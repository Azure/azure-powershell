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

using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public class JobScheduleTests : BatchTestRunner
    {
        public JobScheduleTests(Xunit.Abstractions.ITestOutputHelper output) : base(output)
        {

        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestJobScheduleCRUD()
        {
            BatchAccountContext context = null;
            // This test's own pools, with no nodes: the script runs no tasks.
            string poolId1 = "jobschedulecrudpool1";
            string poolId2 = "jobschedulecrudpool2";
            // The tear-down deletes only the pools this test created.
            List<string> createdPools = new List<string>();

            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    BatchClient client = new BatchClient(BatchManagementClient, ResourceManagementClient);
                    FailIfPoolsExist(client, context, poolId1, poolId2);

                    CreateNewPool(client, context, poolId1, createdPools);
                    ScenarioTestHelpers.WaitForSteadyPoolAllocation(this, context, poolId1);

                    CreateNewPool(client, context, poolId2, createdPools);
                    ScenarioTestHelpers.WaitForSteadyPoolAllocation(this, context, poolId2);
                },
                () =>
                {
                    foreach (string poolId in createdPools)
                    {
                        ScenarioTestHelpers.DeletePool(this, context, poolId);
                    }
                },
                $"Test-JobScheduleCRUD '{poolId1}' '{poolId2}'"
            );
        }

        /// <summary>
        /// Stops TestJobScheduleCRUD before it creates anything if a pool already has one of its IDs, so the test never
        /// uses or deletes a pool it didn't create. The check doesn't keep the IDs for the test: see CreateNewPool.
        /// </summary>
        private static void FailIfPoolsExist(BatchClient client, BatchAccountContext context, params string[] poolIds)
        {
            ListPoolOptions options = new ListPoolOptions(context)
            {
                Filter = string.Join(" or ", poolIds.Select(id => $"id eq '{id}'"))
            };
            List<PSCloudPool> found = client.ListPools(options).ToList();
            foreach (string poolId in poolIds)
            {
                if (found.Any(pool => string.Equals(pool.Id, poolId, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException(
                        $"A pool with the ID '{poolId}' is already there, so the test stops before creating anything. Delete that pool, or wait until it is deleted, and run the test again.");
                }
            }
        }

        /// <summary>
        /// Creates one of TestJobScheduleCRUD's pools, with no nodes, after FailIfPoolsExist found its ID free. It's the
        /// pool ScenarioTestHelpers.CreateTestPoolVirtualMachine makes, but a conflict (HTTP status 409, for example
        /// PoolExists) fails the test instead of using what has the ID. The test never deletes a pool whose create got
        /// a conflict, and always cleans up the pools it created: if the first pool was created and the second gets
        /// PoolExists, the first is still deleted after recording, by BatchTestRunner.Dispose. A create that fails
        /// without an answer of the service, with a server error or with another unexpected answer may still have made
        /// the pool, so it's deleted after recording if it's there; after another answer from 400 to 499 there's no
        /// pool. The client sends a create again after a server error, so if the first try made the pool, the second
        /// gets PoolExists and the test leaves its own pool behind until someone deletes it; a pool with no nodes costs
        /// nothing.
        /// </summary>
        private void CreateNewPool(BatchClient client, BatchAccountContext context, string poolId, List<string> createdPools)
        {
            PSVirtualMachineConfiguration vmConfiguration = new PSVirtualMachineConfiguration(
                new PSImageReference(offer: "ubuntu-24_04-lts", publisher: "canonical", sku: "server"), "batch.node.ubuntu 24.04");
            vmConfiguration.NodePlacementConfiguration = new PSNodePlacementConfiguration(NodePlacementPolicyType.Zonal);
            NewPoolParameters parameters = new NewPoolParameters(context, poolId)
            {
                VirtualMachineSize = "STANDARD_D2DS_V5",
                VirtualMachineConfiguration = vmConfiguration,
                TargetDedicatedComputeNodes = 0,
                TargetLowPriorityComputeNodes = 0,
                TaskSlotsPerNode = 1,
                InterComputeNodeCommunicationEnabled = true
            };

            try
            {
                client.CreatePool(parameters);
            }
            catch (BatchException e) when (e.RequestInformation?.HttpStatusCode == HttpStatusCode.Conflict)
            {
                throw new InvalidOperationException(
                    $"Creating the pool '{poolId}' got a conflict, so a pool with that ID isn't this test's. The test stops without deleting it.");
            }
            catch (BatchException e) when (IsClientError(e.RequestInformation?.HttpStatusCode))
            {
                // The service turned the create down: there's no pool.
                throw;
            }
            catch
            {
                // A timeout, a lost answer, a server error or an unexpected answer leaves open whether the service made
                // the pool. Its ID was free, so it's deleted after recording if it's there.
                DeletePoolAfterRecording(poolId);
                throw;
            }

            createdPools.Add(poolId);
            // Deleted after recording even if the test fails later, for example when the other pool's create gets a
            // conflict.
            DeletePoolAfterRecording(poolId);
        }

        // An HTTP status from 400 to 499: the service's answer that it didn't do what was asked
        private static bool IsClientError(HttpStatusCode? status)
        {
            return status.HasValue && (int)status.Value >= 400 && (int)status.Value < 500;
        }


        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestDisableEnableTerminateJobSchedule()
        {
            string jobScheduleId = "testDisableEnableTerminateJobSchedule";

            BatchAccountContext context = null;
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateTestJobSchedule(this, context, jobScheduleId, null);
                },
                () =>
                {
                    ScenarioTestHelpers.DeleteJobSchedule(this, context, jobScheduleId);
                },
                $"Test-DisableEnableTerminateJobSchedule '{jobScheduleId}'"
            );
        }
    }
}
