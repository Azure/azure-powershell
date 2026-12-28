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
using Microsoft.Azure.Commands.Batch.Utils;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Microsoft.Azure.Commands.Batch.Test.UtilsTests
{
    public class WindowsPowerShellSharedKeyCredentialTests
    {
        private const string Url = "https://account.westus.batch.azure.com";
        private const string UnknownLength = "unknown length";

        // Made up for every run.
        private static readonly string Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        // The kinds of requests that the cmdlets send, and the SDK's special case: a body whose length isn't known.
        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("GET", "/pools?api-version=2024-07-01.20.0&$filter=state%20eq%20%27active%27&$select=id%2Cstate&$expand=stats&maxresults=1000", null)]
        [InlineData("GET", "/jobs?$skiptoken=1%2140%21YWJj%2Bdef%2F%3D%3D&api-version=2024-07-01.20.0&timeout=30", null)]
        [InlineData("GET", "/jobs/my%20job/tasks/caf%C3%A9/files/wd%2Fstdout.txt?api-version=2024-07-01.20.0", null, "ocp-range: bytes=0-1023")]
        [InlineData("HEAD", "/jobs/job1/tasks/task1/files/stdout.txt?api-version=2024-07-01.20.0", null, "If-Modified-Since: Fri, 25 Dec 2026 17:00:00 GMT", "If-Unmodified-Since: Sat, 26 Dec 2026 17:00:00 GMT")]
        [InlineData("POST", "/pools?api-version=2024-07-01.20.0", "{\"id\":\"pool1\",\"displayName\":\"caf\u00e9\"}")]
        [InlineData("POST", "/jobs/job1/tasks/task1/reactivate?api-version=2024-07-01.20.0", null, "If-Match: \"0x8D4EDFEBFADF4AB\"")]
        [InlineData("PATCH", "/jobs/job1?api-version=2024-07-01.20.0", "{\"priority\":1}", "If-None-Match: \"0x8D4EDFEBFADF4AB\"")]
        [InlineData("PUT", "/jobs/job1?api-version=2024-07-01.20.0", "{\"priority\":1}", "If-Match: *")]
        [InlineData("DELETE", "/pools/pool1?api-version=2024-07-01.20.0", null, "client-request-id: 00000000-0000-0000-0000-000000000001", "Ocp-Custom:  two  words ")]
        [InlineData("POST", "/jobs?api-version=2024-07-01.20.0", UnknownLength)]
        [InlineData("PUT", "/jobs/job1?api-version=2024-07-01.20.0", UnknownLength)]
        public async Task SignsTheSameWayAsTheSdk(string method, string pathAndQuery, string body, params string[] headers)
        {
            using (HttpRequestMessage sdkRequest = CreateRequest(method, pathAndQuery, body, headers))
            using (HttpRequestMessage ownRequest = CreateRequest(method, pathAndQuery, body, headers))
            {
                await new BatchSharedKeyCredential("account", Key).ProcessHttpRequestAsync(sdkRequest, CancellationToken.None);
                await new WindowsPowerShellSharedKeyCredential("account", Key).ProcessHttpRequestAsync(ownRequest, CancellationToken.None);

                Assert.StartsWith("SharedKey account:", sdkRequest.Headers.Authorization.ToString(), StringComparison.Ordinal);
                Assert.Equal(sdkRequest.Headers.Authorization, ownRequest.Headers.Authorization);
                Assert.Equal(sdkRequest.Content?.Headers.ContentLength, ownRequest.Content?.Headers.ContentLength);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public async Task AddsAndSignsTheDateWhenTheRequestHasNone()
        {
            using (HttpRequestMessage request = CreateRequest("GET", "/pools", null))
            {
                request.Headers.Remove("ocp-date");

                await new WindowsPowerShellSharedKeyCredential("account", Key).ProcessHttpRequestAsync(request, CancellationToken.None);

                string date = Assert.Single(request.Headers.GetValues("ocp-date"));
                Assert.InRange(DateTimeOffset.ParseExact(date, "R", null), DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddMinutes(1));
                string ownSignature = request.Headers.Authorization.Parameter;
                await new BatchSharedKeyCredential("account", Key).ProcessHttpRequestAsync(request, CancellationToken.None);
                Assert.Equal(request.Headers.Authorization.Parameter, ownSignature);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public async Task WritesATraceLineWhenItSigns()
        {
            Mock<IServiceClientTracingInterceptor> trace = new Mock<IServiceClientTracingInterceptor>();
            bool wasEnabled = ServiceClientTracing.IsEnabled;
            ServiceClientTracing.IsEnabled = true;
            ServiceClientTracing.AddTracingInterceptor(trace.Object);
            try
            {
                using (HttpRequestMessage request = CreateRequest("GET", "/pools", null))
                {
                    await new WindowsPowerShellSharedKeyCredential("account", Key).ProcessHttpRequestAsync(request, CancellationToken.None);
                }
            }
            finally
            {
                ServiceClientTracing.RemoveTracingInterceptor(trace.Object);
                ServiceClientTracing.IsEnabled = wasEnabled;
            }

            trace.Verify(t => t.Information(It.Is<string>(message => message.Contains("Az.Batch signs the request itself"))), Times.Once());
            trace.VerifyNoOtherCalls();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PowerShell7KeepsTheSdksOwnCredential()
        {
            CredentialRecordingContext context = new CredentialRecordingContext();

            Assert.NotNull(context.BatchOMClient);

            Assert.IsType<BatchSharedKeyCredential>(context.Credentials);
        }

        private static HttpRequestMessage CreateRequest(string method, string pathAndQuery, string body, params string[] headers)
        {
            HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method), Url + pathAndQuery);
            if (body == UnknownLength)
            {
                request.Content = new UnknownLengthContent();
            }
            else if (body != null)
            {
                request.Content = new StringContent(body, Encoding.UTF8);
                request.Content.Headers.Remove("Content-Type");
                request.Content.Headers.TryAddWithoutValidation("Content-Type", "application/json; odata=minimalmetadata; charset=utf-8");
            }

            request.Headers.TryAddWithoutValidation("ocp-date", "Sun, 27 Dec 2026 08:00:00 GMT");
            foreach (string header in headers)
            {
                string[] nameAndValue = header.Split(new[] { ": " }, 2, StringSplitOptions.None);
                request.Headers.TryAddWithoutValidation(nameAndValue[0], nameAndValue[1]);
            }
            return request;
        }

        private class CredentialRecordingContext : BatchAccountContext
        {
            public CredentialRecordingContext() : base(null)
            {
                this.AccountName = "account";
                this.TaskTenantUrl = Url;
                this.PrimaryAccountKey = Key;
            }

            public ServiceClientCredentials Credentials { get; private set; }

            protected override BatchServiceClient CreateBatchRestClient(string url, ServiceClientCredentials creds, DelegatingHandler handler = default(DelegatingHandler))
            {
                this.Credentials = creds;
                return base.CreateBatchRestClient(url, creds, handler);
            }
        }

        private class UnknownLengthContent : HttpContent
        {
            protected override Task SerializeToStreamAsync(Stream stream, TransportContext context)
            {
                return Task.CompletedTask;
            }

            protected override bool TryComputeLength(out long length)
            {
                length = 0;
                return false;
            }
        }
    }
}
