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
using System.Net;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Pools
{
    /// <summary>
    /// The pools that Get-AzBatchPool reads and Set-AzBatchPool saves.
    /// </summary>
    public class PoolReadAndSaveTests : Track2ReadAndSaveTests
    {
        public PoolReadAndSaveTests(ITestOutputHelper testOutput) : base(testOutput)
        {
        }

        protected override Kind Objects { get; } = new Kind
        {
            ListPath = "/pools",
            SaveMethod = "POST",
            SavePath = "/updateproperties",
            SaveAnswer = HttpStatusCode.NoContent,
            IdName = "poolId",
            Json = "{ " + Header + ", " + PoolSettings + @",
                'allocationState': 'resizing', 'allocationStateTransitionTime': '2026-11-30T08:05:00Z', 'currentDedicatedNodes': 1, 'currentLowPriorityNodes': 0, 'currentNodeCommunicationMode': 'classic',
                'identity': { 'type': 'UserAssigned', 'userAssignedIdentities': [ { 'resourceId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity1',
                    'clientId': '11111111-1111-1111-1111-111111111111', 'principalId': '22222222-2222-2222-2222-222222222222' } ] },
                'resizeErrors': [ { 'code': 'AllocationTimedOut', 'message': 'Too slow', 'values': [ { 'name': 'a', 'value': 'b' } ] } ],
                'autoScaleRun': { 'timestamp': '2026-11-30T08:05:00Z', 'results': '$TargetDedicatedNodes=1', 'error': { 'code': 'code1', 'message': 'Wrong', 'values': [ { 'name': 'a', 'value': 'b' } ] } },
                'stats': { 'url': 'https://account.westus.batch.azure.com/pools/item1/stats', 'startTime': '2026-11-30T08:01:00Z', 'lastUpdateTime': '2026-11-30T08:10:00Z',
                    'usageStats': { 'startTime': '2026-11-30T08:01:00Z', 'lastUpdateTime': '2026-11-30T08:10:00Z', 'dedicatedCoreTime': 'PT1H30M' },
                    'resourceStats': { 'startTime': '2026-11-30T08:01:00Z', 'lastUpdateTime': '2026-11-30T08:10:00Z', 'avgCPUPercentage': 12.345678901234, 'avgMemoryGiB': 1.5, 'peakMemoryGiB': 3.75,
                        'avgDiskGiB': 10.25, 'peakDiskGiB': 20.5, 'diskReadIOps': 123456789012, 'diskWriteIOps': 7, 'diskReadGiB': 0.1, 'diskWriteGiB': 0.2, 'networkReadGiB': 0.3, 'networkWriteGiB': 0.4 } } }",
            NotShown = item => new object[]
            {
                ((PSCloudPool)item).omObject.CertificateReferences,
                ((PSCloudPool)item).omObject.TargetNodeCommunicationMode,
                ((PSCloudPool)item).omObject.CurrentNodeCommunicationMode,
                ((PSCloudPool)item).omObject.ResourceTags,
            },
            Change = item => ((PSCloudPool)item).StartTask.CommandLine = "changed.sh",
            NewGet = (id, maxCount) => new GetBatchPoolCommand { Id = id, MaxCount = maxCount },
            NewSet = item => new SetBatchPoolCommand { Pool = (PSCloudPool)item },
            SetInput = (set, item) => ((SetBatchPoolCommand)set).Pool = (PSCloudPool)item,
            SaveFromDotNet = (context, item) => new BatchClient().UpdatePool(context, (PSCloudPool)item),
        };
    }
}
