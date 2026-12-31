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
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.Common;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Microsoft.Azure.Commands.Batch.Test.ComputeNodes
{
    /// <summary>
    /// What the compute node cmdlets send to the Batch service.
    /// </summary>
    public class ComputeNodeRequestTests : RMTestBase, IDisposable
    {
        private const string ContainerUrl = "https://fakeaccount.blob.core.windows.net/logs?sv=2025-01-05&sp=w&sig=FAKE";

        private readonly ITestOutputHelper testOutput;

        private readonly FakeBatchService service;

        public ComputeNodeRequestTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void ResetBatchComputeNodeSendsTheReimageOfANodeReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, NodeFromTheService("node1"))
                .On("POST /pools/pool1/nodes/node1/reimage", HttpStatusCode.Accepted);
            PSComputeNode node = GetNode("node1");

            Assert.Empty(service.Run(new ResetBatchComputeNodeCommand { ComputeNode = node, ReimageOption = ComputeNodeReimageOption.TaskCompletion }));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1", apiVersion: ApiVersion(onTrack2)),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/reimage", body: "{ 'nodeReimageOption': 'taskcompletion' }", apiVersion: FakeBatchService.Track1ApiVersion));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(ComputeNodeDeallocationOption.Requeue, "requeue", false)]
        [InlineData(ComputeNodeDeallocationOption.Requeue, "requeue", true)]
        [InlineData(ComputeNodeDeallocationOption.Terminate, "terminate", false)]
        [InlineData(ComputeNodeDeallocationOption.Terminate, "terminate", true)]
        [InlineData(ComputeNodeDeallocationOption.TaskCompletion, "taskcompletion", false)]
        [InlineData(ComputeNodeDeallocationOption.TaskCompletion, "taskcompletion", true)]
        [InlineData(ComputeNodeDeallocationOption.RetainedData, "retaineddata", false)]
        [InlineData(ComputeNodeDeallocationOption.RetainedData, "retaineddata", true)]
        public void RemoveBatchComputeNodeSendsEachDeallocationOption(ComputeNodeDeallocationOption option, string sent, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/removenodes", HttpStatusCode.Accepted);

            Assert.Empty(service.Run(new RemoveBatchComputeNodeCommand { PoolId = "pool1", Ids = new[] { "node1" }, DeallocationOption = option, Force = true }));

            service.AssertOnlyRequest("POST", "/pools/pool1/removenodes", body: "{ 'nodeList': [ 'node1' ], 'nodeDeallocationOption': '" + sent + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void RemoveBatchComputeNodeSendsSeveralNodesAndTheResizeTimeout(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/removenodes", HttpStatusCode.Accepted);

            Assert.Empty(service.Run(new RemoveBatchComputeNodeCommand
            {
                PoolId = "pool1",
                Ids = new[] { "node1", "node2", "node3" },
                ResizeTimeout = TimeSpan.FromMinutes(10),
                Force = true,
            }));

            service.AssertOnlyRequest("POST", "/pools/pool1/removenodes", body: "{ 'nodeList': [ 'node1', 'node2', 'node3' ], 'resizeTimeout': 'PT10M' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorOfRemoveBatchComputeNodeIsTheSameOnBothSdks()
        {
            // An exception for the last check of AssertSameError, that Ctrl+C can end the call. RemoveNodes of Azure.Compute.Batch
            // ignores the token, so this call goes on, as with Track 1. All other checks have to pass. If nothing is
            // thrown here, a newer version passes the token on: then this cmdlet belongs in AnErrorIsTheSameOnBothSdks.
            EqualException difference = Assert.Throws<EqualException>(
                () => FakeBatchService.AssertSameError(testOutput, () => NewCmdlet("Remove-AzBatchComputeNode")));
            Assert.Contains(nameof(CancellationToken), difference.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchComputeNodeSendsNoIdsWithoutAYes()
        {
            FakeBatchService.AssertSendsNothingWithoutAYes(testOutput, force => new RemoveBatchComputeNodeCommand
            {
                PoolId = "pool1",
                Ids = new[] { "node1", "node2" },
                Force = force,
            });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Remove-AzBatchComputeNode", nameof(ICommandRuntime.ShouldContinue), "node1", false)]
        [InlineData("Remove-AzBatchComputeNode", nameof(ICommandRuntime.ShouldContinue), "node1", true)]
        [InlineData("Remove-AzBatchComputeNode -Force", nameof(ICommandRuntime.ShouldProcess), "node1", false)]
        [InlineData("Remove-AzBatchComputeNode -Force", nameof(ICommandRuntime.ShouldProcess), "node1", true)]
        public void NothingIsSentAfterTheAnswerNo(string name, string question, string about, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            BatchObjectModelCmdletBase cmdlet = NewCmdlet(name);
            cmdlet.BatchContext = service.Context;
            cmdlet.BatchClient = new BatchClient();
            // PowerShell's question (ShouldProcess) comes first. It gets a yes only if the cmdlet's own one (ShouldContinue) has to
            // come after it. The last question always gets a no, as with -WhatIf.
            bool twoQuestions = question == nameof(ICommandRuntime.ShouldContinue);
            Mock<ICommandRuntime> commandRuntime = new Mock<ICommandRuntime>();
            commandRuntime.Setup(r => r.ShouldProcess(It.IsAny<string>(), It.IsAny<string>())).Returns(twoQuestions);
            cmdlet.CommandRuntime = commandRuntime.Object;

            cmdlet.ExecuteCmdlet();

            List<IInvocation> asked = commandRuntime.Invocations.Where(i => i.Method.Name.StartsWith("Should", StringComparison.Ordinal)).ToList();
            Assert.Equal(twoQuestions ? new[] { nameof(ICommandRuntime.ShouldProcess), question } : new[] { question }, asked.Select(i => i.Method.Name));
            Assert.All(asked, i => Assert.Contains(about, (string)i.Arguments[0]));
            Assert.Empty(service.Requests);
            Assert.Null(CreatedClients.Track1(service.Context));
            Assert.Null(CreatedClients.Track2(service.Context));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Remove-AzBatchComputeNode", "DeallocationOption", "POST /pools/pool1/removenodes", HttpStatusCode.Accepted, "nodeDeallocationOption")]
        public void AnOptionWithoutANameGoesOutAsItsNumberThroughTrack1(string name, string parameter, string request, HttpStatusCode status, string property)
        {
            service.Context.OnTrack2 = true;
            service.Handler.On(request, status);
            BatchObjectModelCmdletBase cmdlet = NewCmdlet(name);
            PropertyInfo option = cmdlet.GetType().GetProperty(parameter);
            object named = option.GetValue(cmdlet);

            // As with [Enum]::ToObject in PowerShell. Track 2 could only send a text.
            option.SetValue(cmdlet, Enum.ToObject(Nullable.GetUnderlyingType(option.PropertyType), 99));
            Assert.Empty(service.Run(cmdlet));
            Assert.Null(CreatedClients.Track2(service.Context));
            // The choice is only for that one: the next option has a name.
            option.SetValue(cmdlet, named);
            Assert.Empty(service.Run(cmdlet));

            Assert.All(service.Requests, r => Assert.Equal(request, r.Method + " " + FakeBatchService.Path(r)));
            Assert.Equal(new[] { FakeBatchService.Track1ApiVersion, FakeBatchService.Track2ApiVersion },
                service.Requests.Select(r => Assert.Single(FakeBatchService.Query(r)).Value));
            Assert.Equal("99", FakeBatchService.Body(service.Requests[0])[property].ToString(Formatting.None));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void RemoveBatchComputeNodeSendsTheRemovalOfANodeReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1/nodes/node2", HttpStatusCode.OK, NodeFromTheService("node2"))
                .On("POST /pools/pool1/removenodes", HttpStatusCode.Accepted);
            PSComputeNode node = GetNode("node2");

            Assert.Empty(service.Run(new RemoveBatchComputeNodeCommand
            {
                ComputeNode = node,
                DeallocationOption = ComputeNodeDeallocationOption.Terminate,
                ResizeTimeout = TimeSpan.FromMinutes(30),
                Force = true,
            }));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node2", apiVersion: ApiVersion(onTrack2)),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/removenodes",
                    body: "{ 'nodeList': [ 'node2' ], 'resizeTimeout': 'PT30M', 'nodeDeallocationOption': 'terminate' }", apiVersion: ApiVersion(onTrack2)));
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("id,state", false, FakeBatchService.Track1ApiVersion)]
        [InlineData("id,state", true, FakeBatchService.Track2ApiVersion)]
        // These only look like the names that stay on Track 1. No API version knows them.
        [InlineData("id,state,xcertificateReferences,IPv6Address", true, FakeBatchService.Track2ApiVersion)]
        public void GetBatchComputeNodeByIdSendsTheSelect(string select, bool onTrack2, string sentApiVersion)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'node1', 'state': 'idle' }"));

            List<object> output = service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1", Select = select });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/pools/pool1/nodes/node1",
                query: new Dictionary<string, string> { { "$select", select } }, apiVersion: sentApiVersion);
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(output));
            Assert.Equal(("node1", ComputeNodeState.Idle), (node.Id, node.State));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("id,certificateReferences", "node1", HttpStatusCode.OK)]
        [InlineData("certificateReferences", null, HttpStatusCode.OK)]
        [InlineData("id, ipv6Address ,state", "node1", HttpStatusCode.BadRequest)]
        [InlineData("ipv6Address", null, HttpStatusCode.BadRequest)]
        public void ASelectThatTheApiVersionsAnswerDifferentlyStaysOnTrack1(string select, string id, HttpStatusCode todaysAnswer)
        {
            // Track 1's API version has certificateReferences, and Track 2's has ipv6Address. Batch refuses a name that a version
            // doesn't have. So today, the first one works, and the second one is an error.
            service.Context.OnTrack2 = true;
            string path = "/pools/pool1/nodes" + (id == null ? string.Empty : "/" + id);
            string answer = FakeBatchService.Json(id == null ? "{ 'value': [ { 'id': 'node1' } ] }" : "{ 'id': 'node1' }");
            // The list selects only certificateReferences, not id.
            string firstAnswer = todaysAnswer == HttpStatusCode.BadRequest
                ? FakeBatchService.Json("{ 'code': 'InvalidQueryParameterValue', 'message': { 'lang': 'en-US', 'value': 'Unknown property.' } }")
                : id == null ? FakeBatchService.Json("{ 'value': [ {} ] }") : answer;
            service.Handler.On("GET " + path, () =>
            {
                bool first = service.Requests.Count == 1;
                return new HttpResponseMessage(first ? todaysAnswer : HttpStatusCode.OK)
                {
                    Content = new StringContent(first ? firstAnswer : answer, Encoding.UTF8, "application/json"),
                };
            });
            GetBatchComputeNodeCommand cmdlet = new GetBatchComputeNodeCommand { PoolId = "pool1", Id = id, Select = select };

            if (todaysAnswer == HttpStatusCode.OK)
            {
                Assert.Equal(id, Assert.IsType<PSComputeNode>(Assert.Single(service.Run(cmdlet))).Id);
            }
            else
            {
                List<object> output = new List<object>();
                Assert.Throws<BatchException>(() => service.Run(cmdlet, output));
                Assert.Empty(output);
            }

            Assert.Null(CreatedClients.Track2(service.Context));
            // The choice is only for that one.
            cmdlet.Select = "id,state";
            Assert.Equal("node1", Assert.IsType<PSComputeNode>(Assert.Single(service.Run(cmdlet))).Id);

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", path, query: new Dictionary<string, string> { { "$select", select } }, apiVersion: FakeBatchService.Track1ApiVersion),
                r => FakeBatchService.AssertSent(r, "GET", path, query: new Dictionary<string, string> { { "$select", "id,state" } }, apiVersion: FakeBatchService.Track2ApiVersion));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1, 1, new[] { "node1" }, false)]
        [InlineData(1, 1, new[] { "node1" }, true)]
        [InlineData(0, 2, new[] { "node1", "node2", "node3" }, false)]
        [InlineData(0, 2, new[] { "node1", "node2", "node3" }, true)]
        public void GetBatchComputeNodeSendsTheFilterAndSelectButNotTheMaxCount(int maxCount, int pagesRead, string[] nodesWritten, bool onTrack2)
        {
            // -MaxCount isn't sent. The cmdlet stops reading pages once it has written -MaxCount nodes: -MaxCount 1 writes
            // one of the two nodes on the first page and doesn't read the second; 0 or less reads every page.
            service.Context.OnTrack2 = onTrack2;
            string nextLink = FakeBatchService.AccountUrl + "/pools/pool1/nodes?api-version=" + ApiVersion(onTrack2) + "&$skiptoken=page2";
            service.Handler.OnPages("GET /pools/pool1/nodes",
                FakeBatchService.Json(@"{
                    'value': [ { 'id': 'node1', 'state': 'idle' }, { 'id': 'node2', 'state': 'idle' } ],
                    'odata.nextLink': '" + nextLink + @"'
                }"),
                FakeBatchService.Json("{ 'value': [ { 'id': 'node3', 'state': 'idle' } ] }"));

            List<object> output = service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Filter = "state eq 'idle'", Select = "id,state", MaxCount = maxCount });

            Assert.Equal(pagesRead, service.Requests.Count);
            FakeBatchService.AssertSent(service.Requests[0], "GET", "/pools/pool1/nodes",
                query: new Dictionary<string, string> { { "$filter", "state eq 'idle'" }, { "$select", "id,state" } }, apiVersion: ApiVersion(onTrack2));
            if (pagesRead > 1)
            {
                // The second page is read from the service's link, with nothing added.
                FakeBatchService.AssertSent(service.Requests[1], "GET", "/pools/pool1/nodes",
                    query: new Dictionary<string, string> { { "$skiptoken", "page2" } }, apiVersion: ApiVersion(onTrack2));
            }

            Assert.Equal(nodesWritten, output.Select(o => Assert.IsType<PSComputeNode>(o).Id).ToArray());
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchComputeNodeOfAPoolReadFromTheServiceSendsThePoolId(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1/nodes", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ " + NodeFromTheService("node1") + " ] }"))
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService());
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));

            List<object> output = service.Run(new GetBatchComputeNodeCommand { Pool = pool, Filter = "state eq 'idle'" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes",
                    query: new Dictionary<string, string> { { "$filter", "state eq 'idle'" } }, apiVersion: ApiVersion(onTrack2)));
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(output));
            Assert.Equal(("node1", "10.0.0.4", true), (node.Id, node.IPAddress, node.IsDedicated));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void APoolOrANodeReadWithoutItsIdIsTheSameError(bool onTrack2)
        {
            // As in Get-AzBatchPool -Select state | Get-AzBatchComputeNode, and in
            // Get-AzBatchComputeNode pool1 -Select state | Restart-AzBatchComputeNode.
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1/nodes", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'state': 'idle' } ] }"))
                .On("GET /pools", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'state': 'active' } ] }"));
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Select = "state" })));
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Select = "state" })));

            ValidationException noPoolId = Assert.Throws<ValidationException>(() => service.Run(new GetBatchComputeNodeCommand { Pool = pool }));
            ValidationException noNodeId = Assert.Throws<ValidationException>(() => service.Run(new RestartBatchComputeNodeCommand { ComputeNode = node }));

            Assert.Equal(("poolId", "nodeId"), (noPoolId.Target, noNodeId.Target));
            // Only the two reads.
            Dictionary<string, string> select = new Dictionary<string, string> { { "$select", "state" } };
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools", query: select),
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes", query: select, apiVersion: ApiVersion(onTrack2)));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchRemoteLoginSettingSendsTheGetAndWritesTheSettings(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /pools/pool1/nodes/node1/remoteloginsettings", HttpStatusCode.OK,
                FakeBatchService.Json("{ 'remoteLoginIPAddress': '203.0.113.10', 'remoteLoginPort': 50000 }"));

            List<object> output = service.Run(new GetBatchComputeNodeRemoteLoginSettingCommand { PoolId = "pool1", ComputeNodeId = "node1" });

            service.AssertOnlyRequest("GET", "/pools/pool1/nodes/node1/remoteloginsettings");
            PSRemoteLoginSettings settings = Assert.IsType<PSRemoteLoginSettings>(Assert.Single(output));
            Assert.Equal(("203.0.113.10", 50000), (settings.IPAddress, settings.Port));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchComputeNodeExtensionByNameSendsTheSelect(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("GET", "/pools/pool1/nodes/node1/extensions/script",
                query: new Dictionary<string, string> { { "$select", "provisioningState,vmExtension" } });
            PSNodeVMExtension extension = Assert.IsType<PSNodeVMExtension>(Assert.Single(output));
            Assert.Equal(("Succeeded", "script", "CustomScript"), (extension.ProvisioningState, extension.VmExtension.Name, extension.VmExtension.Type));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchComputeNodeExtensionListsTheExtensionsOfANodeInAPoolReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1/nodes/node1/extensions", HttpStatusCode.OK,
                    FakeBatchService.Json("{ 'value': [ " + ExtensionFromTheService("script") + ", " + ExtensionFromTheService("monitor") + " ] }"))
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService());
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));

            List<object> output = service.Run(new GetBatchComputeNodeExtensionCommand { Pool = pool, ComputeNodeId = "node1" });

            // Only the pool's ID is used, so it doesn't matter which SDK read the pool.
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1/extensions", apiVersion: ApiVersion(onTrack2)));
            Assert.Equal(new[] { "script", "monitor" }, output.Select(e => Assert.IsType<PSNodeVMExtension>(e).VmExtension.Name));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1, 1, new[] { "script" }, false)]
        [InlineData(1, 1, new[] { "script" }, true)]
        [InlineData(0, 2, new[] { "script", "monitor", "health" }, false)]
        [InlineData(0, 2, new[] { "script", "monitor", "health" }, true)]
        public void GetBatchComputeNodeExtensionSendsNeitherTheMaxCountNorTheSelectForAList(int maxCount, int pagesRead, string[] extensionsWritten, bool onTrack2)
        {
            // -Select only counts together with -Name.
            service.Context.OnTrack2 = onTrack2;
            string nextLink = FakeBatchService.AccountUrl + "/pools/pool1/nodes/node1/extensions?api-version=" + ApiVersion(onTrack2) + "&$skiptoken=page2";
            service.Handler.OnPages("GET /pools/pool1/nodes/node1/extensions",
                FakeBatchService.Json("{ 'value': [ " + ExtensionFromTheService("script") + ", " + ExtensionFromTheService("monitor") + " ], 'odata.nextLink': '" + nextLink + "' }"),
                FakeBatchService.Json("{ 'value': [ " + ExtensionFromTheService("health") + " ] }"));

            List<object> output = service.Run(new GetBatchComputeNodeExtensionCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                Select = "provisioningState",
                MaxCount = maxCount,
            });

            Assert.Equal(pagesRead, service.Requests.Count);
            FakeBatchService.AssertSent(service.Requests[0], "GET", "/pools/pool1/nodes/node1/extensions", apiVersion: ApiVersion(onTrack2));
            if (pagesRead > 1)
            {
                FakeBatchService.AssertSent(service.Requests[1], "GET", "/pools/pool1/nodes/node1/extensions",
                    query: new Dictionary<string, string> { { "$skiptoken", "page2" } }, apiVersion: ApiVersion(onTrack2));
            }

            Assert.Equal(extensionsWritten, output.Select(e => Assert.IsType<PSNodeVMExtension>(e).VmExtension.Name));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchComputeNode", "/pools/pool1/nodes", false)]
        [InlineData("Get-AzBatchComputeNode", "/pools/pool1/nodes", true)]
        [InlineData("Get-AzBatchComputeNodeExtension", "/pools/pool1/nodes/node1/extensions", false)]
        [InlineData("Get-AzBatchComputeNodeExtension", "/pools/pool1/nodes/node1/extensions", true)]
        public void AnEmptyPageWritesNothingAndTheNextOneIsRead(string name, string path, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            string nextLink = FakeBatchService.AccountUrl + path + "?api-version=" + ApiVersion(onTrack2) + "&$skiptoken=page";
            service.Handler.OnPages("GET " + path,
                FakeBatchService.Json("{ 'value': [], 'odata.nextLink': '" + nextLink + "2' }"),
                FakeBatchService.Json("{ 'value': [ {} ], 'odata.nextLink': '" + nextLink + "3' }"),
                FakeBatchService.Json("{ 'value': [] }"));

            Assert.Single(service.Run(NewCmdlet(name)));

            Assert.Equal(new[] { null, "page2", "page3" }, service.Requests.Select(r => QueryValue(r, "$skiptoken")));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, "2026-11-30T08:00:00Z", "2026-11-30T09:30:00Z")]
        [InlineData(true, "2026-11-30T08:00:00.0000000Z", "2026-11-30T09:30:00.0000000Z")]
        public void StartBatchComputeNodeServiceLogUploadSendsTheContainerAndTimeRangeAndWritesTheResult(bool onTrack2, string sentStartTime, string sentEndTime)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK, LogUploadResult());

            List<object> output = service.Run(new StartBatchComputeNodeServiceLogUploadCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                ContainerUrl = ContainerUrl,
                StartTime = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc),
                EndTime = new DateTime(2026, 11, 30, 9, 30, 0, DateTimeKind.Utc),
            });

            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/uploadbatchservicelogs",
                body: "{ 'containerUrl': '" + ContainerUrl + "', 'startTime': '" + sentStartTime + "', 'endTime': '" + sentEndTime + "' }");
            PSStartComputeNodeServiceLogUploadResult result = Assert.IsType<PSStartComputeNodeServiceLogUploadResult>(Assert.Single(output));
            Assert.Equal(("pool1/node1/00000000-0000-0000-0000-000000000001", 3), (result.VirtualDirectoryName, result.NumberOfFilesUploaded));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        // .NET would write this URL without the port, and the host in lower case.
        [InlineData("https://FakeAccount.blob.core.windows.net:443/logs?sv=2025-01-05&sp=w&sig=FAKE%2bFAKE%3d", false)]
        [InlineData("https://FakeAccount.blob.core.windows.net:443/logs?sv=2025-01-05&sp=w&sig=FAKE%2bFAKE%3d", true)]
        // Batch checks the URL, not the cmdlet.
        [InlineData("fakeaccount/logs", false)]
        [InlineData("fakeaccount/logs", true)]
        public void StartBatchComputeNodeServiceLogUploadSendsTheContainerUrlAsTyped(string containerUrl, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK, LogUploadResult());

            // [DateTime]'2026-11-30 08:00' has no time zone, and counts as UTC.
            service.Run(new StartBatchComputeNodeServiceLogUploadCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                ContainerUrl = containerUrl,
                StartTime = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Unspecified),
            });

            string sentStartTime = onTrack2 ? "2026-11-30T08:00:00.0000000Z" : "2026-11-30T08:00:00Z";
            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/uploadbatchservicelogs",
                body: "{ 'containerUrl': '" + containerUrl + "', 'startTime': '" + sentStartTime + "' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void StartBatchComputeNodeServiceLogUploadSendsLocalTimesInUtcAndWritesACountOfZero(bool onTrack2)
        {
            // A time from Get-Date is a local one. The difference only shows where the local time zone isn't UTC, as on our dev
            // machines (CI may run in UTC). Both SDKs send a time with 7 decimals as the same text.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK,
                FakeBatchService.Json("{ 'virtualDirectoryName': 'pool1/node1/none', 'numberOfFilesUploaded': 0 }"));
            DateTime startTime = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Local).AddTicks(1234567);
            DateTime endTime = startTime.AddHours(1);

            List<object> output = service.Run(new StartBatchComputeNodeServiceLogUploadCommand
            {
                PoolId = "pool1",
                ComputeNodeId = "node1",
                ContainerUrl = ContainerUrl,
                StartTime = startTime,
                EndTime = endTime,
            });

            service.AssertOnlyRequest("POST", "/pools/pool1/nodes/node1/uploadbatchservicelogs",
                body: "{ 'containerUrl': '" + ContainerUrl + "', 'startTime': '" + startTime.ToUniversalTime().ToString("o") + "', 'endTime': '" + endTime.ToUniversalTime().ToString("o") + "' }");
            Assert.Equal(0, Assert.IsType<PSStartComputeNodeServiceLogUploadResult>(Assert.Single(output)).NumberOfFilesUploaded);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, "2026-11-30T08:30:00Z")]
        [InlineData(true, "2026-11-30T08:30:00.0000000Z")]
        public void StartBatchComputeNodeServiceLogUploadOfANodeReadFromTheServiceWithoutAnEndTimeSendsOnlyTheStartTime(bool onTrack2, string sentStartTime)
        {
            service.Context.OnTrack2 = onTrack2;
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
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1", apiVersion: ApiVersion(onTrack2)),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/uploadbatchservicelogs",
                    body: "{ 'containerUrl': '" + ContainerUrl + "', 'startTime': '" + sentStartTime + "' }", apiVersion: ApiVersion(onTrack2)));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchRemoteLoginSetting", "GET /pools/pool1/nodes/node1/remoteloginsettings", HttpStatusCode.OK)]
        [InlineData("New-AzBatchComputeNodeUser", "POST /pools/pool1/nodes/node1/users", HttpStatusCode.Created)]
        [InlineData("Remove-AzBatchComputeNode", "POST /pools/pool1/removenodes", HttpStatusCode.Accepted)]
        [InlineData("Start-AzBatchComputeNodeServiceLogUpload", "POST /pools/pool1/nodes/node1/uploadbatchservicelogs", HttpStatusCode.OK)]
        public void EachNodeGoesToItsOwnAccountThroughTheSdkThatReadIt(string name, string request, HttpStatusCode status)
        {
            // Three nodes from three accounts in one pipe, each from another pool and with another ID. A node keeps the account it
            // was read from. -BatchContext can be for another one.
            using (FakeBatchService account1 = new FakeBatchService(testOutput, onTrack2: true))
            using (FakeBatchService account2 = new FakeBatchService(testOutput, onTrack2: false))
            using (FakeBatchService account3 = new FakeBatchService(testOutput, onTrack2: true))
            {
                FakeBatchService[] accounts = { account1, account2, account3 };
                // For pool1 and node1, for pool2 and node2, and so on.
                string[] requests = { request, request.Replace('1', '2'), request.Replace('1', '3') };
                PSComputeNode[] nodes = new PSComputeNode[accounts.Length];
                for (int i = 0; i < accounts.Length; i++)
                {
                    string poolId = "pool" + (i + 1);
                    string nodeId = "node" + (i + 1);
                    string answer = NodeFromTheService(nodeId, poolId);
                    bool fromList = i == 2;
                    string readPath = "/pools/" + poolId + "/nodes" + (fromList ? string.Empty : "/" + nodeId);
                    accounts[i].Handler
                        .On(requests[i], status, "{}")
                        .On("GET " + readPath, HttpStatusCode.OK, fromList ? "{\"value\":[" + answer + "]}" : answer);
                    GetBatchComputeNodeCommand read = new GetBatchComputeNodeCommand { PoolId = poolId, Id = fromList ? null : nodeId };
                    nodes[i] = Assert.IsType<PSComputeNode>(Assert.Single(accounts[i].Run(read)));
                    FakeBatchService.AssertSent(Assert.Single(accounts[i].Requests), "GET", readPath, apiVersion: ApiVersion(accounts[i].Context.OnTrack2));
                }

                BatchObjectModelCmdletBase cmdlet = NewCmdlet(name, nodes[0]);
                service.Context.OnTrack2 = true;
                foreach (PSComputeNode node in nodes)
                {
                    // As PowerShell does for each object from the pipe.
                    cmdlet.GetType().GetProperty("ComputeNode").SetValue(cmdlet, node);
                    service.Run(cmdlet);
                }

                Assert.Empty(service.Requests);
                for (int i = 0; i < accounts.Length; i++)
                {
                    // The read, and the one call for its node.
                    Assert.Equal(2, accounts[i].Requests.Count);
                    RecordedRequest sent = accounts[i].Requests[1];
                    Assert.Equal(requests[i], sent.Method + " " + FakeBatchService.Path(sent));
                    accounts[i].AssertApiVersion(sent);
                    if (name == "Remove-AzBatchComputeNode")
                    {
                        FakeBatchService.AssertJson("[ 'node" + (i + 1) + "' ]", FakeBatchService.Body(sent)["nodeList"]);
                    }
                }
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchRemoteLoginSetting")]
        [InlineData("New-AzBatchComputeNodeUser")]
        [InlineData("Remove-AzBatchComputeNode")]
        [InlineData("Start-AzBatchComputeNodeServiceLogUpload")]
        public void NothingIsSentForANodeReadBeforeAKeySwitch(string name)
        {
            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, account =>
            {
                account.Handler.On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, NodeFromTheService("node1"));
                return Assert.Single(account.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1" }));
            }, node => NewCmdlet(name, (PSComputeNode)node));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListStopsAfterAKeySwitch()
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, "/pools/pool1/nodes",
                (account, maxCount) => new GetBatchComputeNodeCommand { PoolId = "pool1", MaxCount = maxCount });
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, "/pools/pool1/nodes/node1/extensions",
                (account, maxCount) => new GetBatchComputeNodeExtensionCommand { PoolId = "pool1", ComputeNodeId = "node1", MaxCount = maxCount },
                ExtensionFromTheService("script"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ANodeFromTrack2AlsoWorksWithWhatStaysOnTrack1()
        {
            service.Context.OnTrack2 = true;
            service.Handler
                .On("POST /pools/pool1/nodes/node1/reboot", HttpStatusCode.Accepted)
                .On("GET /pools/pool1/nodes/node1/files", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [] }"))
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, NodeFromTheService("node1"));
            PSComputeNode node = GetNode("node1");

            // Only the unnamed reboot option and the .NET call need the Track 1 node inside it.
            using (FakeBatchService otherAccount = new FakeBatchService(testOutput, onTrack2: true))
            {
                Assert.Empty(otherAccount.Run(new GetBatchNodeFileCommand { ComputeNode = node }));
                otherAccount.Run(new RestartBatchComputeNodeCommand { ComputeNode = node, RebootOption = (ComputeNodeRebootOption)99 });
                new BatchClient().RebootComputeNode(new RebootComputeNodeParameters(otherAccount.Context, null, null, node));

                Assert.Empty(otherAccount.Requests);
            }

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1", apiVersion: FakeBatchService.Track2ApiVersion),
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1/files",
                    query: new Dictionary<string, string> { { "recursive", "false" } }, apiVersion: FakeBatchService.Track2ApiVersion),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/reboot", body: "{ 'nodeRebootOption': 99 }", apiVersion: FakeBatchService.Track1ApiVersion),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/nodes/node1/reboot", apiVersion: FakeBatchService.Track1ApiVersion));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchComputeNode")]
        [InlineData("Get-AzBatchComputeNode -Id")]
        [InlineData("Get-AzBatchRemoteLoginSetting")]
        [InlineData("Get-AzBatchComputeNodeExtension")]
        [InlineData("Get-AzBatchComputeNodeExtension -Name")]
        [InlineData("New-AzBatchComputeNodeUser")]
        [InlineData("Set-AzBatchComputeNodeUser")]
        [InlineData("Start-AzBatchComputeNodeServiceLogUpload")]
        public void AnErrorIsTheSameOnBothSdks(string name)
        {
            FakeBatchService.AssertSameError(testOutput, () => NewCmdlet(name));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("New-AzBatchComputeNodeUser", HttpStatusCode.Created, null)]
        [InlineData("Set-AzBatchComputeNodeUser", HttpStatusCode.OK, null)]
        [InlineData("Remove-AzBatchComputeNode", HttpStatusCode.Accepted, null)]
        [InlineData("Start-AzBatchComputeNodeServiceLogUpload", HttpStatusCode.OK, "{\"virtualDirectoryName\":\"pool1/node1/1\",\"numberOfFilesUploaded\":3}")]
        public void ARequestIsSentOnceMoreIfItsAnswerGotLost(string name, HttpStatusCode status, string answer)
        {
            FakeBatchService.AssertSameRetry(testOutput, () => NewCmdlet(name), status, answer);
            // Batch might have carried out the first request and refuse the second one.
            FakeBatchService.AssertSameRetry(testOutput, () => NewCmdlet(name), HttpStatusCode.Conflict,
                "{\"code\":\"TestConflict\",\"message\":{\"lang\":\"en-US\",\"value\":\"Not now.\"}}");
        }

        /// <summary>
        /// A cmdlet for the given node, or for node1 of pool1 by its ID.
        /// </summary>
        private static BatchObjectModelCmdletBase NewCmdlet(string name, PSComputeNode node = null)
        {
            string poolId = node == null ? "pool1" : null;
            string nodeId = node == null ? "node1" : null;
            // Both SDKs send a time with 7 decimals as the same text.
            DateTime time = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc).AddTicks(1234567);
            switch (name)
            {
                case "Get-AzBatchComputeNode":
                    return new GetBatchComputeNodeCommand { PoolId = poolId, Filter = "state eq 'idle'" };
                case "Get-AzBatchComputeNode -Id":
                    return new GetBatchComputeNodeCommand { PoolId = poolId, Id = nodeId };
                case "Get-AzBatchRemoteLoginSetting":
                    return new GetBatchComputeNodeRemoteLoginSettingCommand { PoolId = poolId, ComputeNodeId = nodeId, ComputeNode = node };
                case "Get-AzBatchComputeNodeExtension":
                    return new GetBatchComputeNodeExtensionCommand { PoolId = poolId, ComputeNodeId = nodeId };
                case "Get-AzBatchComputeNodeExtension -Name":
                    return new GetBatchComputeNodeExtensionCommand { PoolId = poolId, ComputeNodeId = nodeId, Name = "script" };
                case "New-AzBatchComputeNodeUser":
                    return new NewBatchComputeNodeUserCommand
                    {
                        PoolId = poolId,
                        ComputeNodeId = nodeId,
                        ComputeNode = node,
                        Name = "user1",
                        Password = "not-a-real-password".ConvertToSecureString(),
                        ExpiryTime = time,
                        IsAdmin = true,
                    };
                case "Set-AzBatchComputeNodeUser":
                    return new SetBatchComputeNodeUserCommand
                    {
                        PoolId = poolId,
                        ComputeNodeId = nodeId,
                        Name = "user1",
                        Password = "not-a-real-password".ConvertToSecureString(),
                        ExpiryTime = time,
                    };
                case "Remove-AzBatchComputeNode":
                case "Remove-AzBatchComputeNode -Force":
                    return new RemoveBatchComputeNodeCommand
                    {
                        PoolId = poolId,
                        Ids = node == null ? new[] { nodeId } : null,
                        ComputeNode = node,
                        DeallocationOption = ComputeNodeDeallocationOption.Terminate,
                        ResizeTimeout = TimeSpan.FromMinutes(30),
                        Force = name.EndsWith("-Force", StringComparison.Ordinal),
                    };
                case "Start-AzBatchComputeNodeServiceLogUpload":
                    return new StartBatchComputeNodeServiceLogUploadCommand
                    {
                        PoolId = poolId,
                        ComputeNodeId = nodeId,
                        ComputeNode = node,
                        ContainerUrl = ContainerUrl,
                        StartTime = time,
                        EndTime = time.AddHours(1),
                    };
                default:
                    throw new ArgumentException(name);
            }
        }

        private static string ApiVersion(bool onTrack2)
        {
            return onTrack2 ? FakeBatchService.Track2ApiVersion : FakeBatchService.Track1ApiVersion;
        }

        /// <summary>
        /// The value of a query parameter, or null if the request doesn't have it.
        /// </summary>
        private static string QueryValue(RecordedRequest request, string name)
        {
            return FakeBatchService.Query(request).SingleOrDefault(p => p.Key == name).Value;
        }

        private PSComputeNode GetNode(string id)
        {
            return Assert.IsType<PSComputeNode>(Assert.Single(service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = id })));
        }

        /// <summary>
        /// A compute node, as the service returns it.
        /// </summary>
        private static string NodeFromTheService(string id, string poolId = "pool1")
        {
            return FakeBatchService.Json(@"{
                'id': '" + id + @"',
                'url': 'https://account.westus.batch.azure.com/pools/" + poolId + "/nodes/" + id + @"',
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
