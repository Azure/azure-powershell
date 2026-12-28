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

using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.WindowsAzure.Commands.Common;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Globalization;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.ComputeNodeUsers
{
    /// <summary>
    /// What the compute node user cmdlets send to the Batch service. None of them has a parameter for the SSH public key,
    /// so they never send one.
    /// </summary>
    public class ComputeNodeUserRequestTests : RMTestBase, IDisposable
    {
        private const string Password = "not-a-real-password";

        private readonly FakeBatchService service;

        public ComputeNodeUserRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchComputeNodeUserSendsTheNamePasswordExpiryTimeAndAdminFlag()
        {
            service.Handler.On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);

            service.Run(new NewBatchComputeNodeUserCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "user1",
                Password = Password.ConvertToSecureString(),
                ExpiryTime = new DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc),
                IsAdmin = true,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/users",
                body: "{ 'name': 'user1', 'isAdmin': true, 'expiryTime': '2026-12-31T08:00:00Z', 'password': '" + Password + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchComputeNodeUserWithoutAnExpiryTimeLeavesItOut()
        {
            // The service then sets it to 1 day from the current time.
            service.Handler.On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);

            service.Run(new NewBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1", Password = Password.ConvertToSecureString() });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/users",
                body: "{ 'name': 'user1', 'isAdmin': false, 'password': '" + Password + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchComputeNodeUserOnANodeReadFromTheServiceSendsTheExpiryTimeInUtc()
        {
            // As in Get-AzBatchComputeNode pool1 node1 | New-AzBatchComputeNodeUser -Name user1 -Password $password -ExpiryTime (Get-Date).AddDays(30)
            service.Handler
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK,
                    FakeBatchService.Json("{ 'id': 'node1', 'url': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1', 'state': 'idle' }"))
                .On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1" })));
            // The conversion is only checked where the local time zone isn't UTC, as on our dev machines (CI may run in UTC).
            DateTime expiryTime = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Local);

            service.Run(new NewBatchComputeNodeUserCommand { ComputeNode = node, Name = "user1", Password = Password.ConvertToSecureString(), ExpiryTime = expiryTime });

            string sentExpiryTime = expiryTime.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/users",
                    body: "{ 'name': 'user1', 'isAdmin': false, 'expiryTime': '" + sentExpiryTime + "', 'password': '" + Password + "' }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchComputeNodeUserSendsThePasswordAndExpiryTime()
        {
            // The update replaces the password, the expiry time and the SSH public key; without a key the service removes
            // the user's key.
            service.Handler.On("PUT /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);

            service.Run(new SetBatchComputeNodeUserCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "user1",
                Password = Password.ConvertToSecureString(),
                ExpiryTime = new DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc),
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "PUT", "/pools/pool1/nodes/node1/users/user1",
                body: "{ 'password': '" + Password + "', 'expiryTime': '2026-12-31T08:00:00Z' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchComputeNodeUserWithoutAnExpiryTimeLeavesItOut()
        {
            service.Handler.On("PUT /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);

            service.Run(new SetBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1", Password = Password.ConvertToSecureString() });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "PUT", "/pools/pool1/nodes/node1/users/user1",
                body: "{ 'password': '" + Password + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchComputeNodeUserSendsTheDelete()
        {
            service.Handler.On("DELETE /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);

            service.Run(new RemoveBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "DELETE", "/pools/pool1/nodes/node1/users/user1");
        }
    }
}
