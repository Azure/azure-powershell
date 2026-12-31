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
using Microsoft.Azure.Commands.Batch.Utils;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using RetryPolicyProvider = Microsoft.Azure.Batch.RetryPolicyProvider;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    public class Track2SignInTests : WindowsAzure.Commands.Test.Utilities.Common.RMTestBase
    {
        private const string UsGovBatchResource = "https://batch.core.usgovcloudapi.net/";
        private const string AccountUrl = "https://account.usgovvirginia.batch.usgovcloudapi.net";
        private const string MinimalPoolJson = "{\"id\":\"pool1\",\"vmSize\":\"standard_d2s_v3\",\"state\":\"active\"}";

        public Track2SignInTests(Xunit.Abstractions.ITestOutputHelper output)
        {
            ServiceManagement.Common.Models.XunitTracingInterceptor.AddToContext(new ServiceManagement.Common.Models.XunitTracingInterceptor(output));
        }

        private static IAzureContext CreateContext(IAzureEnvironment environment)
        {
            return new AzureContext(
                new AzureSubscription { Id = Guid.NewGuid().ToString(), Name = "test" },
                new AzureAccount { Id = "user@contoso.com", Type = AzureAccount.AccountType.User },
                environment,
                new AzureTenant { Id = Guid.NewGuid().ToString() });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void Track2ClientGetsTheTokenForTheBatchResourceOfTheCurrentCloud()
        {
            // A made-up US Government cloud: only its Batch resource matters here.
            AzureEnvironment usGov = new AzureEnvironment { Name = "FakeUSGovernment" };
            usGov.SetEndpoint(AzureEnvironment.Endpoint.ActiveDirectory, "https://login.microsoftonline.us/");
            usGov.SetEndpoint(AzureEnvironment.Endpoint.BatchEndpointResourceId, UsGovBatchResource);

            RecordingAuthenticationFactory signIn = new RecordingAuthenticationFactory();
            IAuthenticationFactory original = AzureSession.Instance.AuthenticationFactory;
            AzureSession.Instance.AuthenticationFactory = signIn;
            try
            {
                RecordingHandler service = new RecordingHandler().On("GET /pools/pool1", HttpStatusCode.OK, MinimalPoolJson);
                Track2TestContext context = new Track2TestContext(CreateContext(usGov), "account", AccountUrl, service);

                Assert.Equal("pool1", context.Track2Client.GetPool("pool1").Value.Id);

                // Az.Accounts was asked for this cloud's Batch resource (not the public-cloud scope Azure.Compute.Batch requests) ...
                Assert.Same(usGov, signIn.Environment);
                Assert.Equal(AzureEnvironment.Endpoint.BatchEndpointResourceId, signIn.ResourceId);
                // ... and that token is the one sent to the service.
                RecordedRequest request = service.Requests.Single();
                Assert.Equal("Bearer token-for-" + UsGovBatchResource, request.Authorization);
                Assert.Equal("account.usgovvirginia.batch.usgovcloudapi.net", request.Uri.Host);
                Assert.Contains("api-version=2025-06-01", request.Uri.Query);
                Assert.StartsWith("AzurePowershell/", request.UserAgent, StringComparison.Ordinal);
                Assert.Contains("azsdk-net-Compute.Batch/", request.UserAgent);
            }
            finally
            {
                AzureSession.Instance.AuthenticationFactory = original;
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void Track2ClientUsesSharedKeyWhenTheContextHasKeys()
        {
            RecordingAuthenticationFactory signIn = new RecordingAuthenticationFactory();
            IAuthenticationFactory original = AzureSession.Instance.AuthenticationFactory;
            AzureSession.Instance.AuthenticationFactory = signIn;
            try
            {
                RecordingHandler service = new RecordingHandler().On("GET /pools/pool1", HttpStatusCode.OK, MinimalPoolJson);
                string key = Convert.ToBase64String(Encoding.UTF8.GetBytes("not-a-real-key-not-a-real-key-00"));
                Track2TestContext context = new Track2TestContext(null, "account", "https://account.westus.batch.azure.com", service, key);

                context.Track2Client.GetPool("pool1");

                Assert.StartsWith("SharedKey account:", service.Requests.Single().Authorization, StringComparison.Ordinal);
                Assert.Equal(0, signIn.Calls);
            }
            finally
            {
                AzureSession.Instance.AuthenticationFactory = original;
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EveryRequestAsksAzAccountsForTheToken()
        {
            // Both tokens are valid until 2030. Still, the first one must not be sent again: it would outlive a sign-out.
            string first = TokenUntil2030("first@contoso.com");
            string second = TokenUntil2030("second@contoso.com");
            RecordingAuthenticationFactory signIn = new RecordingAuthenticationFactory();
            signIn.Tokens.Enqueue(first);
            signIn.Tokens.Enqueue(second);
            IAuthenticationFactory original = AzureSession.Instance.AuthenticationFactory;
            AzureSession.Instance.AuthenticationFactory = signIn;
            try
            {
                RecordingHandler service = new RecordingHandler().OnPages("GET /supportedimages",
                    "{\"value\":[],\"odata.nextLink\":\"" + AccountUrl + "/supportedimages?$skiptoken=page2\"}", "{\"value\":[]}");
                Track2TestContext context = new Track2TestContext(
                    CreateContext(AzureEnvironment.PublicEnvironments[EnvironmentName.AzureCloud]), "account", AccountUrl, service) { OnTrack2 = true };

                Assert.Empty(FakeBatchService.RunWithoutRequests(
                    new MovedListCommand { BatchContext = context, BatchClient = new BatchClient() }));

                Assert.Equal(new[] { "Bearer " + first, "Bearer " + second }, service.Requests.Select(r => r.Authorization));
                Assert.Equal(2, signIn.Calls);
                Assert.All(service.Requests, r => Assert.Contains("api-version=2025-06-01", r.Uri.Query));
            }
            finally
            {
                AzureSession.Instance.AuthenticationFactory = original;
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void ASignInThatCancelsItselfGivesItsOwnErrorAsOnTrack1(bool onTrack2)
        {
            OperationCanceledException canceled = new OperationCanceledException("The sign-in took too long.");
            RecordingAuthenticationFactory signIn = new RecordingAuthenticationFactory();
            // Azure.Core could ask again without an end. Another error stops that, so that the test fails then.
            signIn.OnSignIn = () => throw (signIn.Calls > 10 ? new InvalidOperationException("Asked again and again.") : (Exception)canceled);
            RecordingHandler service = new RecordingHandler();
            Track2TestContext context = NewContext(service);
            context.OnTrack2 = onTrack2;
            if (!onTrack2)
            {
                // Track 1 shows the last error after 7 tries, which would only take time here.
                context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.NoRetryProvider());
            }

            Exception error = SignInWith(signIn, () => FakeBatchService.RunWithoutRequests(
                new MovedListCommand { BatchContext = context, BatchClient = new BatchClient() }));

            Assert.Same(canceled, error);
            Assert.Equal(1, signIn.Calls);
            Assert.Empty(service.Requests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(true)]
        [InlineData(false)]
        public void NoTokenIsGivenAfterAStop(bool stoppedBefore)
        {
            RecordingAuthenticationFactory signIn = new RecordingAuthenticationFactory();
            BatchTokenCredential credential = new BatchTokenCredential(
                new BatchAadTokenProvider(CreateContext(AzureEnvironment.PublicEnvironments[EnvironmentName.AzureCloud])));
            using (CancellationTokenSource stop = new CancellationTokenSource())
            {
                if (stoppedBefore)
                {
                    stop.Cancel();
                }

                // During the sign-in, which doesn't notice it.
                signIn.OnSignIn = stop.Cancel;

                Exception error = SignInWith(signIn, () => credential.GetToken(default(TokenRequestContext), stop.Token));

                Assert.IsType<OperationCanceledException>(error);
                Assert.Equal(stoppedBefore ? 0 : 1, signIn.Calls);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(true)]
        [InlineData(false)]
        public void AStopBetweenTwoTriesEndsTheCall(bool withKey)
        {
            RecordingAuthenticationFactory signIn = new RecordingAuthenticationFactory();
            RecordingHandler service = new RecordingHandler().On("GET /supportedimages", HttpStatusCode.ServiceUnavailable);
            MovedListCommand cmdlet = new MovedListCommand { BatchClient = new BatchClient() };
            Track2TestContext context = NewContext(service, withKey ? FakeBatchService.AccountKey : null);
            context.ConfigureTrack2 = options =>
            {
                options.Retry.MaxRetries = 6;
                options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                // Azure.Core has the answer then, and only waits before it tries again.
                options.AddPolicy(new OnAnswer(() => CtrlC.Press(cmdlet)), HttpPipelinePosition.PerRetry);
            };
            cmdlet.BatchContext = context;

            Exception error = SignInWith(signIn, () => FakeBatchService.RunWithoutRequests(cmdlet));

            Assert.IsType<TaskCanceledException>(error);
            Assert.Equal(withKey ? 0 : 1, signIn.Calls);
            Assert.Single(service.Requests);
        }

        private static Track2TestContext NewContext(RecordingHandler service, string key = null)
        {
            return new Track2TestContext(
                CreateContext(AzureEnvironment.PublicEnvironments[EnvironmentName.AzureCloud]), "account", AccountUrl, service, key) { OnTrack2 = true };
        }

        // Runs this with a sign-in in place of the one of Az.Accounts, and returns its error.
        private static Exception SignInWith(IAuthenticationFactory signIn, Func<object> call)
        {
            IAuthenticationFactory original = AzureSession.Instance.AuthenticationFactory;
            AzureSession.Instance.AuthenticationFactory = signIn;
            try
            {
                return Record.Exception(call);
            }
            finally
            {
                AzureSession.Instance.AuthenticationFactory = original;
            }
        }

        private static string TokenUntil2030(string user)
        {
            string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"exp\":1893456000,\"upn\":\"" + user + "\"}"));
            return "eyJhbGciOiJub25lIn0." + payload.TrimEnd('=').Replace('+', '-').Replace('/', '_') + ".sig";
        }

        // Does this after the answer of each try.
        private sealed class OnAnswer : HttpPipelineSynchronousPolicy
        {
            private readonly Action action;

            public OnAnswer(Action action) => this.action = action;

            public override void OnReceivedResponse(HttpMessage message) => this.action();
        }
    }
}
