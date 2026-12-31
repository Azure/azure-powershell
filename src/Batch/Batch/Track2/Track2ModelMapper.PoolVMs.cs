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
using Microsoft.Rest.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using ResourceIdentifier = Azure.Core.ResourceIdentifier;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        internal static T2.VirtualMachineConfiguration ToTrack2(PSVirtualMachineConfiguration vm)
        {
            if (vm == null)
            {
                return null;
            }

            T2.VirtualMachineConfiguration result = new T2.VirtualMachineConfiguration(ToTrack2(vm.ImageReference), vm.NodeAgentSkuId)
            {
                WindowsConfiguration = vm.WindowsConfiguration == null ? null : new T2.WindowsConfiguration
                {
                    EnableAutomaticUpdates = vm.WindowsConfiguration.EnableAutomaticUpdates,
                },
                LicenseType = vm.LicenseType,
                ContainerConfiguration = ToTrack2(vm.ContainerConfiguration),
                NodePlacementConfiguration = vm.NodePlacementConfiguration == null ? null : new T2.BatchNodePlacementConfiguration
                {
                    Policy = Track2Enums.ToTrack2OrNull<T2.BatchNodePlacementPolicyType>(vm.NodePlacementConfiguration.Policy),
                },
                OsDisk = ToTrack2(vm.OSDisk),
                SecurityProfile = ToTrack2(vm.SecurityProfile),
                ServiceArtifactReference = vm.ServiceArtifactReference == null ? null : new T2.ServiceArtifactReference(vm.ServiceArtifactReference.Id),
            };
            if (vm.DiskEncryptionConfiguration != null)
            {
                result.DiskEncryptionConfiguration = new T2.DiskEncryptionConfiguration();
                // The PS getter returns a copy. Track 1 sends the list supplied to the constructor.
                SetList(result.DiskEncryptionConfiguration.Targets, vm.DiskEncryptionConfiguration.omObject.Targets
                    ?.Select(target => Track2Enums.ToTrack2<T2.DiskEncryptionTarget>(target)));
            }

            SetList(result.DataDisks, vm.DataDisks?.Select(ToTrack2));
            SetList(result.Extensions, vm.Extensions?.Select(ToTrack2));
            return result;
        }

        private static T2.BatchVmImageReference ToTrack2(PSImageReference image)
        {
            // ExactVersion is read-only on both SDKs and isn't in either request.
            return new T2.BatchVmImageReference
            {
                Publisher = image.Publisher,
                Offer = image.Offer,
                Sku = image.Sku,
                Version = image.Version,
                VirtualMachineImageId = image.VirtualMachineImageId == null ? null : new ResourceIdentifier(image.VirtualMachineImageId),
                CommunityGalleryImageId = image.CommunityGalleryImageId,
                SharedGalleryImageId = image.SharedGalleryImageId,
            };
        }

        private static T2.DataDisk ToTrack2(PSDataDisk disk)
        {
            // 2025-06-01 moved storageAccountType under managedDisk. Don't create an empty managedDisk.
            return new T2.DataDisk(disk.Lun, disk.DiskSizeGB)
            {
                Caching = Track2Enums.ToTrack2OrNull<T2.CachingType>(disk.Caching),
                ManagedDisk = disk.StorageAccountType == null ? null : new T2.ManagedDisk
                {
                    StorageAccountType = Track2Enums.ToTrack2<T2.StorageAccountType>(disk.StorageAccountType.Value),
                },
            };
        }

        private static T2.BatchOsDisk ToTrack2(PSOSDisk disk)
        {
            if (disk == null)
            {
                return null;
            }

            return new T2.BatchOsDisk
            {
                EphemeralOSDiskSettings = disk.EphemeralOSDiskSettings == null ? null : new T2.BatchDiffDiskSettings
                {
                    Placement = Track2Enums.ToTrack2OrNull<T2.DiffDiskPlacement>(disk.EphemeralOSDiskSettings.Placement),
                },
                Caching = Track2Enums.ToTrack2OrNull<T2.CachingType>(disk.Caching),
                DiskSizeGB = disk.DiskSizeGB,
                IsWriteAcceleratorEnabled = disk.WriteAcceleratorEnabled,
                ManagedDisk = disk.ManagedDisk == null ? null : new T2.ManagedDisk
                {
                    StorageAccountType = Track2Enums.ToTrack2OrNull<T2.StorageAccountType>(disk.ManagedDisk.StorageAccountType),
                    SecurityProfile = disk.ManagedDisk.SecurityProfile == null ? null : new T2.BatchVmDiskSecurityProfile
                    {
                        SecurityEncryptionType = Track2Enums.FromString<T2.SecurityEncryptionTypes>(disk.ManagedDisk.SecurityProfile.SecurityEncryptionType),
                    },
                },
            };
        }

        private static T2.SecurityProfile ToTrack2(PSSecurityProfile profile)
        {
            return profile == null ? null : new T2.SecurityProfile
            {
                SecurityType = Track2Enums.ToTrack2OrNull<T2.SecurityTypes>(profile.SecurityType),
                IsEncryptedAtHost = profile.EncryptionAtHost,
                UefiSettings = profile.UefiSettings == null ? null : new T2.BatchUefiSettings
                {
                    SecureBootEnabled = profile.UefiSettings.SecureBootEnabled,
                    VTpmEnabled = profile.UefiSettings.VTpmEnabled,
                },
            };
        }

        private static T2.BatchContainerConfiguration ToTrack2(PSContainerConfiguration container)
        {
            if (container == null)
            {
                return null;
            }

            T2.BatchContainerConfiguration result = new T2.BatchContainerConfiguration(new T2.ContainerType(container.Type));
            SetList(result.ContainerImageNames, container.ContainerImageNames);
            SetList(result.ContainerRegistries, container.ContainerRegistries?.Select(ToTrack2));
            return result;
        }

        private static T2.VMExtension ToTrack2(PSVMExtension extension)
        {
            T2.VMExtension result = new T2.VMExtension(extension.Name, extension.Publisher, extension.Type)
            {
                TypeHandlerVersion = extension.TypeHandlerVersion,
                IsMinorVersionAutoUpgradeEnabled = extension.AutoUpgradeMinorVersion,
                IsAutomaticUpgradeEnabled = extension.EnableAutomaticUpgrade,
            };
            SetExtensionSettings(result.Settings, extension.Settings);
            SetExtensionSettings(result.ProtectedSettings, extension.ProtectedSettings);
            // The PS setter leaves [] in the backing object, and Track 1 sends that. Keep it, and any list read from Batch.
            SetList(result.ProvisionAfterExtensions, extension.omObject.ProvisionAfterExtensions);
            return result;
        }

        private static void SetExtensionSettings(IDictionary<string, string> target, object settings)
        {
            if (settings == null)
            {
                return;
            }

            // Match Track 1's JSON for PowerShell dictionaries, nested objects, unzoned dates and durations.
            JsonSerializer serializer = JsonSerializer.Create(new JsonSerializerSettings
            {
                DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                NullValueHandling = NullValueHandling.Ignore,
                ContractResolver = new ReadOnlyJsonContractResolver(),
                Converters = { new Iso8601TimeSpanConverter() },
            });
            foreach (KeyValuePair<string, string> item in Track2Workarounds.ToSettings(JToken.FromObject(settings, serializer)))
            {
                target.Add(item.Key, item.Value);
            }
        }
    }
}
