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

using Microsoft.Rest.Azure;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Pools
{
    /// <summary>
    /// What Update-AzRmBatchPool sends to Azure Resource Manager, and what the customer sees.
    /// </summary>
    public class UpdateRmBatchPoolCommandTests : RMTestBase, IDisposable
    {
        // The subscription of the BatchAccountContext. The current one is FakeResourceManager.SubscriptionId.
        private const string PoolPath = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account/pools/pool1";

        private const string ETag = "W/\"0x8DE45C2F1A3B4D5\"";

        private const string Id1 = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/id1";

        private const string Id1InOtherLetters = "/subscriptions/00000000-0000-0000-0000-000000000000/resourcegroups/RG1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/ID1";

        private const string Id2 = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/id2";

        private readonly FakeResourceManager resourceManager;
        private readonly Mock<ICommandRuntime> commandRuntimeMock = new Mock<ICommandRuntime>();
        private readonly List<object> output;

        public UpdateRmBatchPoolCommandTests(ITestOutputHelper testOutput)
        {
            resourceManager = new FakeResourceManager(testOutput);
            output = FakeResourceManager.CaptureOutput(commandRuntimeMock);
            SetupConfirmation(commandRuntimeMock);
        }

        public void Dispose()
        {
            resourceManager.Dispose();
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(new string[0], new[] { Id1 }, "'" + Id1 + "': {}")]
        [InlineData(new[] { Id1 }, new[] { Id1, Id2 }, "'" + Id1 + "': {}, '" + Id2 + "': {}")]
        [InlineData(new[] { Id1, Id2 }, new[] { Id2 }, "'" + Id1 + "': null, '" + Id2 + "': {}")]
        [InlineData(new[] { Id1 }, new[] { Id2 }, "'" + Id1 + "': null, '" + Id2 + "': {}")]
        [InlineData(new[] { Id1InOtherLetters }, new[] { Id1 }, "'" + Id1InOtherLetters + "': {}")]
        [InlineData(new string[0], new[] { Id1, Id1InOtherLetters }, "'" + Id1 + "': {}")]
        public void SendsTheListAndTheOtherIdentitiesAsNull(string[] current, string[] list, string sent)
        {
            AnswerWithThePool(current);

            Run(list);

            AssertReadAndUpdate("{ 'identity': { 'type': 'UserAssigned', 'userAssignedIdentities': { " + sent + " } } }");
            Assert.Empty(output);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(Id1, Id2)]
        [InlineData]
        public void AnEmptyListRemovesAllIdentities(params string[] current)
        {
            AnswerWithThePool(current);

            Run();

            AssertReadAndUpdate("{ 'identity': { 'type': 'None' } }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(Id1, "")]
        public void RefusesAMissingListOrId(params string[] list)
        {
            // What PowerShell passes for a list that was left out, and for variables that are empty by mistake. None of them
            // may remove identities.
            PSArgumentNullException error = Assert.Throws<PSArgumentNullException>(() => Run(list));

            Assert.Contains("or an empty array, @(), to remove them all", error.Message);

            Assert.Empty(resourceManager.Requests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Steady", 0, 0, 0, 0, false)]
        [InlineData("Steady", 1, 0, 1, 0, true)]
        [InlineData("Steady", 0, 1, 0, 1, true)]
        [InlineData("Resizing", 0, 0, 0, 0, false)] // a new pool with 0 nodes
        [InlineData("Resizing", 0, 0, 1, 0, true)] // the first nodes are on their way
        [InlineData("Resizing", 0, 0, 0, 1, true)]
        [InlineData("Stopping", 0, 0, 1, 0, true)] // nodes can still come while the resize stops
        [InlineData("Steady", 0, 0, 1, 0, false)] // the last resize failed
        public void WarnsThatNodesKeepTheirIdentities(string state, int dedicated, int lowPriority, int targetDedicated, int targetLowPriority, bool warns)
        {
            AnswerWithThePool(new string[0], "'allocationState': '" + state + "', 'currentDedicatedNodes': " + dedicated + ", 'currentLowPriorityNodes': " + lowPriority +
                ", 'resizeOperationStatus': { 'targetDedicatedNodes': " + targetDedicated + ", 'targetLowPriorityNodes': " + targetLowPriority + " }");

            Run(Id1);

            Assert.Equal(new[] { "GET", "PATCH" }, resourceManager.Requests.Select(r => r.Method));
            commandRuntimeMock.Verify(r => r.WriteWarning(It.Is<string>(text => text.StartsWith("Pool 'pool1' has nodes"))), warns ? Times.Once() : Times.Never());
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("GET", HttpStatusCode.NotFound, 1)]
        [InlineData("PATCH", HttpStatusCode.PreconditionFailed, 2)] // the pool was changed after it was read
        public void AnErrorReachesTheCustomerAndNothingIsTriedAgain(string method, HttpStatusCode status, int requests)
        {
            resourceManager.Handler.On(method + " " + PoolPath, status, FakeResourceManager.Json("{ 'error': { 'code': 'code1', 'message': 'message1' } }"));
            AnswerWithThePool(new[] { Id1 });

            CloudException error = Assert.Throws<CloudException>(() => Run(Id2));

            Assert.Equal("message1", error.Message);
            Assert.Equal(status, error.Response.StatusCode);
            Assert.Equal(requests, resourceManager.Requests.Count);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void WhatIfSendsNothing()
        {
            commandRuntimeMock.Setup(r => r.ShouldProcess("pool1")).Returns(false);

            Run(Id1);

            Assert.Empty(resourceManager.Requests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(true, false, false, true)]
        [InlineData(false, false, false, false)] // without -PassThru
        [InlineData(true, true, false, false)] // with -WhatIf
        [InlineData(true, false, true, false)] // the update fails
        public void PassThruReturnsOneTrueOnlyIfTheUpdateSucceeds(bool passThru, bool whatIf, bool fails, bool returnsTrue)
        {
            commandRuntimeMock.Setup(r => r.ShouldProcess("pool1")).Returns(!whatIf);
            if (fails)
            {
                resourceManager.Handler.On("PATCH " + PoolPath, HttpStatusCode.PreconditionFailed);
            }

            AnswerWithThePool(new string[0]);

            Exception error = Record.Exception(() => Run(passThru, Id1));

            Assert.Equal(fails ? typeof(CloudException) : null, error?.GetType());
            Assert.Equal(returnsTrue ? new object[] { true } : new object[0], output);
        }

        private void Run(params string[] identities)
        {
            Run(false, identities);
        }

        private void Run(bool passThru, params string[] identities)
        {
            new UpdateRmBatchPoolCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                BatchContext = BatchTestHelpers.CreateBatchContextWithKeys(),
                Id = "pool1",
                UserAssignedIdentity = identities,
                PassThru = passThru,
            }.ExecuteCmdlet();
        }

        /// <summary>
        /// Answers both requests with a pool that has these identities. It also has a tag and a VM size, which the cmdlet must not send back.
        /// </summary>
        private void AnswerWithThePool(string[] identities, string properties = "'allocationState': 'Steady', 'currentDedicatedNodes': 0, 'currentLowPriorityNodes': 0")
        {
            string identity = identities.Length == 0
                ? "{ 'type': 'None' }"
                : "{ 'type': 'UserAssigned', 'userAssignedIdentities': { " + string.Join(", ", identities.Select(id => "'" + id + "': { 'principalId': 'p', 'clientId': 'c' }")) + " } }";
            string pool = FakeResourceManager.Json("{ 'name': 'pool1', 'etag': '" + ETag + "', 'tags': { 'tag1': 'value1' }, 'identity': " + identity + ", 'properties': { 'vmSize': 'STANDARD_D2S_V3', " + properties + " } }");
            resourceManager.Handler
                .On("GET " + PoolPath, HttpStatusCode.OK, pool)
                .On("PATCH " + PoolPath, HttpStatusCode.OK, pool);
        }

        private void AssertReadAndUpdate(string body)
        {
            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", PoolPath),
                r =>
                {
                    FakeResourceManager.AssertSent(r, "PATCH", PoolPath, body);
                    Assert.Equal(ETag, r.Headers["If-Match"]);
                });
        }
    }
}
