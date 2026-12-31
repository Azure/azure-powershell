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
using System;
using System.Linq;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        internal static bool CanCreateJobSchedule(NewJobScheduleParameters schedule)
        {
            PSJobSpecification job = schedule.JobSpecification;
            return schedule.Schedule != null && job != null && CanMapJobTasks(job.JobManagerTask, job.JobPreparationTask, job.JobReleaseTask)
                && job.PoolInformation != null && CanMapPoolInformation(job.PoolInformation)
                && (job.NetworkConfiguration == null || job.NetworkConfiguration.SubnetId != null)
                && Track2Enums.HasName(job.OnAllTasksComplete) && Track2Enums.HasName(job.OnTaskFailure)
                && CanMapJobMetadata(schedule.Metadata) && CanMapJobMetadata(job.Metadata);
        }

        internal static T2.BatchJobScheduleCreateOptions ToTrack2(NewJobScheduleParameters schedule)
        {
            var result = new T2.BatchJobScheduleCreateOptions(schedule.JobScheduleId, ToTrack2(schedule.Schedule), ToTrack2(schedule.JobSpecification))
            {
                DisplayName = schedule.DisplayName,
            };
            SetMetadata(result.Metadata, schedule.Metadata);
            return result;
        }

        private static T2.BatchJobScheduleConfiguration ToTrack2(PSSchedule schedule)
        {
            return new T2.BatchJobScheduleConfiguration
            {
                DoNotRunBefore = schedule.DoNotRunUntil.HasValue ? ToDateTimeOffset(schedule.DoNotRunUntil.Value) : (DateTimeOffset?)null,
                DoNotRunAfter = schedule.DoNotRunAfter.HasValue ? ToDateTimeOffset(schedule.DoNotRunAfter.Value) : (DateTimeOffset?)null,
                StartWindow = schedule.StartWindow,
                RecurrenceInterval = schedule.RecurrenceInterval,
            };
        }

        private static T2.BatchJobSpecification ToTrack2(PSJobSpecification job)
        {
            Utils.Utils.JobSpecificationSyncCollections(job);
            PSJobNetworkConfiguration network = job.NetworkConfiguration;
            var result = new T2.BatchJobSpecification(ToTrack2(job.PoolInformation))
            {
                DisplayName = job.DisplayName,
                Priority = job.Priority,
                MaxParallelTasks = job.MaxParallelTasks,
                AllowTaskPreemption = job.AllowTaskPreemption,
                UsesTaskDependencies = job.UsesTaskDependencies,
                AllTasksCompleteMode = Track2Enums.ToTrack2OrNull<T2.BatchAllTasksCompleteMode>(job.OnAllTasksComplete),
                TaskFailureMode = Track2Enums.ToTrack2OrNull<T2.BatchTaskFailureMode>(job.OnTaskFailure),
                NetworkConfiguration = network == null ? null : new T2.BatchJobNetworkConfiguration(network.SubnetId)
                {
                    SkipWithdrawFromVnet = network.SkipWithdrawFromVNet,
                },
                Constraints = ToTrack2(job.Constraints),
                JobManagerTask = ToTrack2(job.JobManagerTask),
                JobPreparationTask = ToTrack2(job.JobPreparationTask),
                JobReleaseTask = ToTrack2(job.JobReleaseTask),
            };
            SetList(result.CommonEnvironmentSettings, job.omObject.CommonEnvironmentSettings
                ?.Select(setting => new T2.EnvironmentSetting(setting.Name) { Value = setting.Value }));
            SetList(result.Metadata, job.omObject.Metadata?.Select(item => new T2.BatchMetadataItem(item.Name, item.Value)));
            return result;
        }

        internal static void FreezeJobScheduleSettings(NewJobScheduleParameters schedule)
        {
            FreezeTrack1Settings(schedule.Schedule.omObject);
            FreezeTrack1Settings(schedule.JobSpecification.omObject);
        }
    }
}
