// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

namespace Microsoft.Azure.Commands.ResourceManager.Cmdlets.Utilities
{
    using Microsoft.Azure.Commands.Common.Authentication;
    using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
    using Microsoft.Azure.Commands.Common.Exceptions;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;

    /// <summary>
    /// Handles automatically downloading and installing Bicep when it cannot be found on the PATH,
    /// mirroring the behavior of the Azure CLI's Bicep auto-install support.
    /// </summary>
    internal class BicepInstaller
    {
        private const string DownloadUrlTemplate = "https://downloads.bicep.azure.com/{0}/bicep-{1}{2}";

        /// <summary>
        /// Prefix used for the per-version cache subdirectories created when a 'bicep.version'
        /// constraint is in effect, e.g. "bin/bicep-0.26.0/".
        /// </summary>
        private const string VersionedDirectoryPrefix = "bicep-";

        /// <summary>
        /// Name of the sidecar metadata file, written alongside the unpinned/default Bicep
        /// executable, that records which version is currently installed there. The default
        /// install location has no version-bearing folder name (unlike the versioned cache), so
        /// this file is the only way to answer "what version is installed?" without invoking the
        /// binary itself.
        /// </summary>
        private const string InstalledVersionMetadataFileName = ".bicep-version";

        private readonly IBicepDownloader downloader;
        private readonly IDataStore dataStore;
        private readonly IProcessInvoker processInvoker;
        private readonly string profileDirectory;

        /// <summary>
        /// Atomically replaces an existing file with another, keeping the original intact on failure.
        /// Settable so unit tests using a mocked <see cref="IDataStore"/> can substitute a fake.
        /// </summary>
        internal Action<string, string> ReplaceFile { get; set; } =
            (source, destination) => File.Replace(source, destination, destinationBackupFileName: null);

        public static BicepInstaller Create()
            => new BicepInstaller(BicepDownloader.Create(), FileUtilities.DataStore, ProcessInvoker.Create(), AzureSession.Instance.ProfileDirectory);

        public BicepInstaller(IBicepDownloader downloader, IDataStore dataStore, IProcessInvoker processInvoker, string profileDirectory)
        {
            this.downloader = downloader;
            this.dataStore = dataStore;
            this.processInvoker = processInvoker;
            this.profileDirectory = profileDirectory;
        }

        /// <summary>
        /// The directory Bicep is installed to: "{ProfileDirectory}/bin". This is used only for the unpinned
        /// (no 'bicep.version' constraint) case; pinned versions are cached separately, see
        /// <see cref="GetVersionedInstallationDirectory"/>.
        /// </summary>
        public string GetInstallationDirectory()
            => Path.Combine(profileDirectory, "bin");

        /// <summary>
        /// The full path to the unpinned Bicep executable.
        /// </summary>
        public string GetInstallationPath()
            => Path.Combine(GetInstallationDirectory(), IsWindows() ? "bicep.exe" : "bicep");

        /// <summary>
        /// The full path to the sidecar metadata file recording the version currently installed
        /// at <see cref="GetInstallationPath"/>.
        /// </summary>
        private string GetInstalledVersionMetadataPath()
            => Path.Combine(GetInstallationDirectory(), InstalledVersionMetadataFileName);

        /// <summary>
        /// Returns the version currently installed at the default (unpinned) location, backing
        /// the 'Get-AzBicepVersion' cmdlet; or null if nothing is installed there, or its
        /// recorded version is missing/unreadable.
        /// </summary>
        public BicepSemanticVersion GetInstalledVersion()
        {
            if (!dataStore.FileExists(GetInstallationPath()) || !dataStore.FileExists(GetInstalledVersionMetadataPath()))
            {
                return null;
            }

            BicepSemanticVersion version;
            BicepSemanticVersion.TryParse(dataStore.ReadFileAsText(GetInstalledVersionMetadataPath()), out version);
            return version;
        }

