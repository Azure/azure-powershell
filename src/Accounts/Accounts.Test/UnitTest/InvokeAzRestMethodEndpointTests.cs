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

using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.Common.Authentication.Factories;
using Microsoft.Azure.Commands.Common.Authentication.Models;
using Microsoft.Azure.Commands.Profile.Models;
using Microsoft.Azure.Commands.Profile.Rest;
using Microsoft.Azure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Microsoft.Azure.Commands.Profile.Test.UnitTest
{
    public class InvokeAzRestMethodEndpointTests : IDisposable
    {
        private const string Token = "fake-token";

        private readonly IAuthenticationFactory previousAuthenticationFactory;
        private readonly IClientFactory previousClientFactory;
        private readonly RecordingHandler handler = new RecordingHandler(new List<HttpRequestMessage>());

        public InvokeAzRestMethodEndpointTests()
        {
            TestExecutionHelpers.SetUpSessionAndProfile();
            AzureSession.Instance.RegisterComponent(AuthenticationTelemetry.Name, () => new AuthenticationTelemetry());
            previousAuthenticationFactory = AzureSession.Instance.AuthenticationFactory;
            previousClientFactory = AzureSession.Instance.ClientFactory;

            var clientFactory = new ClientFactory();
            clientFactory.AddHandler(handler);
            AzureSession.Instance.ClientFactory = clientFactory;
            AzureSession.Instance.AuthenticationFactory = new AuthenticationFactory();
        }

        public void Dispose()
        {
            AzureSession.Instance.AuthenticationFactory = previousAuthenticationFactory;
            AzureSession.Instance.ClientFactory = previousClientFactory;
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("https://store.azconfig.io/kv")]
        [InlineData("https://STORE.AZCONFIG.IO:443/kv")]
        [InlineData("https://store.privatelink.azconfig.io/kv")]
        [InlineData("https://account.azuredatalakestore.net/webhdfs/v1/")]
        [InlineData("https://account.azuredatalakeanalytics.net/jobs")]
        [InlineData("https://workspace.dev.azuresynapse.net/pipelines")]
        [InlineData("https://management.azure.com/subscriptions")]
        public void ResolvesResourceIdForKnownEndpoint(string uri)
        {
            Invoke(uri);

            AssertRequestSentTo(uri);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("config.contoso.com", "https://store.config.contoso.com/kv", true)]
        [InlineData(".config.contoso.com", "https://store.config.contoso.com/kv", true)]
        [InlineData("config.contoso.com", "https://config.contoso.com/kv", true)]
        [InlineData("config.contoso.com", "https://store-config.contoso.com/kv", false)]
        [InlineData(".config.contoso.com", "https://store-config.contoso.com/kv", false)]
        [InlineData("config.contoso.com", "https://api.contoso.com/items", false)]
        public void ResolvesResourceIdForCustomSuffix(string suffix, string uri, bool matches)
        {
            var environment = new AzureEnvironment(AzureEnvironment.PublicEnvironments[EnvironmentName.AzureCloud]);
            environment.SetProperty(AzureEnvironment.ExtendedEndpoint.AzureAppConfigurationEndpointSuffix, suffix);

            if (matches)
            {
                Invoke(uri, environment);
                AssertRequestSentTo(uri);
            }
            else
            {
                AssertRejected("Cannot find resource id(audience) for authentication", uri, environment);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("http://store.azconfig.io/kv", null)]
        [InlineData("http://management.azure.com/subscriptions", null)]
        [InlineData("http://api.contoso.com/items", "api://contoso")]
        public void UriRequiresHttps(string uri, string resourceId)
        {
            AssertRejected("must use HTTPS", uri, resourceId: resourceId);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("https://management.core.windows.net/")]
        [InlineData("https://management.azure.com/")]
        [InlineData("https://MANAGEMENT.azure.com")]
        [InlineData("https://management.azure.com//")]
        [InlineData("797f4846-ba00-4fd7-ba43-dac1f8f63013")]
        public void ResourceManagerResourceIdRequiresResourceManagerEndpoint(string resourceId)
        {
            AssertRejected("cannot be used for other endpoint", "https://api.contoso.com/items", resourceId: resourceId);

            const string resourceManagerUri = "https://management.azure.com/subscriptions";
            Invoke(resourceManagerUri, resourceId: resourceId);
            AssertRequestSentTo(resourceManagerUri);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ExplicitResourceIdAllowsCustomEndpoint()
        {
            const string uri = "https://api.contoso.com/items";

            Invoke(uri, resourceId: "api://contoso");

            AssertRequestSentTo(uri);
        }

        private void AssertRejected(string expectedMessage, string uri, IAzureEnvironment environment = null, string resourceId = null)
        {
            var exception = Record.Exception(() => Invoke(uri, environment, resourceId));

            Assert.Empty(handler.Requests);
            Assert.IsAssignableFrom<RuntimeException>(exception);
            Assert.Contains(expectedMessage, exception.Message);
        }

        private void AssertRequestSentTo(string uri)
        {
            var request = Assert.Single(handler.Requests);
            Assert.Equal(new Uri(uri).Host, request.RequestUri.Host);
            Assert.Equal("Bearer", request.Headers.Authorization.Scheme);
            Assert.Equal(Token, request.Headers.Authorization.Parameter);
        }

        private static void Invoke(string uri, IAzureEnvironment environment = null, string resourceId = null)
        {
            var account = new AzureAccount { Id = "user@contoso.com", Type = AzureAccount.AccountType.AccessToken };
            account.SetProperty(AzureAccount.Property.AccessToken, Token);
            var profile = new AzureRmProfile
            {
                DefaultContext = new AzureContext(
                    new AzureSubscription { Id = Guid.NewGuid().ToString(), Name = "test" },
                    account,
                    environment ?? AzureEnvironment.PublicEnvironments[EnvironmentName.AzureCloud],
                    new AzureTenant { Id = Guid.NewGuid().ToString() })
            };

            var sessionState = InitialSessionState.CreateDefault2();
            sessionState.Commands.Add(new SessionStateCmdletEntry("Invoke-AzRestMethod", typeof(InvokeAzRestMethodCommand), null));
            using (var runspace = RunspaceFactory.CreateRunspace(sessionState))
            {
                runspace.Open();
                using (var powershell = System.Management.Automation.PowerShell.Create())
                {
                    powershell.Runspace = runspace;
                    powershell.AddCommand("Invoke-AzRestMethod")
                        .AddParameter("Uri", new Uri(uri))
                        .AddParameter("DefaultProfile", profile)
                        .AddParameter("ErrorAction", ActionPreference.Stop);
                    if (resourceId != null)
                    {
                        powershell.AddParameter("ResourceId", new Uri(resourceId, UriKind.RelativeOrAbsolute));
                    }

                    var response = Assert.IsType<PSHttpResponse>(powershell.Invoke().Single().BaseObject);
                    Assert.Equal(200, response.StatusCode);
                }
            }
        }

        private class RecordingHandler : DelegatingHandler, ICloneable
        {
            public RecordingHandler(List<HttpRequestMessage> requests)
            {
                Requests = requests;
            }

            public List<HttpRequestMessage> Requests { get; }

            public object Clone() => new RecordingHandler(Requests);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{}"),
                    RequestMessage = request
                });
            }
        }
    }
}
