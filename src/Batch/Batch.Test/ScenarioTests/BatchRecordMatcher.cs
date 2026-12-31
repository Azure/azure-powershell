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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Azure.Commands.TestFx.Recorder;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    /// <summary>
    /// Matches a recorded request by method and URL, like the default matcher, and also by the JSON body of POST,
    /// PUT and PATCH requests. In playback, a cmdlet that sends a different body than the recorded one then fails
    /// with "Unable to find a matching HTTP request" instead of passing. The API versions of Track 1 and Track 2 count as
    /// the same, as does the position of recursive in a file request. Which SDK a cmdlet uses doesn't show here,
    /// only in the request tests.
    /// </summary>
    public class BatchRecordMatcher : PermissiveRecordMatcherWithApiExclusion
    {
        private static readonly HashSet<string> MethodsWithBody = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH" };

        // Only for pools, jobs and job schedules, because the default matcher leaves the API version out for the rest. And only a
        // whole query parameter: the path of a file or another value can have the same text.
        private static readonly Regex Track1ApiVersion = new Regex(
            @"^(/(?:pools|jobs|jobschedules)(?:/[^?]*)?\?(?:[^&]*&)*api-version=)" + Regex.Escape(FakeBatchService.Track1ApiVersion) + "(?=&|$)");

        // Track 1 puts recursive first on file lists and deletes, Track 2 last. Keep the escaped filter and path as sent.
        private static readonly Regex Track1FileQuery = new Regex(
            @"^(/(?:jobs/[^/?]+/tasks|pools/[^/?]+/nodes)/[^/?]+/files(?:/[^?]+)?\?)(recursive=true|recursive=false)&(api-version=[^&]+(?:&\$filter=[^&]+)?)$");

        public BatchRecordMatcher(bool ignoreResourcesClient, Dictionary<string, string> providers, Dictionary<string, string> userAgents)
            : base(ignoreResourcesClient, providers, userAgents)
        {
        }

        public override string GetMatchingKey(HttpRequestMessage request)
        {
            string key = WithTrack2Query(base.GetMatchingKey(request));

            // Check the method first, so the body of a GET, DELETE or HEAD request is never read.
            if (request.Content == null || !MethodsWithBody.Contains(request.Method.Method))
            {
                return key;
            }

            // Same formatting and secret masking the recorder applies before it saves a request body.
            return WithBody(key, request.Method.Method, RecorderUtilities.FormatHttpContent(request.Content));
        }

        public override string GetMatchingKey(RecordEntry recordEntry)
        {
            return WithBody(WithTrack2Query(base.GetMatchingKey(recordEntry)), recordEntry.RequestMethod, recordEntry.RequestBody);
        }

        // The key is the method and the encoded path and query.
        private static string WithTrack2Query(string key)
        {
            string[] parts = key.Split(' ');
            string pathAndQuery = Encoding.UTF8.GetString(Convert.FromBase64String(parts[1]));
            pathAndQuery = Track1FileQuery.Replace(pathAndQuery, "$1$3&$2");
            return parts[0] + " " + RecorderUtilities.EncodeUriAsBase64(
                Track1ApiVersion.Replace(pathAndQuery, "${1}" + FakeBatchService.Track2ApiVersion));
        }

        internal static string WithBody(string key, string method, string body)
        {
            if (!MethodsWithBody.Contains(method))
            {
                return key;
            }

            string normalized = NormalizeJson(body);
            return normalized == null ? key : key + " body:" + normalized;
        }

        /// <summary>
        /// The body as one-line JSON with object properties in name order, lists of named items in name order and
        /// dates in UTC, or null if the body isn't a JSON object or array. Empty lists, nulls and missing properties
        /// stay different.
        /// </summary>
        internal static string NormalizeJson(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            string trimmed = body.TrimStart();
            if (!trimmed.StartsWith("{") && !trimmed.StartsWith("["))
            {
                return null;
            }

            try
            {
                using (var reader = new JsonTextReader(new StringReader(body)) { DateParseHandling = DateParseHandling.DateTimeOffset })
                {
                    return Normalize(JToken.ReadFrom(reader)).ToString(Formatting.None);
                }
            }
            catch (JsonReaderException)
            {
                return null;
            }
        }

        private static JToken Normalize(JToken token)
        {
            switch (token)
            {
                case JObject obj:
                    return new JObject(obj.Properties()
                        .OrderBy(p => p.Name, StringComparer.Ordinal)
                        .Select(p => new JProperty(p.Name, Normalize(p.Value))));
                case JArray array:
                    var items = array.Select(Normalize).ToList();
                    // Lists made from PowerShell hashtables (environment settings, metadata) have no fixed order.
                    if (items.Count > 1 && items.All(i => i is JObject o && o["name"]?.Type == JTokenType.String))
                    {
                        items = items
                            .OrderBy(i => (string)i["name"], StringComparer.Ordinal)
                            .ThenBy(i => i.ToString(Formatting.None), StringComparer.Ordinal)
                            .ToList();
                    }

                    return new JArray(items);
                case JValue value when value.Value is DateTimeOffset date:
                    return new JValue(date.UtcDateTime.ToString("o", CultureInfo.InvariantCulture));
                default:
                    return token.DeepClone();
            }
        }
    }
}