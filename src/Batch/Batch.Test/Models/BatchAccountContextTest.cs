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

using Microsoft.Azure.Commands.Batch;
using Microsoft.Azure.Management.Batch;
using Microsoft.Azure.Management.Batch.Models;
using Microsoft.Azure.Commands.Batch.Test;
using Microsoft.Rest;
using Microsoft.Rest.Serialization;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Microsoft.Azure.Commands.BatchManager.Test
{
    public class BatchAccountContextTest : WindowsAzure.Commands.Test.Utilities.Common.RMTestBase
    {
        public BatchAccountContextTest(Xunit.Abstractions.ITestOutputHelper output)
        {
            ServiceManagement.Common.Models.XunitTracingInterceptor.AddToContext(new ServiceManagement.Common.Models.XunitTracingInterceptor(output));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void BatchAccountContextFromResourceTest()
        {
            string account = "account";
            string tenantUrlEnding = "batch-test.windows-int.net";
            string endpoint = string.Format("{0}.{1}", account, tenantUrlEnding);
            string subscription = "00000000-0000-0000-0000-000000000000";
            string resourceGroup = "resourceGroup";
            string id = string.Format("id/subscriptions/{0}/resourceGroups/{1}/providers/Microsoft.Batch/batchAccounts/abc", subscription, resourceGroup);
            PoolAllocationMode allocationMode = PoolAllocationMode.UserSubscription;
            KeyVaultReference keyVault = new KeyVaultReference(
                string.Format("/subscriptions{0}/resourceGroups/{1}/providers/Microsoft.KeyVault/vaults/foo", subscription, resourceGroup),
                "https://foo.vaults.azure.com");

            BatchAccount resource = new BatchAccount(
                dedicatedCoreQuota: BatchTestHelpers.DefaultQuotaCount,
                lowPriorityCoreQuota: BatchTestHelpers.DefaultQuotaCount,
                poolQuota: BatchTestHelpers.DefaultQuotaCount,
                activeJobAndJobScheduleQuota: BatchTestHelpers.DefaultQuotaCount,
                accountEndpoint: endpoint,
                id: id,
                type: "type",
                location: "location",
                provisioningState: ProvisioningState.Succeeded,
                poolAllocationMode: allocationMode,
                keyVaultReference: keyVault);

            BatchAccountContext context = BatchAccountContext.ConvertAccountResourceToNewAccountContext(resource, null);

            Assert.Equal(resource.Id, context.Id);
            Assert.Equal(resource.AccountEndpoint, context.AccountEndpoint);
            Assert.Equal(resource.Location, context.Location);
            Assert.Equal(resource.ProvisioningState.ToString(), context.State);
            Assert.Equal(account, context.AccountName);
            Assert.Equal(string.Format("https://{0}", endpoint), context.TaskTenantUrl);
            Assert.Equal(subscription, context.Subscription);
            Assert.Equal(resourceGroup, context.ResourceGroupName);
            Assert.Equal(allocationMode, context.PoolAllocationMode);
            Assert.Equal(keyVault.Id, context.KeyVaultReference.Id);
            Assert.Equal(keyVault.Url, context.KeyVaultReference.Url);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OmittedProvisioningStateIsShownAsInvalid()
        {
            BatchAccount resource = new BatchAccount(
                location: "location",
                id: "id/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account",
                accountEndpoint: "account.batch-test.windows-int.net");

            BatchAccountContext context = BatchAccountContext.ConvertAccountResourceToNewAccountContext(resource, null);

            Assert.Null(resource.ProvisioningState);
            Assert.Equal("Invalid", context.State);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OmittedQuotasAreShownAsZero()
        {
            BatchAccount resource = new BatchAccount(
                location: "location",
                id: "id/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account",
                accountEndpoint: "account.batch-test.windows-int.net",
                dedicatedCoreQuotaPerVMFamily: new List<VirtualMachineFamilyCoreQuota> { new VirtualMachineFamilyCoreQuota("standardDv2Family") });

            BatchAccountContext context = BatchAccountContext.ConvertAccountResourceToNewAccountContext(resource, null);

            Assert.Equal(0, context.DedicatedCoreQuotaPerVMFamily["standardDv2Family"]);
            Assert.Equal(0, context.PoolQuota);
            Assert.Equal(0, context.ActiveJobAndJobScheduleQuota);
            Assert.False(context.DedicatedCoreQuotaPerVMFamilyEnforced);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PrivateEndpointConnectionsKeepTheirShape()
        {
            // The account cmdlets show these management SDK objects directly in BatchAccountContext.PrivateEndpointConnections,
            // so their type and properties are part of the cmdlets' output. The first connection has systemData, which the
            // 2025-06-01 spec adds; the README directive keeps the 2024-07-01 shape, which has no SystemData.
            const string AccountId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account";
            const string EndpointsId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/resourceGroup/providers/Microsoft.Network/privateEndpoints/";
            string json = @"{
                'id': '" + AccountId + @"',
                'name': 'account',
                'type': 'Microsoft.Batch/batchAccounts',
                'location': 'westus2',
                'properties': {
                    'accountEndpoint': 'account.westus2.batch.azure.com',
                    'privateEndpointConnections': [
                        {
                            'id': '" + AccountId + @"/privateEndpointConnections/pe01',
                            'name': 'pe01',
                            'type': 'Microsoft.Batch/batchAccounts/privateEndpointConnections',
                            'etag': 'W/""0x8DE34242DFA9481""',
                            'properties': {
                                'provisioningState': 'Succeeded',
                                'privateEndpoint': { 'id': '" + EndpointsId + @"pe01' },
                                'groupIds': [ 'batchAccount' ],
                                'privateLinkServiceConnectionState': { 'status': 'Approved', 'description': 'Auto-approved', 'actionsRequired': 'None' }
                            },
                            'systemData': { 'createdBy': 'user@example.com', 'createdByType': 'User', 'createdAt': '2026-11-28T09:00:00Z' }
                        },
                        {
                            'id': '" + AccountId + @"/privateEndpointConnections/pe02',
                            'name': 'pe02',
                            'type': 'Microsoft.Batch/batchAccounts/privateEndpointConnections',
                            'etag': 'W/""0x8DE34242DFA9482""',
                            'properties': {
                                'provisioningState': 'Succeeded',
                                'privateEndpoint': { 'id': '" + EndpointsId + @"pe02' },
                                'groupIds': [ 'nodeManagement' ],
                                'privateLinkServiceConnectionState': { 'status': 'Pending', 'description': '', 'actionsRequired': 'None' }
                            },
                            'tags': { 'tag1': 'value1' }
                        }
                    ]
                }
            }";
            BatchManagementClient client = new BatchManagementClient(new TokenCredentials("not-a-token"));
            BatchAccount resource = SafeJsonConvert.DeserializeObject<BatchAccount>(json, client.DeserializationSettings);

            BatchAccountContext context = BatchAccountContext.ConvertAccountResourceToNewAccountContext(resource, null);

            // The type and its properties (full types, public get and set), in the order PowerShell lists them, as in the
            // 2024-07-01 SDK.
            Assert.Equal(typeof(AzureProxyResource), typeof(PrivateEndpointConnection).BaseType);
            Assert.Equal(typeof(object), typeof(AzureProxyResource).BaseType);
            Assert.Equal(
                new[]
                {
                    "PrivateEndpoint: Microsoft.Azure.Management.Batch.Models.PrivateEndpoint (get)",
                    "ProvisioningState: Microsoft.Azure.Management.Batch.Models.PrivateEndpointConnectionProvisioningState (get)",
                    "GroupIds: System.Collections.Generic.IList`1[System.String] (get)",
                    "PrivateLinkServiceConnectionState: Microsoft.Azure.Management.Batch.Models.PrivateLinkServiceConnectionState (get; set)",
                    "Id: System.String (get)",
                    "Name: System.String (get)",
                    "Type: System.String (get)",
                    "Etag: System.String (get)",
                    "Tags: System.Collections.Generic.IDictionary`2[System.String,System.String] (get; set)",
                },
                typeof(PrivateEndpointConnection).GetProperties().Select(p => p.Name + ": " + p.PropertyType + (p.GetSetMethod() != null ? " (get; set)" : " (get)")));
            Assert.Collection(context.PrivateEndpointConnections,
                c =>
                {
                    Assert.Equal(AccountId + "/privateEndpointConnections/pe01", c.Id);
                    Assert.Equal("pe01", c.Name);
                    Assert.Equal("Microsoft.Batch/batchAccounts/privateEndpointConnections", c.Type);
                    Assert.Equal("W/\"0x8DE34242DFA9481\"", c.Etag);
                    Assert.Null(c.Tags);
                    Assert.Equal(PrivateEndpointConnectionProvisioningState.Succeeded, c.ProvisioningState);
                    Assert.Equal(EndpointsId + "pe01", c.PrivateEndpoint.Id);
                    Assert.Equal(new[] { "batchAccount" }, c.GroupIds);
                    Assert.Equal(PrivateLinkServiceConnectionStatus.Approved, c.PrivateLinkServiceConnectionState.Status);
                    Assert.Equal("Auto-approved", c.PrivateLinkServiceConnectionState.Description);
                    Assert.Equal("None", c.PrivateLinkServiceConnectionState.ActionsRequired);
                },
                c =>
                {
                    Assert.Equal(AccountId + "/privateEndpointConnections/pe02", c.Id);
                    Assert.Equal("pe02", c.Name);
                    Assert.Equal("W/\"0x8DE34242DFA9482\"", c.Etag);
                    Assert.Equal(EndpointsId + "pe02", c.PrivateEndpoint.Id);
                    Assert.Equal(new[] { "nodeManagement" }, c.GroupIds);
                    Assert.Equal(PrivateLinkServiceConnectionStatus.Pending, c.PrivateLinkServiceConnectionState.Status);
                    Assert.Equal("value1", Assert.Single(c.Tags, t => t.Key == "tag1").Value);
                    c.Tags = new Dictionary<string, string> { { "tag2", "value2" } };
                    Assert.Equal("value2", c.Tags["tag2"]);
                });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void HasKeysPropertyIsCorrect()
        {
            BatchAccountContext context = new BatchAccountContext(null);
            Assert.False(context.HasKeys);

            context.PrimaryAccountKey = "key1";
            Assert.True(context.HasKeys);

            context.PrimaryAccountKey = null;
            context.SecondaryAccountKey = "key2";
            Assert.True(context.HasKeys);

            context.PrimaryAccountKey = "key1";
            context.SecondaryAccountKey = "key2";
            Assert.True(context.HasKeys);
        }
    }
}
