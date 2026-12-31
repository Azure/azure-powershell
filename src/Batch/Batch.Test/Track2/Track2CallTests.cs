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

using Azure.Core;
using Azure.Core.Pipeline;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using BatchErrorException = Microsoft.Azure.Batch.Protocol.Models.BatchErrorException;
using BatchException = Microsoft.Azure.Batch.Common.BatchException;
using RetryPolicyProvider = Microsoft.Azure.Batch.RetryPolicyProvider;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// What all cmdlets on Track 2 have in common: the errors, retries and time-outs of their calls, Ctrl+C, and a change of
    /// KeyInUse. <see cref="MovedListCommand"/> stands for them.
    /// </summary>
    public class Track2CallTests : RMTestBase
    {
        private const string Filter = "osType eq 'linux'";
        private const string ErrorBody = "{ 'code': 'AuthenticationFailed', 'message': { 'lang': 'en-US', 'value': 'Not signed in.' } }";
        private const string RequestId = "7d1e2f3a-8b9c-4d0e-a1f2-b3c4d5e6f701";
        private const string ClientRequestId = "0f6c3a52-4c5e-4d5b-9b7e-3f2a1c9d8e01";

        private readonly ITestOutputHelper testOutput;

        // For the tests that add it to their Track 2 client.
        private readonly TimeLimit timeLimit = new TimeLimit();

        public Track2CallTests(ITestOutputHelper output)
        {
            this.testOutput = output;
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(true)]
        [InlineData(false)]
        public void AnErrorOnALaterPageComesAfterTheImagesBeforeIt(bool answered)
        {
            using (FakeBatchService service = NewService())
            {
                // The second page has its own path here, so that only it fails.
                const string page2 = "GET /supportedimages/page2";
                RecordingHandler handler = answered
                    ? service.Handler.On(page2, HttpStatusCode.Forbidden, FakeBatchService.Json(ErrorBody))
                    : service.Handler.OnNoAnswer(page2, () => new HttpRequestException());
                handler.OnPages("GET /supportedimages", Page("/page2", "z", "b"));
                List<object> output = new List<object>();

                Exception error = Record.Exception(() => service.Run(new MovedListCommand(), output));

                Type onTrack1 = answered ? typeof(BatchException) : typeof(HttpRequestException);
                Assert.IsType(onTrack1, error);
                if (answered)
                {
                    // The fake answers a request it doesn't know with an error too, so check which one this is.
                    Assert.Equal(HttpStatusCode.Forbidden, ((BatchException)error).RequestInformation.HttpStatusCode);
                    Assert.Equal("AuthenticationFailed", ((BatchException)error).RequestInformation.BatchError.Code);
                }

                Assert.Equal(new[] { "/supportedimages", "/supportedimages/page2" }, service.Requests.Select(r => r.Uri.AbsolutePath));
                Assert.Equal(new[] { "z", "b" }, Skus(output));
                Assert.All(service.Requests, AssertTrack2);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheListStopsAfterAKeySwitch()
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(this.testOutput, "/supportedimages",
                (service, maxCount) => new MovedListCommand { MaxCount = maxCount },
                @"{ 'nodeAgentSKUId': 'batch.node.a', 'osType': 'linux', 'verificationType': 'verified',
                    'imageReference': { 'publisher': 'publisher1', 'offer': 'offer1', 'sku': 'a', 'version': 'latest' } }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void ACallThatHasStartedGoesOnAfterAKeySwitch(bool onTrack2)
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2))
            {
                TimeSpan wait = TimeSpan.FromMilliseconds(1);
                service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.LinearRetryProvider(wait, 6));
                service.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 6;
                    options.Retry.Delay = wait;
                };
                // Another thread changes the key while this one waits for the answer, which doesn't come. The next try still does.
                service.Handler.On("GET /supportedimages", () =>
                {
                    if (service.Requests.Count == 1)
                    {
                        service.SwitchKey();
                        throw new HttpRequestException("The connection was closed.");
                    }

                    return new HttpResponseMessage { Content = new StringContent(Page(null, "a")) };
                });

                Assert.Equal(new[] { "a" }, Skus(service.Run(new MovedListCommand())));

                Assert.Equal(2, service.Requests.Count);
                Assert.All(service.Requests, service.AssertApiVersion);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("client-request-id")]
        [InlineData("Client-Request-Id")]
        public void AnErrorFromBatchIsTheSameAsOnTrack1ApartFromTheRequestId(string clientRequestIdHeader)
        {
            using (FakeBatchService service1 = new FakeBatchService(this.testOutput))
            using (FakeBatchService service2 = NewService())
            {
                // Only Track 2 asks for the client's ID back, so only it gets the second header. Its error still doesn't show it.
                Dictionary<string, string> headers = new Dictionary<string, string> { { "Request-Id", RequestId }, { clientRequestIdHeader, ClientRequestId } };
                BatchException track1 = RunIntoAnError(service1, headers);
                BatchException track2 = RunIntoAnError(service2, headers);
                Assert.False(service1.Requests[0].Headers.ContainsKey("return-client-request-id"));
                Assert.Equal("true", service2.Requests[0].Headers["return-client-request-id"]);

                Assert.Equal(ErrorText(null), track1.Message);
                Assert.Equal(ErrorText(RequestId), track2.Message);
                foreach ((BatchException error, FakeBatchService service) in new[] { (track1, service1), (track2, service2) })
                {
                    BatchErrorException inner = Assert.IsType<BatchErrorException>(error.InnerException);
                    Assert.Null(inner.InnerException);
                    Assert.Equal(HttpMethod.Get, inner.Request.Method);
                    Assert.Equal(service.Requests[0].Uri, inner.Request.RequestUri);
                    Assert.Equal(new[] { "REDACTED" }, inner.Request.Headers["Authorization"]);
                    Assert.Equal(new[] { "application/json; charset=utf-8" }, inner.Response.Headers["Content-Type"]);
                    Assert.Equal(new[] { RequestId }, inner.Response.Headers["Request-Id"]);
                    Assert.DoesNotContain(clientRequestIdHeader, inner.Response.Headers.Keys);
                }

                // The request of a call that worked isn't kept.
                service2.Handler.On("GET /pools/pool1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'pool1', 'vmSize': 'standard_d2s_v3', 'state': 'active' }"));
                Assert.Null(BatchFailedRequestPolicy.RequestOf(service2.Context.Track2Client.GetPool("pool1").GetRawResponse()));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void WithoutAnAnswerTheErrorOfTheLastTryIsShown(bool timeOut, bool answersBefore)
        {
            using (FakeBatchService service1 = new FakeBatchService(this.testOutput))
            using (FakeBatchService service2 = NewService())
            {
                // Both SDKs try 7 times, as for customers, but hardly wait in between. For a time-out, only Track 2's time has to be
                // over: Azure.Core then puts its own text around the error.
                TimeSpan wait = TimeSpan.FromMilliseconds(1);
                service1.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.LinearRetryProvider(wait, 6));
                service2.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 6;
                    options.Retry.Delay = wait;
                    options.AddPolicy(this.timeLimit, HttpPipelinePosition.BeforeTransport);
                };

                Exception track1 = RunWithoutAnAnswer(service1, timeOut, answersBefore);
                Exception track2 = RunWithoutAnAnswer(service2, timeOut, answersBefore);

                Assert.IsType(track1.GetType(), track2);
                Assert.Equal(track1.Message, track2.Message);
                Assert.All(service2.Requests, AssertTrack2);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ABodyFromTheNetworkIsReadOnceAndClosed()
        {
            using (FakeBatchService service = NewService())
            {
                // Reading on after the end fails: nothing is left then.
                string page = Page(null, "a", "b");
                Queue<string> parts = new Queue<string>(new[] { page.Substring(0, 20), page.Substring(20), string.Empty });
                NetworkBody body = new NetworkBody(_ => parts.Dequeue());
                service.Handler.On("GET /supportedimages", () => new HttpResponseMessage { Content = new StreamContent(body) });

                List<object> output = service.Run(new MovedListCommand());

                Assert.Equal(new[] { "a", "b" }, Skus(output));
                Assert.Empty(parts);
                Assert.True(body.Closed.IsSet);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void AnErrorInTheBodyIsShownAndTheBodyIsClosed(bool timeOver)
        {
            using (FakeBatchService service = NewService())
            {
                // Without another try, as here, the SDK itself leaves the body open. And even when the time is over, only the error
                // of a closed stream counts as the time-out.
                Exception inBody = timeOver ? new InvalidOperationException("Not about the stream.") : (Exception)new IOException("The connection was closed.");
                NetworkBody body = new NetworkBody(_ =>
                {
                    if (timeOver)
                    {
                        this.timeLimit.End();
                    }

                    throw inBody;
                });
                service.Context.ConfigureTrack2 = options => options.AddPolicy(this.timeLimit, HttpPipelinePosition.BeforeTransport);
                service.Handler.On("GET /supportedimages", () => new HttpResponseMessage { Content = new StreamContent(body) });

                Exception error = Record.Exception(() => service.Run(new MovedListCommand()));

                Assert.Same(inBody, error);
                Assert.True(body.Closed.IsSet);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AfterABrokenBodyTheNextTryWorksEvenIfClosingFails()
        {
            using (FakeBatchService service = NewService())
            {
                service.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 1;
                    options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                };
                NetworkBody broken = new NetworkBody(_ => throw new IOException("The connection was closed.")) { FailsToClose = true };
                Queue<HttpContent> bodies = new Queue<HttpContent>(new HttpContent[] { new StreamContent(broken), new StringContent(Page(null, "a")) });
                service.Handler.On("GET /supportedimages", () => new HttpResponseMessage { Content = bodies.Dequeue() });

                List<object> output = service.Run(new MovedListCommand());

                Assert.Equal(new[] { "a" }, Skus(output));
                Assert.Equal(2, service.Requests.Count);
                Assert.True(broken.Closed.IsSet);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void HeadersThenStalledBodyTimesOut()
        {
            AssertEveryTryTimesOut(body =>
            {
                this.timeLimit.End();
                return Stalled(body);
            });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SlowChunksCannotExtendAttempt()
        {
            int parts = 0;
            AssertEveryTryTimesOut(body =>
            {
                // In each try, the time is over at the third part.
                if (++parts % 3 != 0)
                {
                    return " ";
                }

                this.timeLimit.End();
                // A closed stream can also look like the end of the body, as here.
                return body.Closed.IsSet ? string.Empty : throw new TimeoutException("Nobody closed the stream.");
            });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void HeadersAndBodyShareOneTimeLimit()
        {
            using (FakeBatchService service = NewService())
            {
                // The only test in which Azure.Core's timer ends the time. On a slow machine that can happen before the request is
                // sent, or before a complete answer is read. The next try does it then.
                service.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 6;
                    options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                    options.Retry.NetworkTimeout = TimeSpan.FromSeconds(1);
                    options.AddPolicy(this.timeLimit, HttpPipelinePosition.BeforeTransport);
                };
                bool stalled = false;
                NetworkBody waiting = new NetworkBody(body =>
                {
                    stalled = true;
                    this.timeLimit.AssertStillRunning();
                    return Stalled(body);
                });
                service.Handler.On("GET /supportedimages", () => new HttpResponseMessage
                {
                    Content = stalled ? new StringContent(Page(null, "a")) : (HttpContent)new StreamContent(waiting)
                });

                // Only the end of the stalled read leads to the complete answer.
                Assert.Equal(new[] { "a" }, Skus(service.Run(new MovedListCommand())));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public async Task StopEndsTheWaitForAStalledBody(bool closingFails)
        {
            using (FakeBatchService service = NewService())
            {
                // With the real time limit of a minute, and with retries.
                service.Context.ConfigureTrack2 = options => options.Retry.MaxRetries = 6;
                MovedListCommand cmdlet = new MovedListCommand();
                Task stop = null;
                NetworkBody waiting = new NetworkBody(body =>
                {
                    // PowerShell stops the cmdlet on another thread, while this one waits.
                    stop = stop ?? Task.Run(() => CtrlC.Press(cmdlet));
                    return Stalled(body);
                }) { FailsToClose = closingFails };
                service.Handler.On("GET /supportedimages", () => new HttpResponseMessage { Content = new StreamContent(waiting) });

                Assert.Throws<TaskCanceledException>(() => service.Run(cmdlet));

                Assert.Single(service.Requests);
                // Throws if stopping the cmdlet did.
                await stop;
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NothingIsWrittenAfterAStop()
        {
            using (FakeBatchService service = NewService())
            {
                MovedListCommand cmdlet = new MovedListCommand();
                MemoryStream body = new MemoryStream(Encoding.UTF8.GetBytes(Page(null, "a")));
                service.Handler.On("GET /supportedimages", () =>
                {
                    // The answer is complete, and still comes too late.
                    CtrlC.Press(cmdlet);
                    return new HttpResponseMessage { Content = new StreamContent(body) };
                });
                List<object> output = new List<object>();

                Assert.Throws<TaskCanceledException>(() => service.Run(cmdlet, output));

                Assert.Empty(output);
                Assert.False(body.CanRead, "The answer isn't closed.");
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AStopAfterTheEndIsIgnored()
        {
            MovedListCommand cmdlet = new MovedListCommand();

            cmdlet.Dispose();

            // The source of its token is disposed now. PowerShell can still stop the cmdlet then.
            Assert.Throws<ObjectDisposedException>(() => cmdlet.StopToken);
            CtrlC.Press(cmdlet);
        }

        private void AssertEveryTryTimesOut(Func<NetworkBody, string> nextPart)
        {
            using (FakeBatchService service = NewService())
            {
                service.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 1;
                    options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                    options.AddPolicy(this.timeLimit, HttpPipelinePosition.BeforeTransport);
                };
                service.Handler.On("GET /supportedimages", () => new HttpResponseMessage { Content = new StreamContent(new NetworkBody(nextPart)) });

                TaskCanceledException error = Assert.Throws<TaskCanceledException>(() => service.Run(new MovedListCommand()));

                // As when no answer comes at all.
                Assert.Equal(new TaskCanceledException().Message, error.Message);
                Assert.Equal(2, service.Requests.Count);
            }
        }

        private FakeBatchService NewService()
        {
            FakeBatchService service = new FakeBatchService(this.testOutput);
            service.Context.OnTrack2 = true;
            return service;
        }

        private static BatchException RunIntoAnError(FakeBatchService service, Dictionary<string, string> headers)
        {
            service.Handler.On("GET /supportedimages", HttpStatusCode.Forbidden, FakeBatchService.Json(ErrorBody), headers);
            return Assert.Throws<BatchException>(() => service.Run(new MovedListCommand { Filter = Filter }));
        }

        private Exception RunWithoutAnAnswer(FakeBatchService service, bool timeOut, bool answersBefore)
        {
            service.Handler.On("GET /supportedimages", () =>
            {
                if (answersBefore && service.Requests.Count < 7)
                {
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent(string.Empty) };
                }

                if (!timeOut)
                {
                    throw new HttpRequestException("try " + service.Requests.Count);
                }

                if (service.Context.OnTrack2)
                {
                    this.timeLimit.End();
                }

                throw new TaskCanceledException();
            });

            Exception error = Record.Exception(() => service.Run(new MovedListCommand()));

            Assert.Equal(7, service.Requests.Count);
            return error;
        }

        private static string ErrorText(string requestId)
        {
            return string.Join(Environment.NewLine,
                "HttpStatusCode: Forbidden",
                "StatusMessage: Forbidden",
                "ClientRequestId: ",
                "RequestId: " + requestId,
                string.Empty,
                "Error code: AuthenticationFailed",
                "Message: Not signed in.",
                string.Empty);
        }

        private static void AssertTrack2(RecordedRequest request)
        {
            Assert.Contains("api-version=2025-06-01", request.Uri.Query);
        }

        private static IEnumerable<string> Skus(List<object> output)
        {
            return output.Select(o => Assert.IsType<string>(o).Substring("batch.node.".Length));
        }

        private static string Page(string nextLinkEnd, params string[] skus)
        {
            IEnumerable<string> images = skus.Select(sku => @"{
                'nodeAgentSKUId': 'batch.node." + sku + @"', 'osType': 'linux', 'verificationType': 'verified',
                'imageReference': { 'publisher': 'publisher1', 'offer': 'offer1', 'sku': '" + sku + @"', 'version': 'latest' }
            }");
            return FakeBatchService.Json("{ 'value': [ " + string.Join(", ", images) + " ]"
                + (nextLinkEnd == null ? string.Empty : ", 'odata.nextLink': '" + FakeBatchService.AccountUrl + "/supportedimages" + nextLinkEnd + "'") + " }");
        }

        /// <summary>
        /// A body that stops after the headers. After 30 seconds it fails with another error, so that a test fails then and doesn't
        /// wait for good.
        /// </summary>
        private static string Stalled(NetworkBody body)
        {
            throw body.Closed.Wait(TimeSpan.FromSeconds(30))
                ? new IOException("The stream was closed.")
                : (Exception)new TimeoutException("Nobody closed the stream.");
        }

        /// <summary>
        /// The time limit of the current try. A test ends it itself, so that it never waits for a real limit, and never has to be
        /// faster than one. Added before the transport, where the message has the limit that Azure.Core started for this try.
        /// </summary>
        private sealed class TimeLimit : HttpPipelineSynchronousPolicy
        {
            private HttpMessage message;

            private CancellationToken token;

            public override void OnSendingRequest(HttpMessage message)
            {
                this.message = message;
                this.token = message.CancellationToken;
            }

            /// <summary>
            /// Fails if the limit that began before the headers has stopped. Azure.Core takes its token out of the message then.
            /// </summary>
            public void AssertStillRunning()
            {
                Assert.True(this.message.CancellationToken == this.token, "The time limit of this try has stopped already.");
            }

            /// <summary>
            /// Ends the time, as Azure.Core's timer does. By reflection, because only Azure.Core has the source of the token.
            /// </summary>
            public void End()
            {
                AssertStillRunning();
                FieldInfo source = typeof(CancellationToken).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic);
                ((CancellationTokenSource)source.GetValue(this.token)).Cancel();
            }
        }

        /// <summary>
        /// The body of an answer as it comes over the network: not in memory, so it can't seek. Only closing it ends a read that
        /// waits.
        /// </summary>
        private sealed class NetworkBody : Stream
        {
            private readonly Func<NetworkBody, string> nextPart;

            /// <param name="nextPart">What the next read gets. An empty text is the end.</param>
            public NetworkBody(Func<NetworkBody, string> nextPart)
            {
                this.nextPart = nextPart;
            }

            public ManualResetEventSlim Closed { get; } = new ManualResetEventSlim();

            public bool FailsToClose { get; set; }

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => false;

            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                byte[] part = Encoding.UTF8.GetBytes(this.nextPart(this));
                part.CopyTo(buffer, offset);
                return part.Length;
            }

            public override void Flush()
            {
            }

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                this.Closed.Set();
                base.Dispose(disposing);
                if (this.FailsToClose)
                {
                    throw new InvalidOperationException("The stream can't be closed.");
                }
            }
        }
    }
}
