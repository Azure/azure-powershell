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

using Microsoft.Azure.Batch;
using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.Common.Authentication.Factories;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.Common.Test.Mocks;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using RequestFailedException = Azure.RequestFailedException;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// The debug text of cmdlets that use Track 2.
    /// </summary>
    public class Track2DebugTextTests : RMTestBase, IDisposable
    {
        private const string PoolJson = "{\"id\":\"pool1\",\"vmSize\":\"standard_d2s_v3\",\"state\":\"active\"}";

        private readonly FakeBatchService service;

        private readonly bool addedListenerFactory;

        public Track2DebugTextTests(ITestOutputHelper output)
        {
            this.service = new FakeBatchService(output);
            // Az.Accounts registers this when it's imported. It adds the SDK's own debug text to the cmdlet's.
            this.addedListenerFactory = !AzureSession.Instance.TryGetComponent(nameof(IAzureEventListenerFactory), out IAzureEventListenerFactory _);
            AzureSession.Instance.RegisterComponent<IAzureEventListenerFactory>(nameof(IAzureEventListenerFactory), () => new AzureEventListenerFactory());
        }

        public void Dispose()
        {
            if (this.addedListenerFactory)
            {
                AzureSession.Instance.UnregisterComponent<IAzureEventListenerFactory>(nameof(IAzureEventListenerFactory));
            }

            this.service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFilterAndAnAnswerAreShownAsOnTrack1()
        {
            // An odd answer on purpose: a header with two values, another character set, and a token that the text has to hide.
            this.service.Handler.On("GET /supportedimages", HttpStatusCode.OK, "{\"value\":[],\"note\":\"caf\u00e9\",\"access_token\":\"secret\"}",
                new Dictionary<string, string> { { "Server", "Microsoft-HTTPAPI/2.0 Batch/1.0" }, { "Content-Type", "application/json; charset=iso-8859-1" } });

            AssertSameText(
                track1 => track1.PoolOperations.ListSupportedImages(new ODATADetailLevel(filterClause: "osType eq 'linux'")).ToList(),
                track2 => track2.GetSupportedImages(filter: "osType eq 'linux'").ToList());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ABodyIsShownAsOnTrack1()
        {
            // The two SDKs write dates and characters like + and & differently, and the text doesn't show that.
            string container = "https://account.blob.core.windows.net/logs?a+b&c";
            DateTime start = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            this.service.Handler.On("POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK, "{\"virtualDirectoryName\":\"logs\",\"numberOfFilesUploaded\":1}");

            AssertSameText(
                track1 => track1.PoolOperations.UploadComputeNodeBatchServiceLogs("pool1", "node1", container, start),
                track2 => track2.UploadNodeLogs("pool1", "node1", new T2.UploadBatchServiceLogsOptions(new Uri(container), start)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorAnswerIsShownAsOnTrack1()
        {
            this.service.Handler.On("GET /pools/pool1", HttpStatusCode.NotFound, "{\"code\":\"PoolNotFound\",\"message\":{\"lang\":\"en-US\",\"value\":\"No such pool.\"}}");

            AssertSameText(
                track1 => Assert.Throws<BatchException>(() => track1.PoolOperations.GetPool("pool1", additionalBehaviors: new[] { RetryPolicyProvider.NoRetryProvider() })),
                track2 => Assert.Throws<RequestFailedException>(() => track2.GetPool("pool1")));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFailedCmdletAlsoShowsWhereTheSdkThrew()
        {
            this.service.Handler.On("GET /pools/pool1", HttpStatusCode.NotFound, "{\"code\":\"PoolNotFound\",\"message\":{\"lang\":\"en-US\",\"value\":\"No such pool.\"}}");
            CallCmdlet cmdlet = new CallCmdlet(() => this.service.Context.Track2Client.GetPool("pool1"));

            Assert.Throws<BatchException>(() => cmdlet.Run());

            // The request, the answer, and then the type and stack of the SDK's error. Its text would show the answer once more.
            Assert.Equal(3, cmdlet.Text.Count);
            Assert.Contains("No such pool.", cmdlet.Text[1]);
            Assert.StartsWith(typeof(RequestFailedException).FullName, cmdlet.Text[2]);
            Assert.Contains("Azure.Compute.Batch.BatchClient.GetPool(", cmdlet.Text[2]);
            Assert.DoesNotContain("No such pool.", cmdlet.Text[2]);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(true)]
        [InlineData(false)]
        public void TheSignInIsNotShown(bool withKey)
        {
            this.service.Handler.On("GET /pools/pool1", HttpStatusCode.OK, PoolJson);
            Track2TestContext account = new Track2TestContext(this.currentProfile.DefaultContext, FakeBatchService.AccountName,
                FakeBatchService.AccountUrl, this.service.Handler, withKey ? FakeBatchService.AccountKey : null);

            string text = string.Concat(new CallCmdlet(() => account.Track2Client.GetPool("pool1")).Run());

            // "SharedKey" and the key's signature, or "Bearer" and the token.
            string[] signIn = this.service.Requests.Single().Authorization.Split(' ');
            Assert.Equal(withKey ? "SharedKey" : "Bearer", signIn[0]);
            Assert.Contains("HTTP REQUEST", text);
            Assert.DoesNotContain("Authorization", text);
            Assert.DoesNotContain(signIn[1], text);
            Assert.DoesNotContain(FakeBatchService.AccountKey, text);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EveryTryAndEveryPageIsShownAsItWasSent()
        {
            AnswersInTurn answers = new AnswersInTurn(
                () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                () => throw new HttpRequestException("No connection."),
                () => new HttpResponseMessage { Content = new StringContent("{\"value\":[],\"odata.nextLink\":\"" + FakeBatchService.AccountUrl + "/supportedimages?$skiptoken=page2\"}") },
                () => new HttpResponseMessage { Content = new StringContent("{\"value\":[]}") });
            RetryingContext account = new RetryingContext(answers);
            CallCmdlet cmdlet = new CallCmdlet(() => account.Track2Client.GetSupportedImages().ToList());

            List<string> text = cmdlet.Run();

            // The SDK writes a line of its own before each new try.
            Assert.Equal(
                new[] { "REQUEST", "ServiceUnavailable", "attempt number 1", "REQUEST", "attempt number 2", "REQUEST", "OK", "REQUEST", "OK" },
                text.Select(entry => Regex.Match(entry, @"REQUEST|(?<=Status Code:\s+)\w+|attempt number \d").Value));
            string[] requests = text.Where(entry => entry.Contains("HTTP REQUEST")).ToArray();
            for (int i = 0; i < requests.Length; i++)
            {
                Assert.Equal(cmdlet.Id, answers.Requests[i].Headers["x-ms-client-request-id"]);
                Assert.Contains(cmdlet.Id, requests[i]);
                Assert.Contains(answers.Requests[i].Headers["client-request-id"], requests[i]);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorInTheTextDoesntReachTheCmdletOrTheService()
        {
            // The text hides the token in this answer.
            this.service.Handler.On("GET /pools/pool1", HttpStatusCode.OK, PoolJson.Insert(1, "\"access_token\":\"secret\","));
            // Fails on every call, also on the line about each error, because nothing is set up for that. Az's text code wraps its
            // errors like the first one. After the second one, the SDK would send the request again. Both quote the token.
            Mock<IServiceClientTracingInterceptor> broken = new Mock<IServiceClientTracingInterceptor>(MockBehavior.Strict);
            broken.Setup(listener => listener.SendRequest(It.IsAny<string>(), It.IsAny<HttpRequestMessage>())).Throws(new AggregateException(new FormatException("Can't read 'secret'.")));
            broken.Setup(listener => listener.ReceiveResponse(It.IsAny<string>(), It.IsAny<HttpResponseMessage>())).Throws(new IOException("Can't read 'secret'."));
            CallCmdlet cmdlet = new CallCmdlet(() =>
            {
                // Added here, it's called after the cmdlet's own listener.
                ServiceClientTracing.AddTracingInterceptor(broken.Object);
                try
                {
                    Assert.Equal("pool1", new RetryingContext(this.service.Handler).Track2Client.GetPool("pool1").Value.Id);
                }
                finally
                {
                    ServiceClientTracing.RemoveTracingInterceptor(broken.Object);
                }
            });

            List<string> text = cmdlet.Run();

            Assert.Equal(
                new[] { "Failed to show the HTTP request: FormatException", "Failed to show the HTTP response: IOException" },
                text.Where(entry => !entry.StartsWith("===")));
            Assert.DoesNotContain("secret", string.Concat(text));
            // Sent once, with the cmdlet's own ID.
            Assert.Equal(cmdlet.Id, this.service.Requests.Single().Headers["x-ms-client-request-id"]);
            // The sign-in isn't handed over.
            Assert.Null(((HttpRequestMessage)broken.Invocations[0].Arguments[1]).Headers.Authorization);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AShortJsonAnswerIsRetriedAndOnlyTheCompleteAnswerIsShown()
        {
            StringContent partial = new StringContent("{\"id\":");
            partial.Headers.ContentLength = PoolJson.Length;
            AnswersInTurn answers = new AnswersInTurn(
                () => new HttpResponseMessage { Content = partial },
                () => new HttpResponseMessage { Content = new StringContent(PoolJson) });
            RetryingContext account = new RetryingContext(answers);

            List<string> text = new CallCmdlet(() => Assert.Equal("pool1", account.Track2Client.GetPool("pool1").Value.Id)).Run();

            Assert.Equal(2, answers.Requests.Count);
            Assert.Single(text, entry => entry.Contains("Status Code:"));
        }

        /// <summary>
        /// Makes a call on Track 1 and then twice on Track 2, in three cmdlets with one context. Each cmdlet has to get the same
        /// text once, with its own ID.
        /// </summary>
        private void AssertSameText(Action<BatchClient> track1, Action<T2.BatchClient> track2)
        {
            List<string> today = ComparableText(() => track1(this.service.Context.BatchOMClient));

            Assert.Equal(2, today.Count);
            Assert.Equal(today, ComparableText(() => track2(this.service.Context.Track2Client)));
            Assert.Equal(today, ComparableText(() => track2(this.service.Context.Track2Client)));
        }

        /// <summary>
        /// A cmdlet's debug text without what differs in the requests themselves: the API version, the time, the IDs other than
        /// the cmdlet's, and the headers that only one SDK sends.
        /// </summary>
        private static List<string> ComparableText(Action call)
        {
            CallCmdlet cmdlet = new CallCmdlet(call);
            return cmdlet.Run().Select(text =>
            {
                text = Regex.Replace(text.Replace(cmdlet.Id, "the cmdlet's"), @"(?<=api-version=)[^&\s]+|(?<=ocp-date *: ).+|[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", "*");
                return Regex.Replace(text, "^(Accept-Language|Accept|return-client-request-id|x-ms-return-client-request-id) *: .*\n", string.Empty, RegexOptions.Multiline);
            }).ToList();
        }

        /// <summary>
        /// A cmdlet that makes one call, with the tracing that every Az cmdlet sets up. Run returns its debug text.
        /// </summary>
        private sealed class CallCmdlet : BatchCmdletBase
        {
            private readonly Action call;

            public CallCmdlet(Action call) => this.call = call;

            public string Id => this._clientRequestId;

            /// <summary>The debug text, also after a call that failed.</summary>
            public List<string> Text => ((MockCommandRuntime)this.CommandRuntime).DebugStream;

            public List<string> Run()
            {
                this.CommandRuntime = new MockCommandRuntime();
                this.InitDebuggingFilter();
                this.SetupDebuggingTraces();
                try
                {
                    this.ExecuteCmdlet();
                }
                finally
                {
                    this.TearDownDebuggingTraces();
                }

                return this.Text;
            }

            protected override void ExecuteCmdletImpl() => this.call();
        }

        /// <summary>Gives each request the next answer, or the next error.</summary>
        private sealed class AnswersInTurn : RecordingHandler
        {
            private readonly Func<HttpResponseMessage>[] answers;

            public AnswersInTurn(params Func<HttpResponseMessage>[] answers) => this.answers = answers;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                return this.answers[this.Requests.Count - 1]();
            }
        }

        /// <summary>Tries three times, almost at once.</summary>
        private sealed class RetryingContext : Track2TestContext
        {
            public RetryingContext(HttpMessageHandler service)
                : base(null, FakeBatchService.AccountName, FakeBatchService.AccountUrl, service, FakeBatchService.AccountKey)
            {
            }

            protected override T2.BatchClientOptions CreateTrack2ClientOptions()
            {
                T2.BatchClientOptions options = base.CreateTrack2ClientOptions();
                options.Retry.MaxRetries = 2;
                options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                return options;
            }
        }
    }
}
