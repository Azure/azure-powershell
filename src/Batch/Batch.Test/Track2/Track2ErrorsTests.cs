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
using Microsoft.Azure.Batch.Protocol.Models;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using HttpMessage = Azure.Core.HttpMessage;
using HttpPipelinePosition = Azure.Core.HttpPipelinePosition;
using HttpPipelineSynchronousPolicy = Azure.Core.Pipeline.HttpPipelineSynchronousPolicy;
using HttpRequestMessageWrapper = Microsoft.Rest.HttpRequestMessageWrapper;
using PSResourceFile = Microsoft.Azure.Commands.Batch.Models.PSResourceFile;
using RequestContent = Azure.Core.RequestContent;
using RequestFailedException = Azure.RequestFailedException;
using RequestMethod = Azure.Core.RequestMethod;
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;
using WaitUntil = Azure.WaitUntil;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    public class Track2ErrorsTests
    {
        private const string AccountUrl = "https://account.westus.batch.azure.com";
        private const string ClientRequestId = "0f6c3a52-4c5e-4d5b-9b7e-3f2a1c9d8e01";
        private const string RequestId = "7d1e2f3a-8b9c-4d0e-a1f2-b3c4d5e6f701";
        private const string Echo = "a part of the request";

        public static IEnumerable<object[]> ServiceErrors => new List<object[]>
        {
            new object[] { HttpStatusCode.NotFound, "The specified pool does not exist.", ErrorBody("PoolNotFound", "The specified pool does not exist."), null, "PoolNotFound" },
            new object[] { HttpStatusCode.BadRequest, "The value for one of the HTTP query parameters is not in the correct format.", ErrorBody("InvalidQueryParameterValue", "Value for one of the query parameters specified in the request URI is invalid.", "{\"key\":\"QueryParameterName\",\"value\":\"$select\"},{\"key\":\"QueryParameterValue\",\"value\":\"notAProperty\"},{\"key\":\"Reason\",\"value\":\"The specified property does not exist.\"}"), null, "InvalidQueryParameterValue" },
            new object[] { HttpStatusCode.ServiceUnavailable, "Server Busy", ErrorBody("ServerBusy", "The server is currently unable to receive requests. Please retry your request."), "30", "ServerBusy" },
            new object[] { HttpStatusCode.InternalServerError, "Internal Server Error", string.Empty, null, null },
            new object[] { HttpStatusCode.BadGateway, "Bad Gateway", "<html><body>Bad gateway</body></html>", null, null },
        };

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [MemberData(nameof(ServiceErrors))]
        public void Track2ErrorsBecomeTheSameBatchExceptionAsTrack1(HttpStatusCode status, string reasonPhrase, string body, string retryAfter, string errorCode)
        {
            Track2TestContext context = NewContext(status, reasonPhrase, body, retryAfter);

            BatchException track1 = Assert.Throws<BatchException>(() => context.BatchOMClient.PoolOperations.GetPool(
                "pool1", additionalBehaviors: new[] { RetryPolicyProvider.NoRetryProvider() }));
            RequestFailedException track2Error = Assert.Throws<RequestFailedException>(() => context.Track2Client.GetPool("pool1"));
            BatchException track2 = Track2Errors.ToBatchException(track2Error);

            Assert.NotNull(track2);
            Assert.Equal(track1.GetType(), track2.GetType());
            Assert.Equal(track1.Message, track2.Message);
            AssertSameRequestInformation(track1.RequestInformation, track2.RequestInformation);
            Assert.Equal(status, track2.RequestInformation.HttpStatusCode);
            Assert.Equal(reasonPhrase, track2.RequestInformation.HttpStatusMessage);
            // Track 2's answer has the client's ID. The error doesn't show it, as today.
            Assert.True(track2Error.GetRawResponse().Headers.Contains("client-request-id"));
            Assert.Null(track2.RequestInformation.ClientRequestId);
            Assert.Equal(RequestId, track2.RequestInformation.ServiceRequestId);
            // Track 1 looks up "retry-after" in a case-sensitive list and HttpClient names the header "Retry-After", so
            // RetryAfter is empty today, even when the service sends it. It stays the same.
            Assert.Null(track2.RequestInformation.RetryAfter);
            Assert.Equal(errorCode, track2.RequestInformation.BatchError?.Code);

            // Track 1's protocol-layer error sits under it, as with Track 1, and nothing under that.
            Assert.Null(Assert.IsType<BatchErrorException>(track1.InnerException).InnerException);
            Assert.Null(Assert.IsType<BatchErrorException>(track2.InnerException).InnerException);

            // What the cmdlet shows.
            BatchException shownForTrack1 = Assert.IsType<BatchException>(RunCmdlet(track1));
            BatchException shownForTrack2 = Assert.IsType<BatchException>(RunCmdlet(track2Error));
            Assert.Equal(shownForTrack1.Message, shownForTrack2.Message);
            AssertSameRequestInformation(shownForTrack1.RequestInformation, shownForTrack2.RequestInformation);
            Assert.Null(Assert.IsType<BatchErrorException>(shownForTrack2.InnerException).InnerException);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("application/json", "{\"code\":\"PoolNotFound\",\"message\":{\"lang\":\"en-US\",\"value\":\"No such pool.\"},\"request\":\"" + Echo + "\"}")]
        [InlineData("text/plain", "Can't forward " + Echo)]
        public void ALoggedErrorHasNoMoreOfTheAnswerThanOnTrack1(string contentType, string body)
        {
            // The service, or a gateway in front of it, sends a part of the request back, but not in the service's own message.
            Track2TestContext context = NewContext(new RecordingHandler().On("GET /pools/pool1", () =>
            {
                HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent(body, Encoding.UTF8, contentType) };
                answer.Headers.Add("request-id", RequestId);
                return answer;
            }));

            Exception track1 = RunCmdlet(Record.Exception(() => context.BatchOMClient.PoolOperations.GetPool(
                "pool1", additionalBehaviors: new[] { RetryPolicyProvider.NoRetryProvider() })));
            Exception track2 = RunCmdlet(Record.Exception(() => context.Track2Client.GetPool("pool1")));

            // What a script gets with $_.Exception.ToString().
            Assert.Equal(FakeBatchService.TextWithoutStack(track1), FakeBatchService.TextWithoutStack(track2));
            foreach (Exception error in new[] { track1, track2 })
            {
                Assert.DoesNotContain(Echo, error.ToString());
                Assert.Contains(Echo, Assert.IsType<BatchErrorException>(error.InnerException).Response.Content);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheCmdletShowsTheRequestDetailsForBothTracks()
        {
            Track2TestContext context = NewContext(HttpStatusCode.BadRequest, "The value for one of the HTTP query parameters is not in the correct format.",
                ErrorBody("InvalidQueryParameterValue", "Value for one of the query parameters specified in the request URI is invalid.",
                    "{\"key\":\"QueryParameterName\",\"value\":\"$select\"},{\"key\":\"Reason\",\"value\":\"The specified property does not exist.\"}"),
                null);
            BatchException track1 = Assert.Throws<BatchException>(() => context.BatchOMClient.PoolOperations.GetPool(
                "pool1", additionalBehaviors: new[] { RetryPolicyProvider.NoRetryProvider() }));
            RequestFailedException track2Error = Assert.Throws<RequestFailedException>(() => context.Track2Client.GetPool("pool1"));

            string expected = string.Join(Environment.NewLine,
                "HttpStatusCode: BadRequest",
                "StatusMessage: The value for one of the HTTP query parameters is not in the correct format.",
                "ClientRequestId: ",
                "RequestId: " + RequestId,
                string.Empty,
                "Error code: InvalidQueryParameterValue",
                "Message: Value for one of the query parameters specified in the request URI is invalid.\nRequestId:" + RequestId + "\nTime:2026-11-10T19:00:00.0000000Z",
                "Error details:",
                "QueryParameterName: $select",
                "Reason: The specified property does not exist.",
                string.Empty);
            Assert.Equal(expected, RunCmdlet(track1).Message);
            Assert.Equal(expected, RunCmdlet(track2Error).Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ErrorsWithoutAnAnswerFromTheServicePassThrough()
        {
            RequestFailedException noAnswer = new RequestFailedException("No such host is known.");
            InvalidOperationException other = new InvalidOperationException("Not a service error.");

            Assert.Null(Track2Errors.ToBatchException(noAnswer));
            Assert.Same(noAnswer, RunCmdlet(noAnswer));
            Assert.Same(other, RunCmdlet(other));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorThatCantBeConvertedIsKept()
        {
            // Track 1 reads client-request-id as a GUID.
            RequestFailedException error = CustomersError("not-a-guid");

            Assert.Null(Track2Errors.ToBatchException(error));
            Assert.Same(error, RunCmdlet(error));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CustomersErrorIsConvertedAsBeforeTheFirstMove()
        {
            RequestFailedException error = CustomersError(ClientRequestId);

            BatchException shown = Assert.IsType<BatchException>(RunCmdlet(error));

            // Each of these is different in the error of a moved cmdlet.
            Assert.Equal(Guid.Parse(ClientRequestId), shown.RequestInformation.ClientRequestId);
            BatchErrorException inner = Assert.IsType<BatchErrorException>(shown.InnerException);
            Assert.Same(error, inner.InnerException);
            Assert.Null(inner.Request);
            Assert.Equal(new[] { ClientRequestId }, inner.Response.Headers["client-request-id"]);
            Assert.Equal(new[] { "a,b,c" }, inner.Response.Headers["x-ms-test"]);
            Assert.DoesNotContain("Content-Type", inner.Response.Headers.Keys);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Request-Id")]
        [InlineData("REQUEST-ID")]
        public void TheRequestIdIsShownForAnySpellingOfItsHeader(string requestIdHeader)
        {
            Track2TestContext context = NewContext(HttpStatusCode.NotFound, "The specified pool does not exist.",
                ErrorBody("PoolNotFound", "The specified pool does not exist."), null, requestIdHeader: requestIdHeader);
            RequestFailedException track2Error = Assert.Throws<RequestFailedException>(() => context.Track2Client.GetPool("pool1"));

            BatchException shown = Assert.IsType<BatchException>(RunCmdlet(track2Error));

            Assert.Equal(RequestId, shown.RequestInformation.ServiceRequestId);
            Assert.Equal(PoolNotFoundMessage(RequestId), shown.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheRequestIdIsShownWhenTheServiceSendsNoMessage()
        {
            Track2TestContext context = NewContext(HttpStatusCode.InternalServerError, "Internal Server Error", string.Empty, null, requestIdHeader: "Request-Id");
            RequestFailedException track2Error = Assert.Throws<RequestFailedException>(() => context.Track2Client.GetPool("pool1"));

            BatchException shown = Assert.IsType<BatchException>(RunCmdlet(track2Error));

            // The whole text: the id is nowhere else in it.
            string expected = string.Join(Environment.NewLine,
                "HttpStatusCode: InternalServerError",
                "StatusMessage: Internal Server Error",
                "ClientRequestId: ",
                "RequestId: " + RequestId,
                string.Empty);
            Assert.Equal(RequestId, shown.RequestInformation.ServiceRequestId);
            Assert.Equal(expected, shown.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OnlyTheRequestIdDiffersFromTrack1()
        {
            Track2TestContext context = NewContext(HttpStatusCode.NotFound, "The specified pool does not exist.",
                ErrorBody("PoolNotFound", "The specified pool does not exist."), null, requestIdHeader: "Request-Id");
            BatchException track1 = Assert.Throws<BatchException>(() => context.BatchOMClient.PoolOperations.GetPool(
                "pool1", additionalBehaviors: new[] { RetryPolicyProvider.NoRetryProvider() }));
            RequestFailedException track2Error = Assert.Throws<RequestFailedException>(() => context.Track2Client.GetPool("pool1"));

            BatchException shownForTrack1 = Assert.IsType<BatchException>(RunCmdlet(track1));
            BatchException shownForTrack2 = Assert.IsType<BatchException>(RunCmdlet(track2Error));

            // Track 1 finds only "request-id", so today's line is empty.
            Assert.Null(shownForTrack1.RequestInformation.ServiceRequestId);
            Assert.Equal(PoolNotFoundMessage(null), shownForTrack1.Message);
            AssertSameRequestInformation(shownForTrack1.RequestInformation, shownForTrack2.RequestInformation, serviceRequestId: RequestId);
            Assert.Equal(PoolNotFoundMessage(RequestId), shownForTrack2.Message);

            // The service's header stays on Track 1's protocol-layer error, where a script may already read it.
            BatchErrorException protocolError = Assert.IsType<BatchErrorException>(shownForTrack2.InnerException);
            Assert.Equal(new[] { RequestId }, protocolError.Response.Headers["Request-Id"]);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFailedWriteKeepsTheRequestThatTrack1Keeps()
        {
            const string signedLink = "https://account.blob.core.windows.net/container/file.txt?sv=2024-11-04&sig=not-a-real-signature%3D";
            Track2TestContext context = NewContext(new RecordingHandler().On(
                "POST /jobs/job1/tasks", HttpStatusCode.Conflict, ErrorBody("TaskExists", "The specified task already exists.")));
            T1.ResourceFile file = T1.ResourceFile.FromUrl(signedLink, "file.txt");
            T2.BatchTaskCreateOptions track2Task = new T2.BatchTaskCreateOptions("task1", "hostname")
            {
                ResourceFiles = { Track2ModelMapper.ToTrack2(new PSResourceFile(file)) },
            };

            BatchException track1 = Assert.Throws<BatchException>(() => context.BatchOMClient.JobOperations.AddTask(
                "job1", new T1.CloudTask("task1", "hostname") { ResourceFiles = new List<T1.ResourceFile> { file } },
                new[] { RetryPolicyProvider.NoRetryProvider() }));
            BatchException track2 = Track2Errors.ToBatchException(
                Assert.Throws<RequestFailedException>(() => context.Track2Client.CreateTask("job1", track2Task)));

            // Today's error has the whole body, so the signed link in it isn't new. It's the link as typed, not the stand-in that
            // the Track 2 client gets for it.
            const string body = "{ 'id': 'task1', 'commandLine': 'hostname', 'resourceFiles': [ { 'httpUrl': '" + signedLink + "', 'filePath': 'file.txt' } ] }";
            foreach (BatchException error in new[] { track1, track2 })
            {
                HttpRequestMessageWrapper request = Assert.IsType<BatchErrorException>(error.InnerException).Request;
                FakeBatchService.AssertJson(body, FakeBatchService.Body(new RecordedRequest { Body = request.Content }));
                Assert.StartsWith("application/json; odata=minimalmetadata", Assert.Single(request.Headers["Content-Type"]));
                Assert.Equal(Encoding.UTF8.GetByteCount(request.Content).ToString(), Assert.Single(request.Headers["Content-Length"]));
                Assert.Equal(new[] { "REDACTED" }, request.Headers["Authorization"]);
                // Nobody sees the link without looking for the request.
                Assert.DoesNotContain("not-a-real-signature", error.ToString());
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFailedDeleteHasNoBodyEvenIfTheSdkSendsAnEmptyOne()
        {
            // An empty body sent for shared-key signing must not appear in the error, just as on Track 1.
            Track2TestContext context = NewContext(new RecordingHandler().On(
                "DELETE /pools/pool1", HttpStatusCode.Conflict, ErrorBody("PoolBeingDeleted", "The specified pool is being deleted.")));
            context.ConfigureTrack2 = options => options.AddPolicy(new EmptyBody(), HttpPipelinePosition.PerRetry);

            BatchException track1 = Assert.Throws<BatchException>(() => context.BatchOMClient.PoolOperations.DeletePool(
                "pool1", new[] { RetryPolicyProvider.NoRetryProvider() }));
            BatchException track2 = Track2Errors.ToBatchException(
                Assert.Throws<RequestFailedException>(() => context.Track2Client.DeletePool(WaitUntil.Started, "pool1")));

            Assert.Null(Assert.IsType<BatchErrorException>(track1.InnerException).Request.Content);
            HttpRequestMessageWrapper request = Assert.IsType<BatchErrorException>(track2.InnerException).Request;
            Assert.Null(request.Content);
            Assert.Equal(new[] { "0" }, request.Headers["Content-Length"]);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("application/json", true)]
        [InlineData("application/octet-stream", false)]
        public void TheServicesErrorIsShownEvenIfTheBodyIsGone(string contentType, bool triesToReadIt)
        {
            BodyForOneCall body = new BodyForOneCall();
            Track2TestContext context = NewContext(new RecordingHandler().On("PUT /jobs/job1", () =>
            {
                body.IsGone = true;
                return new HttpResponseMessage(HttpStatusCode.Conflict)
                {
                    Content = new StringContent(ErrorBody("JobCompleted", "The specified job is already completed."))
                };
            }));
            using (HttpMessage message = context.Track2Client.Pipeline.CreateMessage())
            {
                message.Request.Method = RequestMethod.Put;
                message.Request.Uri.Reset(new Uri(AccountUrl + "/jobs/job1"));
                message.Request.Headers.SetValue("Content-Type", contentType);
                message.Request.Content = body;

                context.Track2Client.Pipeline.Send(message, CancellationToken.None);
                BatchException error = Track2Errors.ToBatchException(new RequestFailedException(message.Response));

                Assert.Equal("JobCompleted", error.RequestInformation.BatchError.Code);
                BatchErrorException inner = Assert.IsType<BatchErrorException>(error.InnerException);
                Assert.Null(inner.InnerException);
                Assert.Null(inner.Request.Content);
                Assert.Equal(new[] { contentType }, inner.Request.Headers["Content-Type"]);
                // JSON is in memory, so it can be read again. Any other body may be a stream, which can't.
                Assert.Equal(triesToReadIt, body.WasReadTooLate);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RepeatedErrorResponseHeaderValuesMatchTrack1()
        {
            // One value has a comma of its own, so a joined text couldn't be split again.
            string[] values = { "a", "b,c" };
            Track2TestContext context = NewContext(new RecordingHandler().On("GET /pools/pool1", () =>
            {
                HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent(ErrorBody("PoolNotFound", "The specified pool does not exist."))
                };
                answer.Headers.Add("x-ms-test", values);
                return answer;
            }));

            BatchException track1 = Assert.Throws<BatchException>(() => context.BatchOMClient.PoolOperations.GetPool(
                "pool1", additionalBehaviors: new[] { RetryPolicyProvider.NoRetryProvider() }));
            BatchException track2 = Track2Errors.ToBatchException(Assert.Throws<RequestFailedException>(() => context.Track2Client.GetPool("pool1")));

            Assert.Equal(values, Assert.IsType<BatchErrorException>(track1.InnerException).Response.Headers["x-ms-test"]);
            Assert.Equal(values, Assert.IsType<BatchErrorException>(track2.InnerException).Response.Headers["x-ms-test"]);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void WhenTheLastTryFailsInAnotherWayThatErrorIsShownAsWithTrack1()
        {
            // Azure.Core throws an AggregateException with the errors of all tries. The failed sign-in is shown whole, even with
            // a network error inside.
            InvalidOperationException signIn = new InvalidOperationException("Your credentials have expired.", new HttpRequestException("No such host is known."));
            OperationCanceledException canceledSignIn = new OperationCanceledException("The sign-in took too long.");
            IOException lostConnection = new IOException("The connection was closed.");

            Assert.Same(signIn, CallTrack2(new AggregateException("Retry failed after 2 tries.", lostConnection, signIn)));
            Assert.Same(canceledSignIn, CallTrack2(new AggregateException("Retry failed after 2 tries.", lostConnection, new SignInCanceledException(canceledSignIn))));
            Assert.Same(lostConnection, CallTrack2(new AggregateException("Retry failed after 2 tries.", lostConnection, lostConnection)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OtherErrorsOfACallPassThrough()
        {
            Exception[] errors =
            {
                new TaskCanceledException(),
                new AggregateException(new IOException()),
                new AggregateException(new InvalidOperationException(), new IOException()),
            };

            Assert.All(errors, error => Assert.Same(error, CallTrack2(error)));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void UnmovedCmdletPreservesAggregateStartingWithIoOrCancellation(bool canceled)
        {
            // From a customer's own client, which can do anything.
            AggregateException error = new AggregateException(
                canceled ? new TaskCanceledException() : (Exception)new IOException(), new InvalidOperationException());
            Mock<BatchClient> client = new Mock<BatchClient>();
            client.Setup(c => c.GetAccount("group1", "account1")).Throws(error);
            GetBatchAccountCommand cmdlet = new GetBatchAccountCommand { BatchClient = client.Object, ResourceGroupName = "group1", AccountName = "account1" };

            Assert.Same(error, Record.Exception(() => cmdlet.ExecuteCmdlet()));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CustomCmdletPreservesResponseLessRequestFailedException()
        {
            // From a customer's own cmdlet that calls another Azure SDK.
            RequestFailedException noAnswer = new RequestFailedException("No such host is known.", new HttpRequestException("No such host is known."));

            Assert.Same(noAnswer, RunCmdlet(noAnswer));
        }

        private static Track2TestContext NewContext(HttpStatusCode status, string reasonPhrase, string body, string retryAfter, string requestIdHeader = "request-id")
        {
            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                { "client-request-id", ClientRequestId },
                { requestIdHeader, RequestId },
            };
            if (retryAfter != null)
            {
                headers.Add("Retry-After", retryAfter);
            }

            return NewContext(new RecordingHandler().On("GET /pools/pool1", status, body, headers, reasonPhrase));
        }

        private static Track2TestContext NewContext(RecordingHandler handler)
        {
            string key = Convert.ToBase64String(Encoding.UTF8.GetBytes("account-key-not-a-real-key-00000"));
            return new Track2TestContext(null, "account", AccountUrl, handler, key);
        }

        // From a customer's own cmdlet, which calls Batch with a client of its own.
        private static RequestFailedException CustomersError(string clientRequestId)
        {
            CustomersContext context = new CustomersContext(new RecordingHandler().On("GET /pools/pool1", () =>
            {
                HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent(ErrorBody("PoolNotFound", "The specified pool does not exist."))
                };
                answer.Headers.Add("client-request-id", clientRequestId);
                answer.Headers.Add("x-ms-test", new[] { "a", "b,c" });
                return answer;
            }));

            return Assert.Throws<RequestFailedException>(() => context.NewClient().GetPool("pool1"));
        }

        // The service's error answer: code, message (with the request id and time) and optional details.
        private static string ErrorBody(string code, string message, string values = null)
        {
            string body = "{\"odata.metadata\":\"" + AccountUrl + "/$metadata#Microsoft.Azure.Batch.Protocol.Entities.Container.errors/@Element\","
                + "\"code\":\"" + code + "\","
                + "\"message\":{\"lang\":\"en-US\",\"value\":\"" + message + "\\nRequestId:" + RequestId + "\\nTime:2026-11-10T19:00:00.0000000Z\"}";
            if (values != null)
            {
                body += ",\"values\":[" + values + "]";
            }
            return body + "}";
        }

        // What the cmdlet shows for a missing pool, with the id it found in the header. The service's own message has the
        // id too, so finding the id somewhere in the text isn't enough.
        private static string PoolNotFoundMessage(string requestId)
        {
            return string.Join(Environment.NewLine,
                "HttpStatusCode: NotFound",
                "StatusMessage: The specified pool does not exist.",
                "ClientRequestId: ",
                "RequestId: " + requestId,
                string.Empty,
                "Error code: PoolNotFound",
                "Message: The specified pool does not exist.\nRequestId:" + RequestId + "\nTime:2026-11-10T19:00:00.0000000Z",
                string.Empty);
        }

        private static void AssertSameRequestInformation(RequestInformation expected, RequestInformation actual, string serviceRequestId = null)
        {
            Assert.NotNull(expected);
            Assert.NotNull(actual);
            Assert.Equal(expected.HttpStatusCode, actual.HttpStatusCode);
            Assert.Equal(expected.HttpStatusMessage, actual.HttpStatusMessage);
            Assert.Equal(expected.ClientRequestId, actual.ClientRequestId);
            Assert.Equal(serviceRequestId ?? expected.ServiceRequestId, actual.ServiceRequestId);
            Assert.Equal(expected.RetryAfter, actual.RetryAfter);
            if (expected.BatchError == null)
            {
                Assert.Null(actual.BatchError);
                return;
            }

            Assert.NotNull(actual.BatchError);
            Assert.Equal(expected.BatchError.Code, actual.BatchError.Code);
            Assert.Equal(expected.BatchError.Message?.Language, actual.BatchError.Message?.Language);
            Assert.Equal(expected.BatchError.Message?.Value, actual.BatchError.Message?.Value);
            Assert.Equal(
                expected.BatchError.Values?.Select(v => v.Key + "=" + v.Value),
                actual.BatchError.Values?.Select(v => v.Key + "=" + v.Value));
        }

        private static Exception RunCmdlet(Exception error)
        {
            return Record.Exception(() => new ThrowingCmdlet(error).ExecuteCmdlet());
        }

        // What a cmdlet gets when a call to Track 2 fails with this error.
        private static Exception CallTrack2(Exception error)
        {
            return Record.Exception(() => Track2Errors.Call<object>(() => throw error));
        }

        // As in a customer's .NET code: a class derived from our context, whose options also make a client of its own.
        private sealed class CustomersContext : Track2TestContext
        {
            public CustomersContext(RecordingHandler service)
                : base(null, "account", AccountUrl, service)
            {
            }

            public global::Azure.Compute.Batch.BatchClient NewClient()
            {
                return new global::Azure.Compute.Batch.BatchClient(new Uri(AccountUrl),
                    new global::Azure.AzureNamedKeyCredential("account", FakeBatchService.AccountKey), this.CreateTrack2ClientOptions());
            }
        }

        /// <summary>
        /// Gives each request without a body an empty one.
        /// </summary>
        private sealed class EmptyBody : HttpPipelineSynchronousPolicy
        {
            public override void OnSendingRequest(HttpMessage message)
            {
                message.Request.Content = message.Request.Content ?? RequestContent.Create(new byte[0]);
            }
        }

        /// <summary>
        /// A body that is gone once the service has answered, such as a stream that was closed.
        /// </summary>
        private sealed class BodyForOneCall : RequestContent
        {
            private static readonly byte[] Bytes = Encoding.UTF8.GetBytes("{\"priority\":1}");

            public bool IsGone { get; set; }

            public bool WasReadTooLate { get; private set; }

            public override void WriteTo(Stream stream, CancellationToken cancellation)
            {
                if (this.IsGone)
                {
                    this.WasReadTooLate = true;
                    throw new ObjectDisposedException("The body");
                }

                stream.Write(Bytes, 0, Bytes.Length);
            }

            public override Task WriteToAsync(Stream stream, CancellationToken cancellation)
            {
                this.WriteTo(stream, cancellation);
                return Task.CompletedTask;
            }

            public override bool TryComputeLength(out long length)
            {
                length = Bytes.Length;
                return true;
            }

            public override void Dispose()
            {
            }
        }

        private class ThrowingCmdlet : BatchCmdletBase
        {
            private readonly Exception error;

            public ThrowingCmdlet(Exception error)
            {
                this.error = error;
            }

            protected override void ExecuteCmdletImpl()
            {
                throw this.error;
            }
        }
    }
}
