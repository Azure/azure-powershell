// Copyright Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Management.Network;
using Microsoft.Azure.Management.Network.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Newtonsoft.Json.Linq;
using Xunit;
using HttpMethod = System.Net.Http.HttpMethod;

namespace Commands.Network.Test.UnitTests
{
    public class NetworkSecurityPerimeterWireTests
    {
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public async Task GeoLinkedPerimeterCreateSendsPropertiesAndPolls()
        {
            const string remoteId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Network/networkSecurityPerimeters/primary";
            var handler = new PerimeterHandler();
            using (var client = new NetworkManagementClient(new TokenCredentials("test"), handler))
            {
                client.SubscriptionId = "00000000-0000-0000-0000-000000000000";
                client.LongRunningOperationRetryTimeout = 0;
                var response = await client.NetworkSecurityPerimeters.CreateOrUpdateWithHttpMessagesAsync(
                    "rg", "linked", new NetworkSecurityPerimeter
                    {
                        Location = "eastus",
                        CreateMode = "GeoLinkedPerimeter",
                        RemotePerimeterId = remoteId
                    });

                Assert.Equal(HttpMethod.Put, handler.Methods[0]);
                Assert.Contains("api-version=2026-07-01", handler.Uris[0].Query);
                var body = JObject.Parse(handler.Body);
                Assert.Equal("GeoLinkedPerimeter", (string)body["properties"]["createMode"]);
                Assert.Equal(remoteId, (string)body["properties"]["remotePerimeterId"]);
                Assert.Contains(handler.Uris, uri => uri.AbsolutePath == "/operations/create-perimeter");
                Assert.Equal("Succeeded", response.Body.ProvisioningState);
                Assert.Equal(remoteId, response.Body.RemotePerimeterId);
            }
        }

        private sealed class PerimeterHandler : DelegatingHandler
        {
            public List<Uri> Uris { get; } = new List<Uri>();
            public List<HttpMethod> Methods { get; } = new List<HttpMethod>();
            public string Body { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Uris.Add(request.RequestUri);
                Methods.Add(request.Method);
                if (request.Method == HttpMethod.Put)
                {
                    Body = await request.Content.ReadAsStringAsync();
                    var accepted = new HttpResponseMessage(HttpStatusCode.Accepted)
                    {
                        RequestMessage = request,
                        Content = new StringContent("{\"properties\":{\"provisioningState\":\"Creating\"}}", Encoding.UTF8, "application/json")
                    };
                    accepted.Headers.TryAddWithoutValidation("Azure-AsyncOperation", "https://management.azure.com/operations/create-perimeter");
                    accepted.Headers.TryAddWithoutValidation("Retry-After", "0");
                    return accepted;
                }

                var content = request.RequestUri.AbsolutePath == "/operations/create-perimeter"
                    ? "{\"status\":\"Succeeded\"}"
                    : "{\"name\":\"linked\",\"location\":\"eastus\",\"properties\":{\"provisioningState\":\"Succeeded\",\"createMode\":\"GeoLinkedPerimeter\",\"remotePerimeterId\":\"/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Network/networkSecurityPerimeters/primary\"}}";
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent(content, Encoding.UTF8, "application/json")
                };
            }
        }
    }
}
