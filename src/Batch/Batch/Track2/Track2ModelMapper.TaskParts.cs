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
using Microsoft.Azure.Commands.Batch.Track2.Workarounds;
using System.Linq;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// What tasks have in common with subtasks and the tasks of a job (manager, preparation and release task). For a request,
    /// the constraints and output files. For the output, how a run went, in the classes that Track 1 reads the service's answer
    /// into.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        internal static T2.BatchTaskConstraints ToTrack2(PSTaskConstraints constraints)
        {
            return constraints == null ? null : new T2.BatchTaskConstraints
            {
                MaxWallClockTime = constraints.MaxWallClockTime,
                RetentionTime = constraints.RetentionTime,
                MaxTaskRetryCount = constraints.MaxTaskRetryCount,
            };
        }

        internal static T2.OutputFile ToTrack2(PSOutputFile file)
        {
            var destination = new T2.OutputFileDestination();
            PSOutputFileBlobContainerDestination blob = file.Destination.Container;
            if (blob != null)
            {
                destination.Container = new T2.OutputFileBlobContainerDestination(Track2Workarounds.ToExactUrl(blob.ContainerUrl))
                {
                    IdentityReference = ToTrack2(blob.IdentityReference),
                    Path = blob.Path,
                };
                // As on Track 1, headers set in PowerShell go out as [], and headers read from Batch with their values.
                SetList(destination.Container.UploadHeaders, blob.omObject.UploadHeaders?.Select(
                    header => new T2.OutputFileUploadHeader(header.Name) { Value = header.Value }));
            }

            return new T2.OutputFile(file.FilePattern, destination,
                new T2.OutputFileUploadConfig(Track2Enums.ToTrack2<T2.OutputFileUploadCondition>(file.UploadOptions.UploadCondition)));
        }

        /// <summary>
        /// Whether Track 2 can send this output file as Track 1 does. Track 2's classes refuse a missing value. Track 1 leaves the
        /// property out, and the service's error names it. So such a call stays on Track 1. Ask before anything is sent.
        /// </summary>
        internal static bool CanMap(PSOutputFile file)
        {
            PSOutputFileBlobContainerDestination blob = file?.Destination?.Container;
            return file?.FilePattern != null && file.Destination != null && file.UploadOptions != null
                && (blob == null || (blob.ContainerUrl != null && blob.IdentityReference?.ResourceId != string.Empty
                    && blob.omObject.UploadHeaders?.All(header => header.Name != null) != false))
                && Track2Enums.HasName(file.UploadOptions.UploadCondition);
        }

        private static bool CanMap(PSTaskContainerSettings settings, bool checkBindMounts = true)
        {
            return settings == null || (settings.ImageName != null && Track2Enums.HasName(settings.WorkingDirectory)
                && settings.Registry?.IdentityReference?.ResourceId != string.Empty
                && (!checkBindMounts || AllItems(settings.ContainerHostBatchBindMounts, mount => true)));
        }

        private static bool CanMap(PSUserIdentity identity)
        {
            return Track2Enums.HasName(identity?.AutoUser?.Scope) && Track2Enums.HasName(identity?.AutoUser?.ElevationLevel);
        }

        private static bool CanMap(PSResourceFile file)
        {
            return file.IdentityReference?.ResourceId != string.Empty;
        }

        internal static T1P.TaskExecutionResult? ToProtocol(T2.BatchTaskExecutionResult? result)
        {
            return ToProtocolEnum<T1P.TaskExecutionResult?>(result);
        }

        internal static T1P.TaskContainerExecutionInformation ToProtocol(T2.BatchTaskContainerExecutionInfo info)
        {
            return info == null ? null : new T1P.TaskContainerExecutionInformation(info.ContainerId, info.State, info.Error);
        }

        internal static T1P.TaskFailureInformation ToProtocol(T2.BatchTaskFailureInfo info)
        {
            return info == null ? null : new T1P.TaskFailureInformation(
                ToProtocolEnum<T1P.ErrorCategory>(info.Category), info.Code, info.Message,
                ToList(info.Details, pair => new T1P.NameValuePair(pair.Name, pair.Value)));
        }
    }
}
