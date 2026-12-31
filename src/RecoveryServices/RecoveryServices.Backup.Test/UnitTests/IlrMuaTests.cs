// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

extern alias BackupSdk;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.Common.Authentication.Models;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Cmdlets.ServiceClientAdapterNS;
using Microsoft.Azure.Commands.RecoveryServices.Backup.Helpers;
using Microsoft.Azure.Commands.TestFx.Mocks;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Abstractions;
using BackupClient = BackupSdk::Microsoft.Azure.Management.RecoveryServices.Backup.RecoveryServicesBackupClient;
using Sdk = BackupSdk::Microsoft.Azure.Management.RecoveryServices.Backup.Models;

namespace Microsoft.Azure.Commands.RecoveryServices.Backup.Test.UnitTests
{
    public class IlrMuaTests
    {
        private const string SubscriptionId = "11111111-1111-1111-1111-111111111111";
        private const string VaultId = "/subscriptions/" + SubscriptionId +
            "/resourceGroups/test-rg/providers/Microsoft.RecoveryServices/vaults/test-vault";
        private const string GuardId = "/subscriptions/22222222-2222-2222-2222-222222222222" +
            "/resourceGroups/guard-rg/providers/Microsoft.DataProtection/resourceGuards/test-guard";
        private const string IlrApproval = GuardId + "/provisionInstantItemRecoveryRequests/default";
        private readonly ITestOutputHelper output;

