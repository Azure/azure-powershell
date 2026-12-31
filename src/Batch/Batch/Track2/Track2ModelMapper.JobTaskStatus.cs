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
using System.Reflection;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        // Track 1's internal constructor builds the read-only task and failure details the PS properties expose.
        private static readonly ConstructorInfo JobTaskStatusFromProtocol = typeof(T1.JobPreparationAndReleaseTaskExecutionInformation)
            .GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.JobPreparationAndReleaseTaskExecutionInformation) }, null);

        internal static PSJobPreparationAndReleaseTaskExecutionInformation ToPS(T2.BatchJobPreparationAndReleaseTaskStatus status)
        {
            var protocol = new T1P.JobPreparationAndReleaseTaskExecutionInformation
            {
                PoolId = status.PoolId,
                NodeId = status.NodeId,
                NodeUrl = ToUrl(status.NodeUri),
                JobPreparationTaskExecutionInfo = ToProtocol(status.JobPreparationTaskExecutionInfo),
                JobReleaseTaskExecutionInfo = ToProtocol(status.JobReleaseTaskExecutionInfo),
            };
            return new PSJobPreparationAndReleaseTaskExecutionInformation(
                (T1.JobPreparationAndReleaseTaskExecutionInformation)JobTaskStatusFromProtocol.Invoke(new object[] { protocol }));
        }

        private static T1P.JobPreparationTaskExecutionInformation ToProtocol(T2.BatchJobPreparationTaskExecutionInfo info)
        {
            return info == null ? null : new T1P.JobPreparationTaskExecutionInformation
            {
                StartTime = ToDateTimeOrNull(info.StartTime).GetValueOrDefault(),
                EndTime = info.EndTime?.UtcDateTime,
                State = ToProtocolEnum<T1P.JobPreparationTaskState>(info.State),
                TaskRootDirectory = info.TaskRootDirectory,
                TaskRootDirectoryUrl = ToUrl(info.TaskRootDirectoryUri),
                ExitCode = info.ExitCode,
                ContainerInfo = ToProtocol(info.ContainerInfo),
                FailureInfo = ToProtocol(info.FailureInfo),
                RetryCount = info.RetryCount,
                LastRetryTime = info.LastRetryTime?.UtcDateTime,
                Result = ToProtocol(info.Result),
            };
        }

        private static T1P.JobReleaseTaskExecutionInformation ToProtocol(T2.BatchJobReleaseTaskExecutionInfo info)
        {
            return info == null ? null : new T1P.JobReleaseTaskExecutionInformation
            {
                StartTime = ToDateTimeOrNull(info.StartTime).GetValueOrDefault(),
                EndTime = info.EndTime?.UtcDateTime,
                State = ToProtocolEnum<T1P.JobReleaseTaskState>(info.State),
                TaskRootDirectory = info.TaskRootDirectory,
                TaskRootDirectoryUrl = ToUrl(info.TaskRootDirectoryUri),
                ExitCode = info.ExitCode,
                ContainerInfo = ToProtocol(info.ContainerInfo),
                FailureInfo = ToProtocol(info.FailureInfo),
                Result = ToProtocol(info.Result),
            };
        }
    }
}
