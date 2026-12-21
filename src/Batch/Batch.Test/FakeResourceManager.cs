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

using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Azure.Management.Batch;
using Microsoft.Azure.Management.Internal.Resources;
using Microsoft.Rest;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Reflection;
using Xunit;
using Xunit.Abstractions;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test
{
    /// <summary>
    /// A fake Azure Resource Manager for testing what the management cmdlets send. <see cref="BatchClient"/> is a real
    /// BatchClient over the real management clients (Batch.Management.Sdk, and the resource client that finds an
    /// account's resource group). Their requests go to <see cref="Handler"/>, which records them and answers with the
    /// canned responses the test gives it. Disposing it writes the requests (with their api-version) and their bodies
    /// to the test output.
    /// </summary>
    internal sealed class FakeResourceManager : IDisposable
    {
        public const string Url = "https://management.azure.com";

        public const string SubscriptionId = "11111111-2222-3333-4444-555555555555";

        private readonly ITestOutputHelper testOutput;

        public FakeResourceManager(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
            Uri baseUri = new Uri(Url);
            ServiceClientCredentials credentials = new TokenCredentials("not-a-real-token");

            BatchManagementClient batchManagementClient = new BatchManagementClient(baseUri, credentials, new ForwardingHandler(Handler));
            // Set as Az.Accounts' ClientFactory.CreateArmClient sets it, which works whether the SDK makes it a string or a Guid.
            PropertyInfo subscriptionId = typeof(BatchManagementClient).GetProperty(nameof(BatchManagementClient.SubscriptionId));
            subscriptionId.SetValue(batchManagementClient, subscriptionId.PropertyType == typeof(Guid) ? (object)Guid.Parse(SubscriptionId) : SubscriptionId);
            // Poll long running operations without waiting.
            batchManagementClient.LongRunningOperationRetryTimeout = 0;

            ResourceManagementClient resourceManagementClient = new ResourceManagementClient(baseUri, credentials, new ForwardingHandler(Handler))
            {
                SubscriptionId = SubscriptionId
            };

            BatchClient = new BatchClient(batchManagementClient, resourceManagementClient);
        }

        public RecordingHandler Handler { get; } = new RecordingHandler();

        public BatchClient BatchClient { get; }

        public List<RecordedRequest> Requests => Handler.Requests;

        /// <summary>
        /// Collects what the cmdlet writes to the pipeline. A collection written with enumeration is collected item by
        /// item, as PowerShell would write it.
        /// </summary>
        public static List<object> CaptureOutput(Mock<ICommandRuntime> commandRuntime)
        {
            List<object> output = new List<object>();
            commandRuntime.Setup(r => r.WriteObject(It.IsAny<object>())).Callback<object>(output.Add);
            commandRuntime.Setup(r => r.WriteObject(It.IsAny<object>(), It.IsAny<bool>()))
                .Callback<object, bool>((o, enumerate) => output.AddRange(enumerate && o is IEnumerable items ? items.Cast<object>() : new[] { o }));
            return output;
        }

        /// <summary>
        /// Real JSON from JSON written with single quotes, so canned responses are easy to read in the tests.
        /// </summary>
        public static string Json(string json)
        {
            return JToken.Parse(json).ToString(Formatting.None);
        }

        /// <summary>
        /// The Location header of a long running operation: the URL to poll.
        /// </summary>
        public static IDictionary<string, string> Location(string path)
        {
            return new Dictionary<string, string> { { "Location", Url + path } };
        }

        /// <summary>
        /// Checks a request the management client built: method, path, query and body. The query must have exactly one
        /// api-version, whatever its value (it changes with the management SDK), and otherwise exactly the parameters in
        /// <paramref name="query"/> ("name=value&amp;name=value", not escaped). The body is compared as JSON, in any
        /// property order; null means no body.
        /// </summary>
        public static void AssertSent(RecordedRequest request, string method, string path, string body = null, string query = null)
        {
            Assert.Equal(method + " " + path, request.Method + " " + request.Uri.AbsolutePath);
            // Uri.Query keeps the one "?" that ends the path; anything after it is part of the query.
            string sentQuery = request.Uri.Query.StartsWith("?", StringComparison.Ordinal) ? request.Uri.Query.Substring(1) : request.Uri.Query;
            List<KeyValuePair<string, string>> sent = QueryParameters(sentQuery);
            KeyValuePair<string, string> apiVersion = Assert.Single(sent, p => p.Key == "api-version");
            Assert.False(string.IsNullOrEmpty(apiVersion.Value), "No api-version value in " + request.Uri);
            Assert.Equal(Sorted(QueryParameters(query)), Sorted(sent.Where(p => p.Key != "api-version")));
            AssertBody(body, request);
        }

        /// <summary>
        /// Checks a request to a URL the service gave (an operation to poll, or the next page of a list): sent as given,
        /// with no body.
        /// </summary>
        public static void AssertSentTo(RecordedRequest request, string method, string url)
        {
            Assert.Equal(method + " " + url, request.Method + " " + request.Uri.AbsoluteUri);
            AssertBody(null, request);
        }

        public void Dispose()
        {
            foreach (RecordedRequest request in Requests)
            {
                testOutput.WriteLine(request.Method + " " + request.Uri.PathAndQuery + (string.IsNullOrEmpty(request.Body) ? string.Empty : " " + request.Body));
            }
        }

        private static void AssertBody(string expected, RecordedRequest request)
        {
            if (expected == null)
            {
                Assert.True(string.IsNullOrEmpty(request.Body), "Expected no body, sent " + request.Body);
                return;
            }

            Assert.False(string.IsNullOrEmpty(request.Body), "Expected a body, sent none");
            // Json.NET also reads single quotes (the expected bodies use them), so check the sent body strictly first.
            System.Text.Json.JsonDocument.Parse(request.Body).Dispose();
            // A repeated property would otherwise hide behind its last value.
            JsonLoadSettings noRepeatedProperties = new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };
            JToken sent = JToken.Parse(request.Body, noRepeatedProperties);
            Assert.True(JToken.DeepEquals(JToken.Parse(expected, noRepeatedProperties), sent), "Expected " + Json(expected) + ", sent " + sent.ToString(Formatting.None));
        }

        private static List<KeyValuePair<string, string>> QueryParameters(string query)
        {
            List<KeyValuePair<string, string>> parameters = new List<KeyValuePair<string, string>>();
            foreach (string part in (query ?? string.Empty).Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int equals = part.IndexOf('=');
                string name = Uri.UnescapeDataString(equals < 0 ? part : part.Substring(0, equals));
                string value = equals < 0 ? string.Empty : Uri.UnescapeDataString(part.Substring(equals + 1));
                parameters.Add(new KeyValuePair<string, string>(name, value));
            }

            return parameters;
        }

        /// <summary>
        /// The decoded parameters in a fixed order, kept as separate pairs so an escaped "&amp;" or "=" inside a value
        /// can't pass for another parameter.
        /// </summary>
        private static List<Tuple<string, string>> Sorted(IEnumerable<KeyValuePair<string, string>> parameters)
        {
            return parameters
                .OrderBy(p => p.Key, StringComparer.Ordinal)
                .ThenBy(p => p.Value, StringComparer.Ordinal)
                .Select(p => Tuple.Create(p.Key, p.Value))
                .ToList();
        }
    }
}
