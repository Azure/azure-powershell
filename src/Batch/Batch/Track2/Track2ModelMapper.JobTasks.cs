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
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        private static bool CanMapJobTasks(PSJobManagerTask manager, PSJobPreparationTask preparation, PSJobReleaseTask release)
        {
            // The new SDK has no AuthenticationTokenSettings. Never silently drop it.
            return (manager == null || (manager.AuthenticationTokenSettings == null && manager.Id != null
                    && CanMapJobTask(manager.CommandLine, manager.ContainerSettings, manager.UserIdentity, manager.ResourceFiles)
                    && manager.ApplicationPackageReferences?.All(app => app?.ApplicationId != null) != false
                    && AllItems(manager.OutputFiles, CanMap)))
                && (preparation == null || CanMapJobTask(preparation.CommandLine, preparation.ContainerSettings, preparation.UserIdentity, preparation.ResourceFiles))
                && (release == null || CanMapJobTask(release.CommandLine, release.ContainerSettings, release.UserIdentity, release.ResourceFiles));
        }

        private static bool CanMapJobTask(string commandLine, PSTaskContainerSettings container, PSUserIdentity user, IList<PSResourceFile> files)
        {
            return commandLine != null && CanMap(container) && CanMap(user) && AllItems(files, CanMap);
        }

        private static T2.BatchJobManagerTask ToTrack2(PSJobManagerTask task)
        {
            if (task == null)
            {
                return null;
            }

            var result = new T2.BatchJobManagerTask(task.Id, task.CommandLine)
            {
                DisplayName = task.DisplayName,
                ContainerSettings = ToTrack2(task.ContainerSettings),
                Constraints = ToTrack2(task.Constraints),
                RequiredSlots = task.RequiredSlots,
                KillJobOnCompletion = task.KillJobOnCompletion,
                UserIdentity = ToTrack2(task.UserIdentity),
                RunExclusive = task.RunExclusive,
                AllowLowPriorityNode = task.AllowLowPriorityNode,
            };
            SetList(result.ApplicationPackageReferences, task.ApplicationPackageReferences?.Select(ToTrack2));
            SetList(result.OutputFiles, task.OutputFiles?.Select(ToTrack2));
            SetJobTaskCollections(result.ResourceFiles, result.EnvironmentSettings, task.omObject.ResourceFiles, task.omObject.EnvironmentSettings);
            return result;
        }

        private static T2.BatchJobPreparationTask ToTrack2(PSJobPreparationTask task)
        {
            if (task == null)
            {
                return null;
            }

            var result = new T2.BatchJobPreparationTask(task.CommandLine)
            {
                Id = task.Id,
                ContainerSettings = ToTrack2(task.ContainerSettings),
                Constraints = ToTrack2(task.Constraints),
                WaitForSuccess = task.WaitForSuccess,
                UserIdentity = ToTrack2(task.UserIdentity),
                RerunOnNodeRebootAfterSuccess = task.RerunOnComputeNodeRebootAfterSuccess,
            };
            SetJobTaskCollections(result.ResourceFiles, result.EnvironmentSettings, task.omObject.ResourceFiles, task.omObject.EnvironmentSettings);
            return result;
        }

        private static T2.BatchJobReleaseTask ToTrack2(PSJobReleaseTask task)
        {
            if (task == null)
            {
                return null;
            }

            var result = new T2.BatchJobReleaseTask(task.CommandLine)
            {
                Id = task.Id,
                ContainerSettings = ToTrack2(task.ContainerSettings),
                MaxWallClockTime = task.MaxWallClockTime,
                RetentionTime = task.RetentionTime,
                UserIdentity = ToTrack2(task.UserIdentity),
            };
            SetJobTaskCollections(result.ResourceFiles, result.EnvironmentSettings, task.omObject.ResourceFiles, task.omObject.EnvironmentSettings);
            return result;
        }

        // Use the synced values: ConvertResourceFile chooses one source, and the dictionary values are already strings.
        private static void SetJobTaskCollections(IList<T2.ResourceFile> targetFiles, IList<T2.EnvironmentSetting> targetSettings,
            IEnumerable<T1.ResourceFile> files, IEnumerable<T1.EnvironmentSetting> settings)
        {
            SetList(targetFiles, files?.Select(file => ToTrack2(new PSResourceFile(file))));
            SetList(targetSettings, settings?.Select(setting => new T2.EnvironmentSetting(setting.Name) { Value = setting.Value }));
        }
    }
}
