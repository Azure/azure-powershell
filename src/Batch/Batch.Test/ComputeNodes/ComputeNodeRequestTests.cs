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
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.ComputeNodes
{
    /// <summary>
    /// What the compute node cmdlets send to the Batch service.
    /// </summary>
    public class ComputeNodeRequestTests : RMTestBase, IDisposable
    {
        private const string ContainerUrl = "https://fakeaccount.blob.core.windows.net/logs?sv=2025-01-05&sp=w&sig=FAKE";

        private readonly FakeBatchService service;

        public ComputeNodeRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(ComputeNodeRebootOption.Requeue, "requeue")]
        [InlineData(ComputeNodeRebootOption.Terminate, "terminate")]
        [InlineData(ComputeNodeRebootOption.TaskCompletion, "taskcompletion")]
        [InlineData(ComputeNodeRebootOption.RetainedData, "retaineddata")]
        [InlineData(null, null)]
        public void RestartBatchComputeNodeSendsEachRebootOption(ComputeNodeRebootOption? option, string sent)
        {
            service.Handler.On("POST /pools/pool1/nodes/node1/reboot", HttpStatusCode.Accepted);

            service.Run(new RestartBatchComputeNodeCommand { PoolId = "pool1", Id = "node1", RebootOption = option });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/reboot",
                body: sent == null ? null : "{ 'nodeRebootOption': '" + sent + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(ComputeNodeReimageOption.Requeue, "requeue")]
        [InlineData(ComputeNodeReimageOption.Terminate, "terminate")]
        [InlineData(ComputeNodeReimageOption.TaskCompletion, "taskcompletion")]
        [InlineData(ComputeNodeReimageOption.RetainedData, "retaineddata")]
        [InlineData(null, null)]
        public void ResetBatchComputeNodeSendsEachReimageOption(ComputeNodeReimageOption? option, string sent)
        {
            service.Handler.On("POST /pools/pool1/nodes/node1/reimage", HttpStatusCode.Accepted);

            service.Run(new ResetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1", ReimageOption = option });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/reimage",
                body: sent == null ? null : "{ 'nodeReimageOption': '" + sent + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ResetBatchComputeNodeSendsTheReimageOfANodeReadFromTheService()
        {
            service.Handler
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, NodeFromTheService("node1"))
                .On("POST /pools/pool1/nodes/node1/reimage", HttpStatusCode.Accepted);
            PSComputeNode node = GetNode("node1");

            service.Run(new ResetBatchComputeNodeCommand { ComputeNode = node, ReimageOption = ComputeNodeReimageOption.TaskCompletion });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/reimage", body: "{ 'nodeReimageOption': 'taskcompletion' }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(ComputeNodeDeallocationOption.Requeue, "requeue")]
        [InlineData(ComputeNodeDeallocationOption.Terminate, "terminate")]
        [InlineData(ComputeNodeDeallocationOption.TaskCompletion, "taskcompletion")]
        [InlineData(ComputeNodeDeallocationOption.RetainedData, "retaineddata")]
        public void RemoveBatchComputeNodeSendsEachDeallocationOption(ComputeNodeDeallocationOption option, string sent)
        {
            service.Handler.On("POST /pools/pool1/removenodes", HttpStatusCode.Accepted);

            service.Run(new RemoveBatchComputeNodeCommand { PoolId = "pool1", Ids = new[] { "node1" }, DeallocationOption = option, Force = true });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/removenodes",
                body: "{ 'nodeList': [ 'node1' ], 'nodeDeallocationOption': '" + sent + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchComputeNodeSendsSeveralNodesAndTheResizeTimeout()
        {
            service.Handler.On("POST /pools/pool1/removenodes", HttpStatusCode.Accepted);

            service.Run(new RemoveBatchComputeNodeCommand
            {
                PoolId = "pool1",
                Ids = new[] { "node1", "node2", "node3" },
                ResizeTimeout = TimeSpan.FromMinutes(10),
                Force = true,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/removenodes",
                body: "{ 'nodeList': [ 'node1', 'node2', 'node3' ], 'resizeTimeout': 'PT10M' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchComputeNodeSendsTheRemovalOfANodeReadFromTheService()
        {
            service.Handler
                .On("GET /pools/pool1/nodes/node2", HttpStatusCode.OK, NodeFromTheService("node2"))
                .On("POST /pools/pool1/removenodes", HttpStatusCode.Accepted);
            PSComputeNode node = GetNode("node2");

            service.Run(new RemoveBatchComputeNodeCommand
            {
                ComputeNode = node,
                DeallocationOption = ComputeNodeDeallocationOption.Terminate,
                ResizeTimeout = TimeSpan.FromMinutes(30),
                Force = true,
            });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node2"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/removenodes",
                    body: "{ 'nodeList': [ 'node2' ], 'resizeTimeout': 'PT30M', 'nodeDeallocationOption': 'terminate' }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(DisableComputeNodeSchedulingOption.Requeue, "requeue")]
        [InlineData(DisableComputeNodeSchedulingOption.Terminate, "terminate")]
        [InlineData(DisableComputeNodeSchedulingOption.TaskCompletion, "taskcompletion")]
        [InlineData(null, null)]
        public void DisableBatchComputeNodeSchedulingSendsEachOption(DisableComputeNodeSchedulingOption? option, string sent)
        {
            service.Handler.On("POST /pools/pool1/nodes/node1/disablescheduling", HttpStatusCode.OK);

            service.Run(new DisableBatchComputeNodeSchedulingCommand { PoolId = "pool1", Id = "node1", DisableSchedulingOption = option });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/disablescheduling",
                body: sent == null ? null : "{ 'nodeDisableSchedulingOption': '" + sent + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnableBatchComputeNodeSchedulingSendsTheEnable()
        {
            service.Handler.On("POST /pools/pool1/nodes/node1/enablescheduling", HttpStatusCode.OK);

            service.Run(new EnableBatchComputeNodeSchedulingCommand { PoolId = "pool1", Id = "node1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/enablescheduling");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchComputeNodeByIdSendsTheSelect()
        {
            service.Handler.On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'node1', 'state': 'idle' }"));

            List<object> output = service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1", Select = "id,state" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/pools/pool1/nodes/node1",
                query: new Dictionary<string, string> { { "$select", "id,state" } });
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(output));
            Assert.Equal(("node1", ComputeNodeState.Idle), (node.Id, node.State));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1, 1, new[] { "node1" })]
        [InlineData(0, 2, new[] { "node1", "node2", "node3" })]
        public void GetBatchComputeNodeSendsTheFilterAndSelectButNotTheMaxCount(int maxCount, int pagesRead, string[] nodesWritten)
        {
            // -MaxCount isn't sent. The cmdlet stops reading pages once it has written -MaxCount nodes: -MaxCount 1 writes
            // one of the two nodes on the first page and doesn't read the second; 0 or less reads every page.
            const string NextLink = FakeBatchService.AccountUrl + "/pools/pool1/nodes?api-version=2024-07-01.20.0&$skiptoken=page2";
            service.Handler.OnPages("GET /pools/pool1/nodes",
                FakeBatchService.Json(@"{
                    'value': [ { 'id': 'node1', 'state': 'idle' }, { 'id': 'node2', 'state': 'idle' } ],
                    'odata.nextLink': '" + NextLink + @"'
                }"),
                FakeBatchService.Json("{ 'value': [ { 'id': 'node3', 'state': 'idle' } ] }"));

            List<object> output = service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Filter = "state eq 'idle'", Select = "id,state", MaxCount = maxCount });

            Assert.Equal(pagesRead, service.Requests.Count);
            FakeBatchService.AssertSent(service.Requests[0], "GET", "/pools/pool1/nodes",
                query: new Dictionary<string, string> { { "$filter", "state eq 'idle'" }, { "$select", "id,state" } });
            if (pagesRead > 1)
            {
                // The second page is read from the service's link, exactly, with no body.
                RecordedRequest next = service.Requests[1];
                Assert.Equal("GET " + NextLink, next.Method + " " + next.Uri.AbsoluteUri);
                Assert.True(string.IsNullOrEmpty(next.Body), "Expected no body, sent " + next.Body);
            }

            Assert.Equal(nodesWritten, output.Select(o => Assert.IsType<PSComputeNode>(o).Id).ToArray());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchComputeNodeOfAPoolReadFromTheServiceSendsThePoolId()
        {
            service.Handler
                .On("GET /pools/pool1/nodes", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ " + NodeFromTheService("node1") + " ] }"))
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService());
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));

            List<object> output = service.Run(new GetBatchComputeNodeCommand { Pool = pool, Filter = "state eq 'idle'" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes", query: new Dictionary<string, string> { { "$filter", "state eq 'idle'" } }));
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(output));
            Assert.Equal(("node1", "10.0.0.4", true), (node.Id, node.IPAddress, node.IsDedicated));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchRemoteLoginSettingSendsTheGetAndWritesTheSettings()
        {
            service.Handler.On("GET /pools/pool1/nodes/node1/remoteloginsettings", HttpStatusCode.OK,
                FakeBatchService.Json("{ 'remoteLoginIPAddress': '203.0.113.10', 'remoteLoginPort': 50000 }"));

            List<object> output = service.Run(new GetBatchComputeNodeRemoteLoginSettingCommand { PoolId = "pool1", ComputeNodeId = "node1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/pools/pool1/nodes/node1/remoteloginsettings");
            PSRemoteLoginSettings settings = Assert.IsType<PSRemoteLoginSettings>(Assert.Single(output));
            Assert.Equal(("203.0.113.10", 50000), (settings.IPAddress, settings.Port));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchComputeNodeExtensionByNameSendsTheSelect()
        {
            // The service returns only the selected properties.
            service.Handler.On("GET /pools/pool1/nodes/node1/extensions/script", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'provisioningState': 'Succeeded',
                'vmExtension': {
                    'name': 'script', 'publisher': 'Microsoft.Azure.Extensions', 'type': 'CustomScript', 'typeHandlerVersion': '2.1',
                    'autoUpgradeMinorVersion': true
                }
            }"));

            List<object> output = service.Run(new GetBatchComputeNodeExtensionCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Name = "script",
                Select = "provisioningState,vmExtension",
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/pools/pool1/nodes/node1/extensions/script",
                query: new Dictionary<string, string> { { "$select", "provisioningState,vmExtension" } });
            PSNodeVMExtension extension = Assert.IsType<PSNodeVMExtension>(Assert.Single(output));
            Assert.Equal(("Succeeded", "script", "CustomScript"), (extension.ProvisioningState, extension.VmExtension.Name, extension.VmExtension.Type));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchComputeNodeExtensionListsTheExtensionsOfANodeInAPoolReadFromTheService()
        {
            service.Handler
                .On("GET /pools/pool1/nodes/node1/extensions", HttpStatusCode.OK,
                    FakeBatchService.Json("{ 'value': [ " + ExtensionFromTheService("script") + ", " + ExtensionFromTheService("monitor") + " ] }"))
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService());
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));

            List<object> output = service.Run(new GetBatchComputeNodeExtensionCommand { Pool = pool, ComputeNodeId = "node1" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1/extensions"));
            Assert.Equal(new[] { "script", "monitor" }, output.Select(e => Assert.IsType<PSNodeVMExtension>(e).VmExtension.Name));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StartBatchComputeNodeServiceLogUploadSendsTheContainerAndTimeRangeAndWritesTheResult()
        {
            service.Handler.On("POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK, LogUploadResult());

            List<object> output = service.Run(new StartBatchComputeNodeServiceLogUploadCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                ContainerUrl = ContainerUrl,
                StartTime = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2026, 11, 30, 9, 30, 0, DateTimeKind.Utc),
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/nodes/node1/uploadbatchservicelogs",
                body: "{ 'containerUrl': '" + ContainerUrl + "', 'startTime': '2026-11-30T08:00:00Z', 'endTime': '2026-11-30T09:30:00Z' }");
            PSStartComputeNodeServiceLogUploadResult result = Assert.IsType<PSStartComputeNodeServiceLogUploadResult>(Assert.Single(output));
            Assert.Equal(("pool1/node1/00000000-0000-0000-0000-000000000001", 3), (result.VirtualDirectoryName, result.NumberOfFilesUploaded));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StartBatchComputeNodeServiceLogUploadOfANodeReadFromTheServiceWithoutAnEndTimeSendsOnlyTheStartTime()
        {
            service.Handler
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, NodeFromTheService("node1"))
                .On("POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK, LogUploadResult());
            PSComputeNode node = GetNode("node1");

            // -StartTime is neither the node's allocation time nor its state transition time, so sending either of those
            // instead would show.
            service.Run(new StartBatchComputeNodeServiceLogUploadCommand
            {
                ComputeNode = node,
                ContainerUrl = ContainerUrl,
                StartTime = new DateTime(2026, 11, 30, 8, 30, 0, DateTimeKind.Utc),
            });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/uploadbatchservicelogs",
                    body: "{ 'containerUrl': '" + ContainerUrl + "', 'startTime': '2026-11-30T08:30:00Z' }"));
        }

        private PSComputeNode GetNode(string id)
        {
            return Assert.IsType<PSComputeNode>(Assert.Single(service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = id })));
        }

        /// <summary>
        /// A compute node of pool1, as the service returns it.
        /// </summary>
        private static string NodeFromTheService(string id)
        {
            return FakeBatchService.Json(@"{
                'id': '" + id + @"',
                'url': 'https://account.westus.batch.azure.com/pools/pool1/nodes/" + id + @"',
                'state': 'idle',
                'schedulingState': 'enabled',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'allocationTime': '2026-11-30T07:00:00Z',
                'ipAddress': '10.0.0.4',
                'affinityId': 'TVM:" + id + @"',
                'vmSize': 'standard_d2s_v3',
                'totalTasksRun': 0,
                'runningTasksCount': 0,
                'runningTaskSlotsCount': 0,
                'totalTasksSucceeded': 0,
                'isDedicated': true
            }");
        }

        private static string PoolFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'pool1',
                'url': 'https://account.westus.batch.azure.com/pools/pool1',
                'eTag': '0x8DD12345678ABCD',
                'lastModified': '2026-11-30T08:00:00Z',
                'creationTime': '2026-11-30T08:00:00Z',
                'state': 'active',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'allocationState': 'steady',
                'allocationStateTransitionTime': '2026-11-30T08:00:00Z',
                'vmSize': 'standard_d2s_v3',
                'currentDedicatedNodes': 1,
                'currentLowPriorityNodes': 0,
                'targetDedicatedNodes': 1,
                'targetLowPriorityNodes': 0,
                'enableAutoScale': false,
                'enableInterNodeCommunication': false,
                'taskSlotsPerNode': 1,
                'virtualMachineConfiguration': {
                    'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest' },
                    'nodeAgentSKUId': 'batch.node.ubuntu 24.04'
                }
            }");
        }

        private static string ExtensionFromTheService(string name)
        {
            return FakeBatchService.Json(@"{
                'provisioningState': 'Succeeded',
                'vmExtension': {
                    'name': '" + name + @"', 'publisher': 'Microsoft.Azure.Extensions', 'type': 'CustomScript', 'typeHandlerVersion': '2.1',
                    'autoUpgradeMinorVersion': true
                },
                'instanceView': {
                    'name': '" + name + @"',
                    'statuses': [ { 'code': 'ProvisioningState/succeeded', 'level': 'Info', 'displayStatus': 'Provisioning succeeded', 'time': '2026-11-30T08:00:00Z' } ]
                }
            }");
        }

        private static string LogUploadResult()
        {
            return FakeBatchService.Json("{ 'virtualDirectoryName': 'pool1/node1/00000000-0000-0000-0000-000000000001', 'numberOfFilesUploaded': 3 }");
        }
    }
}
