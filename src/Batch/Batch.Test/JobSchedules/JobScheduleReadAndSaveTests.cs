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

namespace Microsoft.Azure.Commands.Batch.Test.JobSchedules
{
    /// <summary>
    /// The job schedules that Get-AzBatchJobSchedule reads and Set-AzBatchJobSchedule saves.
    /// </summary>
    public class JobScheduleReadAndSaveTests : Track2ReadAndSaveTests
    {
        public JobScheduleReadAndSaveTests(ITestOutputHelper testOutput) : base(testOutput)
        {
        }

        protected override Kind Objects { get; } = new Kind
        {
            ListPath = "/jobschedules",
            IdName = "jobScheduleId",
            Json = "{ " + Header + ", 'previousState': 'disabled', 'previousStateTransitionTime': '2026-11-30T08:00:30Z', 'displayName': 'Schedule 1'"
                + ", 'schedule': { 'doNotRunUntil': '2026-12-02T08:00:00Z', 'doNotRunAfter': '2026-12-31T08:00:00.1234567Z', 'startWindow': 'PT1H', 'recurrenceInterval': 'P1D' }"
                + ", 'jobSpecification': { " + JobSettings + " }, 'metadata': " + Metadata + ", 'stats': " + TaskStatistics
                + ", 'executionInfo': { 'nextRunTime': '2026-12-02T08:00:00Z', 'endTime': '2026-12-31T08:00:00Z', 'recentJob': { 'id': 'item1:job-1', 'url': 'https://account.westus.batch.azure.com/jobs/item1:job-1' } } }",
            NotShown = item => new object[] { ((PSCloudJobSchedule)item).omObject.JobSpecification },
            Change = item => ((PSCloudJobSchedule)item).JobSpecification.Priority = 5,
            NewGet = (id, maxCount) => new GetBatchJobScheduleCommand { Id = id, MaxCount = maxCount },
            NewSet = item => new SetBatchJobScheduleCommand { JobSchedule = (PSCloudJobSchedule)item },
            SetInput = (set, item) => ((SetBatchJobScheduleCommand)set).JobSchedule = (PSCloudJobSchedule)item,
            SaveFromDotNet = (context, item) => new BatchClient().UpdateJobSchedule(context, (PSCloudJobSchedule)item),
        };
    }
}
