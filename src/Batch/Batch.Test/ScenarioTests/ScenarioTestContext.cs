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

using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Test.HttpRecorder;
using Microsoft.Rest;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public partial class ScenarioTestContext : BatchAccountContext
    {
        public ScenarioTestContext() : base(null)
        {
            // Only set the properties needed for interacting with the Batch service.
            this.AccountName = BatchTestRunner.BatchAccount;
            this.PrimaryAccountKey = BatchTestRunner.BatchAccountKey;
            this.TaskTenantUrl = BatchTestRunner.BatchAccountUrl;
            this.ResourceGroupName = BatchTestRunner.BatchResourceGroup;
            this.Subscription = BatchTestRunner.Subscription;
        }

        protected override BatchServiceClient CreateBatchRestClient(string url, ServiceClientCredentials credentials, DelegatingHandler handler = default(DelegatingHandler))
        {
            // Add HTTP recorder to the BatchRestClient
            HttpMockServer mockServer = HttpMockServer.CreateInstance();
            mockServer.InnerHandler = new HttpClientHandler();

            var contentTypeFix = new PlaybackContentTypeHandler { InnerHandler = mockServer };
            BatchServiceClient restClient = base.CreateBatchRestClient(url, credentials, contentTypeFix);

            return restClient;
        }
    }

    /// <summary>
    /// In playback, the test framework rebuilds a text response as a StringContent, which has its own
    /// "Content-Type: text/plain; charset=utf-8", and then adds the recorded Content-Type as a second value. The Batch
    /// client reads the headers of a node file response into a single Content-Type string, so it fails on two values,
    /// retries, and the retry finds no recorded response left (https://github.com/Azure/azure-powershell/issues/7512).
    /// This keeps only the recorded value, which is the last one.
    /// </summary>
    internal class PlaybackContentTypeHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

            if (HttpMockServer.Mode == HttpRecorderMode.Playback
                && response.Content != null
                && response.Content.Headers.TryGetValues("Content-Type", out IEnumerable<string> values))
            {
                List<string> contentTypes = values.ToList();
                if (contentTypes.Count > 1)
                {
                    response.Content.Headers.Remove("Content-Type");
                    response.Content.Headers.TryAddWithoutValidation("Content-Type", contentTypes.Last());
                }
            }

            return response;
        }
    }
}
