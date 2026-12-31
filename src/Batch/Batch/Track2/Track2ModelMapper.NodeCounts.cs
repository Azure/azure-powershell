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
    /// The node counts of Get-AzBatchPoolNodeCount.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        // PSPoolNodeCounts shows a Track 1 object, and only this internal constructor makes one, as with the images.
        private static readonly ConstructorInfo PoolNodeCountsFromProtocol = typeof(T1.PoolNodeCounts).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.PoolNodeCounts) }, null);

        internal static PSPoolNodeCounts ToPS(T2.BatchPoolNodeCounts pool)
        {
            T1P.PoolNodeCounts protocolPool = new T1P.PoolNodeCounts(
                poolId: pool.PoolId,
                dedicated: ToProtocol(pool.Dedicated),
                lowPriority: ToProtocol(pool.LowPriority));

            return new PSPoolNodeCounts((T1.PoolNodeCounts)PoolNodeCountsFromProtocol.Invoke(new object[] { protocolPool }));
        }

        // Both SDKs know the same 17 counts, but not in the same order, so they go by name.
        private static T1P.NodeCounts ToProtocol(T2.BatchNodeCounts counts)
        {
            return counts == null ? null : new T1P.NodeCounts(
                creating: counts.Creating,
                idle: counts.Idle,
                offline: counts.Offline,
                preempted: counts.Preempted,
                rebooting: counts.Rebooting,
                reimaging: counts.Reimaging,
                running: counts.Running,
                starting: counts.Starting,
                startTaskFailed: counts.StartTaskFailed,
                leavingPool: counts.LeavingPool,
                unknown: counts.Unknown,
                unusable: counts.Unusable,
                waitingForStartTask: counts.WaitingForStartTask,
                upgradingOS: counts.UpgradingOS,
                deallocated: counts.Deallocated,
                deallocating: counts.Deallocating,
                total: counts.Total);
        }
    }
}
