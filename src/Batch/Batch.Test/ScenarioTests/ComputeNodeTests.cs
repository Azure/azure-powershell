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

using Microsoft.Azure.Batch;
using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using Xunit;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public class ComputeNodeTests : BatchTestRunner
    {
        private const string poolId = ScenarioTestHelpers.SharedPool;
        private const string iaasPoolId = ScenarioTestHelpers.SharedIaasPool;

        public ComputeNodeTests(Xunit.Abstractions.ITestOutputHelper output) : base(output)
        {

        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestRemoveComputeNodes()
        {
            BatchAccountContext context = null;
            string removeNodePoolId = "removenodepool";
            UpgradePolicy upgradePolicy = new UpgradePolicy(Azure.Batch.Common.UpgradeMode.Automatic);
            upgradePolicy.AutomaticOSUpgradePolicy = new AutomaticOSUpgradePolicy();
            upgradePolicy.AutomaticOSUpgradePolicy.DisableAutomaticRollback = true;
            upgradePolicy.AutomaticOSUpgradePolicy.EnableAutomaticOSUpgrade = true;
            upgradePolicy.AutomaticOSUpgradePolicy.UseRollingUpgradePolicy = true;
            upgradePolicy.AutomaticOSUpgradePolicy.OsRollingUpgradeDeferral = true;

            upgradePolicy.RollingUpgradePolicy = new RollingUpgradePolicy();
            upgradePolicy.RollingUpgradePolicy.EnableCrossZoneUpgrade = true;
            upgradePolicy.RollingUpgradePolicy.MaxBatchInstancePercent = 20;
            upgradePolicy.RollingUpgradePolicy.MaxUnhealthyUpgradedInstancePercent = 20;
            upgradePolicy.RollingUpgradePolicy.MaxUnhealthyInstancePercent = 20;
            upgradePolicy.RollingUpgradePolicy.PauseTimeBetweenBatches = TimeSpan.FromSeconds(5);
            upgradePolicy.RollingUpgradePolicy.PrioritizeUnhealthyInstances = false;
            upgradePolicy.RollingUpgradePolicy.RollbackFailedInstancesOnPolicyBreach = false;

            // Automatic OS upgrade works only with images on the scale set list, which has no x64 Ubuntu 24.04 image yet
            // (https://learn.microsoft.com/azure/virtual-machine-scale-sets/virtual-machine-scale-sets-automatic-upgrade#supported-os-images).
            // So this pool keeps Ubuntu 22.04, which Batch supports until June 30, 2027.
            PSImageReference ubuntu2204 = new PSImageReference(offer: "0001-com-ubuntu-server-jammy", publisher: "canonical", sku: "22_04-lts-gen2");

            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateTestPoolVirtualMachine(this, context, removeNodePoolId, targetDedicated: 2, targetLowPriority: 0, upgradePolicy: upgradePolicy,
                        imageReference: ubuntu2204, nodeAgentSkuId: "batch.node.ubuntu 22.04");
                    ScenarioTestHelpers.WaitForSteadyPoolAllocation(this, context, removeNodePoolId);
                },
                () =>
                {
                    ScenarioTestHelpers.DeletePool(this, context, removeNodePoolId);
                },
                $"Test-RemoveComputeNodes '{removeNodePoolId}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestRebootAndReimageComputeNode()
        {
            BatchAccountContext context = null;
            string poolId = "rebootandreimagenodepool";

            TestRunner.RunTestScript(
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateTestPoolVirtualMachine(this, context, poolId, targetDedicated: 2, targetLowPriority: 0);
                    ScenarioTestHelpers.WaitForSteadyPoolAllocation(this, context, poolId);
                },
                $"Test-RebootAndReimageComputeNode '{poolId}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestDisableAndEnableComputeNodeScheduling()
        {
            BatchAccountContext context = null;
            string poolId = "disableandenablenodepool";

            TestRunner.RunTestScript(
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateTestPoolVirtualMachine(this, context, poolId, targetDedicated: 2, targetLowPriority: 0);
                    ScenarioTestHelpers.WaitForSteadyPoolAllocation(this, context, poolId);
                },
                $"Test-DisableAndEnableComputeNodeScheduling '{poolId}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestGetComputeNodeRemoteLoginSettings()
        {
            BatchAccountContext context = null;
            string poolId = "noderemoteloginpool";

            TestRunner.RunTestScript(
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    PSPoolEndpointConfiguration pSPoolEndpointConfiguration = new PSPoolEndpointConfiguration(new InboundNatPool[] {
            new InboundNatPool(
                name: "RDP",
                protocol: InboundEndpointProtocol.Tcp,
                backendPort: 3389,
                frontendPortRangeStart: 1,
                frontendPortRangeEnd: 1000,
                networkSecurityGroupRules: null)
            });

                    PSNetworkConfiguration pSNetworkConfiguration = new PSNetworkConfiguration()
                    {
                        EndpointConfiguration = pSPoolEndpointConfiguration
                    };
                    ScenarioTestHelpers.CreateTestPoolVirtualMachine(this, context, poolId, targetDedicated: 2, targetLowPriority: 0, networkConfiguration: pSNetworkConfiguration);
                    ScenarioTestHelpers.WaitForSteadyPoolAllocation(this, context, poolId);
                },
                $"Test-GetRemoteLoginSettings '{poolId}'"
            );
        }
    }
}
