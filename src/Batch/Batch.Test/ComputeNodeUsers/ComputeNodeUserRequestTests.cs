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
using Newtonsoft.Json;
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

        // The two SDKs escape different characters in JSON.
        private const string OddCharacters = "not-a-real-'\"\\/+&<\u00FC\u20AC>\t-password";

        private readonly FakeBatchService service;

        public ComputeNodeUserRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, "2026-12-31T08:00:00Z")]
        [InlineData(true, "2026-12-31T08:00:00.0000000Z")]
        public void NewBatchComputeNodeUserSendsTheNamePasswordExpiryTimeAndAdminFlag(bool onTrack2, string sentExpiryTime)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);

            Assert.Empty(service.Run(new NewBatchComputeNodeUserCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "user1",
                Password = Password.ConvertToSecureString(),
                ExpiryTime = new DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc),
                IsAdmin = true,
            }));

            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/users",
                body: "{ 'name': 'user1', 'isAdmin': true, 'expiryTime': '" + sentExpiryTime + "', 'password': '" + Password + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchComputeNodeUserWithoutAnExpiryTimeLeavesItOut(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // The service then sets it to 1 day from the current time.
            service.Handler.On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);

            Assert.Empty(service.Run(new NewBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1", Password = Password.ConvertToSecureString() }));

            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/users",
                body: "{ 'name': 'user1', 'isAdmin': false, 'password': '" + Password + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(DateTimeKind.Unspecified, false)]
        [InlineData(DateTimeKind.Unspecified, true)]
        [InlineData(DateTimeKind.Local, false)]
        [InlineData(DateTimeKind.Local, true)]
        public void NewBatchComputeNodeUserSendsTheExpiryTimeInUtc(DateTimeKind kind, bool onTrack2)
        {
            // [DateTime]'2026-12-31' has no time zone, and counts as UTC. A time from Get-Date is a local one. The difference only
            // shows where the local time zone isn't UTC, as on our dev machines (CI may run in UTC).
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);
            DateTime expiryTime = new DateTime(2026, 12, 31, 0, 0, 0, kind);

            Assert.Empty(service.Run(new NewBatchComputeNodeUserCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "user1",
                Password = Password.ConvertToSecureString(),
                ExpiryTime = expiryTime,
            }));

            DateTime utc = kind == DateTimeKind.Local ? expiryTime.ToUniversalTime() : expiryTime;
            string sentExpiryTime = utc.ToString(onTrack2 ? "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'" : "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/users",
                body: "{ 'name': 'user1', 'isAdmin': false, 'expiryTime': '" + sentExpiryTime + "', 'password': '" + Password + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchComputeNodeUserSendsEveryCharacterOfThePassword(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);

            Assert.Empty(service.Run(new NewBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1", Password = OddCharacters.ConvertToSecureString() }));

            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/users",
                body: "{ 'name': 'user1', 'isAdmin': false, 'password': " + JsonConvert.ToString(OddCharacters) + " }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, FakeBatchService.Track1ApiVersion)]
        [InlineData(true, FakeBatchService.Track2ApiVersion)]
        public void NewBatchComputeNodeUserOnANodeReadFromTheServiceSendsTheExpiryTimeInUtc(bool onTrack2, string apiVersion)
        {
            // As in Get-AzBatchComputeNode pool1 node1 | New-AzBatchComputeNodeUser -Name user1 -Password $password -ExpiryTime (Get-Date).AddDays(30)
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK,
                    FakeBatchService.Json("{ 'id': 'node1', 'url': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1', 'state': 'idle' }"))
                .On("POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created);
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1" })));
            // The conversion is only checked where the local time zone isn't UTC, as on our dev machines (CI may run in UTC).
            DateTime expiryTime = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Local);

            Assert.Empty(service.Run(new NewBatchComputeNodeUserCommand { ComputeNode = node, Name = "user1", Password = Password.ConvertToSecureString(), ExpiryTime = expiryTime }));

            string sentExpiryTime = expiryTime.ToUniversalTime().ToString(onTrack2 ? "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'" : "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1", apiVersion: apiVersion),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/users",
                    body: "{ 'name': 'user1', 'isAdmin': false, 'expiryTime': '" + sentExpiryTime + "', 'password': '" + Password + "' }", apiVersion: apiVersion));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, "2026-12-31T08:00:00Z")]
        [InlineData(true, "2026-12-31T08:00:00.0000000Z")]
        public void SetBatchComputeNodeUserSendsThePasswordAndExpiryTime(bool onTrack2, string sentExpiryTime)
        {
            service.Context.OnTrack2 = onTrack2;
            // The update replaces the password, the expiry time and the SSH public key; without a key the service removes
            // the user's key.
            service.Handler.On("PUT /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);

            Assert.Empty(service.Run(new SetBatchComputeNodeUserCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "user1",
                Password = Password.ConvertToSecureString(),
                ExpiryTime = new DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc),
            }));

            service.AssertOnlyRequest("PUT", "/pools/pool1/nodes/node1/users/user1",
                body: "{ 'password': '" + Password + "', 'expiryTime': '" + sentExpiryTime + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchComputeNodeUserWithoutAnExpiryTimeLeavesItOut(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("PUT /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);

            Assert.Empty(service.Run(new SetBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1", Password = Password.ConvertToSecureString() }));

            service.AssertOnlyRequest("PUT", "/pools/pool1/nodes/node1/users/user1", body: "{ 'password': '" + Password + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(DateTimeKind.Unspecified, false)]
        [InlineData(DateTimeKind.Unspecified, true)]
        [InlineData(DateTimeKind.Local, false)]
        [InlineData(DateTimeKind.Local, true)]
        public void SetBatchComputeNodeUserSendsEveryCharacterOfThePasswordAndTheExpiryTimeInUtc(DateTimeKind kind, bool onTrack2)
        {
            // As for a new user, a time without a time zone counts as UTC. Both SDKs send a time with 7 decimals as the same text.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("PUT /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);
            DateTime expiryTime = new DateTime(2026, 12, 31, 0, 0, 0, kind).AddTicks(1234567);

            Assert.Empty(service.Run(new SetBatchComputeNodeUserCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "user1",
                Password = OddCharacters.ConvertToSecureString(),
                ExpiryTime = expiryTime,
            }));

            DateTime utc = kind == DateTimeKind.Local ? expiryTime.ToUniversalTime() : DateTime.SpecifyKind(expiryTime, DateTimeKind.Utc);
            service.AssertOnlyRequest("PUT", "/pools/pool1/nodes/node1/users/user1",
                body: "{ 'password': " + JsonConvert.ToString(OddCharacters) + ", 'expiryTime': '" + utc.ToString("o") + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchComputeNodeUserWithoutAPasswordLeavesItOut(bool onTrack2)
        {
            // Only .NET code can do that: in PowerShell, -Password is mandatory.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("PUT /pools/pool1/nodes/node1/users/user1", HttpStatusCode.OK);

            Assert.Empty(service.Run(new SetBatchComputeNodeUserCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "user1" }));

            service.AssertOnlyRequest("PUT", "/pools/pool1/nodes/node1/users/user1", body: "{}");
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
