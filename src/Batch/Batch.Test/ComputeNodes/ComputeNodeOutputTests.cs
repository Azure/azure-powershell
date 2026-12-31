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
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Azure.Commands.Batch.Track2.Workarounds;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections.Generic;
using System.Net;
using Xunit;
using Xunit.Abstractions;
using RetryPolicyProvider = Microsoft.Azure.Batch.RetryPolicyProvider;

namespace Microsoft.Azure.Commands.Batch.Test.ComputeNodes
{
    /// <summary>
    /// What the compute node cmdlets write: for the same answer from the service, the same on both SDKs.
    /// </summary>
    public class ComputeNodeOutputTests : RMTestBase
    {
        // As Batch answered on December 1, 2026: the settings come back as Base64 text, and the time isn't in the JSON format.
        private const string RealExtension = @"{
            'provisioningState': 'Succeeded',
            'instanceView': {
                'name': 'apphealth',
                'statuses': [
                    { 'code': 'ProvisioningState/succeeded', 'level': 'Info', 'displayStatus': 'Provisioning succeeded',
                      'message': 'Successfully polling for application health', 'time': '12/1/2026 6:14:30 PM' }
                ],
                'subStatuses': [
                    { 'code': 'ComponentStatus/ApplicationHealthState/succeeded', 'level': 'Info', 'displayStatus': 'Provisioning succeeded', 'message': 'Healthy' }
                ]
            },
            'vmExtension': {
                'name': 'apphealth', 'publisher': 'Microsoft.ManagedServices', 'type': 'ApplicationHealthLinux', 'typeHandlerVersion': '2.0',
                'autoUpgradeMinorVersion': true, 'enableAutomaticUpgrade': false, 'settings': 'eyJwcm90b2NvbCI6InRjcCIsInBvcnQiOjIyfQ=='
            }
        }";

