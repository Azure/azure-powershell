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
using ResourceIdentifier = Azure.Core.ResourceIdentifier;
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        private static T2.BatchTaskSchedulingPolicy ToTrack2(PSTaskSchedulingPolicy policy)
        {
            return policy == null ? null : new T2.BatchTaskSchedulingPolicy(Track2Enums.ToTrack2<T2.BatchNodeFillType>(policy.ComputeNodeFillType));
        }

        private static T2.UpgradePolicy ToTrack2(PSUpgradePolicy policy)
        {
            if (policy == null)
            {
                return null;
            }

            PSAutomaticOSUpgradePolicy automatic = policy.AutomaticOSUpgradePolicy;
            PSRollingUpgradePolicy rolling = policy.RollingUpgradePolicy;
            return new T2.UpgradePolicy(Track2Enums.ToTrack2<T2.UpgradeMode>(policy.Mode))
            {
                AutomaticOsUpgradePolicy = automatic == null ? null : new T2.AutomaticOsUpgradePolicy
                {
                    DisableAutomaticRollback = automatic.DisableAutomaticRollback,
                    EnableAutomaticOsUpgrade = automatic.EnableAutomaticOSUpgrade,
                    UseRollingUpgradePolicy = automatic.UseRollingUpgradePolicy,
                    OsRollingUpgradeDeferral = automatic.OsRollingUpgradeDeferral,
                },
                RollingUpgradePolicy = rolling == null ? null : new T2.RollingUpgradePolicy
                {
                    IsCrossZoneUpgradeEnabled = rolling.EnableCrossZoneUpgrade,
                    MaxBatchInstancePercent = rolling.MaxBatchInstancePercent,
                    MaxUnhealthyInstancePercent = rolling.MaxUnhealthyInstancePercent,
                    MaxUnhealthyUpgradedInstancePercent = rolling.MaxUnhealthyUpgradedInstancePercent,
                    PauseTimeBetweenBatches = rolling.PauseTimeBetweenBatches,
                    PrioritizeUnhealthyInstances = rolling.PrioritizeUnhealthyInstances,
                    RollbackFailedInstancesOnPolicyBreach = rolling.RollbackFailedInstancesOnPolicyBreach,
                },
            };
        }

        private static T2.NetworkConfiguration ToTrack2(PSNetworkConfiguration network)
        {
            if (network == null)
            {
                return null;
            }

            T2.NetworkConfiguration result = new T2.NetworkConfiguration
            {
                SubnetId = network.SubnetId,
                EnableAcceleratedNetworking = network.EnableAcceleratedNetworking,
                DynamicVnetAssignmentScope = Track2Enums.ToTrack2OrNull<T2.DynamicVNetAssignmentScope>(network.DynamicVNetAssignmentScope),
                // The three read-only PS lists are copies. Track 1 sends the original constructor arguments.
                EndpointConfiguration = network.EndpointConfiguration == null ? null :
                    new T2.BatchPoolEndpointConfiguration(network.EndpointConfiguration.omObject.InboundNatPools.Select(ToTrack2)),
            };

            PSPublicIPAddressConfiguration addresses = network.PublicIPAddressConfiguration;
            if (addresses != null)
            {
                result.PublicIpAddressConfiguration = new T2.BatchPublicIpAddressConfiguration
                {
                    IpAddressProvisioningType = Track2Enums.ToTrack2OrNull<T2.IpAddressProvisioningType>(addresses.Provision),
                };
                // Use the list Track 1 sends, [] for IDs set in PowerShell, not the unsynchronized copy from the PS setter.
                SetList(result.PublicIpAddressConfiguration.IpAddressIds, addresses.omObject.IpAddressIds?.Select(id => new ResourceIdentifier(id)));
            }

            return result;
        }

        private static T2.BatchInboundNatPool ToTrack2(T1.InboundNatPool pool)
        {
            T2.BatchInboundNatPool result = new T2.BatchInboundNatPool(pool.Name,
                Track2Enums.ToTrack2<T2.InboundEndpointProtocol>(pool.Protocol), pool.BackendPort, pool.FrontendPortRangeStart, pool.FrontendPortRangeEnd);
            SetList(result.NetworkSecurityGroupRules, pool.NetworkSecurityGroupRules?.Select(ToTrack2));
            return result;
        }

        private static T2.NetworkSecurityGroupRule ToTrack2(T1.NetworkSecurityGroupRule rule)
        {
            T2.NetworkSecurityGroupRule result = new T2.NetworkSecurityGroupRule(rule.Priority,
                Track2Enums.ToTrack2<T2.NetworkSecurityGroupRuleAccess>(rule.Access), rule.SourceAddressPrefix);
            SetList(result.SourcePortRanges, rule.SourcePortRanges);
            return result;
        }

        private static T2.UserAccount ToTrack2(PSUserAccount user)
        {
            return new T2.UserAccount(user.Name, user.Password)
            {
                ElevationLevel = Track2Enums.ToTrack2OrNull<T2.ElevationLevel>(user.ElevationLevel),
                LinuxUserConfiguration = user.LinuxUserConfiguration == null ? null : new T2.LinuxUserConfiguration
                {
                    Gid = user.LinuxUserConfiguration.Gid,
                    Uid = user.LinuxUserConfiguration.Uid,
                    SshPrivateKey = user.LinuxUserConfiguration.SshPrivateKey,
                },
                WindowsUserConfiguration = user.WindowsUserConfiguration == null ? null : new T2.WindowsUserConfiguration
                {
                    LoginMode = Track2Enums.ToTrack2OrNull<T2.LoginMode>(user.WindowsUserConfiguration.LoginMode),
                },
            };
        }

        private static T2.MountConfiguration ToTrack2(PSMountConfiguration mount)
        {
            PSAzureBlobFileSystemConfiguration blob = mount.AzureBlobFileSystemConfiguration;
            PSAzureFileShareConfiguration share = mount.AzureFileShareConfiguration;
            PSNfsMountConfiguration nfs = mount.NfsMountConfiguration;
            PSCifsMountConfiguration cifs = mount.CifsMountConfiguration;
            return new T2.MountConfiguration
            {
                AzureBlobFileSystemConfiguration = blob == null ? null :
                    new T2.AzureBlobFileSystemConfiguration(blob.AccountName, blob.ContainerName, blob.RelativeMountPath)
                    {
                        AccountKey = blob.AccountKey,
                        SasKey = blob.SasKey,
                        BlobfuseOptions = blob.BlobfuseOptions,
                        IdentityReference = ToTrack2(blob.IdentityReference),
                    },
                AzureFileShareConfiguration = share == null ? null :
                    new T2.AzureFileShareConfiguration(share.AccountName, share.AccountKey, Track2Workarounds.ToExactUrl(share.AzureFileUrl), share.RelativeMountPath)
                    {
                        MountOptions = share.MountOptions,
                    },
                NfsMountConfiguration = nfs == null ? null : new T2.NfsMountConfiguration(nfs.Source, nfs.RelativeMountPath)
                {
                    MountOptions = nfs.MountOptions,
                },
                CifsMountConfiguration = cifs == null ? null : new T2.CifsMountConfiguration(cifs.Username, cifs.Source, cifs.RelativeMountPath, cifs.Password)
                {
                    MountOptions = cifs.MountOptions,
                },
            };
        }
    }
}
