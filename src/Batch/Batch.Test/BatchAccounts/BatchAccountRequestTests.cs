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

using Microsoft.Azure.Management.Batch.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Accounts
{
    /// <summary>
    /// What the account and account key cmdlets send to Azure Resource Manager, and what they write from its answers.
    /// </summary>
    public class BatchAccountRequestTests : RMTestBase, IDisposable
    {
        private const string ResourceGroup = "resourceGroup";
        private const string SubscriptionPath = "/subscriptions/" + FakeResourceManager.SubscriptionId;
        private const string AccountPath = SubscriptionPath + "/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account01";
        private const string StorageId = SubscriptionPath + "/resourceGroups/resourceGroup/providers/Microsoft.Storage/storageAccounts/storage01";

        private readonly FakeResourceManager resourceManager;
        private readonly Mock<ICommandRuntime> commandRuntimeMock = new Mock<ICommandRuntime>();
        private readonly List<object> output;

        public BatchAccountRequestTests(ITestOutputHelper testOutput)
        {
            resourceManager = new FakeResourceManager(testOutput);
            output = FakeResourceManager.CaptureOutput(commandRuntimeMock);
            SetupConfirmation(commandRuntimeMock);
        }

        public void Dispose()
        {
            resourceManager.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchAccountSendsTheAccountAndWritesTheCreatedOne()
        {
            string operation = AcceptTheCreate();

            new NewBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Location = "westus2",
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "PUT", AccountPath,
                    body: "{ 'location': 'westus2', 'identity': { 'type': 'None' }, 'properties': { 'publicNetworkAccess': 'Enabled' } }"),
                r => FakeResourceManager.AssertSentTo(r, "GET", FakeResourceManager.Url + operation));
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchAccountSendsTagsAutoStorageIdentityAndPublicNetworkAccess()
        {
            string operation = AcceptTheCreate();

            new NewBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Location = "westus2",
                Tag = new Hashtable { { "tag1", "value1" } },
                AutoStorageAccountId = StorageId,
                IdentityType = ResourceIdentityType.SystemAssigned,
                PublicNetworkAccess = PublicNetworkAccessType.Disabled,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "PUT", AccountPath,
                    body: "{ 'location': 'westus2', 'tags': { 'tag1': 'value1' }, 'identity': { 'type': 'SystemAssigned' }, " +
                        "'properties': { 'autoStorage': { 'storageAccountId': '" + StorageId + "' }, 'publicNetworkAccess': 'Disabled' } }"),
                r => FakeResourceManager.AssertSentTo(r, "GET", FakeResourceManager.Url + operation));
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchAccountInUserSubscriptionModeSendsTheKeyVault()
        {
            const string keyVaultId = SubscriptionPath + "/resourceGroups/resourceGroup/providers/Microsoft.KeyVault/vaults/vault01";
            string operation = AcceptTheCreate();

            new NewBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Location = "westus2",
                PoolAllocationMode = PoolAllocationMode.UserSubscription,
                KeyVaultId = keyVaultId,
                KeyVaultUrl = "https://vault01.vault.azure.net/",
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "PUT", AccountPath,
                    body: "{ 'location': 'westus2', 'identity': { 'type': 'None' }, 'properties': { 'poolAllocationMode': 'UserSubscription', " +
                        "'keyVaultReference': { 'id': '" + keyVaultId + "', 'url': 'https://vault01.vault.azure.net/' }, 'publicNetworkAccess': 'Enabled' } }"),
                r => FakeResourceManager.AssertSentTo(r, "GET", FakeResourceManager.Url + operation));
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchAccountWithACustomerManagedKeySendsTheIdentityAndTheKey()
        {
            const string identityId = SubscriptionPath + "/resourceGroups/resourceGroup/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity01";
            const string keyId = "https://vault01.vault.azure.net/keys/key01/0123456789abcdef0123456789abcdef";
            string operation = AcceptTheCreate();

            new NewBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Location = "westus2",
                IdentityType = ResourceIdentityType.UserAssigned,
                IdentityId = new[] { identityId },
                EncryptionKeySource = KeySource.MicrosoftKeyVault,
                EncryptionKeyIdentifier = keyId,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "PUT", AccountPath,
                    body: "{ 'location': 'westus2', 'identity': { 'type': 'UserAssigned', 'userAssignedIdentities': { '" + identityId + "': { } } }, " +
                        "'properties': { 'encryption': { 'keySource': 'Microsoft.KeyVault', 'keyVaultProperties': { 'keyIdentifier': '" + keyId + "' } }, " +
                        "'publicNetworkAccess': 'Enabled' } }"),
                r => FakeResourceManager.AssertSentTo(r, "GET", FakeResourceManager.Url + operation));
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchAccountRefusesAnUppercaseNameBeforeSendingAnArmRequest()
        {
            ValidationException error = Assert.Throws<ValidationException>(() => new NewBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "Account01",
                ResourceGroupName = ResourceGroup,
                Location = "westus2",
            }.ExecuteCmdlet());

            Assert.Equal(ValidationRules.Pattern, error.Rule);
            Assert.Equal("accountName", error.Target);
            Assert.Empty(resourceManager.Requests);
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchAccountWithItsResourceGroupGetsTheAccount()
        {
            resourceManager.Handler.On("GET " + AccountPath, HttpStatusCode.OK, AccountJson());

            new GetBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "GET", AccountPath);
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchAccountWithoutItsResourceGroupLooksTheGroupUpFirst()
        {
            resourceManager.Handler
                .On("GET " + SubscriptionPath + "/resources", HttpStatusCode.OK, FakeResourceManager.Json("{ 'value': [ " +
                    "{ 'id': '" + SubscriptionPath + "/resourceGroups/otherGroup/providers/Microsoft.Batch/batchAccounts/account02', 'name': 'account02', 'type': 'Microsoft.Batch/batchAccounts', 'location': 'westus2' }, " +
                    "{ 'id': '" + AccountPath + "', 'name': 'account01', 'type': 'Microsoft.Batch/batchAccounts', 'location': 'westus2' } ] }"))
                .On("GET " + AccountPath, HttpStatusCode.OK, AccountJson());

            new GetBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", SubscriptionPath + "/resources", query: "$filter=resourceType eq 'Microsoft.Batch/batchAccounts'"),
                r => FakeResourceManager.AssertSent(r, "GET", AccountPath));
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchAccountListsTheSubscriptionPageByPage()
        {
            const string listPath = SubscriptionPath + "/providers/Microsoft.Batch/batchAccounts";
            const string nextPage = FakeResourceManager.Url + listPath + "?$skiptoken=page2";
            resourceManager.Handler.OnPages("GET " + listPath,
                FakeResourceManager.Json("{ 'value': [ " + AccountJson() + " ], 'nextLink': '" + nextPage + "' }"),
                FakeResourceManager.Json("{ 'value': [ " + AccountJson("account02", "otherGroup") + " ] }"));

            new GetBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", listPath),
                r => FakeResourceManager.AssertSentTo(r, "GET", nextPage));
            Assert.Collection(output,
                o => AssertAccount01(Assert.IsType<BatchAccountContext>(o)),
                o =>
                {
                    BatchAccountContext account = Assert.IsType<BatchAccountContext>(o);
                    Assert.Equal("account02", account.AccountName);
                    Assert.Equal("otherGroup", account.ResourceGroupName);
                });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchAccountListsTheResourceGroupAndKeepsTheAccountsWithTheTag()
        {
            const string listPath = SubscriptionPath + "/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts";
            resourceManager.Handler.On("GET " + listPath, HttpStatusCode.OK,
                FakeResourceManager.Json("{ 'value': [ " + AccountJson() + ", " + AccountJson("account03", tag1: "other") + " ] }"));

            new GetBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                ResourceGroupName = ResourceGroup,
                Tag = new Hashtable { { "tag1", "value1" } },
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "GET", listPath);
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchAccountSendsOnlyTheTags()
        {
            resourceManager.Handler.On("PATCH " + AccountPath, HttpStatusCode.OK, AccountJson());

            new SetBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Tag = new Hashtable { { "tag2", "value2" } },
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "PATCH", AccountPath, body: "{ 'tags': { 'tag2': 'value2' } }");
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchAccountSendsTheTagsAndTheAutoStorageAccount()
        {
            resourceManager.Handler.On("PATCH " + AccountPath, HttpStatusCode.OK, AccountJson());

            new SetBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Tag = new Hashtable { { "tag2", "value2" } },
                AutoStorageAccountId = StorageId,
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "PATCH", AccountPath,
                body: "{ 'tags': { 'tag2': 'value2' }, 'properties': { 'autoStorage': { 'storageAccountId': '" + StorageId + "' } } }");
            AssertAccount01(Assert.IsType<BatchAccountContext>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchAccountSendsTheDeleteAndWaitsForIt()
        {
            const string operation = SubscriptionPath + "/providers/Microsoft.Batch/locations/westus2/accountOperationResults/account01-operation1";
            resourceManager.Handler
                .On("DELETE " + AccountPath, HttpStatusCode.Accepted, headers: FakeResourceManager.Location(operation))
                .On("GET " + operation, HttpStatusCode.OK);

            new RemoveBatchAccountCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                Force = true,
            }.ExecuteCmdlet();

            // The delete, then reads of the operation until it's done. The recording of TestBatchAccountEndToEnd has two
            // reads; how many depends on the shared runtime library, not on Batch code.
            Assert.True(resourceManager.Requests.Count >= 2, "Expected the delete and at least one read of the operation");
            FakeResourceManager.AssertSent(resourceManager.Requests[0], "DELETE", AccountPath);
            Assert.All(resourceManager.Requests.Skip(1), r => FakeResourceManager.AssertSentTo(r, "GET", FakeResourceManager.Url + operation));
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchAccountKeyGetsTheAccountThenItsKeys()
        {
            resourceManager.Handler
                .On("GET " + AccountPath, HttpStatusCode.OK, AccountJson())
                .On("POST " + AccountPath + "/listKeys", HttpStatusCode.OK, Keys);

            new GetBatchAccountKeyCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", AccountPath),
                r => FakeResourceManager.AssertSent(r, "POST", AccountPath + "/listKeys"));
            BatchAccountContext account = Assert.IsType<BatchAccountContext>(Assert.Single(output));
            AssertAccount01(account);
            Assert.Equal("primary-key-not-a-real-key", account.PrimaryAccountKey);
            Assert.Equal("secondary-key-not-a-real-key", account.SecondaryAccountKey);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Primary")]
        [InlineData("Secondary")]
        public void NewBatchAccountKeyRegeneratesTheKeyThenGetsTheAccount(string keyType)
        {
            resourceManager.Handler
                .On("POST " + AccountPath + "/regenerateKeys", HttpStatusCode.OK, Keys)
                .On("GET " + AccountPath, HttpStatusCode.OK, AccountJson());

            new RegenBatchAccountKeyCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                KeyType = keyType,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "POST", AccountPath + "/regenerateKeys", body: "{ 'keyName': '" + keyType + "' }"),
                r => FakeResourceManager.AssertSent(r, "GET", AccountPath));
            BatchAccountContext account = Assert.IsType<BatchAccountContext>(Assert.Single(output));
            AssertAccount01(account);
            Assert.Equal("primary-key-not-a-real-key", account.PrimaryAccountKey);
            Assert.Equal("secondary-key-not-a-real-key", account.SecondaryAccountKey);
        }

        private static readonly string Keys = FakeResourceManager.Json(
            "{ 'accountName': 'account01', 'primary': 'primary-key-not-a-real-key', 'secondary': 'secondary-key-not-a-real-key' }");

        /// <summary>
        /// Answers the create as the service does: accepted, with an operation to poll, which returns the account.
        /// </summary>
        private string AcceptTheCreate()
        {
            string operation = AccountPath + "/operationResults/operation1";
            resourceManager.Handler
                .On("PUT " + AccountPath, HttpStatusCode.Accepted, headers: FakeResourceManager.Location(operation))
                .On("GET " + operation, HttpStatusCode.OK, AccountJson());
            return operation;
        }

        /// <summary>
        /// An account as the service returns it, trimmed to what the cmdlets read.
        /// </summary>
        private static string AccountJson(string name = "account01", string resourceGroup = ResourceGroup, string tag1 = "value1")
        {
            return FakeResourceManager.Json(@"{
                'id': '" + SubscriptionPath + "/resourceGroups/" + resourceGroup + "/providers/Microsoft.Batch/batchAccounts/" + name + @"',
                'name': '" + name + @"',
                'type': 'Microsoft.Batch/batchAccounts',
                'location': 'westus2',
                'tags': { 'tag1': '" + tag1 + @"' },
                'identity': { 'type': 'None' },
                'properties': {
                    'accountEndpoint': '" + name + @".westus2.batch.azure.com',
                    'provisioningState': 'Succeeded',
                    'dedicatedCoreQuota': 24,
                    'dedicatedCoreQuotaPerVMFamily': [ { 'name': 'standardDv2Family', 'coreQuota': 8 } ],
                    'dedicatedCoreQuotaPerVMFamilyEnforced': true,
                    'lowPriorityCoreQuota': 12,
                    'poolQuota': 100,
                    'activeJobAndJobScheduleQuota': 300,
                    'poolAllocationMode': 'BatchService',
                    'publicNetworkAccess': 'Enabled',
                    'autoStorage': { 'storageAccountId': '" + StorageId + @"', 'lastKeySync': '2026-11-01T08:00:00Z' },
                    'encryption': { 'keySource': 'Microsoft.Batch' },
                    'allowedAuthenticationModes': [ 'SharedKey', 'AAD' ],
                    'privateEndpointConnections': []
                }
            }");
        }

        private static void AssertAccount01(BatchAccountContext account)
        {
            Assert.Equal(AccountPath, account.Id);
            Assert.Equal("account01", account.AccountName);
            Assert.Equal(ResourceGroup, account.ResourceGroupName);
            Assert.Equal(FakeResourceManager.SubscriptionId, account.Subscription);
            Assert.Equal("westus2", account.Location);
            Assert.Equal("Succeeded", account.State);
            Assert.Equal("account01.westus2.batch.azure.com", account.AccountEndpoint);
            Assert.Equal("https://account01.westus2.batch.azure.com", account.TaskTenantUrl);
            Assert.Equal("value1", account.Tags["tag1"]);
            Assert.Equal(24, account.DedicatedCoreQuota);
            Assert.Equal(12, account.LowPriorityCoreQuota);
            Assert.Equal(8, account.DedicatedCoreQuotaPerVMFamily["standardDv2Family"]);
            Assert.True(account.DedicatedCoreQuotaPerVMFamilyEnforced);
            Assert.Equal(100, account.PoolQuota);
            Assert.Equal(300, account.ActiveJobAndJobScheduleQuota);
            Assert.Equal(PoolAllocationMode.BatchService, account.PoolAllocationMode);
            Assert.Equal(PublicNetworkAccessType.Enabled, account.PublicNetworkAccess);
            Assert.Equal(StorageId, account.AutoStorageProperties.StorageAccountId);
            Assert.Equal(new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc), account.AutoStorageProperties.LastKeySync);
            Assert.Equal(ResourceIdentityType.None, account.Identity.Type);
            Assert.Equal(KeySource.MicrosoftBatch, account.Encryption.KeySource);
        }
    }
}