        // Every property that Batch can return for a node. ipv6Address is new in API version 2025-06-01.
        private const string FullNode = @"{
            'id': 'tvmps_1', 'url': 'https://account.westus.batch.azure.com/pools/pool1/nodes/tvmps_1', 'state': 'starttaskfailed', 'schedulingState': 'disabled',
            'stateTransitionTime': '2026-12-01T18:14:30.1234567Z', 'lastBootTime': '2026-12-01T18:10:00Z', 'allocationTime': '2026-12-01T18:05:00.5Z',
            'ipAddress': '10.0.0.4', 'ipv6Address': 'fd00::4', 'affinityId': 'TVM:tvmps_1', 'vmSize': 'standard_d2s_v3', 'isDedicated': false,
            'totalTasksRun': 5, 'runningTasksCount': 1, 'runningTaskSlotsCount': 2, 'totalTasksSucceeded': 3,
            'recentTasks': [
                {
                    'taskUrl': 'https://account.westus.batch.azure.com/jobs/job1/tasks/task1', 'jobId': 'job1', 'taskId': 'task1', 'subtaskId': 1, 'taskState': 'completed',
                    'executionInfo': {
                        'startTime': '2026-12-01T18:11:00Z', 'endTime': '2026-12-01T18:12:00.25Z', 'exitCode': -1, 'result': 'failure',
                        'retryCount': 1, 'lastRetryTime': '2026-12-01T18:11:30Z', 'requeueCount': 2, 'lastRequeueTime': '2026-12-01T18:10:30Z',
                        'containerInfo': { 'containerId': 'c1', 'state': 'exited', 'error': '' },
                        'failureInfo': { 'category': 'usererror', 'code': 'FailureExitCode', 'message': 'It failed.', 'details': [ { 'name': 'Message', 'value': 'Exit code -1' } ] }
                    }
                },
                { 'taskState': 'active', 'executionInfo': { 'retryCount': 0, 'requeueCount': 0 } }
            ],
            'startTask': {
                'commandLine': '/bin/bash -c \'echo hello\'', 'maxTaskRetryCount': -1, 'waitForSuccess': true,
                'containerSettings': {
                    'containerRunOptions': '--rm', 'imageName': 'contoso.azurecr.io/start', 'workingDirectory': 'taskWorkingDirectory',
                    'registry': { 'username': 'user1', 'registryServer': 'contoso.azurecr.io', 'identityReference': { 'resourceId': '/subscriptions/s1/identity1' } },
                    'containerHostBatchBindMounts': [ { 'source': 'Task', 'isReadOnly': true } ]
                },
                'resourceFiles': [
                    { 'httpUrl': 'https://fakeaccount.blob.core.windows.net/in/a.txt', 'filePath': 'a.txt', 'fileMode': '0644' },
                    { 'autoStorageContainerName': 'files', 'blobPrefix': 'in/' },
                    { 'storageContainerUrl': 'https://fakeaccount.blob.core.windows.net/in', 'identityReference': { 'resourceId': '/subscriptions/s1/identity1' } }
                ],
                'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'NOTHING' } ],
                'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } }
            },
            'startTaskInfo': {
                'state': 'completed', 'startTime': '2026-12-01T18:10:01Z', 'endTime': '2026-12-01T18:10:02Z', 'exitCode': 1, 'result': 'failure',
                'retryCount': 1, 'lastRetryTime': '2026-12-01T18:10:01.5Z', 'containerInfo': { 'containerId': 'c0', 'state': 'exited' },
                'failureInfo': { 'category': 'servererror', 'code': 'Code', 'message': 'Text', 'details': [] }
            },
            'errors': [ { 'code': 'StartTaskFailed', 'message': 'The start task failed', 'errorDetails': [ { 'name': 'Exit code', 'value': '1' } ] } ],
            'endpointConfiguration': { 'inboundEndpoints': [
                { 'name': 'SSHRule.0', 'protocol': 'tcp', 'publicIPAddress': '203.0.113.10', 'publicFQDN': 'dns1.westus.cloudapp.azure.com', 'frontendPort': 50000, 'backendPort': 22 }
            ] },
            'nodeAgentInfo': { 'version': '1.9.25', 'lastUpdateTime': '2026-12-01T18:06:00Z' },
            'virtualMachineInfo': {
                'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest', 'exactVersion': '24.04.202611200' },
                'scaleSetVmResourceId': '/subscriptions/s1/vm1'
            }
        }";

        // A URL that looks like our stand-in for the text "A" in a request. In an answer, it isn't ours.
        private static readonly string StandInUrl = Track2Workarounds.ToExactUrl("A").OriginalString;

        private readonly ITestOutputHelper testOutput;

        public ComputeNodeOutputTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
        }

        public static IEnumerable<object[]> Nodes => new List<object[]>
        {
            new object[] { FullNode, true },
            // Empty isn't the same as missing.
            new object[] { @"{
                'id': 'node1', 'url': '', 'state': 'creating', 'affinityId': '', 'vmSize': '', 'recentTasks': [], 'errors': [], 'startTask': {}, 'startTaskInfo': {},
                'endpointConfiguration': { 'inboundEndpoints': [] }, 'nodeAgentInfo': {}, 'virtualMachineInfo': { 'imageReference': {} }
            }", true },
            new object[] { "{}", true },
            // With -Select, Batch sends only the chosen properties. A start task that still runs has no end, exit code or result.
            new object[] { "{ 'id': 'node1', 'startTaskInfo': { 'state': 'running', 'startTime': '2026-12-01T18:10:01Z', 'retryCount': 0 } }", true },
            // URLs that look like our stand-ins stay as Batch sent them.
            new object[] { @"{
                'id': 'node1',
                'startTask': {
                    'commandLine': 'hostname',
                    'containerSettings': { 'imageName': 'start', 'registry': { 'registryServer': '" + StandInUrl + @"' } },
                    'resourceFiles': [ { 'httpUrl': '" + StandInUrl + @"', 'filePath': 'a.txt' }, { 'storageContainerUrl': '" + StandInUrl + @"' } ]
                }
            }", true },
            // Batch leaves out what a node doesn't have. If it ever sends null for a required property, the new SDK's list call fails,
            // so this one is only by ID.
            new object[] { @"{
                'id': null, 'url': null, 'state': null, 'schedulingState': null, 'stateTransitionTime': null, 'lastBootTime': null, 'allocationTime': null,
                'ipAddress': null, 'affinityId': null, 'vmSize': null, 'isDedicated': null, 'totalTasksRun': null, 'runningTasksCount': null,
                'runningTaskSlotsCount': null, 'totalTasksSucceeded': null, 'recentTasks': null, 'startTask': null, 'startTaskInfo': null, 'errors': null,
                'endpointConfiguration': null, 'nodeAgentInfo': null, 'virtualMachineInfo': null
            }", false },
        };

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [MemberData(nameof(Nodes))]
        public void GetBatchComputeNodeWritesTheSame(string answer, bool inAList)
        {
            AssertSameOutput("GET /pools/pool1/nodes/node1", answer, () => new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1" });
            if (inAList)
            {
                AssertSameOutput("GET /pools/pool1/nodes", "{ 'value': [ " + answer + " ] }", () => new GetBatchComputeNodeCommand { PoolId = "pool1" });
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("state")]
        [InlineData("schedulingState")]
        public void AnUnknownStateOfANodeIsTheSameError(string property)
        {
            string answer = "{ 'id': 'node2', '" + property + "': 'dreaming' }";
            AssertSameReadingError("GET /pools/pool1/nodes/node2", answer, () => new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node2" });
            // One such node is an error before anything of its page is written.
            AssertSameReadingError("GET /pools/pool1/nodes", "{ 'value': [ { 'id': 'node1', 'state': 'idle' }, " + answer + " ] }",
                () => new GetBatchComputeNodeCommand { PoolId = "pool1", MaxCount = 1 });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("{ 'remoteLoginIPAddress': '203.0.113.10', 'remoteLoginPort': 50000 }")]
        // The address is text for a script, so it doesn't have to be an IP address.
        [InlineData("{ 'remoteLoginIPAddress': 'node1.contoso.com', 'remoteLoginPort': 22 }")]
        [InlineData("{ 'remoteLoginIPAddress': '', 'remoteLoginPort': 0 }")]
        [InlineData("{ 'remoteLoginIPAddress': null, 'remoteLoginPort': null }")]
        [InlineData("{}")]
        // New in API version 2025-06-01.
        [InlineData("{ 'remoteLoginIPAddress': '203.0.113.10', 'remoteLoginPort': 22, 'ipv6RemoteLoginIPAddress': '2001:db8::1', 'ipv6RemoteLoginPort': 23 }")]
        public void GetBatchRemoteLoginSettingWritesTheSame(string answer)
        {
            AssertSameOutput("GET /pools/pool1/nodes/node1/remoteloginsettings", answer,
                () => new GetBatchComputeNodeRemoteLoginSettingCommand { PoolId = "pool1", ComputeNodeId = "node1" });
        }

        public static IEnumerable<object[]> Extensions => new List<object[]>
        {
            new object[] { RealExtension },
            new object[] { @"{
                'provisioningState': 'Failed',
                'vmExtension': {
                    'name': 'script', 'publisher': 'Microsoft.Azure.Extensions', 'type': 'CustomScript',
                    'settings': {
                        'commandToExecute': 'echo \'a+b\'', 'timestamp': 123456789, 'ratio': 0.250, 'at': '2026-12-01T18:14:30Z', 'files': [ 'a', null ], 'nothing': null,
                        'nested': {}, 'httpUrl': '" + StandInUrl + "', 'text': '" + Track2Workarounds.JsonSettingPrefix + @"1'
                    },
                    'protectedSettings': [ 1, 'two' ],
                    'provisionAfterExtensions': [ 'apphealth' ]
                }
            }" },
            // Empty isn't the same as missing.
            new object[] { @"{
                'provisioningState': '',
                'vmExtension': { 'name': '', 'settings': {}, 'protectedSettings': '', 'provisionAfterExtensions': [] },
                'instanceView': { 'statuses': [ {}, { 'time': '2026-12-01T18:14:30.5Z' } ], 'subStatuses': [] }
            }" },
            new object[] { "{ 'vmExtension': {}, 'instanceView': {} }" },
            new object[] { @"{
                'provisioningState': null,
                'vmExtension': {
                    'name': null, 'publisher': null, 'type': null, 'typeHandlerVersion': null, 'autoUpgradeMinorVersion': null, 'enableAutomaticUpgrade': null,
                    'settings': null, 'protectedSettings': null, 'provisionAfterExtensions': null
                },
                'instanceView': { 'name': null, 'statuses': [ { 'code': null, 'level': null, 'time': null } ], 'subStatuses': null }
            }" },
            new object[] { "{ 'vmExtension': null, 'instanceView': null }" },
            new object[] { "{}" },
        };

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [MemberData(nameof(Extensions))]
        public void GetBatchComputeNodeExtensionWritesTheSame(string answer)
        {
            AssertSameOutput("GET /pools/pool1/nodes/node1/extensions/script", answer,
                () => new GetBatchComputeNodeExtensionCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "script" });
            AssertSameOutput("GET /pools/pool1/nodes/node1/extensions", "{ 'value': [ " + answer + " ] }",
                () => new GetBatchComputeNodeExtensionCommand { PoolId = "pool1", ComputeNodeId = "node1" });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchComputeNodeExtensionShowsTheTextsAsTheServiceSentThem()
        {
            PSNodeVMExtension extension = Assert.IsType<PSNodeVMExtension>(Assert.Single(Run("GET /pools/pool1/nodes/node1/extensions/apphealth", RealExtension,
                new GetBatchComputeNodeExtensionCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "apphealth" }, onTrack2: true)));

            Assert.Equal("12/1/2026 6:14:30 PM", Assert.Single(extension.InstanceView.Statuses).Time);
            Assert.Equal("eyJwcm90b2NvbCI6InRjcCIsInBvcnQiOjIyfQ==", extension.VmExtension.Settings);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnUnknownLevelOfAnExtensionStatusIsTheSameError()
        {
            const string Answer = "{ 'instanceView': { 'statuses': [ { 'level': 'Debug' } ] } }";
            AssertSameReadingError("GET /pools/pool1/nodes/node1/extensions/script", Answer,
                () => new GetBatchComputeNodeExtensionCommand { PoolId = "pool1", ComputeNodeId = "node1", Name = "script" });
            // One such value on a page is an error before anything of this page is written.
            AssertSameReadingError("GET /pools/pool1/nodes/node1/extensions", "{ 'value': [ " + RealExtension + ", " + Answer + " ] }",
                () => new GetBatchComputeNodeExtensionCommand { PoolId = "pool1", ComputeNodeId = "node1", MaxCount = 1 });
        }

        /// <summary>
        /// Runs a cmdlet that writes one object, once on each SDK and with the same answer from the service, and compares them.
        /// </summary>
        private void AssertSameOutput(string request, string answer, Func<BatchObjectModelCmdletBase> newCmdlet)
        {
            object track1 = Assert.Single(Run(request, answer, newCmdlet(), onTrack2: false));
            object track2 = Assert.Single(Run(request, answer, newCmdlet(), onTrack2: true));

            Assert.Empty(OutputComparer.Compare(track1, track2, track1.GetType().Name));
        }

        /// <summary>
        /// Runs a cmdlet with an answer that Track 1 can't read, once on each SDK, and compares the errors. Nothing of the answer
        /// may be written before.
        /// </summary>
        private void AssertSameReadingError(string request, string answer, Func<BatchObjectModelCmdletBase> newCmdlet)
        {
            List<object> output = new List<object>();
            SerializationException track1 = Assert.Throws<SerializationException>(() => Run(request, answer, newCmdlet(), onTrack2: false, output));
            SerializationException track2 = Assert.Throws<SerializationException>(() => Run(request, answer, newCmdlet(), onTrack2: true, output));

            Assert.Empty(output);
            Assert.Equal(track1.InnerException.GetType(), track2.InnerException.GetType());
            Assert.Equal(FakeBatchService.TextWithoutStack(track1), FakeBatchService.TextWithoutStack(track2));
        }

        private List<object> Run(string request, string answer, BatchObjectModelCmdletBase cmdlet, bool onTrack2, List<object> output = null)
        {
            using (FakeBatchService service = new FakeBatchService(testOutput, onTrack2))
            {
                service.Handler.On(request, HttpStatusCode.OK, FakeBatchService.Json(answer));
                // Track 1 asks again after an answer that it can't read, with longer and longer waits.
                service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.NoRetryProvider());
                try
                {
                    return service.Run(cmdlet, output);
                }
                finally
                {
                    string[] methodAndPath = request.Split(' ');
                    service.AssertOnlyRequest(methodAndPath[0], methodAndPath[1]);
                }
            }
        }
    }
}
