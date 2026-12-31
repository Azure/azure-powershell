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
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Jobs
{
    /// <summary>
    /// The jobs that Get-AzBatchJob reads and Set-AzBatchJob saves.
    /// </summary>
    public class JobReadAndSaveTests : Track2ReadAndSaveTests
    {
        public JobReadAndSaveTests(ITestOutputHelper testOutput) : base(testOutput)
        {
        }

        protected override Kind Objects { get; } = new Kind
        {
            ListPath = "/jobs",
            IdName = "jobId",
            Json = "{ " + Header + ", 'previousState': 'enabling', 'previousStateTransitionTime': '2026-11-30T08:00:30Z', " + JobSettings + ", 'stats': " + TaskStatistics + @",
                'executionInfo': { 'startTime': '2026-11-30T08:00:00Z', 'endTime': '2026-11-30T09:00:00Z', 'poolId': 'pool1', 'terminateReason': 'done',
                    'schedulingError': { 'category': 'usererror', 'code': 'code1', 'message': 'No pool', 'details': [ { 'name': 'a', 'value': 'b' } ] } } }",
            NotShown = item => new object[] { ((PSCloudJob)item).omObject.PoolInformation },
            Change = item => ((PSCloudJob)item).Priority = 5,
            NewGet = (id, maxCount) => new GetBatchJobCommand { Id = id, MaxCount = maxCount },
            NewSet = item => new SetBatchJobCommand { Job = (PSCloudJob)item },
            SetInput = (set, item) => ((SetBatchJobCommand)set).Job = (PSCloudJob)item,
            SaveFromDotNet = (context, item) => new BatchClient().UpdateJob(context, (PSCloudJob)item),
        };
    }
}
