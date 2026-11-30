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
    using Newtonsoft.Json.Linq;
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;

    public interface IBicepDownloader
    {
        /// <summary>
        /// Resolves the tag name (e.g. "v0.26.54") of the latest published Bicep release.
        /// </summary>
        string GetLatestReleaseTag();

        /// <summary>
        /// Resolves the tag names (e.g. "v0.26.54") of the most recent published Bicep releases,
        /// newest first, so that a specific version satisfying a 'bicep.version' constraint can
        /// be selected. This list is capped to a small number of recent releases - it is not the
        /// complete release history - so it is only suitable for resolving range constraints
        /// against recent versions; see <see cref="GetAllReleaseTags"/> for callers that need to
        /// reach older releases. An exact pinned version is instead downloaded directly via
        /// <see cref="DownloadFile"/> without going through this list.
        /// </summary>
        IReadOnlyList<string> GetAvailableReleaseTags();

        /// <summary>
        /// Resolves the tag names (e.g. "v0.26.54") of every published Bicep release, by
        /// paginating through the complete release history. Slower than
        /// <see cref="GetAvailableReleaseTags"/>, so it is meant as a fallback for range
        /// constraints that aren't satisfied by the fast, recent-only list.
        /// </summary>
        IReadOnlyList<string> GetAllReleaseTags();

        /// <summary>
        /// Downloads the file at the given URL and returns its raw contents, or null if the
        /// server responded with 404 Not Found.
        /// </summary>
        /// <remarks>
        /// Bicep's distribution storage holds every release ever published, even ones older
        /// than <see cref="GetAvailableReleaseTags"/>'s capped list. So for a pinned version,
        /// callers build the download URL directly instead of checking existence first; a
        /// 404 (returned as null) means that version was never released.
        /// </remarks>
        byte[] DownloadFile(string url);
    }

    public class BicepDownloader : IBicepDownloader
    {
        // Bicep's official, purpose-built distribution endpoint (also used by the official
        // "bicep-deploy" GitHub Action/ADO task). Unlike the raw GitHub API, this requires no
        // User-Agent header, isn't subject to GitHub's unauthenticated rate limits, and returns
        // the releases list in a single, non-paginated response.
        private const string DownloadBaseUrl = "https://downloads.bicep.azure.com";

        private const string LatestReleaseUrl = DownloadBaseUrl + "/releases/latest";

        private const string ReleasesListUrl = DownloadBaseUrl + "/releases";

        // The raw GitHub Releases API, used only as a fallback for releases older than what the
        // fast, non-paginated downloads.bicep.azure.com list contains. Unlike that endpoint, this
        // one requires a User-Agent header and supports real pagination and per-tag lookups.
        private const string GitHubReleasesUrl = "https://api.github.com/repos/Azure/bicep/releases";

        private const string GitHubUserAgent = "azure-powershell-bicep-installer";

        private const int GitHubReleasesPageSize = 100;

        private static IBicepDownloader Instance = null;

        /// <summary>
        /// This hook can be used by the test framework to provide a mock IBicepDownloader instance,
        /// so that tests do not depend on real network access.
        /// </summary>
        /// <param name="instance">The downloader instance</param>
        public static void InitializeWithMock(IBicepDownloader instance)
            => Instance = instance;

        public static IBicepDownloader Create()
            => Instance ?? new BicepDownloader();

        private readonly HttpClient httpClient;

        public BicepDownloader()
            : this(new HttpClient())
        {
        }

        /// <summary>
        /// Lets tests inject an <see cref="HttpClient"/> backed by a fake handler, so they can
        /// exercise the real parsing logic without hitting the network.
        /// </summary>
        internal BicepDownloader(HttpClient httpClient)
        {
            this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        public string GetLatestReleaseTag()
        {
            var response = httpClient.GetStringAsync(LatestReleaseUrl).GetAwaiter().GetResult();
            var json = JObject.Parse(response);
            return json["tag_name"]?.ToString();
        }

        public IReadOnlyList<string> GetAvailableReleaseTags()
        {
            var response = httpClient.GetStringAsync(ReleasesListUrl).GetAwaiter().GetResult();
            var releases = JArray.Parse(response);

            var tags = new List<string>();
            foreach (var release in releases)
            {
                var tag = release["tag_name"]?.ToString();
                if (!string.IsNullOrEmpty(tag))
                {
                    tags.Add(tag);
                }
            }

            return tags;
        }

        public IReadOnlyList<string> GetAllReleaseTags()
        {
            var tags = new List<string>();
            var page = 1;
            while (true)
            {
                var url = $"{GitHubReleasesUrl}?per_page={GitHubReleasesPageSize}&page={page}";
                var response = SendGitHubApiRequest(url);
                var releases = JArray.Parse(response ?? "[]");
                if (releases.Count == 0)
                {
                    break;
                }

                foreach (var release in releases)
                {
                    var tag = release["tag_name"]?.ToString();
                    if (!string.IsNullOrEmpty(tag))
                    {
                        tags.Add(tag);
                    }
                }

                page++;
            }

            return tags;
        }

        public byte[] DownloadFile(string url)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                var response = httpClient.SendAsync(request).GetAwaiter().GetResult();

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                response.EnsureSuccessStatusCode();
                return response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// Sends a GET request to the GitHub Releases API (which, unlike
        /// downloads.bicep.azure.com, requires a User-Agent header) and returns the raw response
        /// body, or null if the resource wasn't found (404).
        /// </summary>
        private string SendGitHubApiRequest(string url)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.UserAgent.ParseAdd(GitHubUserAgent);
                var response = httpClient.SendAsync(request).GetAwaiter().GetResult();

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                response.EnsureSuccessStatusCode();
                return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
        }
    }
}