        /// <summary>
        /// The cache directory for a specific installed Bicep version, e.g. "{bin}/bicep-0.26.0/".
        /// Multiple pinned versions are cached side-by-side so that switching between projects
        /// pinned to different versions does not require re-downloading each time.
        /// </summary>
        public string GetVersionedInstallationDirectory(BicepSemanticVersion version)
            => Path.Combine(GetInstallationDirectory(), VersionedDirectoryPrefix + version.ToString());

        /// <summary>
        /// The full path to the Bicep executable for a specific version.
        /// </summary>
        public string GetVersionedInstallationPath(BicepSemanticVersion version)
            => Path.Combine(GetVersionedInstallationDirectory(version), IsWindows() ? "bicep.exe" : "bicep");

        /// <summary>
        /// Enumerates the versions currently cached under the installation directory, by
        /// scanning for "bicep-{version}" subdirectories. A directory is only counted if its
        /// Bicep executable actually exists inside it - a failed or interrupted download can
        /// leave behind an empty versioned directory, which must not be reported as installed
        /// (otherwise later resolutions would be handed a nonexistent executable instead of
        /// retrying the download).
        /// </summary>
        public IReadOnlyList<BicepSemanticVersion> GetInstalledVersions()
        {
            var versions = new List<BicepSemanticVersion>();

            var baseDirectory = GetInstallationDirectory();
            if (!dataStore.DirectoryExists(baseDirectory))
            {
                return versions;
            }

            foreach (var directory in dataStore.GetDirectories(baseDirectory))
            {
                var name = Path.GetFileName(directory);
                if (name == null || !name.StartsWith(VersionedDirectoryPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                BicepSemanticVersion version;
                if (!BicepSemanticVersion.TryParse(name.Substring(VersionedDirectoryPrefix.Length), out version))
                {
                    continue;
                }

                if (dataStore.FileExists(GetVersionedInstallationPath(version)))
                {
                    versions.Add(version);
                }
            }

            return versions;
        }

        /// <summary>
        /// Parses a GitHub release tag (e.g. "v0.26.54") into a <see cref="BicepSemanticVersion"/>.
        /// Unlike a 'bicep.version' config value, release tags are always "v"-prefixed, so that
        /// prefix is stripped here rather than in <see cref="BicepSemanticVersion"/> itself (which
        /// otherwise mirrors the Bicep compiler's own, stricter parsing).
        /// </summary>
        private static bool TryParseReleaseTag(string tag, out BicepSemanticVersion version)
        {
            version = null;
            if (string.IsNullOrEmpty(tag))
            {
                return false;
            }

            var trimmed = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag.Substring(1) : tag;
            return BicepSemanticVersion.TryParse(trimmed, out version);
        }

        /// <summary>
        /// Returns the highest cached installed version that satisfies the given constraint, or
        /// null if none of the currently-cached versions satisfy it.
        /// </summary>
        public BicepSemanticVersion FindSatisfyingInstalledVersion(BicepVersionConstraint constraint)
        {
            BicepSemanticVersion best = null;
            foreach (var version in GetInstalledVersions())
            {
                if (constraint.IsSatisfiedBy(version) && (best == null || version.CompareTo(best) > 0))
                {
                    best = version;
                }
            }

            return best;
        }

        /// <summary>
        /// Returns the path to a working Bicep installation, downloading and installing it first if necessary.
        /// </summary>
        public string EnsureInstalled(BicepUtility.OutputCallback writeVerbose = null)
        {
            var installationPath = GetInstallationPath();
            if (dataStore.FileExists(installationPath))
            {
                return installationPath;
            }

            writeVerbose?.Invoke(Properties.Resources.BicepAutoInstallStarting);

            string releaseTag;
            try
            {
                releaseTag = downloader.GetLatestReleaseTag();
            }
            catch (Exception ex)
            {
                throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, ex.Message));
            }

            BicepSemanticVersion installedVersion;
            if (releaseTag == null || !TryParseReleaseTag(releaseTag, out installedVersion))
            {
                throw new AzPSApplicationException(string.Format(Properties.Resources.BicepVersionNoMatchingReleaseFound, "latest", releaseTag));
            }

            DownloadAndInstall(releaseTag, installationPath, installedVersion);

            writeVerbose?.Invoke(string.Format(Properties.Resources.BicepAutoInstallComplete, releaseTag));

            return installationPath;
        }

