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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using FluentAssertions;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Utilities;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using Xunit;

namespace Microsoft.Azure.Commands.Resources.Test.UnitTests.Utilities
{
    public class BicepInstallerTests
    {
        // Built from native segments (not a hardcoded "/fake/profile" literal): a literal "/"
        // gets normalized to "\" by Path.GetDirectoryName on Windows, which made test-computed
        // and production-computed paths differ only on Windows.
        private static readonly string FakeProfileDirectory = Path.Combine(Path.DirectorySeparatorChar.ToString(), "fake", "profile");

        private static string ExpectedFileName => RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "bicep.exe" : "bicep";

        /// <summary>
        /// Matches the uniquely-named temp file DownloadAndInstall writes to before atomically
        /// renaming it into <paramref name="installationPath"/>, so tests can assert against it
        /// without needing to know its random suffix.
        /// </summary>
        private static string IsTempPathFor(string installationPath) => installationPath + ".tmp-";

        /// <summary>
        /// A process invoker mock that succeeds for any invocation (including "chmod +x" on the
        /// non-Windows install path), for tests that exercise a real download/install but aren't
        /// specifically testing process-invocation behavior themselves.
        /// </summary>
        private static IProcessInvoker SucceedingProcessInvoker()
        {
            var mock = new Mock<IProcessInvoker>();
            mock.Setup(x => x.Invoke(It.IsAny<ProcessInput>())).Returns(new ProcessOutput { ExitCode = 0, Stdout = "", Stderr = "" });
            return mock.Object;
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstallationPath_combines_profile_directory_bin_and_platform_specific_file_name()
        {
            var installer = new BicepInstaller(
                Mock.Of<IBicepDownloader>(),
                Mock.Of<IDataStore>(),
                Mock.Of<IProcessInvoker>(),
                FakeProfileDirectory);

            installer.GetInstallationDirectory().Should().Be(Path.Combine(FakeProfileDirectory, "bin"));
            installer.GetInstallationPath().Should().Be(Path.Combine(FakeProfileDirectory, "bin", ExpectedFileName));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_returns_existing_path_without_downloading_when_already_installed()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var expectedPath = Path.Combine(FakeProfileDirectory, "bin", ExpectedFileName);
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);

            var result = installer.EnsureInstalled();

            result.Should().Be(expectedPath);
            downloaderMock.Verify(x => x.GetLatestReleaseTag(), Times.Never);
            downloaderMock.Verify(x => x.DownloadFile(It.IsAny<string>()), Times.Never);
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_downloads_and_writes_file_when_not_already_installed()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            var processInvokerMock = new Mock<IProcessInvoker>();

            var expectedPath = Path.Combine(FakeProfileDirectory, "bin", ExpectedFileName);
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(false);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);
            processInvokerMock.Setup(x => x.Invoke(It.IsAny<ProcessInput>())).Returns(new ProcessOutput { ExitCode = 0, Stdout = "", Stderr = "" });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, processInvokerMock.Object, FakeProfileDirectory);

            var verboseMessages = new List<string>();
            var result = installer.EnsureInstalled(msg => verboseMessages.Add(msg));

