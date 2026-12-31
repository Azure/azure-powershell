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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// The tasks that New-AzBatchTask adds, one or many.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        #region Can Track 2 send it?

        /// <summary>
        /// Whether Track 2 can send this task as Track 1 does. If not, the call stays on Track 1, decided before anything is sent.
        /// Track 1 can send authentication tokens, unnamed options and missing values that Track 2 refuses.
        /// </summary>
        internal static bool CanMap(NewTaskParameters task)
        {
            return task.AuthenticationTokenSettings == null && task.CommandLine != null
                && CanMap(task.AffinityInformation) && CanMap(task.ContainerSettings) && CanMap(task.DependsOn)
                && CanMap(task.ExitConditions) && CanMap(task.MultiInstanceSettings) && CanMap(task.UserIdentity)
                && AllItems(task.ApplicationPackageReferences, CanMap) && AllItems(task.OutputFiles, CanMap)
                && AllItems(task.ResourceFiles, CanMap);
        }

        /// <summary>
        /// The same for the tasks of New-AzBatchTask -Tasks. If one of them has to stay on Track 1, all of them do. There can be
        /// very many, so Ctrl+C ends this too.
        /// </summary>
        internal static bool CanMap(IEnumerable<PSCloudTask> tasks, CancellationToken stopToken)
        {
            bool canMap = tasks.All(task =>
            {
                stopToken.ThrowIfCancellationRequested();
                return CanMap(task);
            });
            // A stop during the last check must not start a Track 1 submission, which has no stop token.
            stopToken.ThrowIfCancellationRequested();
            return canMap;
        }

        private static bool CanMap(PSCloudTask task)
        {
            return task != null && task.AuthenticationTokenSettings == null && task.CommandLine != null
                && CanMap(task.AffinityInformation) && CanMap(task.ContainerSettings) && CanMap(task.DependsOn?.omObject)
                && CanMap(task.ExitConditions) && CanMap(task.MultiInstanceSettings) && CanMap(task.UserIdentity)
                && AllItems(task.ApplicationPackageReferences, CanMap) && AllItems(task.OutputFiles, CanMap)
                && AllItems(task.ResourceFiles, CanMap);
        }

        private static bool CanMap(PSAffinityInformation affinity)
        {
            return affinity == null || affinity.AffinityId != null;
        }

        private static bool CanMap(PSApplicationPackageReference reference)
        {
            return reference.ApplicationId != null;
        }

        private static bool CanMap(T1.TaskDependencies dependencies)
        {
            return AllItems(dependencies?.TaskIdRanges, range => true);
        }

        private static bool CanMap(PSExitConditions conditions)
        {
            return conditions == null || (CanMap(conditions.Default) && CanMap(conditions.FileUploadError) && CanMap(conditions.PreProcessingError)
                && AllItems(conditions.ExitCodes, item => item.ExitOptions != null && CanMap(item.ExitOptions))
                && AllItems(conditions.ExitCodeRanges, item => item.ExitOptions != null && CanMap(item.ExitOptions)));
        }

        private static bool CanMap(PSExitOptions options)
        {
            return options == null || (Track2Enums.HasName(options.JobAction) && Track2Enums.HasName(options.DependencyAction));
        }

        private static bool CanMap(PSMultiInstanceSettings settings)
        {
            return settings == null || (settings.CoordinationCommandLine != null && AllItems(settings.CommonResourceFiles, CanMap));
        }

        #endregion

        /// <summary>
        /// A task for a request, from the object that Track 1 would send. That object doesn't always have what the customer's PS
        /// objects show: the upload headers of an output file, for example, go out as an empty list.
        /// </summary>
        internal static T2.BatchTaskCreateOptions ToTrack2(T1.CloudTask track1Task)
        {
            // New PS objects show exactly what the Track 1 object has.
            PSCloudTask task = new PSCloudTask(track1Task);
            T2.BatchTaskCreateOptions track2 = new T2.BatchTaskCreateOptions(task.Id, task.CommandLine)
            {
                AffinityInfo = task.AffinityInformation == null ? null : new T2.BatchAffinityInfo(task.AffinityInformation.AffinityId),
                Constraints = ToTrack2(task.Constraints),
                ContainerSettings = ToTrack2(task.ContainerSettings),
                DependsOn = ToTrack2(track1Task.DependsOn),
                DisplayName = task.DisplayName,
                ExitConditions = ToTrack2(task.ExitConditions),
                MultiInstanceSettings = ToTrack2(task.MultiInstanceSettings),
                RequiredSlots = task.RequiredSlots,
                UserIdentity = ToTrack2(task.UserIdentity),
            };
            SetList(track2.ApplicationPackageReferences, task.ApplicationPackageReferences?.Select(ToTrack2));
            // Not from the PS object: its dictionary can't have a name twice, but Track 1's list can.
            SetList(track2.EnvironmentSettings, track1Task.EnvironmentSettings?.Select(setting => new T2.EnvironmentSetting(setting.Name) { Value = setting.Value }));
            SetList(track2.OutputFiles, task.OutputFiles?.Select(ToTrack2));
            SetList(track2.ResourceFiles, task.ResourceFiles?.Select(ToTrack2));
            return track2;
        }

        /// <summary>Both lists always go out, even an empty one, as with Track 1.</summary>
        private static T2.BatchTaskDependencies ToTrack2(T1.TaskDependencies dependencies)
        {
            if (dependencies == null)
            {
                return null;
            }

            T2.BatchTaskDependencies track2 = new T2.BatchTaskDependencies();
            SetList(track2.TaskIds, dependencies.TaskIds);
            SetList(track2.TaskIdRanges, dependencies.TaskIdRanges?.Select(range => new T2.BatchTaskIdRange(range.Start, range.End)));
            return track2;
        }

        private static T2.ExitConditions ToTrack2(PSExitConditions conditions)
        {
            if (conditions == null)
            {
                return null;
            }

            T2.ExitConditions track2 = new T2.ExitConditions
            {
                DefaultExitOptions = ToTrack2(conditions.Default),
                FileUploadError = ToTrack2(conditions.FileUploadError),
                PreProcessingError = ToTrack2(conditions.PreProcessingError),
            };
            SetList(track2.ExitCodes, conditions.ExitCodes?.Select(item => new T2.ExitCodeMapping(item.Code, ToTrack2(item.ExitOptions))));
            SetList(track2.ExitCodeRanges, conditions.ExitCodeRanges
                ?.Select(item => new T2.ExitCodeRangeMapping(item.Start, item.End, ToTrack2(item.ExitOptions))));
            return track2;
        }

        private static T2.ExitOptions ToTrack2(PSExitOptions options)
        {
            return options == null ? null : new T2.ExitOptions
            {
                DependencyAction = Track2Enums.ToTrack2OrNull<T2.DependencyAction>(options.DependencyAction),
                JobAction = Track2Enums.ToTrack2OrNull<T2.BatchJobActionKind>(options.JobAction),
            };
        }

        private static T2.MultiInstanceSettings ToTrack2(PSMultiInstanceSettings settings)
        {
            if (settings == null)
            {
                return null;
            }

            T2.MultiInstanceSettings track2 = new T2.MultiInstanceSettings(settings.CoordinationCommandLine) { NumberOfInstances = settings.NumberOfInstances };
            SetList(track2.CommonResourceFiles, settings.CommonResourceFiles?.Select(ToTrack2));
            return track2;
        }

        /// <summary>The service's result for one of many tasks, in the class that Track 1 reads it into.</summary>
        internal static T1P.TaskAddResult ToProtocol(T2.BatchTaskCreateResult result)
        {
            return new T1P.TaskAddResult(ToProtocolEnum<T1P.TaskAddStatus>(result.Status), result.TaskId, result.ETag?.ToString(),
                result.LastModified?.UtcDateTime, result.Location, ToProtocol(result.Error));
        }

        private static T1P.BatchError ToProtocol(T2.BatchError error)
        {
            return error == null ? null : new T1P.BatchError(error.Code,
                error.Message == null ? null : new T1P.ErrorMessage(error.Message.Lang, error.Message.Value),
                ToList(error.Values, item => new T1P.BatchErrorDetail(item.Key, item.Value)));
        }
    }
}
