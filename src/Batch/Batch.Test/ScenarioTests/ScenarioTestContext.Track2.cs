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
using Microsoft.Azure.Test.HttpRecorder;
using System.Net.Http;
using System.Threading;
using HttpClientTransport = Azure.Core.Pipeline.HttpClientTransport;
using Track2BatchClientOptions = Azure.Compute.Batch.BatchClientOptions;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    /// <summary>
    /// The Track 2 side of the replay tests' context: moved cmdlets use Track 2 with it, and this client's requests go through
    /// the recorder too.
    /// </summary>
    public partial class ScenarioTestContext
    {
        /// <summary>
        /// Keeps moved cmdlets on Track 1, as they are with a customer's class derived from BatchAccountContext.
        /// </summary>
        public bool OnlyTrack1 { get; set; }

        /// <summary>
        /// Whether a cmdlet used this SDK. A recording can fit both, so a test that passes doesn't show which one got it.
        /// </summary>
        public bool UsedTrack1 => CreatedClients.Track1(this) != null;

        public bool UsedTrack2 => CreatedClients.Track2(this) != null;

        internal override bool AllowsTrack2 => !this.OnlyTrack1;

        protected override Track2BatchClientOptions CreateTrack2ClientOptions()
        {
            Track2BatchClientOptions options = base.CreateTrack2ClientOptions();
            HttpMockServer recorder = HttpMockServer.CreateInstance();
            // In playback the recorder sends nothing on. If it tried, .NET would throw, because it has no next handler.
            if (HttpMockServer.Mode != HttpRecorderMode.Playback)
            {
                // As in Azure.Core's own handler: no redirect is followed unseen, and no cookies are kept.
                recorder.InnerHandler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
            }

            // The time-outs stay the ones in the options, so HttpClient's own is off.
            var contentTypeFix = new PlaybackContentTypeHandler { InnerHandler = recorder };
            HttpClient client = new HttpClient(new SendThroughRecorder { InnerHandler = contentTypeFix }) { Timeout = Timeout.InfiniteTimeSpan };
            options.Transport = new HttpClientTransport(client);
            return options;
        }

        /// <summary>
        /// The recorder only sees SendAsync. Track 2's synchronous calls use Send, which would go past it.
        /// </summary>
        private sealed class SendThroughRecorder : DelegatingHandler
        {
            protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return SendAsync(request, cancellationToken).GetAwaiter().GetResult();
            }
        }
    }
}