        /// <summary>
        /// Returns the path to a Bicep installation satisfying the given 'bicep.version' constraint,
        /// downloading and caching a matching version first if necessary. If <paramref name="constraint"/>
        /// is null, this delegates to the unpinned <see cref="EnsureInstalled(BicepUtility.OutputCallback)"/> behavior.
        /// </summary>
        public string EnsureInstalled(BicepVersionConstraint constraint, BicepUtility.OutputCallback writeVerbose = null)
        {
            if (constraint == null)
            {
                return EnsureInstalled(writeVerbose);
            }

            var existingVersion = FindSatisfyingInstalledVersion(constraint);
            if (existingVersion != null)
            {
                return GetVersionedInstallationPath(existingVersion);
            }

            writeVerbose?.Invoke(Properties.Resources.BicepAutoInstallStarting);

            string selectedTag;
            BicepSemanticVersion selectedVersion;

            if (constraint.IsExactVersion)
            {
                // Build the tag directly; a non-existent version is caught later by
                // DownloadAndInstall via a 404 download result.
                selectedVersion = constraint.LowerBound.Version;
                selectedTag = "v" + selectedVersion;
            }
            else
            {
                IReadOnlyList<string> availableTags;
                try
                {
                    availableTags = downloader.GetAvailableReleaseTags();
                }
                catch (Exception ex)
                {
                    throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, ex.Message));
                }

                SelectHighestSatisfyingRelease(availableTags, constraint, out selectedTag, out selectedVersion);

                if (selectedVersion == null)
                {
                    // The fast list only contains the most recent releases; fall back to the
                    // full (paginated) release history in case an older release satisfies the
                    // range.
                    try
                    {
                        availableTags = downloader.GetAllReleaseTags();
                    }
                    catch (Exception ex)
                    {
                        throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, ex.Message));
                    }

