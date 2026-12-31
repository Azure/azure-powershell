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

using Microsoft.Azure.Batch;
using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using Xunit;
using Xunit.Abstractions;
using CommandMetadata = System.Management.Automation.CommandMetadata;
using ParameterMetadata = System.Management.Automation.ParameterMetadata;

namespace Microsoft.Azure.Commands.Batch.Test.Pools
{
    /// <summary>
    /// What the pool cmdlets send to the Batch service.
    /// </summary>
    public class PoolRequestTests : RMTestBase, IDisposable
    {
        private const string IdentityId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity1";

        private const string Identity = "{ 'resourceId': '" + IdentityId + "' }";

        private const string UbuntuImage = "'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest' }, 'nodeAgentSKUId': 'batch.node.ubuntu 24.04'";

        private const string UbuntuWithContainers = UbuntuImage + ", 'containerConfiguration': { 'type': 'dockerCompatible' }";

        private const string GalleryImageId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Compute/galleries/gallery1/images/image1/versions/1.0.0";

        private readonly ITestOutputHelper testOutput;

        private readonly FakeBatchService service;

        public PoolRequestTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolCloudServiceAndTargetDedicatedSendsNoVirtualMachineConfiguration()
        {
            // The default parameter set is named after the retired cloud service pools and has no -VirtualMachineConfiguration,
            // which the API says must be specified.
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                TargetDedicatedComputeNodes = 2,
                TargetLowPriorityComputeNodes = 1,
                ResizeTimeout = TimeSpan.FromMinutes(20),
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3', 'resizeTimeout': 'PT20M',
                'targetDedicatedNodes': 2, 'targetLowPriorityNodes': 1, 'enableInterNodeCommunication': false
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolCloudServiceAndAutoScaleSendsNoVirtualMachineConfiguration()
        {
            // Also named after the retired cloud service pools, with no -VirtualMachineConfiguration.
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                AutoScaleFormula = "$TargetDedicatedNodes=1;",
                AutoScaleEvaluationInterval = TimeSpan.FromMinutes(10),
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3', 'enableAutoScale': true,
                'autoScaleFormula': '$TargetDedicatedNodes=1;', 'autoScaleEvaluationInterval': 'PT10M',
                'enableInterNodeCommunication': false
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolVirtualMachineAndTargetDedicatedSendsThePoolSettings()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                DisplayName = "Pool 1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                TargetDedicatedComputeNodes = 3,
                ResizeTimeout = TimeSpan.FromMinutes(15),
                InterComputeNodeCommunicationEnabled = true,
                Metadata = new Hashtable { { "owner", "batch" } },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'displayName': 'Pool 1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'resizeTimeout': 'PT15M', 'targetDedicatedNodes': 3, 'enableInterNodeCommunication': true,
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ]
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolVirtualMachineAndAutoScaleSendsTheFormula()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                AutoScaleFormula = "$TargetDedicatedNodes=min(2, $PendingTasks.GetSample(1));",
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'enableAutoScale': true, 'autoScaleFormula': '$TargetDedicatedNodes=min(2, $PendingTasks.GetSample(1));',
                'enableInterNodeCommunication': false
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("marketplace", "{ 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest' }")]
        [InlineData("virtualMachineImageId", "{ 'virtualMachineImageId': '" + GalleryImageId + "' }")]
        [InlineData("sharedGalleryImageId", "{ 'sharedGalleryImageId': '/SharedGalleries/gallery1/Images/image1/Versions/1.0.0' }")]
        [InlineData("communityGalleryImageId", "{ 'communityGalleryImageId': '/CommunityGalleries/gallery1/Images/image1/Versions/latest' }")]
        public void NewBatchPoolSendsEachKindOfImage(string kind, string imageJson)
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            PSImageReference image = kind switch
            {
                "marketplace" => new PSImageReference("ubuntu-24_04-lts", "canonical", "server", "latest"),
                "virtualMachineImageId" => new PSImageReference(GalleryImageId),
                "sharedGalleryImageId" => new PSImageReference { SharedGalleryImageId = "/SharedGalleries/gallery1/Images/image1/Versions/1.0.0" },
                _ => new PSImageReference { CommunityGalleryImageId = "/CommunityGalleries/gallery1/Images/image1/Versions/latest" },
            };

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = new PSVirtualMachineConfiguration(image, "batch.node.ubuntu 24.04"),
                TargetDedicatedComputeNodes = 0,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { 'imageReference': " + imageJson + @", 'nodeAgentSKUId': 'batch.node.ubuntu 24.04' },
                'targetDedicatedNodes': 0, 'enableInterNodeCommunication': false
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsAStartTaskBuiltInPowerShell()
        {
            // Built as a script does: resource files from New-AzBatchResourceFile, an environment setting without a value
            // ([ordered]@{ A = '1'; B = $null }), and bind mounts added after the container settings were made.
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            PSTaskContainerSettings containerSettings = new PSTaskContainerSettings(
                "myregistry.azurecr.io/ubuntu", "--rm", new PSContainerRegistry("user1", "not-a-real-password", "myregistry.azurecr.io"), ContainerWorkingDirectory.ContainerImageDefault);
            containerSettings.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Shared", IsReadOnly = true });
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Task" });
            PSStartTask startTask = new PSStartTask("/bin/bash -c 'echo start'")
            {
                ContainerSettings = containerSettings,
                ResourceFiles = new List<PSResourceFile>
                {
                    NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/file.txt", FilePath = "file.txt", FileMode = "0755" }),
                    NewResourceFile(new NewBatchResourceFileCommand { StorageContainerUrl = "https://account.blob.core.windows.net/container", FilePath = "inputs", BlobPrefix = "data/" }),
                    NewResourceFile(new NewBatchResourceFileCommand { AutoStorageContainerName = "container2" }),
                },
                EnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Pool, ElevationLevel.Admin)),
                MaxTaskRetryCount = 3,
                WaitForSuccess = true,
            };

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuWithContainersConfiguration(),
                TargetDedicatedComputeNodes = 1,
                StartTask = startTask,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuWithContainers + @" },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'startTask': {
                    'commandLine': '/bin/bash -c \'echo start\'',
                    'containerSettings': {
                        'containerRunOptions': '--rm', 'imageName': 'myregistry.azurecr.io/ubuntu',
                        'registry': { 'username': 'user1', 'password': 'not-a-real-password', 'registryServer': 'myregistry.azurecr.io' },
                        'workingDirectory': 'containerImageDefault',
                        'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task' } ]
                    },
                    'resourceFiles': [
                        { 'httpUrl': 'https://account.blob.core.windows.net/container/file.txt', 'filePath': 'file.txt', 'fileMode': '0755' },
                        { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'data/', 'filePath': 'inputs' },
                        { 'autoStorageContainerName': 'container2' }
                    ],
                    'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                    'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
                    'maxTaskRetryCount': 3,
                    'waitForSuccess': true
                }
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchPoolSendsTheStartTaskOfAPoolReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // A resource file gets an identity only from the service (New-AzBatchResourceFile has no parameter for it), so
            // a script copies it from another pool.
            service.Handler
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService())
                .On("POST /pools", HttpStatusCode.Created);
            PSCloudPool pool1 = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool2",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuWithContainersConfiguration(),
                TargetDedicatedComputeNodes = 1,
                StartTask = pool1.StartTask,
            });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools", body: @"{
                    'id': 'pool2', 'vmSize': 'standard_d2s_v3',
                    'virtualMachineConfiguration': { " + UbuntuWithContainers + @" },
                    'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                    'startTask': " + StartTaskFromTheService + @"
                }"));
            service.AssertApiVersion(service.Requests[1]);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsEachKindOfMount()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                TargetDedicatedComputeNodes = 1,
                MountConfiguration = new[]
                {
                    new PSMountConfiguration(new PSAzureBlobFileSystemConfiguration("account1", "container1", "blob1",
                        new PSComputeNodeIdentityReference { ResourceId = IdentityId }, "-o allow_other")),
                    new PSMountConfiguration(new PSAzureBlobFileSystemConfiguration("account1", "container2", "blob2",
                        AzureStorageAuthenticationKey.FromSasKey("sv=2024-11-04&sig=not-a-real-signature"))),
                    new PSMountConfiguration(new PSAzureFileShareConfiguration("account1", "https://account1.file.core.windows.net/share1", "share1",
                        "not-a-real-key", "-o vers=3.0")),
                    new PSMountConfiguration(new PSNfsMountConfiguration("10.0.0.4:/exports", "nfs1", "-o rw")),
                    new PSMountConfiguration(new PSCifsMountConfiguration("user1", "not-a-real-password", "//10.0.0.5/share", "cifs1")),
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'mountConfiguration': [
                    { 'azureBlobFileSystemConfiguration': { 'accountName': 'account1', 'containerName': 'container1', 'blobfuseOptions': '-o allow_other',
                        'relativeMountPath': 'blob1', 'identityReference': " + Identity + @" } },
                    { 'azureBlobFileSystemConfiguration': { 'accountName': 'account1', 'containerName': 'container2',
                        'sasKey': 'sv=2024-11-04&sig=not-a-real-signature', 'relativeMountPath': 'blob2' } },
                    { 'azureFileShareConfiguration': { 'accountName': 'account1', 'azureFileUrl': 'https://account1.file.core.windows.net/share1',
                        'accountKey': 'not-a-real-key', 'relativeMountPath': 'share1', 'mountOptions': '-o vers=3.0' } },
                    { 'nfsMountConfiguration': { 'source': '10.0.0.4:/exports', 'relativeMountPath': 'nfs1', 'mountOptions': '-o rw' } },
                    { 'cifsMountConfiguration': { 'username': 'user1', 'source': '//10.0.0.5/share', 'relativeMountPath': 'cifs1', 'password': 'not-a-real-password' } }
                ]
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsTheNetworkConfiguration()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            const string subnetId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/subnet1";

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                TargetDedicatedComputeNodes = 1,
                NetworkConfiguration = new PSNetworkConfiguration
                {
                    SubnetId = subnetId,
                    DynamicVNetAssignmentScope = DynamicVNetAssignmentScope.None,
                    EnableAcceleratedNetworking = true,
                    EndpointConfiguration = new PSPoolEndpointConfiguration(new[]
                    {
                        new InboundNatPool("ssh", InboundEndpointProtocol.Tcp, 22, 15000, 15099, new[]
                        {
                            new NetworkSecurityGroupRule(150, NetworkSecurityGroupRuleAccess.Allow, "10.0.0.0/24", new[] { "1-65535" }),
                            new NetworkSecurityGroupRule(4000, NetworkSecurityGroupRuleAccess.Deny, "*"),
                        }),
                        new InboundNatPool("app", InboundEndpointProtocol.Udp, 5000, 16000, 16099),
                    }),
                    PublicIPAddressConfiguration = new PSPublicIPAddressConfiguration(IPAddressProvisioningType.BatchManaged),
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'networkConfiguration': {
                    'subnetId': '" + subnetId + @"',
                    'dynamicVNetAssignmentScope': 'none',
                    'endpointConfiguration': { 'inboundNATPools': [
                        { 'name': 'ssh', 'protocol': 'tcp', 'backendPort': 22, 'frontendPortRangeStart': 15000, 'frontendPortRangeEnd': 15099,
                            'networkSecurityGroupRules': [
                                { 'priority': 150, 'access': 'allow', 'sourceAddressPrefix': '10.0.0.0/24', 'sourcePortRanges': [ '1-65535' ] },
                                { 'priority': 4000, 'access': 'deny', 'sourceAddressPrefix': '*' }
                            ] },
                        { 'name': 'app', 'protocol': 'udp', 'backendPort': 5000, 'frontendPortRangeStart': 16000, 'frontendPortRangeEnd': 16099 }
                    ] },
                    'publicIPAddressConfiguration': { 'provision': 'batchmanaged' },
                    'enableAcceleratedNetworking': true
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsContainersAndDataDisks()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            PSVirtualMachineConfiguration configuration = UbuntuConfiguration();
            configuration.ContainerConfiguration = new PSContainerConfiguration
            {
                Type = "dockerCompatible",
                ContainerImageNames = new List<string> { "ubuntu", "myregistry.azurecr.io/tools" },
                ContainerRegistries = new List<PSContainerRegistry>
                {
                    new PSContainerRegistry(registryServer: "myregistry.azurecr.io", identityReference: new PSComputeNodeIdentityReference { ResourceId = IdentityId }),
                    new PSContainerRegistry("user1", "not-a-real-password", "other.azurecr.io"),
                },
            };
            configuration.DataDisks = new List<PSDataDisk>
            {
                new PSDataDisk(0, 128, CachingType.ReadOnly, StorageAccountType.PremiumLrs),
                new PSDataDisk(1, 256),
            };

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = configuration,
                TargetDedicatedComputeNodes = 1,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @",
                    'dataDisks': [
                        { 'lun': 0, 'caching': 'readonly', 'diskSizeGB': 128, 'storageAccountType': 'premium_lrs' },
                        { 'lun': 1, 'diskSizeGB': 256 }
                    ],
                    'containerConfiguration': {
                        'type': 'dockerCompatible',
                        'containerImageNames': [ 'ubuntu', 'myregistry.azurecr.io/tools' ],
                        'containerRegistries': [
                            { 'registryServer': 'myregistry.azurecr.io', 'identityReference': " + Identity + @" },
                            { 'username': 'user1', 'password': 'not-a-real-password', 'registryServer': 'other.azurecr.io' }
                        ]
                    }
                },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsVirtualMachineExtensions()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            PSVirtualMachineConfiguration configuration = UbuntuConfiguration();
            configuration.Extensions = new List<PSVMExtension>
            {
                new PSVMExtension("script", "Microsoft.Azure.Extensions", "CustomScript")
                {
                    TypeHandlerVersion = "2.1",
                    AutoUpgradeMinorVersion = true,
                    EnableAutomaticUpgrade = false,
                    Settings = new Hashtable { { "commandToExecute", "echo hello" } },
                    ProtectedSettings = new Hashtable { { "storageAccountKey", "not-a-real-key" } },
                },
                new PSVMExtension("monitor", "Microsoft.Azure.Monitor", "AzureMonitorLinuxAgent"),
            };

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = configuration,
                TargetDedicatedComputeNodes = 1,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @",
                    'extensions': [
                        { 'name': 'script', 'publisher': 'Microsoft.Azure.Extensions', 'type': 'CustomScript', 'typeHandlerVersion': '2.1',
                            'autoUpgradeMinorVersion': true, 'enableAutomaticUpgrade': false,
                            'settings': { 'commandToExecute': 'echo hello' }, 'protectedSettings': { 'storageAccountKey': 'not-a-real-key' } },
                        { 'name': 'monitor', 'publisher': 'Microsoft.Azure.Monitor', 'type': 'AzureMonitorLinuxAgent' }
                    ]
                },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsTheSettingsOfAWindowsPool()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            PSVirtualMachineConfiguration configuration = new PSVirtualMachineConfiguration(
                new PSImageReference("windowsserver", "microsoftwindowsserver", "2022-datacenter-smalldisk", "latest"), "batch.node.windows amd64")
            {
                WindowsConfiguration = new PSWindowsConfiguration(false),
                LicenseType = "Windows_Server",
                DiskEncryptionConfiguration = new PSDiskEncryptionConfiguration(new List<DiskEncryptionTarget> { DiskEncryptionTarget.OsDisk, DiskEncryptionTarget.TemporaryDisk }),
                OSDisk = new PSOSDisk
                {
                    EphemeralOSDiskSettings = new PSDiffDiskSettings { Placement = DiffDiskPlacement.CacheDisk },
                    Caching = CachingType.ReadOnly,
                    DiskSizeGB = 64,
                    WriteAcceleratorEnabled = false,
                },
                SecurityProfile = new PSSecurityProfile
                {
                    SecurityType = SecurityTypes.TrustedLaunch,
                    EncryptionAtHost = true,
                    UefiSettings = new PSUefiSettings { SecureBootEnabled = true, VTpmEnabled = true },
                },
                NodePlacementConfiguration = new PSNodePlacementConfiguration(NodePlacementPolicyType.Zonal),
                ServiceArtifactReference = new PSServiceArtifactReference("/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Compute/galleries/gallery1/serviceArtifacts/artifact1/vmArtifactsProfiles/profile1"),
            };

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = configuration,
                TargetDedicatedComputeNodes = 1,
                UserAccount = new[]
                {
                    new PSUserAccount("windowsuser", "not-a-real-password", windowsUserConfiguration: new PSWindowsUserConfiguration(LoginMode.Interactive)),
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': {
                    'imageReference': { 'publisher': 'microsoftwindowsserver', 'offer': 'windowsserver', 'sku': '2022-datacenter-smalldisk', 'version': 'latest' },
                    'nodeAgentSKUId': 'batch.node.windows amd64',
                    'windowsConfiguration': { 'enableAutomaticUpdates': false },
                    'licenseType': 'Windows_Server',
                    'diskEncryptionConfiguration': { 'targets': [ 'osdisk', 'temporarydisk' ] },
                    'nodePlacementConfiguration': { 'policy': 'zonal' },
                    'osDisk': { 'ephemeralOSDiskSettings': { 'placement': 'CacheDisk' }, 'caching': 'readonly', 'diskSizeGB': 64, 'writeAcceleratorEnabled': false },
                    'securityProfile': { 'securityType': 'trustedLaunch', 'encryptionAtHost': true, 'uefiSettings': { 'secureBootEnabled': true, 'vTpmEnabled': true } },
                    'serviceArtifactReference': { 'id': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Compute/galleries/gallery1/serviceArtifacts/artifact1/vmArtifactsProfiles/profile1' }
                },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'userAccounts': [ { 'name': 'windowsuser', 'password': 'not-a-real-password', 'windowsUserConfiguration': { 'loginMode': 'interactive' } } ]
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsAConfidentialVirtualMachineOSDisk()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);
            PSVirtualMachineConfiguration configuration = UbuntuConfiguration();
            configuration.OSDisk = new PSOSDisk
            {
                Caching = CachingType.ReadWrite,
                ManagedDisk = new PSManagedDisk(StorageAccountType.StandardSSDLRS, new PSVMDiskSecurityProfile { SecurityEncryptionType = "VMGuestStateOnly" }),
            };
            configuration.SecurityProfile = new PSSecurityProfile
            {
                SecurityType = SecurityTypes.ConfidentialVM,
                UefiSettings = new PSUefiSettings { SecureBootEnabled = true, VTpmEnabled = true },
            };

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_dc2as_v5",
                VirtualMachineConfiguration = configuration,
                TargetDedicatedComputeNodes = 1,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_dc2as_v5',
                'virtualMachineConfiguration': { " + UbuntuImage + @",
                    'osDisk': { 'caching': 'readwrite', 'managedDisk': { 'storageAccountType': 'standardssd_lrs', 'securityProfile': { 'securityEncryptionType': 'VMGuestStateOnly' } } },
                    'securityProfile': { 'securityType': 'confidentialVM', 'uefiSettings': { 'secureBootEnabled': true, 'vTpmEnabled': true } }
                },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsTaskSchedulingAndTheUpgradePolicy()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                TargetDedicatedComputeNodes = 1,
                TaskSlotsPerNode = 4,
                TaskSchedulingPolicy = new PSTaskSchedulingPolicy(ComputeNodeFillType.Pack),
                UpgradePolicy = new PSUpgradePolicy(UpgradeMode.Rolling)
                {
                    AutomaticOSUpgradePolicy = new PSAutomaticOSUpgradePolicy
                    {
                        DisableAutomaticRollback = false,
                        EnableAutomaticOSUpgrade = true,
                        UseRollingUpgradePolicy = true,
                        OsRollingUpgradeDeferral = false,
                    },
                    RollingUpgradePolicy = new PSRollingUpgradePolicy
                    {
                        EnableCrossZoneUpgrade = true,
                        MaxBatchInstancePercent = 20,
                        MaxUnhealthyInstancePercent = 30,
                        MaxUnhealthyUpgradedInstancePercent = 40,
                        PauseTimeBetweenBatches = TimeSpan.FromSeconds(90),
                        PrioritizeUnhealthyInstances = true,
                        RollbackFailedInstancesOnPolicyBreach = false,
                    },
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'taskSlotsPerNode': 4,
                'taskSchedulingPolicy': { 'nodeFillType': 'pack' },
                'upgradePolicy': {
                    'mode': 'rolling',
                    'automaticOSUpgradePolicy': { 'disableAutomaticRollback': false, 'enableAutomaticOSUpgrade': true, 'useRollingUpgradePolicy': true, 'osRollingUpgradeDeferral': false },
                    'rollingUpgradePolicy': { 'enableCrossZoneUpgrade': true, 'maxBatchInstancePercent': 20, 'maxUnhealthyInstancePercent': 30,
                        'maxUnhealthyUpgradedInstancePercent': 40, 'pauseTimeBetweenBatches': 'PT1M30S', 'prioritizeUnhealthyInstances': true,
                        'rollbackFailedInstancesOnPolicyBreach': false }
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsUserAccountsAndAStartTaskThatRunsAsOne()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                TargetDedicatedComputeNodes = 1,
                UserAccount = new[]
                {
                    new PSUserAccount("linuxuser", "not-a-real-password", ElevationLevel.Admin, new PSLinuxUserConfiguration(1001, 1002, "not-a-real-ssh-key")),
                    new PSUserAccount("taskuser", "not-a-real-password"),
                },
                StartTask = new PSStartTask("/bin/bash -c 'id'") { UserIdentity = new PSUserIdentity("linuxuser") },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'startTask': { 'commandLine': '/bin/bash -c \'id\'', 'userIdentity': { 'username': 'linuxuser' } },
                'userAccounts': [
                    { 'name': 'linuxuser', 'password': 'not-a-real-password', 'elevationLevel': 'admin',
                        'linuxUserConfiguration': { 'uid': 1001, 'gid': 1002, 'sshPrivateKey': 'not-a-real-ssh-key' } },
                    { 'name': 'taskuser', 'password': 'not-a-real-password' }
                ]
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchPoolSendsApplicationPackages()
        {
            service.Handler.On("POST /pools", HttpStatusCode.Created);

            service.Run(new NewBatchPoolCommand
            {
                Id = "pool1",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = UbuntuConfiguration(),
                TargetDedicatedComputeNodes = 1,
                ApplicationPackageReferences = new[]
                {
                    new PSApplicationPackageReference { ApplicationId = "app1", Version = "1.0" },
                    new PSApplicationPackageReference { ApplicationId = "app2" },
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools", body: @"{
                'id': 'pool1', 'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'targetDedicatedNodes': 1, 'enableInterNodeCommunication': false,
                'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' }, { 'applicationId': 'app2' } ]
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchPoolByIdSendsTheSelectAndExpand(bool onTrack2)
        {
            // API version 2025-06-01 refuses certificateReferences and resourceTags here.
            const string select = "id,certificateReferences,resourceTags,stats";
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /pools/pool1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'pool1' }"));

            List<object> output = service.Run(new GetBatchPoolCommand { Id = "pool1", Select = select, Expand = "stats" });

            service.AssertOnlyRequest("GET", "/pools/pool1", query: new Dictionary<string, string> { { "$select", select }, { "$expand", "stats" } });
            Assert.Equal("pool1", Assert.IsType<PSCloudPool>(Assert.Single(output)).Id);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchPoolSendsTheFilterSelectAndExpand(bool onTrack2)
        {
            // -MaxCount only limits what the cmdlet writes.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /pools", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'pool1' }, { 'id': 'pool2' } ] }"));

            List<object> output = service.Run(new GetBatchPoolCommand { Filter = "state eq 'active'", Select = "id,state", Expand = "stats", MaxCount = 1 });

            service.AssertOnlyRequest("GET", "/pools",
                query: new Dictionary<string, string> { { "$filter", "state eq 'active'" }, { "$select", "id,state" }, { "$expand", "stats" } });
            Assert.Equal("pool1", Assert.IsType<PSCloudPool>(Assert.Single(output)).Id);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchPoolSendsBackTheStartTaskApplicationPackagesAndMetadataOfAPoolReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // PSCloudPool has no property for the node communication mode, so it can only come from the pool that was
            // read; the API sets it back to the default when it's left out.
            service.Handler
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService())
                .On("POST /pools/pool1/updateproperties", HttpStatusCode.NoContent);
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));

            service.Run(new SetBatchPoolCommand { Pool = pool });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/updateproperties", body: UpdateOfThePoolFromTheService));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchPoolSendsTheChangedStartTaskApplicationPackagesAndMetadata(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService())
                .On("POST /pools/pool1/updateproperties", HttpStatusCode.NoContent);
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));
            pool.StartTask.CommandLine = "/bin/bash -c 'echo changed'";
            pool.StartTask.EnvironmentSettings.Remove("B");
            pool.StartTask.ResourceFiles.RemoveAt(1);
            pool.ApplicationPackageReferences.Add(new PSApplicationPackageReference { ApplicationId = "app3", Version = "2.0" });
            pool.Metadata = new Hashtable { { "owner", "pools team" } };

            service.Run(new SetBatchPoolCommand { Pool = pool });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/updateproperties", body: @"{
                    'startTask': {
                        'commandLine': '/bin/bash -c \'echo changed\'',
                        'containerSettings': " + ContainerSettingsFromTheService + @",
                        'resourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/file.txt', 'filePath': 'file.txt', 'identityReference': " + Identity + @" } ],
                        'environmentSettings': [ { 'name': 'A', 'value': '1' } ],
                        'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
                        'maxTaskRetryCount': 2,
                        'waitForSuccess': true
                    },
                    'certificateReferences': [],
                    'applicationPackageReferences': [
                        { 'applicationId': 'app1', 'version': '1.0' }, { 'applicationId': 'app2' }, { 'applicationId': 'app3', 'version': '2.0' }
                    ],
                    'metadata': [ { 'name': 'owner', 'value': 'pools team' } ],
                    'targetNodeCommunicationMode': 'simplified'
                }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchPoolWithoutAStartTaskApplicationPackagesOrMetadataSendsTheirRemoval(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // The update replaces these settings: a missing start task and empty lists remove them from the pool.
            service.Handler
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService())
                .On("POST /pools/pool1/updateproperties", HttpStatusCode.NoContent);
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));
            pool.StartTask = null;
            pool.ApplicationPackageReferences = null;
            pool.Metadata = null;

            service.Run(new SetBatchPoolCommand { Pool = pool });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/updateproperties", body:
                    "{ 'certificateReferences': [], 'applicationPackageReferences': [], 'metadata': [], 'targetNodeCommunicationMode': 'simplified' }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchPoolDropsChangesToTheOtherSettings(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // Set-AzBatchPool uses the update-properties call, which can't change these settings, so the changes are
            // dropped without an error.
            service.Handler
                .On("GET /pools/pool1", HttpStatusCode.OK, PoolFromTheService())
                .On("POST /pools/pool1/updateproperties", HttpStatusCode.NoContent);
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1" })));
            pool.DisplayName = "New name";
            pool.VirtualMachineSize = "standard_d4s_v3";
            pool.TaskSlotsPerNode = 4;
            pool.TaskSchedulingPolicy = new PSTaskSchedulingPolicy(ComputeNodeFillType.Pack);
            pool.InterComputeNodeCommunicationEnabled = true;
            pool.UpgradePolicy = new PSUpgradePolicy(UpgradeMode.Manual);
            pool.UserAccounts = new List<PSUserAccount> { new PSUserAccount("taskuser", "not-a-real-password") };
            pool.MountConfiguration = new List<PSMountConfiguration> { new PSMountConfiguration(new PSNfsMountConfiguration("10.0.0.4:/exports", "nfs1")) };
            pool.NetworkConfiguration = new PSNetworkConfiguration { EnableAcceleratedNetworking = true };
            pool.VirtualMachineConfiguration = UbuntuConfiguration();

            service.Run(new SetBatchPoolCommand { Pool = pool });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1"),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/updateproperties", body: UpdateOfThePoolFromTheService));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchPoolAfterAPartialReadSendsTheSettingsThatWereNotReadAsRemoved(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // Today's behavior, not necessarily wanted: only the label changes, but the start task and the node
            // communication mode are left out and the lists are empty, as if the script had removed them.
            service.Handler
                .On("GET /pools/pool1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'pool1', 'metadata': [ { 'name': 'label', 'value': 'before' } ] }"))
                .On("POST /pools/pool1/updateproperties", HttpStatusCode.NoContent);
            PSCloudPool pool = Assert.IsType<PSCloudPool>(Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool1", Select = "id,metadata" })));
            pool.Metadata["label"] = "after";

            service.Run(new SetBatchPoolCommand { Pool = pool });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1", query: new Dictionary<string, string> { { "$select", "id,metadata" } }),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/updateproperties", body:
                    "{ 'certificateReferences': [], 'applicationPackageReferences': [], 'metadata': [ { 'name': 'label', 'value': 'after' } ] }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void StartBatchPoolResizeSendsAllItsOptions(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/resize", HttpStatusCode.Accepted);

            List<object> output = service.Run(new StartBatchPoolResizeCommand
            {
                Id = "pool1",
                TargetDedicatedComputeNodes = 2,
                TargetLowPriorityComputeNodes = 3,
                ResizeTimeout = TimeSpan.FromMinutes(30),
                ComputeNodeDeallocationOption = ComputeNodeDeallocationOption.TaskCompletion,
            });

            service.AssertOnlyRequest("POST", "/pools/pool1/resize", body: @"{
                'targetDedicatedNodes': 2, 'targetLowPriorityNodes': 3, 'resizeTimeout': 'PT30M', 'nodeDeallocationOption': 'taskcompletion'
            }");
            Assert.Empty(output);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(ComputeNodeDeallocationOption.Requeue, "requeue", false)]
        [InlineData(ComputeNodeDeallocationOption.Requeue, "requeue", true)]
        [InlineData(ComputeNodeDeallocationOption.Terminate, "terminate", false)]
        [InlineData(ComputeNodeDeallocationOption.Terminate, "terminate", true)]
        [InlineData(ComputeNodeDeallocationOption.TaskCompletion, "taskcompletion", false)]
        [InlineData(ComputeNodeDeallocationOption.TaskCompletion, "taskcompletion", true)]
        [InlineData(ComputeNodeDeallocationOption.RetainedData, "retaineddata", false)]
        [InlineData(ComputeNodeDeallocationOption.RetainedData, "retaineddata", true)]
        public void StartBatchPoolResizeSendsEachDeallocationOption(ComputeNodeDeallocationOption option, string sent, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/resize", HttpStatusCode.Accepted);

            service.Run(new StartBatchPoolResizeCommand { Id = "pool1", TargetDedicatedComputeNodes = 0, ComputeNodeDeallocationOption = option });

            service.AssertOnlyRequest("POST", "/pools/pool1/resize", body: "{ 'targetDedicatedNodes': 0, 'nodeDeallocationOption': '" + sent + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StartBatchPoolResizeSendsADeallocationOptionWithoutANameThroughTrack1()
        {
            // As [Enum]::ToObject makes one. For an option with a name, the same cmdlet uses Track 2.
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /pools/pool1/resize", HttpStatusCode.Accepted);
            StartBatchPoolResizeCommand cmdlet = new StartBatchPoolResizeCommand { Id = "pool1", ComputeNodeDeallocationOption = (ComputeNodeDeallocationOption)99 };

            service.Run(cmdlet);
            cmdlet.ComputeNodeDeallocationOption = ComputeNodeDeallocationOption.Requeue;
            service.Run(cmdlet);

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/resize", body: "{ 'nodeDeallocationOption': 99 }", apiVersion: FakeBatchService.Track1ApiVersion),
                r => FakeBatchService.AssertSent(r, "POST", "/pools/pool1/resize", body: "{ 'nodeDeallocationOption': 'requeue' }", apiVersion: FakeBatchService.Track2ApiVersion));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(5, "{ 'targetLowPriorityNodes': 5 }", false)]
        [InlineData(5, "{ 'targetLowPriorityNodes': 5 }", true)]
        [InlineData(null, "{}", false)]
        [InlineData(null, "{}", true)]
        public void StartBatchPoolResizeSendsOnlyWhatIsGiven(int? lowPriorityNodes, string body, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/resize", HttpStatusCode.Accepted);

            service.Run(new StartBatchPoolResizeCommand { Id = "pool1", TargetLowPriorityComputeNodes = lowPriorityNodes });

            service.AssertOnlyRequest("POST", "/pools/pool1/resize", body: body);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StopBatchPoolResizeSendsTheStop()
        {
            service.Handler.On("POST /pools/pool1/stopresize", HttpStatusCode.Accepted);

            service.Run(new StopBatchPoolResizeCommand { Id = "pool1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/stopresize");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("$TargetDedicatedNodes=2;", 10, "{ 'autoScaleFormula': '$TargetDedicatedNodes=2;', 'autoScaleEvaluationInterval': 'PT10M' }", false)]
        [InlineData("$TargetDedicatedNodes=2;", 10, "{ 'autoScaleFormula': '$TargetDedicatedNodes=2;', 'autoScaleEvaluationInterval': 'PT10M' }", true)]
        [InlineData("$TargetDedicatedNodes=2;", null, "{ 'autoScaleFormula': '$TargetDedicatedNodes=2;' }", false)]
        [InlineData("$TargetDedicatedNodes=2;", null, "{ 'autoScaleFormula': '$TargetDedicatedNodes=2;' }", true)]
        [InlineData(null, 30, "{ 'autoScaleEvaluationInterval': 'PT30M' }", false)]
        [InlineData(null, 30, "{ 'autoScaleEvaluationInterval': 'PT30M' }", true)]
        [InlineData(null, null, "{}", false)]
        [InlineData(null, null, "{}", true)]
        public void EnableBatchAutoScaleSendsOnlyWhatIsGiven(string formula, int? intervalMinutes, string body, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/enableautoscale", HttpStatusCode.OK);

            List<object> output = service.Run(new EnableBatchAutoScaleCommand
            {
                Id = "pool1",
                AutoScaleFormula = formula,
                AutoScaleEvaluationInterval = intervalMinutes.HasValue ? TimeSpan.FromMinutes(intervalMinutes.Value) : (TimeSpan?)null,
            });

            service.AssertOnlyRequest("POST", "/pools/pool1/enableautoscale", body: body);
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DisableBatchAutoScaleSendsTheDisable()
        {
            service.Handler.On("POST /pools/pool1/disableautoscale", HttpStatusCode.OK);

            service.Run(new DisableBatchAutoScaleCommand { Id = "pool1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/pools/pool1/disableautoscale");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void TestBatchAutoScaleSendsTheFormulaAndWritesTheResults(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/evaluateautoscale", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'timestamp': '2026-11-30T08:00:00Z',
                'results': '$TargetDedicatedNodes=2;$TargetLowPriorityNodes=0;$NodeDeallocationOption=requeue'
            }"));

            List<object> output = service.Run(new TestBatchAutoScaleCommand { Id = "pool1", AutoScaleFormula = "$TargetDedicatedNodes=2;" });

            service.AssertOnlyRequest("POST", "/pools/pool1/evaluateautoscale", body: "{ 'autoScaleFormula': '$TargetDedicatedNodes=2;' }");
            PSAutoScaleRun run = Assert.IsType<PSAutoScaleRun>(Assert.Single(output));
            Assert.Equal("$TargetDedicatedNodes=2;$TargetLowPriorityNodes=0;$NodeDeallocationOption=requeue", run.Results);
            Assert.Equal(new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc), run.Timestamp);
            Assert.Equal(DateTimeKind.Utc, run.Timestamp.Kind);
            Assert.Null(run.Error);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void TestBatchAutoScaleWritesTheEvaluationError(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/evaluateautoscale", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'timestamp': '2026-11-30T08:00:00Z',
                'error': { 'code': 'AutoScalingFormulaSyntaxError', 'message': 'The formula has a syntax error',
                    'values': [ { 'name': 'Line', 'value': '1' }, { 'name': 'Column', 'value': '22' } ] }
            }"));

            List<object> output = service.Run(new TestBatchAutoScaleCommand { Id = "pool1", AutoScaleFormula = "$TargetDedicatedNodes=;" });

            service.AssertOnlyRequest("POST", "/pools/pool1/evaluateautoscale", body: "{ 'autoScaleFormula': '$TargetDedicatedNodes=;' }");
            PSAutoScaleRun run = Assert.IsType<PSAutoScaleRun>(Assert.Single(output));
            Assert.Null(run.Results);
            Assert.Equal("AutoScalingFormulaSyntaxError", run.Error.Code);
            Assert.Equal("The formula has a syntax error", run.Error.Message);
            Assert.Collection(run.Error.Values,
                v => Assert.Equal(("Line", "1"), (v.Name, v.Value)),
                v => Assert.Equal(("Column", "22"), (v.Name, v.Value)));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(", 'values': []", 0, false)]
        [InlineData(", 'values': []", 0, true)]
        [InlineData(", 'values': null", null, false)]
        [InlineData(", 'values': null", null, true)]
        [InlineData("", null, false)]
        [InlineData("", null, true)]
        public void TestBatchAutoScaleTellsNoErrorValuesFromAnEmptyList(string values, int? count, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/evaluateautoscale", HttpStatusCode.OK, FakeBatchService.Json(
                "{ 'timestamp': '2026-11-30T08:00:00Z', 'error': { 'code': 'AutoScalingFormulaEvaluationError'" + values + " } }"));

            List<object> output = service.Run(new TestBatchAutoScaleCommand { Id = "pool1", AutoScaleFormula = "$TargetDedicatedNodes=;" });

            service.AssertOnlyRequest("POST", "/pools/pool1/evaluateautoscale", body: "{ 'autoScaleFormula': '$TargetDedicatedNodes=;' }");
            PSAutoScaleRunError error = Assert.IsType<PSAutoScaleRun>(Assert.Single(output)).Error;
            Assert.Null(error.Message);
            Assert.Equal(count, error.Values?.Count);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void TestBatchAutoScaleWritesAnErrorWithANullInItsValues(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /pools/pool1/evaluateautoscale", HttpStatusCode.OK, FakeBatchService.Json(
                "{ 'timestamp': '2026-11-30T08:00:00Z', 'error': { 'code': 'AutoScalingFormulaEvaluationError', 'values': [ null ] } }"));

            List<object> output = service.Run(new TestBatchAutoScaleCommand { Id = "pool1", AutoScaleFormula = "$TargetDedicatedNodes=;" });

            service.AssertOnlyRequest("POST", "/pools/pool1/evaluateautoscale", body: "{ 'autoScaleFormula': '$TargetDedicatedNodes=;' }");
            PSAutoScaleRun run = Assert.IsType<PSAutoScaleRun>(Assert.Single(output));
            Assert.Equal(new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc), run.Timestamp);
            Assert.Equal("AutoScalingFormulaEvaluationError", run.Error.Code);
            // Only the values can't be read, as today.
            Assert.Throws<ArgumentNullException>(() => run.Error.Values);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchPoolSendsTheDelete()
        {
            service.Handler.On("DELETE /pools/pool1", HttpStatusCode.Accepted);

            service.Run(new RemoveBatchPoolCommand { Id = "pool1", Force = true });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "DELETE", "/pools/pool1");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Start-AzBatchPoolResize")]
        [InlineData("Enable-AzBatchAutoScale")]
        [InlineData("Test-AzBatchAutoScale")]
        public void AnErrorIsTheSameOnBothSdks(string name)
        {
            FakeBatchService.AssertSameError(testOutput, () => NewCmdlet(name));
        }

        /// <summary>
        /// The actions, each with the service's answer when it works.
        /// </summary>
        public static IEnumerable<object[]> Actions => new List<object[]>
        {
            new object[] { "Start-AzBatchPoolResize", HttpStatusCode.Accepted, null },
            new object[] { "Enable-AzBatchAutoScale", HttpStatusCode.OK, null },
            new object[] { "Test-AzBatchAutoScale", HttpStatusCode.OK, "{\"timestamp\":\"2026-11-30T08:00:00Z\",\"results\":\"$TargetDedicatedNodes=2;\"}" },
        };

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [MemberData(nameof(Actions))]
        public void ARequestIsSentOnceMoreIfItsAnswerGotLost(string name, HttpStatusCode status, string answer)
        {
            FakeBatchService.AssertSameRetry(testOutput, () => NewCmdlet(name), status, answer);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [MemberData(nameof(Actions))]
        public void APoolPipedFromAnotherAccountOnlyGivesItsId(string name, HttpStatusCode status, string answer)
        {
            // This pool has a client for the account it's from.
            service.Handler.On("GET /pools/pool2", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'pool2', 'vmSize': 'standard_d2s_v3', 'state': 'active' }"));
            object pool = Assert.Single(service.Run(new GetBatchPoolCommand { Id = "pool2" }));
            BatchObjectModelCmdletBase cmdlet = NewCmdlet(name);
            BindByPropertyName(cmdlet, pool);

            using (FakeBatchService accountOfTheContext = new FakeBatchService(testOutput, onTrack2: true))
            {
                accountOfTheContext.Handler.On(string.Empty, status, answer);

                accountOfTheContext.Run(cmdlet);

                Assert.StartsWith("/pools/pool2", FakeBatchService.Path(Assert.Single(accountOfTheContext.Requests)));
                accountOfTheContext.AssertApiVersion(accountOfTheContext.Requests[0]);
            }

            // Only the one that read the pool.
            Assert.Single(service.Requests);
        }

        // What PowerShell takes from a piped object that isn't a parameter's own type: its properties with the names of parameters
        // that accept that.
        private static void BindByPropertyName(BatchObjectModelCmdletBase cmdlet, object piped)
        {
            foreach (ParameterMetadata parameter in new CommandMetadata(cmdlet.GetType()).Parameters.Values
                .Where(p => p.ParameterSets.Values.Any(set => set.ValueFromPipelineByPropertyName)))
            {
                cmdlet.GetType().GetProperty(parameter.Name).SetValue(cmdlet, piped.GetType().GetProperty(parameter.Name).GetValue(piped));
            }
        }

        private static BatchObjectModelCmdletBase NewCmdlet(string name)
        {
            switch (name)
            {
                case "Start-AzBatchPoolResize": return new StartBatchPoolResizeCommand { Id = "pool1", TargetDedicatedComputeNodes = 2, ResizeTimeout = TimeSpan.FromMinutes(30) };
                case "Enable-AzBatchAutoScale": return new EnableBatchAutoScaleCommand { Id = "pool1", AutoScaleFormula = "$TargetDedicatedNodes=2;", AutoScaleEvaluationInterval = TimeSpan.FromMinutes(10) };
                case "Test-AzBatchAutoScale": return new TestBatchAutoScaleCommand { Id = "pool1", AutoScaleFormula = "$TargetDedicatedNodes=2;" };
                default: throw new ArgumentException(name);
            }
        }

        private const string ContainerSettingsFromTheService = @"{
            'imageName': 'ubuntu',
            'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': " + Identity + @" },
            'workingDirectory': 'taskWorkingDirectory',
            'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task', 'isReadOnly': false } ]
        }";

        // The start task of PoolFromTheService, as the service sends it.
        private const string StartTaskFromTheService = @"{
            'commandLine': '/bin/bash -c \'echo start\'',
            'containerSettings': " + ContainerSettingsFromTheService + @",
            'resourceFiles': [
                { 'httpUrl': 'https://account.blob.core.windows.net/container/file.txt', 'filePath': 'file.txt', 'identityReference': " + Identity + @" },
                { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'inputs/', 'identityReference': " + Identity + @" }
            ],
            'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
            'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
            'maxTaskRetryCount': 2,
            'waitForSuccess': true
        }";

        // What Set-AzBatchPool sends for PoolFromTheService when none of the settings it sends changed.
        private const string UpdateOfThePoolFromTheService = @"{
            'startTask': " + StartTaskFromTheService + @",
            'certificateReferences': [],
            'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' }, { 'applicationId': 'app2' } ],
            'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
            'targetNodeCommunicationMode': 'simplified'
        }";

        /// <summary>
        /// A pool as the service returns it, with settings the update can't change and a start task with an identity
        /// on its resource files and registry, bind mounts and an environment setting without a value.
        /// </summary>
        private static string PoolFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'pool1',
                'url': 'https://account.westus.batch.azure.com/pools/pool1',
                'eTag': '0x8DD12345678ABCD',
                'lastModified': '2026-11-30T08:00:00Z',
                'creationTime': '2026-11-30T08:00:00Z',
                'state': 'active',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'allocationState': 'steady',
                'allocationStateTransitionTime': '2026-11-30T08:00:00Z',
                'displayName': 'Pool 1',
                'vmSize': 'standard_d2s_v3',
                'resizeTimeout': 'PT15M',
                'currentDedicatedNodes': 0,
                'currentLowPriorityNodes': 0,
                'targetDedicatedNodes': 0,
                'targetLowPriorityNodes': 0,
                'enableAutoScale': false,
                'enableInterNodeCommunication': false,
                'taskSlotsPerNode': 1,
                'taskSchedulingPolicy': { 'nodeFillType': 'spread' },
                'virtualMachineConfiguration': { " + UbuntuWithContainers + @" },
                'startTask': " + StartTaskFromTheService + @",
                'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' }, { 'applicationId': 'app2' } ],
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
                'targetNodeCommunicationMode': 'simplified',
                'currentNodeCommunicationMode': 'simplified'
            }");
        }

        private static PSVirtualMachineConfiguration UbuntuConfiguration()
        {
            return new PSVirtualMachineConfiguration(new PSImageReference("ubuntu-24_04-lts", "canonical", "server", "latest"), "batch.node.ubuntu 24.04");
        }

        private static PSVirtualMachineConfiguration UbuntuWithContainersConfiguration()
        {
            PSVirtualMachineConfiguration configuration = UbuntuConfiguration();
            configuration.ContainerConfiguration = new PSContainerConfiguration { Type = "dockerCompatible" };
            return configuration;
        }

        private static PSResourceFile NewResourceFile(NewBatchResourceFileCommand cmdlet)
        {
            return Assert.IsType<PSResourceFile>(Assert.Single(FakeBatchService.RunWithoutRequests(cmdlet)));
        }
    }
}