        public IlrMuaTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("none", false, null)]
        [InlineData("restore", false, null)]
        [InlineData("ilr", false, null)]
        [InlineData("ilr", true, null)]
        [InlineData("ilr", false, "test-auxiliary-token")]
        [InlineData("ilr", true, "test-auxiliary-token")]
        public void ProvisionSendsOnlyIlrApproval(string protection, bool renew, string token)
        {
            var handler = new IlrHandler(protection);
            WithAdapter(handler, adapter => adapter.ProvisioninItemLevelRecoveryAccess(
                "IaasVMContainer;iaasvmcontainerv2;test-rg;test-vm",
                "VM;iaasvmcontainerv2;test-rg;test-vm",
                "test-rp",
                new Sdk.IaasVmilrRegistrationRequest
                {
                    RecoveryPointId = "test-rp",
                    RenewExistingRegistration = renew
                },
                vaultName: "test-vault",
                resourceGroupName: "test-rg",
                auxiliaryAccessToken: token));

            Assert.Equal(1, handler.MappingRequests);
            Assert.Equal(1, handler.ProvisionRequests);
            Assert.Equal("IaasVMILRRegistrationRequest", (string)handler.Properties["objectType"]);
            Assert.Equal("test-rp", (string)handler.Properties["recoveryPointId"]);
            Assert.Equal(renew, (bool)handler.Properties["renewExistingRegistration"]);
            if (protection == "ilr")
            {
                var approvals = Assert.IsType<JArray>(handler.Properties["resourceGuardOperationRequests"]);
                Assert.Equal(IlrApproval, (string)Assert.Single(approvals));
            }
            else
            {
                Assert.Null(handler.Properties["resourceGuardOperationRequests"]);
            }
            Assert.Equal(token == null ? null : "Bearer " + token, handler.AuxiliaryAuthorization);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("none")]
        [InlineData("restore")]
        public void UnprotectedIlrRejectsAuxiliaryTokenBeforeProvisioning(string protection)
        {
            var handler = new IlrHandler(protection);
            WithAdapter(handler, adapter =>
            {
                var error = Assert.Throws<ArgumentException>(() => adapter.ProvisioninItemLevelRecoveryAccess(
                    "test-container", "test-item", "test-rp",
                    new Sdk.IaasVmilrRegistrationRequest(),
                    vaultName: "test-vault",
                    resourceGroupName: "test-rg",
                    auxiliaryAccessToken: "test-auxiliary-token"));
                Assert.Equal("SecureToken", error.ParamName);
            });
            Assert.Equal(1, handler.MappingRequests);
            Assert.Equal(0, handler.ProvisionRequests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void ConcreteIlrContractsPreservePositionalArgumentsAndOptionalApproval(bool fileShare)
        {
            using (var client = new BackupClient(new TokenCredentials("test-token"), new IlrHandler("none")))
            {
                Sdk.ILRRequest properties = fileShare
                    ? (Sdk.ILRRequest)new Sdk.AzureFileShareProvisionILRRequest("test-rp", VaultId)
                    : new Sdk.IaasVmilrRegistrationRequest("test-rp", VaultId, "test-initiator", true);
                var request = new Sdk.ILRRequestResource { Properties = properties };
                var body = JObject.Parse(JsonConvert.SerializeObject(request, client.SerializationSettings));
                Assert.Null(body.SelectToken("properties.resourceGuardOperationRequests"));
                Assert.Equal("test-rp", (string)body.SelectToken("properties.recoveryPointId"));
                Assert.Equal(VaultId, (string)body.SelectToken(fileShare
                    ? "properties.sourceResourceId" : "properties.virtualMachineId"));
                if (!fileShare)
                {
                    Assert.Equal("test-initiator", (string)body.SelectToken("properties.initiatorName"));
                    Assert.True((bool)body.SelectToken("properties.renewExistingRegistration"));
                }

                if (properties is Sdk.AzureFileShareProvisionILRRequest fileShareRequest)
                {
                    fileShareRequest.ResourceGuardOperationRequests = new List<string> { IlrApproval };
                }
                else
                {
                    ((Sdk.IaasVmilrRegistrationRequest)properties).ResourceGuardOperationRequests =
                        new List<string> { IlrApproval };
                }
                body = JObject.Parse(JsonConvert.SerializeObject(request, client.SerializationSettings));
                var approvals = Assert.IsType<JArray>(body.SelectToken("properties.resourceGuardOperationRequests"));
                Assert.Equal(IlrApproval, (string)Assert.Single(approvals));
                Assert.Null(body["resourceGuardOperationRequests"]);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AdapterPreservesFileShareApprovalPayload()
        {
            var handler = new IlrHandler("ilr");
            WithAdapter(handler, adapter => adapter.ProvisioninItemLevelRecoveryAccess(
                "test-container", "test-item", "test-rp",
                new Sdk.AzureFileShareProvisionILRRequest("test-rp", VaultId),
                vaultName: "test-vault",
                resourceGroupName: "test-rg"));

            Assert.Equal(1, handler.ProvisionRequests);
            Assert.Equal("AzureFileShareProvisionILRRequest", (string)handler.Properties["objectType"]);
            var approvals = Assert.IsType<JArray>(handler.Properties["resourceGuardOperationRequests"]);
            Assert.Equal(IlrApproval, (string)Assert.Single(approvals));
        }

        private void WithAdapter(IlrHandler handler, Action<ServiceClientAdapter> action)
        {
            using (var client = new BackupClient(new TokenCredentials("test-token"), handler))
            {
                client.SubscriptionId = SubscriptionId;
                AzureSessionInitializer.InitializeAzureSession();
                var originalFactory = AzureSession.Instance.ClientFactory;
                var originalLogger = Logger.Instance;
                try
                {
                    Logger.Instance = new Logger(output.WriteLine, output.WriteLine, output.WriteLine,
                        error => throw error.Exception, error => throw error.Exception);
                    AzureSession.Instance.ClientFactory = new MockClientFactory(null, new List<object> { client });
                    var context = new AzureContext
                    {
                        Subscription = new AzureSubscription { Id = SubscriptionId }
                    };
                    action(new ServiceClientAdapter(context));
                }
                finally
                {
                    AzureSession.Instance.ClientFactory = originalFactory;
                    Logger.Instance = originalLogger;
                }
            }
        }

        private sealed class IlrHandler : DelegatingHandler
        {
            private readonly string protection;
            public int MappingRequests { get; private set; }
            public int ProvisionRequests { get; private set; }
            public JObject Properties { get; private set; }
            public string AuxiliaryAuthorization { get; private set; }

            public IlrHandler(string protection)
            {
                this.protection = protection;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Assert.StartsWith(VaultId + "/", request.RequestUri.AbsolutePath);
                Assert.Equal("?api-version=2027-01-01", request.RequestUri.Query);
                if (request.Method == HttpMethod.Get && request.RequestUri.AbsolutePath.EndsWith("/backupResourceGuardProxies"))
                {
                    MappingRequests++;
                    Assert.False(request.Headers.Contains("x-ms-authorization-auxiliary"));
                    var operations = new JArray(new JObject
                    {
                        ["vaultCriticalOperation"] = "Microsoft.RecoveryServices/vaults/backupFabrics/protectionContainers/protectedItems/recoveryPoints/restore/action",
                        ["defaultResourceRequest"] = GuardId + "/triggerRestoreRequests/default"
                    });
                    if (protection == "ilr")
                    {
                        operations.Add(new JObject
                        {
                            ["vaultCriticalOperation"] = "Microsoft.RecoveryServices/vaults/backupFabrics/protectionContainers/protectedItems/recoveryPoints/provisionInstantItemRecovery/action",
                            ["defaultResourceRequest"] = IlrApproval
                        });
                    }
                    var mappings = new JArray();
                    if (protection != "none")
                    {
                        mappings.Add(new JObject
                        {
                            ["properties"] = new JObject
                            {
                                ["resourceGuardResourceId"] = GuardId,
                                ["resourceGuardOperationDetails"] = operations
                            }
                        });
                    }
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        RequestMessage = request,
                        Content = new StringContent(new JObject { ["value"] = mappings }.ToString(),
                            Encoding.UTF8, "application/json")
                    };
                }

                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.EndsWith("/recoveryPoints/test-rp/provisionInstantItemRecovery", request.RequestUri.AbsolutePath);
                ProvisionRequests++;
                Properties = Assert.IsType<JObject>(JObject.Parse(await request.Content.ReadAsStringAsync())["properties"]);
                if (request.Headers.TryGetValues("x-ms-authorization-auxiliary", out var headers))
                {
                    AuxiliaryAuthorization = Assert.Single(headers);
                }
                return new HttpResponseMessage(HttpStatusCode.Accepted) { RequestMessage = request };
            }
        }
    }
}