                    SelectHighestSatisfyingRelease(availableTags, constraint, out selectedTag, out selectedVersion);
                }

                if (selectedVersion == null)
                {
                    throw new AzPSApplicationException(string.Format(
                        Properties.Resources.BicepVersionNoMatchingReleaseFound,
                        constraint,
                        string.Join(", ", availableTags)));
                }
            }

            var installationPath = GetVersionedInstallationPath(selectedVersion);
            DownloadAndInstall(selectedTag, installationPath, exactVersionToReportIfNotFound: constraint.IsExactVersion ? selectedVersion : null);

            writeVerbose?.Invoke(string.Format(Properties.Resources.BicepAutoInstallComplete, selectedTag));

            return installationPath;
        }

        /// <summary>
        /// Picks the highest version among <paramref name="tags"/> that satisfies
        /// <paramref name="constraint"/>, or leaves both outputs null if none do.
        /// </summary>
        private static void SelectHighestSatisfyingRelease(IReadOnlyList<string> tags, BicepVersionConstraint constraint, out string selectedTag, out BicepSemanticVersion selectedVersion)
        {
            selectedTag = null;
            selectedVersion = null;
            foreach (var tag in tags)
            {
                BicepSemanticVersion candidate;
                if (!TryParseReleaseTag(tag, out candidate) || !constraint.IsSatisfiedBy(candidate))
                {
                    continue;
                }

                if (selectedVersion == null || candidate.CompareTo(selectedVersion) > 0)
                {
                    selectedVersion = candidate;
                    selectedTag = tag;
                }
            }
        }

        /// <summary>
        /// Installs a specific Bicep version (or the latest available version, if
        /// <paramref name="version"/> is null or empty) into the single default/unpinned
        /// location, backing the 'Install-AzBicep' cmdlet - matching 'az bicep install'
        /// semantics. If the requested version is already installed there, this is a no-op;
        /// otherwise, any previously installed version in that location is overwritten.
        /// </summary>
        /// <returns>The installed (or already-installed) version.</returns>
        public BicepSemanticVersion InstallVersion(string version, BicepUtility.OutputCallback writeVerbose = null)
        {
            var installedVersion = GetInstalledVersion();
            string releaseTag;
            BicepSemanticVersion targetVersion;

            if (string.IsNullOrEmpty(version))
            {
                try
                {
                    releaseTag = downloader.GetLatestReleaseTag();
                }
                catch (Exception ex)
                {
                    throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, ex.Message));
                }

                if (releaseTag == null || !TryParseReleaseTag(releaseTag, out targetVersion))
                {
                    throw new AzPSApplicationException(string.Format(Properties.Resources.BicepVersionNoMatchingReleaseFound, "latest", releaseTag));
                }

                // Only skip the download if what's already installed matches the latest release;
                // otherwise, a newer release is available and must be installed (and -Version
                // being omitted means "install the latest", not "keep whatever's already there").
                if (installedVersion != null && installedVersion.CompareTo(targetVersion) == 0)
                {
                    writeVerbose?.Invoke(string.Format(Properties.Resources.BicepVersionAlreadyInstalled, installedVersion));
                    return installedVersion;
                }
            }
            else
            {
                // Accept an optional leading "v"/"V" in -Version (as GitHub release tags use,
                // e.g. "v0.26.0", and as 'az bicep install --version' also accepts), for
                // parity. A 'bicep.version' config value is not normalized this
                // way - it goes through BicepVersionConstraint/BicepVersionComparator instead,
                // never through this code path.
                var normalizedVersion = version.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                    ? version.Substring(1)
                    : version;

                if (!BicepSemanticVersion.TryParse(normalizedVersion, out targetVersion))
                {
                    throw new AzPSApplicationException(string.Format(Properties.Resources.BicepVersionInvalidFormat, version));
                }

                // If this exact version is already installed, there's no need to resolve/
                // validate it against the list of available releases or make any network calls.
                if (installedVersion != null && installedVersion.CompareTo(targetVersion) == 0)
                {
                    writeVerbose?.Invoke(string.Format(Properties.Resources.BicepVersionAlreadyInstalled, targetVersion));
                    return targetVersion;
                }

                // Build the tag directly; a non-existent version is caught later by
                // DownloadAndInstall via a 404 download result.
                releaseTag = "v" + targetVersion;
            }

            writeVerbose?.Invoke(Properties.Resources.BicepAutoInstallStarting);
            DownloadAndInstall(releaseTag, GetInstallationPath(), targetVersion, exactVersionToReportIfNotFound: string.IsNullOrEmpty(version) ? null : targetVersion);
            writeVerbose?.Invoke(string.Format(Properties.Resources.BicepAutoInstallComplete, releaseTag));

            return targetVersion;
        }

        /// <summary>
        /// Removes the Bicep installation at the single default/unpinned location, backing the
        /// 'Uninstall-AzBicep' cmdlet - matching 'az bicep uninstall' semantics. Anything else
        /// that happens to live alongside it is left untouched - including the internal versioned
        /// cache used automatically for pinned 'bicepconfig.json' compilation, which is not
        /// managed by this cmdlet and is left in place.
        /// </summary>
        /// <returns>True if anything was removed; false if there was no managed installation to remove.</returns>
        public bool Uninstall(BicepUtility.OutputCallback writeVerbose = null)
        {
            var installationPath = GetInstallationPath();

            // Uses the same lock as DownloadAndInstall so a concurrent install can't rename its
            // binary into place, only to have it deleted here before its metadata is written.
            using (var installLock = CreateInstallLock(installationPath))
            {
                AcquireInstallLock(installLock);
                try
                {
                    if (!dataStore.FileExists(installationPath))
                    {
                        writeVerbose?.Invoke(Properties.Resources.BicepUninstallNothingInstalled);
                        return false;
                    }

                    dataStore.DeleteFile(installationPath);

                    var metadataPath = GetInstalledVersionMetadataPath();
                    if (dataStore.FileExists(metadataPath))
                    {
                        dataStore.DeleteFile(metadataPath);
                    }
                }
                finally
                {
                    installLock.ReleaseMutex();
                }
            }

            writeVerbose?.Invoke(string.Format(Properties.Resources.BicepUninstallComplete, installationPath));
            return true;
        }

        /// <summary>
        /// Downloads the release for <paramref name="releaseTag"/> and installs it at
        /// <paramref name="installationPath"/>, writing the sidecar metadata file when
        /// <paramref name="installedVersion"/> is given.
        /// </summary>
        /// <param name="releaseTag">The release tag (e.g. "v0.26.54") to download.</param>
        /// <param name="installationPath">Where the downloaded binary is installed.</param>
        /// <param name="installedVersion">Version to record in the metadata file; null for the per-version cache.</param>
        /// <param name="exactVersionToReportIfNotFound">Pinned version to name in the error if the download 404s.</param>
        /// <remarks>
        /// Installs via a temp file + atomic rename, so a race with a concurrent install
        /// either wins cleanly or returns quietly rather than failing.
        /// </remarks>
        private void DownloadAndInstall(string releaseTag, string installationPath, BicepSemanticVersion installedVersion = null, BicepSemanticVersion exactVersionToReportIfNotFound = null)
        {
            var installationDirectory = Path.GetDirectoryName(installationPath);
            if (!dataStore.DirectoryExists(installationDirectory))
            {
                dataStore.CreateDirectory(installationDirectory);
            }

            var targetPlatform = GetTargetPlatform();
            var extension = IsWindows() ? ".exe" : string.Empty;

            byte[] fileContents;
            try
            {
                var downloadUrl = string.Format(DownloadUrlTemplate, releaseTag, targetPlatform, extension);
                fileContents = downloader.DownloadFile(downloadUrl);
            }
            catch (Exception ex)
            {
                throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, ex.Message));
            }

            if (fileContents == null)
            {
                // A null result means the download request came back 404 Not Found.
                if (exactVersionToReportIfNotFound != null)
                {
                    throw new AzPSApplicationException(string.Format(Properties.Resources.BicepVersionExactReleaseNotFound, exactVersionToReportIfNotFound));
                }

                throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, Properties.Resources.BicepDownloadAssetNotFound));
            }

            // Only the default (mutable) install path is reused across different version
            // installs, so only it needs cross-process exclusion: without it, one process's
            // rename and another process's rename+metadata-write could interleave, leaving the
            // binary on disk and the recorded version pointing at different releases. The
            // per-version cache has no such shared slot, so it skips the lock.
            if (installedVersion != null)
            {
                using (var installLock = CreateInstallLock(installationPath))
                {
                    AcquireInstallLock(installLock);
                    try
                    {
                        InstallDownloadedFile(installationPath, installedVersion, fileContents);
                    }
                    finally
                    {
                        installLock.ReleaseMutex();
                    }
                }
            }
            else
            {
                InstallDownloadedFile(installationPath, installedVersion, fileContents);
            }
        }

        /// <summary>
        /// Creates (but does not acquire) the named, OS-wide mutex that guards concurrent
        /// installs to <paramref name="installationPath"/>. The name is a hash of the path so it
        /// stays within the OS's mutex-name length limit while still being unique per path.
        /// </summary>
        private static Mutex CreateInstallLock(string installationPath)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(installationPath));
                var hash = BitConverter.ToString(hashBytes).Replace("-", string.Empty);
                // Use a machine-wide mutex so concurrent installs are coordinated across all
                // sessions of the same user, falling back to a session-scoped mutex if the
                // environment doesn't allow creating machine-wide named objects.
                try
                {
                    return new Mutex(initiallyOwned: false, name: "Global\\AzPSBicepInstall-" + hash);
                }
                catch (UnauthorizedAccessException)
                {
                    return new Mutex(initiallyOwned: false, name: "Local\\AzPSBicepInstall-" + hash);
                }
            }
        }

        /// <summary>
        /// Waits for <paramref name="installLock"/>, treating an abandoned mutex (left behind by
        /// a process that crashed mid-install) the same as a normal acquisition.
        /// </summary>
        private static void AcquireInstallLock(Mutex installLock)
        {
            try
            {
                installLock.WaitOne();
            }
            catch (AbandonedMutexException)
            {
                // Previous holder crashed; we still own the lock now, so just proceed.
            }
        }

        /// <summary>
        /// Writes <paramref name="fileContents"/> to <paramref name="installationPath"/> via a
        /// temp file + atomic rename, and records <paramref name="installedVersion"/> in the
        /// sidecar metadata file once the rename succeeds (unpinned slot only).
        /// </summary>
        private void InstallDownloadedFile(string installationPath, BicepSemanticVersion installedVersion, byte[] fileContents)
        {
            var tempPath = installationPath + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                dataStore.WriteFile(tempPath, fileContents);

                if (!IsWindows())
                {
                    var chmodOutput = processInvoker.Invoke(new ProcessInput { Executable = "chmod", Arguments = $"+x \"{tempPath}\"" });
                    if (chmodOutput.ExitCode != 0)
                    {
                        throw new AzPSApplicationException(string.Format(Properties.Resources.BicepDownloadFailed, chmodOutput.Stderr));
                    }
                }

                try
                {
                    // The default install path is reused across versions, and RenameFile won't
                    // overwrite an existing file. Replace it atomically so concurrent Bicep
                    // launches never see a missing binary, and the old one survives a failure.
                    if (installedVersion != null && dataStore.FileExists(installationPath))
                    {
                        try
                        {
                            ReplaceFile(tempPath, installationPath);
                        }
                        catch (FileNotFoundException) when (!dataStore.FileExists(installationPath))
                        {
                            // Destination was removed after the check above; a plain rename suffices.
                            dataStore.RenameFile(tempPath, installationPath);
                        }
                    }
                    else
                    {
                        dataStore.RenameFile(tempPath, installationPath);
                    }
                }
                catch (IOException) when (installedVersion == null && dataStore.FileExists(installationPath))
                {
                    // Only version-specific cache paths identify the requested binary just by
                    // existing, so only those can safely treat a failed rename as a harmless
                    // race loss. The default (mutable) install path is reused across versions,
                    // so an existing file there could just be a stale older version left behind
                    // by a genuine failure - that must still propagate as an error.
                    return;
                }
            }
            finally
            {
                if (dataStore.FileExists(tempPath))
                {
                    dataStore.DeleteFile(tempPath);
                }
            }

            if (installedVersion != null)
            {
                dataStore.WriteFile(GetInstalledVersionMetadataPath(), installedVersion.ToString());
            }
        }

        private static bool IsWindows()
            => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        /// <summary>
        /// Maps the current OS/architecture to a Bicep release asset platform suffix (e.g. "win-x64")
        /// </summary>
        private string GetTargetPlatform()
        {
            var isArm64 = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;

            if (IsWindows())
            {
                return isArm64 ? "win-arm64" : "win-x64";
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                return isArm64 ? "osx-arm64" : "osx-x64";
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                if (isArm64)
                {
                    return "linux-arm64";
                }

                return HasMuslLibraryOnly() ? "linux-musl-x64" : "linux-x64";
            }

            throw new AzPSApplicationException(Properties.Resources.BicepUnsupportedPlatform);
        }

        /// <summary>
        /// Detects Alpine/musl-based Linux (musl present, glibc absent).
        /// </summary>
        private bool HasMuslLibraryOnly()
            => dataStore.FileExists("/lib/ld-musl-x86_64.so.1") && !dataStore.FileExists("/lib/x86_64-linux-gnu/libc.so.6");
    }
}
