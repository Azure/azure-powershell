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
using System.Collections;
using System.Linq;
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        internal static bool CanCreateJob(NewJobParameters job)
        {
            return CanMapJobTasks(job.JobManagerTask, job.JobPreparationTask, job.JobReleaseTask)
                && job.PoolInformation != null && CanMapPoolInformation(job.PoolInformation)
                && Track2Enums.HasName(job.OnAllTasksComplete) && Track2Enums.HasName(job.OnTaskFailure)
                && CanMapJobMetadata(job.Metadata);
        }

        // Track 1 sends just the name for a null metadata value. Track 2 requires both name and value.
        private static bool CanMapJobMetadata(IDictionary metadata)
        {
            return metadata == null || Entries(metadata).All(entry => entry.Value != null);
        }

        internal static T2.BatchJobCreateOptions ToTrack2(NewJobParameters job)
        {
            // These writes also preserve the error when a task belongs to a job already read or submitted.
            Utils.Utils.JobManagerTaskSyncCollections(job.JobManagerTask);
            Utils.Utils.JobPreparationTaskSyncCollections(job.JobPreparationTask);
            Utils.Utils.JobReleaseTaskSyncCollections(job.JobReleaseTask);
            Utils.Utils.PoolInformationSyncCollections(job.PoolInformation);

            var result = new T2.BatchJobCreateOptions(job.JobId, ToTrack2(job.PoolInformation))
            {
                DisplayName = job.DisplayName,
                Priority = job.Priority,
                Constraints = ToTrack2(job.Constraints),
                UsesTaskDependencies = job.UsesTaskDependencies,
                JobManagerTask = ToTrack2(job.JobManagerTask),
                JobPreparationTask = ToTrack2(job.JobPreparationTask),
                JobReleaseTask = ToTrack2(job.JobReleaseTask),
                AllTasksCompleteMode = Track2Enums.ToTrack2OrNull<T2.BatchAllTasksCompleteMode>(job.OnAllTasksComplete),
                TaskFailureMode = Track2Enums.ToTrack2OrNull<T2.BatchTaskFailureMode>(job.OnTaskFailure),
            };
            SetList(result.CommonEnvironmentSettings, Entries(job.CommonEnvironmentSettings)
                ?.Select(item => new T2.EnvironmentSetting(item.Key.ToString()) { Value = item.Value?.ToString() }));
            SetMetadata(result.Metadata, job.Metadata);
            return result;
        }

        private static T2.BatchJobConstraints ToTrack2(PSJobConstraints constraints)
        {
            return constraints == null ? null : new T2.BatchJobConstraints
            {
                MaxWallClockTime = constraints.MaxWallClockTime,
                MaxTaskRetryCount = constraints.MaxTaskRetryCount,
            };
        }

        // CloudJob.Commit freezes the attached objects before the call, even if the service rejects it.
        // A JobSpecification holds the same inputs without creating a Track 1 account client.
        internal static void FreezeJobSettings(NewJobParameters job)
        {
            FreezeTrack1Settings(new T1.JobSpecification
            {
                Constraints = job.Constraints?.omObject,
                JobManagerTask = job.JobManagerTask?.omObject,
                JobPreparationTask = job.JobPreparationTask?.omObject,
                JobReleaseTask = job.JobReleaseTask?.omObject,
                PoolInformation = job.PoolInformation?.omObject,
            });
        }
    }
}
