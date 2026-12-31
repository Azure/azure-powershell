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
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        internal static T2.BatchPoolCreateOptions ToTrack2(NewPoolParameters pool)
        {
            // These writes also enforce Track 1's read-only state on a reused start task or VM configuration.
            Utils.Utils.StartTaskSyncCollections(pool.StartTask);
            Utils.Utils.VirtualMachineConfigurationSyncCollections(pool.VirtualMachineConfiguration);

            T2.BatchPoolCreateOptions result = new T2.BatchPoolCreateOptions(pool.PoolId, pool.VirtualMachineSize)
            {
                DisplayName = pool.DisplayName,
                VirtualMachineConfiguration = ToTrack2(pool.VirtualMachineConfiguration),
                ResizeTimeout = pool.ResizeTimeout,
                EnableInterNodeCommunication = pool.InterComputeNodeCommunicationEnabled,
                TaskSlotsPerNode = pool.TaskSlotsPerNode,
                TaskSchedulingPolicy = ToTrack2(pool.TaskSchedulingPolicy),
                UpgradePolicy = ToTrack2(pool.UpgradePolicy),
                NetworkConfiguration = ToTrack2(pool.NetworkConfiguration),
                StartTask = ToTrack2(pool.StartTask),
            };
            if (!string.IsNullOrEmpty(pool.AutoScaleFormula))
            {
                result.EnableAutoScale = true;
                result.AutoScaleEvaluationInterval = pool.AutoScaleEvaluationInterval;
                result.AutoScaleFormula = pool.AutoScaleFormula;
            }
            else
            {
                result.TargetDedicatedNodes = pool.TargetDedicatedComputeNodes;
                result.TargetLowPriorityNodes = pool.TargetLowPriorityComputeNodes;
            }

            SetMetadata(result.Metadata, pool.Metadata);
            SetList(result.ApplicationPackageReferences, pool.ApplicationPackageReferences?.Select(ToTrack2));
            SetList(result.MountConfiguration, pool.MountConfiguration?.Select(ToTrack2));
            SetList(result.UserAccounts, pool.UserAccounts?.Select(ToTrack2));
            return result;
        }

        // CloudPool.Commit makes all attached objects read-only before sending, even if Batch rejects the request.
        // Apply the same Track 1 setter to the same objects, without opening a Track 1 client. In particular, this
        // keeps a second create with the same VM configuration from creating a second pool. Today, that fails too.
        internal static void FreezePoolSettings(NewPoolParameters pool)
        {
            T1.PoolSpecification settings = new T1.PoolSpecification
            {
                UpgradePolicy = pool.UpgradePolicy?.omObject,
                TaskSchedulingPolicy = pool.TaskSchedulingPolicy?.omObject,
                StartTask = pool.StartTask?.omObject,
                ApplicationPackageReferences = pool.ApplicationPackageReferences?.Select(app => app.omObject).ToList(),
                VirtualMachineConfiguration = pool.VirtualMachineConfiguration?.omObject,
                NetworkConfiguration = pool.NetworkConfiguration?.omObject,
                MountConfiguration = pool.MountConfiguration?.Select(mount => mount.omObject).ToList(),
                UserAccounts = pool.UserAccounts?.Select(user => user.omObject).ToList(),
            };
            FreezeTrack1Settings(settings);
        }

        internal static void FreezeTrack1Settings(object settings)
        {
            typeof(T1.PoolSpecification).Assembly.GetType("Microsoft.Azure.Batch.IReadOnly", throwOnError: true)
                .GetProperty("IsReadOnly").SetValue(settings, true);
        }

        // Callers must check CanMapPoolInformation before choosing an SDK, not after a failed call.
        internal static T2.BatchPoolInfo ToTrack2(PSPoolInformation info)
        {
            if (info == null)
            {
                return null;
            }

            PSAutoPoolSpecification auto = info.AutoPoolSpecification;
            return new T2.BatchPoolInfo
            {
                PoolId = info.PoolId,
                AutoPoolSpecification = auto == null ? null : new T2.BatchAutoPoolSpecification(Track2Enums.ToTrack2<T2.BatchPoolLifetimeOption>(auto.PoolLifetimeOption))
                {
                    AutoPoolIdPrefix = auto.AutoPoolIdPrefix,
                    KeepAlive = auto.KeepAlive,
                    Pool = ToTrack2(auto.PoolSpecification),
                },
            };
        }

        internal static T2.BatchPoolSpecification ToTrack2(PSPoolSpecification pool)
        {
            if (pool == null)
            {
                return null;
            }

            if (!CanMapPoolSpecification(pool))
            {
                throw new InvalidOperationException("This pool specification requires the Microsoft.Azure.Batch client.");
            }

            // The caller must sync the lists first or the auto-pool silently loses its user accounts.
            // Unlike New-AzBatchPool, an auto-pool has explicit nullable switches and independent formula and targets.
            T2.BatchPoolSpecification result = new T2.BatchPoolSpecification(pool.VirtualMachineSize)
            {
                DisplayName = pool.DisplayName,
                VirtualMachineConfiguration = ToTrack2(pool.VirtualMachineConfiguration),
                ResizeTimeout = pool.ResizeTimeout,
                TargetDedicatedNodes = pool.TargetDedicatedComputeNodes,
                TargetLowPriorityNodes = pool.TargetLowPriorityComputeNodes,
                EnableAutoScale = pool.AutoScaleEnabled,
                AutoScaleFormula = pool.AutoScaleFormula,
                AutoScaleEvaluationInterval = pool.AutoScaleEvaluationInterval,
                EnableInterNodeCommunication = pool.InterComputeNodeCommunicationEnabled,
                TaskSlotsPerNode = pool.TaskSlotsPerNode,
                TaskSchedulingPolicy = ToTrack2(pool.TaskSchedulingPolicy),
                UpgradePolicy = ToTrack2(pool.UpgradePolicy),
                NetworkConfiguration = ToTrack2(pool.NetworkConfiguration),
                StartTask = ToTrack2(pool.StartTask),
            };
            SetMetadata(result.Metadata, pool.Metadata);
            SetList(result.ApplicationPackageReferences, pool.ApplicationPackageReferences?.Select(ToTrack2));
            // Keep today's auto-pool behavior: SyncCollections doesn't copy mounts or Windows user settings.
            SetList(result.MountConfiguration, pool.omObject.MountConfiguration?.Select(mount => ToTrack2(new PSMountConfiguration(mount))));
            SetList(result.UserAccounts, pool.omObject.UserAccounts?.Select(user => ToTrack2(new PSUserAccount(user))));
            return result;
        }
    }
}