            result.Should().Be(expectedPath);
            dataStoreMock.Verify(x => x.CreateDirectory(installationDirectory), Times.Once);
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
            dataStoreMock.Verify(x => x.WriteFile(Path.Combine(installationDirectory, ".bicep-version"), "0.26.54"), Times.Once);
            verboseMessages.Should().Contain(Microsoft.Azure.Commands.ResourceManager.Cmdlets.Properties.Resources.BicepAutoInstallStarting);
            verboseMessages.Should().Contain(string.Format(Microsoft.Azure.Commands.ResourceManager.Cmdlets.Properties.Resources.BicepAutoInstallComplete, "v0.26.54"));

            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                processInvokerMock.Verify(x => x.Invoke(It.Is<ProcessInput>(p => p.Executable == "chmod")), Times.Once);
            }
            else
            {
                processInvokerMock.Verify(x => x.Invoke(It.IsAny<ProcessInput>()), Times.Never);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_does_not_recreate_directory_when_it_already_exists()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();

            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);

            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(new byte[] { 1, 2, 3 });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            installer.EnsureInstalled();

            dataStoreMock.Verify(x => x.CreateDirectory(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_builds_download_url_from_latest_release_tag()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();

            dataStoreMock.Setup(x => x.FileExists(It.IsAny<string>())).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(true);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(new byte[] { 1 });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            installer.EnsureInstalled();

            var expectedExtension = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "";
            string expectedPlatform;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                expectedPlatform = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "win-arm64" : "win-x64";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                expectedPlatform = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "osx-arm64" : "osx-x64";
            }
            else
            {
                expectedPlatform = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "linux-arm64" : "linux-x64";
            }

            var expectedUrl = $"https://downloads.bicep.azure.com/v0.26.54/bicep-{expectedPlatform}{expectedExtension}";
            downloaderMock.Verify(x => x.DownloadFile(expectedUrl), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_selects_musl_asset_when_musl_present_without_glibc()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
            {
                return;
            }

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();

            dataStoreMock.Setup(x => x.FileExists(It.IsAny<string>())).Returns(false);
            dataStoreMock.Setup(x => x.FileExists("/lib/ld-musl-x86_64.so.1")).Returns(true);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(true);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(new byte[] { 1 });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            installer.EnsureInstalled();

            downloaderMock.Verify(x => x.DownloadFile("https://downloads.bicep.azure.com/v0.26.54/bicep-linux-musl-x64"), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_throws_when_download_fails()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();

            dataStoreMock.Setup(x => x.FileExists(It.IsAny<string>())).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(true);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Throws(new Exception("network error"));

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            Assert.Throws<AzPSApplicationException>(() => installer.EnsureInstalled());
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_throws_and_deletes_binary_when_chmod_fails()
        {
            // Regression test: previously, a failed "chmod +x" (e.g. an unsupported filesystem,
            // permissions issue) was silently ignored, leaving a non-executable binary cached as
            // if the install had succeeded - which would then be reused (and keep failing) by
            // every later call, with no way to retry. A failed chmod must now throw and remove
            // the broken binary so the next call starts a fresh download.
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // chmod is only invoked on non-Windows platforms; nothing to test here.
                return;
            }

            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            var processInvokerMock = new Mock<IProcessInvoker>();

            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))))).Returns(true);
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);
            processInvokerMock.Setup(x => x.Invoke(It.Is<ProcessInput>(p => p.Executable == "chmod")))
                .Returns(new ProcessOutput { ExitCode = 1, Stdout = "", Stderr = "chmod: changing permissions: Operation not permitted" });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, processInvokerMock.Object, FakeProfileDirectory);

            Assert.Throws<AzPSApplicationException>(() => installer.EnsureInstalled());

            // The broken binary never reached the final installation path - it's cleaned up from
            // the temp file it was written to, before the (never-attempted) rename into place.
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.DeleteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath)))), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.EndsWith(".bicep-version")), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersions_returns_empty_when_installation_directory_does_not_exist()
        {
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            installer.GetInstalledVersions().Should().BeEmpty();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersions_parses_versioned_subdirectories_and_ignores_others()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            dataStoreMock.Setup(x => x.GetDirectories(installationDirectory)).Returns(new[]
            {
                Path.Combine(installationDirectory, "bicep-0.26.0"),
                Path.Combine(installationDirectory, "bicep-0.30.1"),
                Path.Combine(installationDirectory, "not-a-version-dir"),
            });
            dataStoreMock.Setup(x => x.FileExists(Path.Combine(installationDirectory, "bicep-0.26.0", ExpectedFileName))).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(Path.Combine(installationDirectory, "bicep-0.30.1", ExpectedFileName))).Returns(true);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var versions = installer.GetInstalledVersions();

            versions.Should().HaveCount(2);
            versions.Should().Contain(v => v.ToString() == "0.26.0");
            versions.Should().Contain(v => v.ToString() == "0.30.1");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersions_skips_directories_with_the_versioned_prefix_but_an_unparsable_version_suffix()
        {
            // A directory that matches the "bicep-" prefix but whose suffix isn't a valid semantic version
            // (e.g. left over from a failed/partial install, or created by something else) should be silently
            // skipped rather than causing GetInstalledVersions to throw.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            dataStoreMock.Setup(x => x.GetDirectories(installationDirectory)).Returns(new[]
            {
                Path.Combine(installationDirectory, "bicep-0.26.0"),
                Path.Combine(installationDirectory, "bicep-not-a-version"),
                Path.Combine(installationDirectory, "bicep-"),
            });
            dataStoreMock.Setup(x => x.FileExists(Path.Combine(installationDirectory, "bicep-0.26.0", ExpectedFileName))).Returns(true);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var versions = installer.GetInstalledVersions();

            versions.Should().ContainSingle();
            versions.Should().Contain(v => v.ToString() == "0.26.0");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersions_skips_versioned_directory_whose_executable_is_missing()
        {
            // A versioned directory can exist without its executable if a previous download was
            // interrupted or failed halfway through. Such a directory must not be reported as
            // installed, so that a subsequent resolution retries the download instead of being
            // handed a nonexistent executable path.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            dataStoreMock.Setup(x => x.GetDirectories(installationDirectory)).Returns(new[]
            {
                Path.Combine(installationDirectory, "bicep-0.26.0"),
            });
            dataStoreMock.Setup(x => x.FileExists(It.IsAny<string>())).Returns(false);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            installer.GetInstalledVersions().Should().BeEmpty();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_constraint_reuses_cached_version_without_downloading()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var cachedDirectory = Path.Combine(installationDirectory, "bicep-0.26.0");
            var expectedPath = Path.Combine(cachedDirectory, ExpectedFileName);

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            dataStoreMock.Setup(x => x.GetDirectories(installationDirectory)).Returns(new[] { cachedDirectory });
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse(">=0.26.0", "bicepconfig.json");

            var result = installer.EnsureInstalled(constraint);

            result.Should().Be(expectedPath);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
            downloaderMock.Verify(x => x.DownloadFile(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_constraint_downloads_highest_matching_release_when_not_cached()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedDirectory = Path.Combine(installationDirectory, "bicep-0.30.1");
            var expectedPath = Path.Combine(expectedDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.GetAvailableReleaseTags()).Returns(new[] { "v0.32.0", "v0.30.1", "v0.25.0" });
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse("<=0.30.1", "bicepconfig.json");

            var result = installer.EnsureInstalled(constraint);

            result.Should().Be(expectedPath);
            dataStoreMock.Verify(x => x.CreateDirectory(expectedDirectory), Times.Once);
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_constraint_throws_when_no_release_satisfies_it()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.GetAvailableReleaseTags()).Returns(new[] { "v0.25.0", "v0.24.0" });
            // Neither the fast nor the full release history satisfies the constraint.
            downloaderMock.Setup(x => x.GetAllReleaseTags()).Returns(new[] { "v0.25.0", "v0.24.0" });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse(">=0.26.0", "bicepconfig.json");

            FluentActions.Invoking(() => installer.EnsureInstalled(constraint))
                .Should().Throw<AzPSApplicationException>().WithMessage("*>=0.26.0*");
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_constraint_falls_back_to_full_release_history_when_fast_list_has_no_match()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedDirectory = Path.Combine(installationDirectory, "bicep-0.20.0");
            var expectedPath = Path.Combine(expectedDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            // The fast, recent-only list doesn't contain anything satisfying the range...
            downloaderMock.Setup(x => x.GetAvailableReleaseTags()).Returns(new[] { "v0.32.0", "v0.30.1" });
            // ...but the full release history does.
            downloaderMock.Setup(x => x.GetAllReleaseTags()).Returns(new[] { "v0.32.0", "v0.30.1", "v0.20.0", "v0.15.0" });
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse(">=0.18.0, <0.26.0", "bicepconfig.json");

            var result = installer.EnsureInstalled(constraint);

            result.Should().Be(expectedPath);
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_exact_version_constraint_builds_the_tag_directly_without_a_lookup_call()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedDirectory = Path.Combine(installationDirectory, "bicep-0.26.54");
            var expectedPath = Path.Combine(expectedDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse("0.26.54", "bicepconfig.json");

            var result = installer.EnsureInstalled(constraint);

            result.Should().Be(expectedPath);
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
            downloaderMock.Verify(x => x.GetAllReleaseTags(), Times.Never);
            downloaderMock.Verify(x => x.DownloadFile(It.Is<string>(url => url.Contains("v0.26.54"))), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_exact_version_constraint_throws_when_download_returns_not_found()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            // A null result simulates the download coming back 404, which is how a pinned version
            // that was never actually released is detected (no separate existence check is made).
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns((byte[])null);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse("0.99.0", "bicepconfig.json");

            FluentActions.Invoking(() => installer.EnsureInstalled(constraint))
                .Should().Throw<AzPSApplicationException>().WithMessage("*0.99.0*");
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_with_null_constraint_falls_back_to_unpinned_behavior()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();

            var expectedPath = Path.Combine(FakeProfileDirectory, "bin", ExpectedFileName);
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var result = installer.EnsureInstalled((BicepVersionConstraint)null);

            result.Should().Be(expectedPath);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_no_version_downloads_latest_when_not_installed()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            var result = installer.InstallVersion(null);

            result.ToString().Should().Be("0.26.54");
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
            dataStoreMock.Verify(x => x.WriteFile(metadataPath, "0.26.54"), Times.Once);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_no_version_skips_download_when_latest_already_installed()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");

            var downloaderMock = new Mock<IBicepDownloader>();
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");

            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(true);
            dataStoreMock.Setup(x => x.ReadFileAsText(metadataPath)).Returns("0.26.54");

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var verboseMessages = new List<string>();
            var result = installer.InstallVersion(null, msg => verboseMessages.Add(msg));

            result.ToString().Should().Be("0.26.54");
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            // Even though something's already installed, the latest release still must be looked
            // up (and compared) so a stale install isn't mistaken for "already up to date".
            downloaderMock.Verify(x => x.GetLatestReleaseTag(), Times.Once);
            verboseMessages.Should().Contain(string.Format(Microsoft.Azure.Commands.ResourceManager.Cmdlets.Properties.Resources.BicepVersionAlreadyInstalled, result));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_no_version_downloads_newer_release_when_installed_version_is_stale()
        {
            // Regression test: previously, InstallVersion(null) would return immediately if
            // anything was installed, without ever checking whether a newer release had been
            // published - contradicting 'Install-AzBicep' help text/docs, which say omitting
            // -Version installs the latest release.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.30.1");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(true);
            dataStoreMock.Setup(x => x.ReadFileAsText(metadataPath)).Returns("0.26.54");

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            var replacements = new List<(string Source, string Destination)>();
            installer.ReplaceFile = (source, destination) => replacements.Add((source, destination));

            var result = installer.InstallVersion(null);

            result.ToString().Should().Be("0.30.1");
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            replacements.Should().ContainSingle(r => r.Source.StartsWith(IsTempPathFor(expectedPath)) && r.Destination == expectedPath);
            dataStoreMock.Verify(x => x.RenameFile(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            dataStoreMock.Verify(x => x.WriteFile(metadataPath, "0.30.1"), Times.Once);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_specific_version_downloads_matching_release_tag()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            var result = installer.InstallVersion("0.30.1");

            result.ToString().Should().Be("0.30.1");
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
            dataStoreMock.Verify(x => x.WriteFile(metadataPath, "0.30.1"), Times.Once);
            downloaderMock.Verify(x => x.GetLatestReleaseTag(), Times.Never);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
            downloaderMock.Verify(x => x.DownloadFile(It.Is<string>(url => url.Contains("v0.30.1"))), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_specific_version_overwrites_different_already_installed_version()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(true);
            dataStoreMock.Setup(x => x.ReadFileAsText(metadataPath)).Returns("0.25.0");
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(true);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            var replacements = new List<(string Source, string Destination)>();
            installer.ReplaceFile = (source, destination) => replacements.Add((source, destination));

            var result = installer.InstallVersion("0.30.1");

            result.ToString().Should().Be("0.30.1");
            // A different version was previously installed in the default slot; it must be atomically replaced.
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            replacements.Should().ContainSingle(r => r.Source.StartsWith(IsTempPathFor(expectedPath)) && r.Destination == expectedPath);
            dataStoreMock.Verify(x => x.RenameFile(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            dataStoreMock.Verify(x => x.DeleteFile(expectedPath), Times.Never);
            dataStoreMock.Verify(x => x.WriteFile(metadataPath, "0.30.1"), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_overwrites_real_existing_binary_at_default_install_path()
        {
            // Regression test: DiskDataStore.RenameFile is backed by a non-overwriting
            // File.Move, so it throws if the destination already exists. A mocked IDataStore
            // never exercises that real filesystem behavior, so this test uses a real
            // DiskDataStore against a real temp directory to prove an upgrade/downgrade over an
            // existing default install actually succeeds on disk.
            var realProfileDirectory = Path.Combine(Path.GetTempPath(), "BicepInstallerTests_" + Guid.NewGuid().ToString("N"));
            var installationDirectory = Path.Combine(realProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");

            try
            {
                Directory.CreateDirectory(installationDirectory);
                File.WriteAllBytes(expectedPath, Encoding.UTF8.GetBytes("old-bicep-binary"));
                File.WriteAllText(metadataPath, "0.25.0");

                var newBytes = Encoding.UTF8.GetBytes("new-bicep-binary");
                var downloaderMock = new Mock<IBicepDownloader>();
                downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(newBytes);

                var installer = new BicepInstaller(downloaderMock.Object, new DiskDataStore(), SucceedingProcessInvoker(), realProfileDirectory);

                var result = installer.InstallVersion("0.30.1");

                result.ToString().Should().Be("0.30.1");
                File.ReadAllBytes(expectedPath).Should().BeEquivalentTo(newBytes);
                File.ReadAllText(metadataPath).Should().Be("0.30.1");
            }
            finally
            {
                Directory.Delete(realProfileDirectory, recursive: true);
            }
        }

        [Theory]
        [InlineData("v0.30.1")]
        [InlineData("V0.30.1")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_strips_leading_v_prefix_from_version_parameter(string requestedVersion)
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            var result = installer.InstallVersion(requestedVersion);

            result.ToString().Should().Be("0.30.1");
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_specific_version_skips_download_when_already_installed()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(true);
            dataStoreMock.Setup(x => x.ReadFileAsText(metadataPath)).Returns("0.30.1");

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var result = installer.InstallVersion("0.30.1");

            result.ToString().Should().Be("0.30.1");
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            downloaderMock.Verify(x => x.DownloadFile(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_throws_when_requested_version_has_no_matching_release()
        {
            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns((byte[])null);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            FluentActions.Invoking(() => installer.InstallVersion("0.99.0"))
                .Should().Throw<AzPSApplicationException>().WithMessage("*0.99.0*");
            dataStoreMock.Verify(x => x.WriteFile(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_with_specific_version_handles_old_version_not_in_fast_list()
        {
            // Regression test: an exact -Version pin older than what GetAvailableReleaseTags()'s
            // small, non-paginated list contains must still resolve, since the tag is built
            // directly and downloaded straight from the proxy's full release history.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(false);
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            var result = installer.InstallVersion("0.4.63");

            result.ToString().Should().Be("0.4.63");
            dataStoreMock.Verify(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), fakeBytes), Times.Once);
            dataStoreMock.Verify(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath), Times.Once);
            downloaderMock.Verify(x => x.GetAvailableReleaseTags(), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_throws_for_invalid_version_format()
        {
            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), Mock.Of<IDataStore>(), Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            FluentActions.Invoking(() => installer.InstallVersion("not-a-version"))
                .Should().Throw<AzPSApplicationException>().WithMessage("*not-a-version*");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersion_returns_null_when_nothing_installed()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            installer.GetInstalledVersion().Should().BeNull();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersion_returns_null_when_binary_exists_but_metadata_file_is_missing()
        {
            // Covers a binary installed before this metadata mechanism existed (or placed there
            // by some other means): it should be treated as "not installed" rather than throwing.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(false);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            installer.GetInstalledVersion().Should().BeNull();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetInstalledVersion_returns_parsed_version_from_metadata_file_when_present()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(true);
            dataStoreMock.Setup(x => x.ReadFileAsText(metadataPath)).Returns("0.30.1");

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            installer.GetInstalledVersion().ToString().Should().Be("0.30.1");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void Uninstall_deletes_default_slot_binary_and_metadata_file_only()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var installedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");
            // The internal versioned cache (used for pinned 'bicepconfig.json' compilation) must
            // never be touched by this cmdlet now - this is the crux of the redesign.
            var versionedDirectory = Path.Combine(installationDirectory, "bicep-0.26.0");

            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(installedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(true);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var result = installer.Uninstall();

            result.Should().BeTrue();
            dataStoreMock.Verify(x => x.DeleteFile(installedPath), Times.Once);
            dataStoreMock.Verify(x => x.DeleteFile(metadataPath), Times.Once);
            dataStoreMock.Verify(x => x.DeleteDirectory(It.IsAny<string>()), Times.Never);
            dataStoreMock.Verify(x => x.GetDirectories(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void Uninstall_returns_false_and_does_not_delete_when_nothing_installed()
        {
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var installedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(installedPath)).Returns(false);

            var installer = new BicepInstaller(Mock.Of<IBicepDownloader>(), dataStoreMock.Object, Mock.Of<IProcessInvoker>(), FakeProfileDirectory);

            var verboseMessages = new List<string>();
            var result = installer.Uninstall(msg => verboseMessages.Add(msg));

            result.Should().BeFalse();
            dataStoreMock.Verify(x => x.DeleteFile(It.IsAny<string>()), Times.Never);
            verboseMessages.Should().Contain(Microsoft.Azure.Commands.ResourceManager.Cmdlets.Properties.Resources.BicepUninstallNothingInstalled);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_does_not_throw_when_another_process_wins_a_concurrent_install_of_the_same_pinned_version()
        {
            // Two processes can both try to install the same pinned version into the same
            // version-specific cache folder at once. That folder name already encodes the
            // version, so a destination file appearing there during a failed rename can only be
            // this same version finishing first - a harmless race, safe to ignore.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedDirectory = Path.Combine(installationDirectory, "bicep-0.26.54");
            var expectedPath = Path.Combine(expectedDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))))).Returns(true);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);
            dataStoreMock
                .Setup(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath))
                .Callback(() =>
                {
                    // Simulate the other process having completed its install right before this
                    // rename attempt.
                    dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
                })
                .Throws(new IOException("Cannot create a file when that file already exists."));

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            var constraint = BicepVersionConstraint.Parse("0.26.54", "bicepconfig.json");

            // Must not throw.
            var result = installer.EnsureInstalled(constraint);

            result.Should().Be(expectedPath);
            dataStoreMock.Verify(x => x.DeleteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath)))), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_rethrows_when_rename_fails_for_a_reason_other_than_a_concurrent_install()
        {
            // The above only ignores a failed rename when it's caused by another process winning
            // the race. If the rename fails for any other reason (e.g. no permission, disk
            // full), the file still won't exist at the destination, so the error must still be
            // thrown instead of silently ignored.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(false);
            dataStoreMock.Setup(x => x.FileExists(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))))).Returns(true);
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(false);
            downloaderMock.Setup(x => x.GetLatestReleaseTag()).Returns("v0.26.54");
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);
            dataStoreMock
                .Setup(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath))
                .Throws(new IOException("disk full"));

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);

            Assert.Throws<IOException>(() => installer.EnsureInstalled());

            dataStoreMock.Verify(x => x.DeleteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath)))), Times.Once);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnsureInstalled_rethrows_and_keeps_existing_binary_when_default_installation_replace_fails()
        {
            // Regression test: the default (mutable) install path is reused across versions, so
            // an older version already sitting there must not be mistaken for a same-version
            // race win. A failed replace here must always propagate, and must never delete the
            // previously working binary.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var fakeBytes = Encoding.UTF8.GetBytes("fake-bicep-binary");

            var downloaderMock = new Mock<IBicepDownloader>();
            var dataStoreMock = new Mock<IDataStore>();
            // An older version is already installed at the default path.
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))))).Returns(true);
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            downloaderMock.Setup(x => x.DownloadFile(It.IsAny<string>())).Returns(fakeBytes);

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            installer.ReplaceFile = (_, __) => throw new IOException("file in use");

            Assert.Throws<IOException>(() => installer.InstallVersion("0.30.1"));

            dataStoreMock.Verify(x => x.DeleteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath)))), Times.Once);
            dataStoreMock.Verify(x => x.DeleteFile(expectedPath), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InstallVersion_keeps_binary_and_metadata_in_sync_when_two_different_versions_install_concurrently()
        {
            // Regression test: installing two different versions to the shared default slot at
            // the same time must not let one process's binary-swap and another process's
            // binary-swap+metadata-write interleave - otherwise the binary on disk and the
            // recorded version could end up describing different releases. We force the
            // interleaving that would cause that mismatch, and assert it never happens.
            var installationDirectory = Path.Combine(FakeProfileDirectory, "bin");
            var expectedPath = Path.Combine(installationDirectory, ExpectedFileName);
            var metadataPath = Path.Combine(installationDirectory, ".bicep-version");

            var bytesByVersion = new Dictionary<string, byte[]>
            {
                ["0.30.1"] = Encoding.UTF8.GetBytes("binary-for-0.30.1"),
                ["0.40.0"] = Encoding.UTF8.GetBytes("binary-for-0.40.0"),
            };

            string installedBinaryVersion = null;
            string installedMetadataVersion = null;
            var tempFileContents = new Dictionary<string, byte[]>();
            var firstInstallReachedMetadataWrite = new ManualResetEventSlim(false);
            var secondInstallFinishedDownload = new ManualResetEventSlim(false);
            var allowFirstMetadataWriteToProceed = new ManualResetEventSlim(false);
            var metadataWriteClaimed = 0;

            var downloaderMock = new Mock<IBicepDownloader>();
            downloaderMock.Setup(x => x.DownloadFile(It.Is<string>(u => u.Contains("v0.30.1")))).Returns(bytesByVersion["0.30.1"]);
            downloaderMock
                .Setup(x => x.DownloadFile(It.Is<string>(u => u.Contains("v0.40.0"))))
                .Returns(() =>
                {
                    // Signals that the second install has finished the one slow/async-ish step
                    // (the download) and is about to attempt the lock, so the main thread can
                    // wait for that instead of guessing with a fixed delay.
                    var bytes = bytesByVersion["0.40.0"];
                    secondInstallFinishedDownload.Set();
                    return bytes;
                });

            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.DirectoryExists(installationDirectory)).Returns(true);
            dataStoreMock.Setup(x => x.FileExists(expectedPath)).Returns(() => installedBinaryVersion != null);
            dataStoreMock.Setup(x => x.FileExists(metadataPath)).Returns(() => installedMetadataVersion != null);
            dataStoreMock.Setup(x => x.ReadFileAsText(metadataPath)).Returns(() => installedMetadataVersion);
            dataStoreMock.Setup(x => x.FileExists(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))))).Returns(true);

            dataStoreMock
                .Setup(x => x.WriteFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), It.IsAny<byte[]>()))
                .Callback<string, byte[]>((path, bytes) => tempFileContents[path] = bytes);

            // The first install renames into an empty slot; the second atomically replaces it.
            Action<string, string> swapInBinary = (tempPath, _) =>
            {
                var bytes = tempFileContents[tempPath];
                installedBinaryVersion = bytesByVersion.First(kv => kv.Value.SequenceEqual(bytes)).Key;
            };
            dataStoreMock
                .Setup(x => x.RenameFile(It.Is<string>(p => p.StartsWith(IsTempPathFor(expectedPath))), expectedPath))
                .Callback(swapInBinary);

            dataStoreMock
                .Setup(x => x.WriteFile(metadataPath, It.IsAny<string>()))
                .Callback<string, string>((_, version) =>
                {
                    // Pause the first install right before it records its version, so a second
                    // install - if the lock didn't exist - could fully swap in a different
                    // binary and metadata before this one finally (wrongly) overwrites just the
                    // metadata.
                    if (Interlocked.Exchange(ref metadataWriteClaimed, 1) == 0)
                    {
                        firstInstallReachedMetadataWrite.Set();
                        allowFirstMetadataWriteToProceed.Wait(TimeSpan.FromSeconds(5));
                    }

                    installedMetadataVersion = version;
                });

            var installer = new BicepInstaller(downloaderMock.Object, dataStoreMock.Object, SucceedingProcessInvoker(), FakeProfileDirectory);
            installer.ReplaceFile = swapInBinary;

            Exception firstInstallException = null;
            Exception secondInstallException = null;
            var firstInstall = new Thread(() =>
            {
                try
                {
                    installer.InstallVersion("0.30.1");
                }
                catch (Exception ex)
                {
                    firstInstallException = ex;
                }
            });
            var secondInstall = new Thread(() =>
            {
                try
                {
                    firstInstallReachedMetadataWrite.Wait(TimeSpan.FromSeconds(5));
                    installer.InstallVersion("0.40.0");
                }
                catch (Exception ex)
                {
                    secondInstallException = ex;
                }
            });

            firstInstall.Start();
            secondInstall.Start();

            // Wait for the second install to reach the lock attempt instead of guessing a delay.
            secondInstallFinishedDownload.Wait(TimeSpan.FromSeconds(5)).Should().BeTrue("the second install should reach the lock attempt while the first is paused inside it");
            allowFirstMetadataWriteToProceed.Set();

            firstInstall.Join(TimeSpan.FromSeconds(10));
            secondInstall.Join(TimeSpan.FromSeconds(10));

            firstInstallException.Should().BeNull();
            secondInstallException.Should().BeNull();

            // Whichever version ends up recorded, the binary on disk must be that same version -
            // never a mix of one version's binary with another version's metadata.
            installedMetadataVersion.Should().NotBeNull();
            installedBinaryVersion.Should().Be(installedMetadataVersion);
        }
    }
}
