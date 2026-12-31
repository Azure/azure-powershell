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
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        // Track 1 can omit a required string, send an empty resource ID, or serialize an undefined enum as a number.
        // Leave those calls (including Batch's validation of them) on Track 1. Decide before touching either client.
        internal static bool CanCreatePool(NewPoolParameters pool)
        {
            return pool.VirtualMachineSize != null
                && CanMapPoolSettings(pool.VirtualMachineConfiguration, pool.NetworkConfiguration, pool.StartTask,
                    pool.TaskSchedulingPolicy, pool.UpgradePolicy, pool.ApplicationPackageReferences, pool.UserAccounts, pool.Metadata)
                && AllItems(pool.MountConfiguration, CanMapMount);
        }

        internal static bool CanMapPoolInformation(PSPoolInformation info)
        {
            PSAutoPoolSpecification auto = info?.AutoPoolSpecification;
            return auto == null || (Track2Enums.HasName(auto.PoolLifetimeOption) && CanMapPoolSpecification(auto.PoolSpecification));
        }

        internal static bool CanMapPoolSpecification(PSPoolSpecification pool)
        {
            // An auto-pool read by Track 1 can have settings which aren't visible on the PS wrapper.
            return pool == null || (pool.omObject.CertificateReferences == null && pool.omObject.TargetNodeCommunicationMode == null
                && pool.omObject.ResourceTags == null && pool.VirtualMachineSize != null
                && CanMapPoolSettings(pool.VirtualMachineConfiguration, pool.NetworkConfiguration, pool.StartTask,
                    pool.TaskSchedulingPolicy, pool.UpgradePolicy, pool.ApplicationPackageReferences, pool.UserAccounts, pool.Metadata)
                && AllItems(pool.omObject.MountConfiguration, mount => CanMapMount(new PSMountConfiguration(mount))));
        }

        private static bool CanMapPoolSettings(PSVirtualMachineConfiguration vm, PSNetworkConfiguration network, PSStartTask start,
            PSTaskSchedulingPolicy scheduling, PSUpgradePolicy upgrade, IEnumerable<PSApplicationPackageReference> apps,
            IEnumerable<PSUserAccount> users, IDictionary metadata)
        {
            return CanMapVM(vm) && CanMapNetwork(network)
                && Track2Enums.HasName(scheduling?.ComputeNodeFillType) && Track2Enums.HasName(upgrade?.Mode)
                && AllItems(apps, app => app.ApplicationId != null)
                && AllItems(users, user => user.Name != null && user.Password != null
                    && Track2Enums.HasName(user.ElevationLevel) && Track2Enums.HasName(user.WindowsUserConfiguration?.LoginMode))
                && (metadata == null || Entries(metadata).All(entry => entry.Value != null))
                && (start == null || (start.CommandLine != null && CanMap(start.ContainerSettings, checkBindMounts: false)
                    && CanMap(start.UserIdentity) && AllItems(start.ResourceFiles, CanMap)));
        }

        private static bool CanMapVM(PSVirtualMachineConfiguration vm)
        {
            return vm == null || (vm.ImageReference != null && vm.ImageReference.VirtualMachineImageId != string.Empty && vm.NodeAgentSkuId != null
                && (vm.ContainerConfiguration == null || vm.ContainerConfiguration.Type != null)
                && AllItems(vm.ContainerConfiguration?.ContainerRegistries, registry => registry.IdentityReference?.ResourceId != string.Empty)
                && (vm.ServiceArtifactReference == null || vm.ServiceArtifactReference.Id != null)
                && Track2Enums.HasName(vm.NodePlacementConfiguration?.Policy) && Track2Enums.HasName(vm.SecurityProfile?.SecurityType)
                && Track2Enums.HasName(vm.OSDisk?.Caching) && Track2Enums.HasName(vm.OSDisk?.ManagedDisk?.StorageAccountType)
                && Track2Enums.HasName(vm.OSDisk?.EphemeralOSDiskSettings?.Placement)
                && (vm.DiskEncryptionConfiguration?.omObject.Targets?.All(target => Track2Enums.HasName(target)) != false)
                && AllItems(vm.DataDisks, disk => Track2Enums.HasName(disk.StorageAccountType) && Track2Enums.HasName(disk.Caching))
                && AllItems(vm.Extensions, ext => ext.Name != null && ext.Publisher != null && ext.Type != null
                    && CanMapSettings(ext.Settings) && CanMapSettings(ext.ProtectedSettings)));
        }

        private static bool CanMapSettings(object settings)
        {
            return settings != DBNull.Value && (settings as JToken)?.Type != JTokenType.Null;
        }

        private static bool CanMapNetwork(PSNetworkConfiguration network)
        {
            if (network == null)
            {
                return true;
            }

            var endpoint = network.EndpointConfiguration?.omObject;
            return Track2Enums.HasName(network.DynamicVNetAssignmentScope) && Track2Enums.HasName(network.PublicIPAddressConfiguration?.Provision)
                && AllItems(network.PublicIPAddressConfiguration?.omObject.IpAddressIds, id => id.Length > 0)
                && (endpoint == null || (endpoint.InboundNatPools != null
                    && AllItems(endpoint.InboundNatPools, nat => nat.Name != null && Track2Enums.HasName(nat.Protocol)
                        && AllItems(nat.NetworkSecurityGroupRules, rule => rule.SourceAddressPrefix != null && Track2Enums.HasName(rule.Access)))));
        }

        private static bool CanMapMount(PSMountConfiguration mount)
        {
            PSAzureBlobFileSystemConfiguration blob = mount.AzureBlobFileSystemConfiguration;
            PSAzureFileShareConfiguration share = mount.AzureFileShareConfiguration;
            PSNfsMountConfiguration nfs = mount.NfsMountConfiguration;
            PSCifsMountConfiguration cifs = mount.CifsMountConfiguration;
            return (blob == null || (blob.AccountName != null && blob.ContainerName != null && blob.RelativeMountPath != null
                    && blob.IdentityReference?.ResourceId != string.Empty))
                && (share == null || (share.AccountName != null && share.AccountKey != null && share.AzureFileUrl != null && share.RelativeMountPath != null))
                && (nfs == null || (nfs.Source != null && nfs.RelativeMountPath != null))
                && (cifs == null || (cifs.Username != null && cifs.Source != null && cifs.RelativeMountPath != null && cifs.Password != null));
        }

        private static bool AllItems<T>(IEnumerable<T> items, Func<T, bool> supported) where T : class
        {
            return items == null || items.All(item => item != null && supported(item));
        }
    }
}
