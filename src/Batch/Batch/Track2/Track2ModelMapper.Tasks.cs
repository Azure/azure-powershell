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
    /// <summary>
    /// What the task cmdlets read: task counts and subtasks. <see cref="Track2WithTrack1Json"/> reads the tasks.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        // The PS objects show read-only Track 1 objects, and only these internal constructors make them, as with the images.
        private static readonly ConstructorInfo TaskCountsFromProtocol = typeof(T1.TaskCounts).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.TaskCounts) }, null);

        private static readonly ConstructorInfo TaskSlotCountsFromProtocol = typeof(T1.TaskSlotCounts).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.TaskSlotCounts) }, null);

        private static readonly ConstructorInfo SubtaskFromProtocol = typeof(T1.SubtaskInformation).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.SubtaskInformation) }, null);

        /// <summary>An answer without these counts gives null here, and then PSTaskCounts throws today's error.</summary>
        internal static PSTaskCounts ToPS(T2.BatchTaskCounts counts)
        {
            return new PSTaskCounts(counts == null ? null : (T1.TaskCounts)TaskCountsFromProtocol.Invoke(new object[]
            {
                new T1P.TaskCounts
                {
                    Active = counts.Active,
                    Running = counts.Running,
                    Completed = counts.Completed,
                    Succeeded = counts.Succeeded,
                    Failed = counts.Failed,
                },
            }));
        }

        internal static PSTaskSlotCounts ToPS(T2.BatchTaskSlotCounts counts)
        {
            return new PSTaskSlotCounts(counts == null ? null : (T1.TaskSlotCounts)TaskSlotCountsFromProtocol.Invoke(new object[]
            {
                new T1P.TaskSlotCounts
                {
                    Active = counts.Active,
                    Running = counts.Running,
                    Completed = counts.Completed,
                    Succeeded = counts.Succeeded,
                    Failed = counts.Failed,
                },
            }));
        }

        internal static PSSubtaskInformation ToPS(T2.BatchSubtask subtask)
        {
            T1P.SubtaskInformation protocolSubtask = new T1P.SubtaskInformation
            {
                Id = subtask.Id,
                NodeInfo = ToProtocol(subtask.NodeInfo),
                StartTime = subtask.StartTime?.UtcDateTime,
                EndTime = subtask.EndTime?.UtcDateTime,
                ExitCode = subtask.ExitCode,
                ContainerInfo = ToProtocol(subtask.ContainerInfo),
                FailureInfo = ToProtocol(subtask.FailureInfo),
                State = ToProtocol(subtask.State),
                StateTransitionTime = subtask.StateTransitionTime?.UtcDateTime,
                PreviousState = ToProtocol(subtask.PreviousState),
                PreviousStateTransitionTime = subtask.PreviousStateTransitionTime?.UtcDateTime,
                Result = ToProtocol(subtask.Result),
            };

            return new PSSubtaskInformation((T1.SubtaskInformation)SubtaskFromProtocol.Invoke(new object[] { protocolSubtask }));
        }

        private static T1P.SubtaskState? ToProtocol(T2.BatchSubtaskState? state)
        {
            return ToProtocolEnum<T1P.SubtaskState?>(state);
        }

        private static T1P.ComputeNodeInformation ToProtocol(T2.BatchNodeInfo node)
        {
            return node == null ? null : new T1P.ComputeNodeInformation
            {
                AffinityId = node.AffinityId,
                NodeUrl = ToUrl(node.NodeUri),
                PoolId = node.PoolId,
                NodeId = node.NodeId,
                TaskRootDirectory = node.TaskRootDirectory,
                TaskRootDirectoryUrl = ToUrl(node.TaskRootDirectoryUri),
            };
        }
    }
}
