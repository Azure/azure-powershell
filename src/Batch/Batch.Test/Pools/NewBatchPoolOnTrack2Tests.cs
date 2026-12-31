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
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Management.Automation;
using System.Net;
using System.Net.Http;
using System.Reflection;
using Xunit;
using Xunit.Abstractions;
using BatchErrorException = Microsoft.Azure.Batch.Protocol.Models.BatchErrorException;
using RequestFailedException = Azure.RequestFailedException;

namespace Microsoft.Azure.Commands.Batch.Test.Pools
{
    public class NewBatchPoolOnTrack2Tests : RMTestBase
    {
        private const string ResourceGroup = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/";
        private const string Identity = ResourceGroup + "Microsoft.ManagedIdentity/userAssignedIdentities/identity1";
        private const string Gallery = ResourceGroup + "Microsoft.Compute/galleries/gallery1/";
        private const string Marker = "synthetic-pool-value";
        private const string ReadOnlyError = "This object is in an invalid state.  Write access is not allowed.";

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OnlyRequiredParametersSendNoImplicitTargetsOrVM()
        {
            JObject body = CompareCreates(Minimal);
            FakeBatchService.AssertJson("{'id':'pool1','vmSize':'standard_d2s_v3','enableInterNodeCommunication':false}", body);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EveryPoolSettingMatchesTrack1ApartFromTheThreeSchemaChanges()
        {
            JObject body = CompareCreates(AllSettings, expected =>
            {
                // The 2025-06-01 schema nests the storage type on a data disk and changed two enum spellings.
                JToken vm = expected["virtualMachineConfiguration"];
                JObject disk = (JObject)vm["dataDisks"][0];
                Assert.Equal("premium_lrs", (string)disk["storageAccountType"]);
                disk["managedDisk"] = new JObject { ["storageAccountType"] = disk["storageAccountType"] };
                disk.Remove("storageAccountType");
                Assert.Equal("CacheDisk", (string)vm["osDisk"]["ephemeralOSDiskSettings"]["placement"]);
                vm["osDisk"]["ephemeralOSDiskSettings"]["placement"] = "cachedisk";
                Assert.Equal("confidentialVM", (string)vm["securityProfile"]["securityType"]);
                vm["securityProfile"]["securityType"] = "confidentialvm";
            });

            Assert.Equal("2026-12-31T10:11:12Z", (string)body.SelectToken("virtualMachineConfiguration.extensions[0].settings.start"));
            Assert.Equal("PT1M30.0000001S", (string)body.SelectToken("upgradePolicy.rollingUpgradePolicy.pauseTimeBetweenBatches"));
            Assert.Null(body.SelectToken("virtualMachineConfiguration.dataDisks[1].managedDisk"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(null)]
        [InlineData("virtualMachineImageId")]
        [InlineData("communityGalleryImageId")]
        [InlineData("sharedGalleryImageId")]
        public void AutoScaleAndEachImageKindMatchTrack1(string kind)
        {
            JObject body = CompareCreates(() =>
            {
                NewBatchPoolCommand cmdlet = Minimal();
                cmdlet.AutoScaleFormula = "$TargetDedicatedNodes=min(2, $PendingTasks.GetSample(1));";
                cmdlet.AutoScaleEvaluationInterval = TimeSpan.FromDays(1);
                if (kind != null)
                {
                    PSImageReference image = kind == "virtualMachineImageId" ? new PSImageReference(Gallery + "images/image1/versions/1.0.0")
                        : kind == "communityGalleryImageId" ? new PSImageReference { CommunityGalleryImageId = "/CommunityGalleries/g/Images/i/Versions/latest" }
                        : new PSImageReference { SharedGalleryImageId = "/SharedGalleries/g/Images/i/Versions/1.0.0" };
                    cmdlet.VirtualMachineConfiguration = new PSVirtualMachineConfiguration(image, "batch.node.ubuntu 24.04");
                }

                return cmdlet;
            });

            Assert.Null(body["targetDedicatedNodes"]);
            Assert.Null(body["targetLowPriorityNodes"]);
            Assert.True((bool)body["enableAutoScale"]);
            Assert.Equal("P1D", (string)body["autoScaleEvaluationInterval"]);
            if (kind != null)
            {
                Assert.NotNull(body["virtualMachineConfiguration"]["imageReference"][kind]);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AssignedAddressAndExtensionListsStillGoOutEmpty()
        {
            JObject body = CompareCreates(() =>
            {
                NewBatchPoolCommand cmdlet = Minimal();
                cmdlet.NetworkConfiguration = new PSNetworkConfiguration
                {
                    PublicIPAddressConfiguration = new PSPublicIPAddressConfiguration(IPAddressProvisioningType.UserManaged)
                    {
                        IpAddressIds = new[] { ResourceGroup + "Microsoft.Network/publicIPAddresses/ip1" },
                    },
                };
                cmdlet.VirtualMachineConfiguration = NewVM();
                cmdlet.VirtualMachineConfiguration.Extensions = new[]
                {
                    new PSVMExtension("a", "publisher", "type") { ProvisionAfterExtensions = new[] { "b" } },
                    new PSVMExtension("b", "publisher", "type"),
                };
                return cmdlet;
            });

            FakeBatchService.AssertJson("[]", body.SelectToken("networkConfiguration.publicIPAddressConfiguration.ipAddressIds"));
            FakeBatchService.AssertJson("[]", body.SelectToken("virtualMachineConfiguration.extensions[0].provisionAfterExtensions"));
            Assert.Null(body.SelectToken("virtualMachineConfiguration.extensions[1].provisionAfterExtensions"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EditsToCopiesDoNotChangeTheConstructorListsSentToBatch()
        {
            JObject body = CompareCreates(() =>
            {
                NewBatchPoolCommand cmdlet = Minimal();
                cmdlet.VirtualMachineConfiguration = NewVM();
                cmdlet.VirtualMachineConfiguration.DiskEncryptionConfiguration = new PSDiskEncryptionConfiguration(new[] { DiskEncryptionTarget.OsDisk });
                cmdlet.VirtualMachineConfiguration.DiskEncryptionConfiguration.Targets.Clear();
                PSPoolEndpointConfiguration endpoints = new PSPoolEndpointConfiguration(new[]
                {
                    new InboundNatPool("ssh", InboundEndpointProtocol.Tcp, 22, 15000, 15099, new[]
                    {
                        new NetworkSecurityGroupRule(150, NetworkSecurityGroupRuleAccess.Allow, "10.0.0.0/24", new[] { "1-65535" }),
                    }),
                });
                ((IList<string>)endpoints.InboundNatPools[0].NetworkSecurityGroupRules[0].SourcePortRanges).Clear();
                cmdlet.NetworkConfiguration = new PSNetworkConfiguration { EndpointConfiguration = endpoints };
                return cmdlet;
            });

            FakeBatchService.AssertJson("['osdisk']", body.SelectToken("virtualMachineConfiguration.diskEncryptionConfiguration.targets"));
            FakeBatchService.AssertJson("['1-65535']", body.SelectToken(
                "networkConfiguration.endpointConfiguration.inboundNATPools[0].networkSecurityGroupRules[0].sourcePortRanges"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EmptyCollectionsZeroFalseAndUnknownTextAreNotDefaults()
        {
            JObject body = CompareCreates(() =>
            {
                NewBatchPoolCommand cmdlet = Minimal();
                cmdlet.TargetLowPriorityComputeNodes = 0;
                cmdlet.ResizeTimeout = TimeSpan.Zero;
                cmdlet.Metadata = new Hashtable();
                cmdlet.UserAccount = Array.Empty<PSUserAccount>();
                cmdlet.ApplicationPackageReferences = Array.Empty<PSApplicationPackageReference>();
                cmdlet.MountConfiguration = Array.Empty<PSMountConfiguration>();
                cmdlet.VirtualMachineConfiguration = NewVM();
                cmdlet.VirtualMachineConfiguration.DataDisks = Array.Empty<PSDataDisk>();
                cmdlet.VirtualMachineConfiguration.Extensions = Array.Empty<PSVMExtension>();
                cmdlet.VirtualMachineConfiguration.ContainerConfiguration = new PSContainerConfiguration
                {
                    Type = "future_Container-Type",
                    ContainerImageNames = Array.Empty<string>(),
                    ContainerRegistries = Array.Empty<PSContainerRegistry>(),
                };
                cmdlet.VirtualMachineConfiguration.OSDisk = new PSOSDisk
                {
                    ManagedDisk = new PSManagedDisk(securityProfile: new PSVMDiskSecurityProfile { SecurityEncryptionType = "OtherSecurity" }),
                };
                cmdlet.StartTask = new PSStartTask("cmd")
                {
                    WaitForSuccess = false,
                    UserIdentity = new PSUserIdentity("user"),
                    ResourceFiles = Array.Empty<PSResourceFile>(),
                    EnvironmentSettings = new OrderedDictionary { { "empty", string.Empty }, { "missing", null } },
                    ContainerSettings = new PSTaskContainerSettings("image") { ContainerHostBatchBindMounts = Array.Empty<PSContainerHostBatchBindMountEntry>() },
                };
                return cmdlet;
            });

            Assert.Null(body["targetDedicatedNodes"]);
            Assert.Equal(0, (int)body["targetLowPriorityNodes"]);
            Assert.Equal("PT0S", (string)body["resizeTimeout"]);
            FakeBatchService.AssertJson("[]", body["metadata"]);
            Assert.Equal("future_Container-Type", (string)body.SelectToken("virtualMachineConfiguration.containerConfiguration.type"));
            Assert.Equal("OtherSecurity", (string)body.SelectToken("virtualMachineConfiguration.osDisk.managedDisk.securityProfile.securityEncryptionType"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("required value")]
        [InlineData("enum name")]
        [InlineData("identity")]
        [InlineData("metadata value")]
        public void APoolWithoutAValueThatTrack2NeedsStaysOnTrack1(string missing)
        {
            using (FakeBatchService service = new FakeBatchService(Mock.Of<ITestOutputHelper>()))
            {
                NewPoolParameters pool = Parameters(service.Context, AllSettings());
                Assert.True(Track2ModelMapper.CanCreatePool(pool));

                switch (missing)
                {
                    case "required value":
                        pool.StartTask.CommandLine = null;
                        break;
                    case "enum name":
                        pool.UpgradePolicy = new PSUpgradePolicy((UpgradeMode)998);
                        break;
                    case "identity":
                        pool.VirtualMachineConfiguration.ContainerConfiguration.ContainerRegistries[1].IdentityReference.ResourceId = string.Empty;
                        break;
                    case "metadata value":
                        pool.Metadata["one"] = null;
                        break;
                }

                Assert.False(Track2ModelMapper.CanCreatePool(pool));
                Assert.Empty(service.Requests);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpStatusCode.Created)]
        [InlineData(HttpStatusCode.Conflict)]
        public void ACreateMakesTheSameSettingsReadOnlyAsCloudPoolCommit(HttpStatusCode answer)
        {
            using (FakeBatchService service = new FakeBatchService(Mock.Of<ITestOutputHelper>()))
            {
                service.Handler.On("POST /pools", answer);
                bool refused = answer == HttpStatusCode.Conflict;

                // The public .NET method stays on Track 1 and calls CloudPool.Commit.
                var track1Client = new Microsoft.Azure.Commands.Batch.Models.BatchClient();
                NewPoolParameters track1 = Parameters(service.Context, AllSettings());
                Assert.Equal(refused ? typeof(BatchException) : null, Record.Exception(() => track1Client.CreatePool(track1))?.GetType());

                NewPoolParameters track2 = Parameters(service.Context, AllSettings());
                var request = Track2ModelMapper.ToTrack2(track2);
                Track2ModelMapper.FreezePoolSettings(track2);
                Assert.Equal(refused ? typeof(RequestFailedException) : null, Record.Exception(() => service.Context.Track2Client.CreatePool(request))?.GetType());

                List<string> readOnly = ReadOnlySettings(track1, "pool");
                Assert.Contains("pool.VirtualMachineConfiguration.OSDisk.ManagedDisk.SecurityProfile.SecurityEncryptionType: " + ReadOnlyError, readOnly);
                Assert.Equal(readOnly, ReadOnlySettings(track2, "pool"));

                // A second pool can't use the same VM configuration, and nothing is sent for it.
                NewPoolParameters second1 = Parameters(service.Context, Minimal());
                second1.VirtualMachineConfiguration = track1.VirtualMachineConfiguration;
                NewPoolParameters second2 = Parameters(service.Context, Minimal());
                second2.VirtualMachineConfiguration = track2.VirtualMachineConfiguration;
                Assert.Equal(ReadOnlyError, Assert.Throws<InvalidOperationException>(() => track1Client.CreatePool(second1)).Message);
                Assert.Equal(ReadOnlyError, Assert.Throws<InvalidOperationException>(() => Track2ModelMapper.ToTrack2(second2)).Message);
                Assert.Equal(2, service.Requests.Count);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        [InlineData(false, true)]
        public void ReusingTheVMConfigurationStillFailsBeforeTheSecondRequest(bool firstOnTrack2, bool secondOnTrack2)
        {
            using (FakeBatchService service = NewService())
            {
                service.Handler.On("POST /pools", HttpStatusCode.Created);
                PSVirtualMachineConfiguration vm = NewVM();
                NewBatchPoolCommand first = Minimal();
                first.VirtualMachineConfiguration = vm;
                service.Context.OnTrack2 = firstOnTrack2;
                Assert.Empty(service.Run(first));

                NewBatchPoolCommand second = Minimal();
                second.Id = "pool2";
                second.VirtualMachineConfiguration = vm;
                service.Context.OnTrack2 = secondOnTrack2;
                InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => service.Run(second));
                Assert.Equal(ReadOnlyError, error.Message);
                AssertCreate(Assert.Single(service.Requests), firstOnTrack2);
                Assert.NotNull(CreatedClients.Track2(service.Context));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("metadata")]
        [InlineData("emptyImageId")]
        [InlineData("missingCommand")]
        [InlineData("missingType")]
        [InlineData("numericEnum")]
        [InlineData("behaviors")]
        public void Track1OnlyInputsDoNotChangeTheNextRecord(string kind)
        {
            using (FakeBatchService service = NewService())
            {
                service.Handler.On("POST /pools", HttpStatusCode.Created);
                NewBatchPoolCommand cmdlet = Minimal();
                cmdlet.VirtualMachineConfiguration = NewVM();
                switch (kind)
                {
                    case "metadata":
                        cmdlet.Metadata = new Hashtable { { "missing", null } };
                        break;
                    case "emptyImageId":
                        cmdlet.VirtualMachineConfiguration.ImageReference = new PSImageReference { VirtualMachineImageId = string.Empty };
                        break;
                    case "missingCommand":
                        cmdlet.StartTask = new PSStartTask();
                        break;
                    case "missingType":
                        cmdlet.VirtualMachineConfiguration.ContainerConfiguration = new PSContainerConfiguration();
                        break;
                    case "numericEnum":
                        cmdlet.UpgradePolicy = new PSUpgradePolicy((UpgradeMode)998);
                        break;
                    case "behaviors":
                        cmdlet.AdditionalBehaviors = new List<BatchClientBehavior>();
                        break;
                }

                Assert.Empty(service.Run(cmdlet));
                Assert.Null(CreatedClients.Track2(service.Context));
                JObject old = AssertCreate(Assert.Single(service.Requests), track2: false);
                if (kind == "numericEnum")
                {
                    Assert.Equal(JTokenType.Integer, old.SelectToken("upgradePolicy.mode").Type);
                }

                cmdlet.Metadata = null;
                cmdlet.VirtualMachineConfiguration = NewVM();
                cmdlet.StartTask = null;
                cmdlet.UpgradePolicy = null;
                cmdlet.AdditionalBehaviors = null;
                cmdlet.Id = "pool2";
                Assert.Empty(service.Run(cmdlet));
                Assert.Equal("pool2", (string)AssertCreate(Assert.Single(service.Requests.Skip(1)), track2: true)["id"]);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DecliningShouldProcessNeitherOpensAClientNorFreezesTheVM()
        {
            using (FakeBatchService service = NewService())
            {
                service.Handler.On("POST /pools", HttpStatusCode.Created);
                NewBatchPoolCommand cmdlet = Minimal();
                cmdlet.VirtualMachineConfiguration = NewVM();
                cmdlet.BatchContext = service.Context;
                cmdlet.BatchClient = new Microsoft.Azure.Commands.Batch.Models.BatchClient();
                Mock<ICommandRuntime> runtime = new Mock<ICommandRuntime>();
                runtime.Setup(r => r.ShouldProcess("AzureBatchPool")).Returns(false);
                cmdlet.CommandRuntime = runtime.Object;

                cmdlet.ExecuteCmdlet();

                runtime.Verify(r => r.ShouldProcess("AzureBatchPool"), Times.Once);
                Assert.Empty(service.Requests);
                Assert.Null(CreatedClients.Track1(service.Context));
                Assert.Null(CreatedClients.Track2(service.Context));
                cmdlet.VirtualMachineConfiguration.LicenseType = "Windows_Server";
                Assert.Empty(service.Run(cmdlet));
                AssertCreate(Assert.Single(service.Requests), track2: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ARejectedPoolKeepsTheBatchErrorAndFrozenInputsAndIsNeverSentAgain()
        {
            const string requestId = "7d1e2f3a-8b9c-4d0e-a1f2-b3c4d5e6f701";
            const string errorBody = "{ 'code': 'PoolExists', 'message': { 'lang': 'en-US', 'value': 'The pool already exists.' } }";
            using (FakeBatchService service = NewService())
            {
                service.Handler.On("POST /pools", HttpStatusCode.Conflict, FakeBatchService.Json(errorBody), new Dictionary<string, string>
                {
                    { "Request-Id", requestId },
                    { "client-request-id", "0f6c3a52-4c5e-4d5b-9b7e-3f2a1c9d8e01" },
                });
                JObject expected = null;
                foreach (bool track2 in new[] { false, true })
                {
                    service.Context.OnTrack2 = track2;
                    NewBatchPoolCommand cmdlet = Minimal();
                    cmdlet.VirtualMachineConfiguration = NewVM();
                    cmdlet.UserAccount = new[] { new PSUserAccount("worker", Marker) };
                    List<object> output = new List<object>();
                    BatchException error = Assert.Throws<BatchException>(() => service.Run(cmdlet, output));

                    Assert.Empty(output);
                    Assert.Equal(HttpStatusCode.Conflict, error.RequestInformation.HttpStatusCode);
                    Assert.Equal("PoolExists", error.RequestInformation.BatchError.Code);
                    Assert.Null(error.RequestInformation.ClientRequestId);
                    Assert.Equal(track2 ? requestId : null, error.RequestInformation.ServiceRequestId);
                    Assert.Equal(string.Join(Environment.NewLine, "HttpStatusCode: Conflict", "StatusMessage: Conflict",
                        "ClientRequestId: ", "RequestId: " + (track2 ? requestId : ""), "", "Error code: PoolExists",
                        "Message: The pool already exists.", ""), error.Message);
                    BatchErrorException inner = Assert.IsType<BatchErrorException>(error.InnerException);
                    Assert.DoesNotContain(Marker, error.ToString());
                    Assert.Equal(HttpMethod.Post, inner.Request.Method);
                    Assert.Equal(new[] { "REDACTED" }, inner.Request.Headers["Authorization"]);

                    Assert.Throws<InvalidOperationException>(() => service.Run(cmdlet));
                    RecordedRequest request = Assert.Single(service.Requests);
                    JObject sent = AssertCreate(request, track2);
                    // Only the nested copy of the request already contains this value on Track 1.
                    Assert.Equal(request.Uri, inner.Request.RequestUri);
                    FakeBatchService.AssertJson(inner.Request.Content, sent);
                    if (track2)
                    {
                        FakeBatchService.AssertJson(expected.ToString(Formatting.None), sent);
                    }
                    else
                    {
                        expected = sent;
                    }

                    service.Requests.Clear();
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorIsTheSameOnBothSdks()
        {
            // Also without a connection. And Ctrl+C can end the call to Track 2.
            FakeBatchService.AssertSameError(Mock.Of<ITestOutputHelper>(), Minimal);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void APoolIsSentOnceMoreIfItsAnswerGotLost()
        {
            // The first request created the pool, so Batch refuses the second one, on both SDKs.
            FakeBatchService.AssertSameRetry(Mock.Of<ITestOutputHelper>(), Minimal, HttpStatusCode.Conflict,
                FakeBatchService.Json("{ 'code': 'PoolExists', 'message': { 'lang': 'en-US', 'value': 'The pool already exists.' } }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ATransientFailureRetriesTheSamePoolOnTrack2()
        {
            using (FakeBatchService service = NewService())
            {
                service.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 1;
                    options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                };
                service.Handler.On("POST /pools", () => new HttpResponseMessage(
                    service.Requests.Count == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.Created)
                {
                    Content = new StringContent("{}"),
                });

                Assert.Empty(service.Run(AllSettings()));

                Assert.Collection(service.Requests,
                    first => AssertCreate(first, track2: true),
                    retry => AssertCreate(retry, track2: true));
                Assert.Equal(service.Requests[0].Body, service.Requests[1].Body);
                Assert.Null(CreatedClients.Track1(service.Context));
            }
        }

        private static NewBatchPoolCommand Minimal()
        {
            return new NewBatchPoolCommand { Id = "pool1", VirtualMachineSize = "standard_d2s_v3" };
        }

        private static PSVirtualMachineConfiguration NewVM()
        {
            return new PSVirtualMachineConfiguration(new PSImageReference("windowsserver", "microsoftwindowsserver", "2022-datacenter", "latest"),
                "batch.node.windows amd64");
        }

        // A serialization fixture, not a deployable combination of OS, disk and mount choices.
        internal static NewBatchPoolCommand AllSettings()
        {
            PSVirtualMachineConfiguration vm = NewVM();
            vm.WindowsConfiguration = new PSWindowsConfiguration(false);
            vm.LicenseType = "Windows_Server";
            vm.DataDisks = new List<PSDataDisk>
            {
                new PSDataDisk(0, 128, CachingType.ReadOnly, StorageAccountType.PremiumLrs),
                new PSDataDisk(1, 256),
            };
            vm.DiskEncryptionConfiguration = new PSDiskEncryptionConfiguration(new[] { DiskEncryptionTarget.OsDisk, DiskEncryptionTarget.TemporaryDisk });
            vm.OSDisk = new PSOSDisk
            {
                Caching = CachingType.ReadWrite,
                DiskSizeGB = 64,
                WriteAcceleratorEnabled = false,
                EphemeralOSDiskSettings = new PSDiffDiskSettings { Placement = DiffDiskPlacement.CacheDisk },
                ManagedDisk = new PSManagedDisk(StorageAccountType.StandardSSDLRS, new PSVMDiskSecurityProfile { SecurityEncryptionType = "VMGuestStateOnly" }),
            };
            vm.SecurityProfile = new PSSecurityProfile
            {
                SecurityType = SecurityTypes.ConfidentialVM,
                EncryptionAtHost = true,
                UefiSettings = new PSUefiSettings { SecureBootEnabled = true, VTpmEnabled = false },
            };
            vm.NodePlacementConfiguration = new PSNodePlacementConfiguration(NodePlacementPolicyType.Zonal);
            vm.ServiceArtifactReference = new PSServiceArtifactReference(Gallery + "serviceArtifacts/artifact1/vmArtifactsProfiles/profile1");
            vm.ContainerConfiguration = new PSContainerConfiguration
            {
                Type = "dockerCompatible",
                ContainerImageNames = new[] { "ubuntu", "registry.example/tools" },
                ContainerRegistries = new[]
                {
                    new PSContainerRegistry("user", Marker, "registry.example"),
                    new PSContainerRegistry(registryServer: "https://second.example", identityReference: new PSComputeNodeIdentityReference { ResourceId = Identity }),
                },
            };
            vm.Extensions = new[]
            {
                new PSVMExtension("script", "publisher", "CustomScript")
                {
                    TypeHandlerVersion = "2.1",
                    AutoUpgradeMinorVersion = true,
                    EnableAutomaticUpgrade = false,
                    Settings = new Hashtable
                    {
                        { "start", new DateTime(2026, 12, 31, 10, 11, 12, DateTimeKind.Unspecified) },
                        { "values", new object[] { true, 7, new Hashtable { { "nested", "azure-powershell-json:false" } } } },
                    },
                    ProtectedSettings = new Hashtable { { "key", Marker }, { "active", true } },
                    ProvisionAfterExtensions = new[] { "monitor" },
                },
                new PSVMExtension("monitor", "publisher", "Monitor") { Settings = new Hashtable(), ProtectedSettings = new[] { 2, 3 } },
            };

            NewBatchPoolCommand cmdlet = Minimal();
            cmdlet.DisplayName = "Pool one";
            cmdlet.VirtualMachineConfiguration = vm;
            cmdlet.TargetDedicatedComputeNodes = 0;
            cmdlet.TargetLowPriorityComputeNodes = 3;
            cmdlet.ResizeTimeout = TimeSpan.FromMinutes(20);
            cmdlet.InterComputeNodeCommunicationEnabled = true;
            cmdlet.TaskSlotsPerNode = 4;
            cmdlet.TaskSchedulingPolicy = new PSTaskSchedulingPolicy(ComputeNodeFillType.Pack);
            cmdlet.UpgradePolicy = new PSUpgradePolicy(UpgradeMode.Rolling)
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
                    PauseTimeBetweenBatches = TimeSpan.FromSeconds(90).Add(TimeSpan.FromTicks(1)),
                    PrioritizeUnhealthyInstances = true,
                    RollbackFailedInstancesOnPolicyBreach = false,
                },
            };
            cmdlet.NetworkConfiguration = new PSNetworkConfiguration
            {
                SubnetId = ResourceGroup + "Microsoft.Network/virtualNetworks/vnet1/subnets/subnet1",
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
                PublicIPAddressConfiguration = new PSPublicIPAddressConfiguration(IPAddressProvisioningType.UserManaged)
                {
                    IpAddressIds = new[] { ResourceGroup + "Microsoft.Network/publicIPAddresses/ip1" },
                },
            };
            cmdlet.UserAccount = new[]
            {
                new PSUserAccount("linux", Marker, ElevationLevel.Admin, new PSLinuxUserConfiguration(1001, 1002, Marker)),
                new PSUserAccount("windows", Marker, windowsUserConfiguration: new PSWindowsUserConfiguration(LoginMode.Interactive)),
            };
            cmdlet.StartTask = new PSStartTask("cmd /c echo hello")
            {
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Pool, ElevationLevel.Admin)),
                MaxTaskRetryCount = 0,
                WaitForSuccess = false,
                EnvironmentSettings = new OrderedDictionary { { "A", 42 }, { "B", null } },
                ResourceFiles = new[]
                {
                    new PSResourceFile(ResourceFile.FromUrl("https://files.example/path%2Ffile", "file", "0755")),
                    new PSResourceFile(ResourceFile.FromStorageContainerUrl("https://files.example/container",
                        new ComputeNodeIdentityReference { ResourceId = Identity }, "inputs", "data/", null)),
                    new PSResourceFile(ResourceFile.FromAutoStorageContainer("auto", "path", "prefix", "0600")),
                },
                ContainerSettings = new PSTaskContainerSettings("registry.example/tools", "--rm",
                    new PSContainerRegistry("user", Marker, "registry.example"), ContainerWorkingDirectory.ContainerImageDefault)
                {
                    ContainerHostBatchBindMounts = new[] { new PSContainerHostBatchBindMountEntry { Source = "Shared", IsReadOnly = true } },
                },
            };
            cmdlet.Metadata = new OrderedDictionary { { "one", "value" }, { "two", 42 } };
            cmdlet.ApplicationPackageReferences = new[]
            {
                new PSApplicationPackageReference { ApplicationId = ResourceGroup + "Microsoft.Batch/batchAccounts/account/applications/app1", Version = "1.0" },
                new PSApplicationPackageReference { ApplicationId = "app2" },
            };
            cmdlet.MountConfiguration = new[]
            {
                new PSMountConfiguration(new PSAzureBlobFileSystemConfiguration("a", "b", "blob1", AzureStorageAuthenticationKey.FromAccountKey(Marker))),
                new PSMountConfiguration(new PSAzureBlobFileSystemConfiguration("a", "c", "blob2", AzureStorageAuthenticationKey.FromSasKey(Marker))),
                new PSMountConfiguration(new PSAzureBlobFileSystemConfiguration("a", "d", "blob3",
                    new PSComputeNodeIdentityReference { ResourceId = Identity }, "-o allow_other")),
                new PSMountConfiguration(new PSAzureFileShareConfiguration("a", "https://Files.Example/share/./folder", "share", Marker, "-o vers=3.0")),
                new PSMountConfiguration(new PSNfsMountConfiguration("10.0.0.4:/exports", "nfs", "-o rw")),
                new PSMountConfiguration(new PSCifsMountConfiguration("user", Marker, "//10.0.0.5/share", "cifs", "-o ro")),
            };
            return cmdlet;
        }

        // As in New-AzBatchPool.
        private static NewPoolParameters Parameters(BatchAccountContext context, NewBatchPoolCommand cmdlet)
        {
            return new NewPoolParameters(context, cmdlet.Id)
            {
                VirtualMachineSize = cmdlet.VirtualMachineSize,
                DisplayName = cmdlet.DisplayName,
                ResizeTimeout = cmdlet.ResizeTimeout,
                TargetDedicatedComputeNodes = cmdlet.TargetDedicatedComputeNodes,
                TargetLowPriorityComputeNodes = cmdlet.TargetLowPriorityComputeNodes,
                AutoScaleEvaluationInterval = cmdlet.AutoScaleEvaluationInterval,
                AutoScaleFormula = cmdlet.AutoScaleFormula,
                TaskSlotsPerNode = cmdlet.TaskSlotsPerNode,
                TaskSchedulingPolicy = cmdlet.TaskSchedulingPolicy,
                UpgradePolicy = cmdlet.UpgradePolicy,
                Metadata = cmdlet.Metadata,
                InterComputeNodeCommunicationEnabled = cmdlet.InterComputeNodeCommunicationEnabled.IsPresent,
                StartTask = cmdlet.StartTask,
                ApplicationPackageReferences = cmdlet.ApplicationPackageReferences,
                VirtualMachineConfiguration = cmdlet.VirtualMachineConfiguration,
                NetworkConfiguration = cmdlet.NetworkConfiguration,
                UserAccounts = cmdlet.UserAccount,
                MountConfiguration = cmdlet.MountConfiguration,
            };
        }

        /// <summary>
        /// The nested settings that can't be changed, each with the error for it.
        /// </summary>
        private static List<string> ReadOnlySettings(object settings, string path)
        {
            List<string> result = new List<string>();
            if (settings is IEnumerable items && !(settings is string))
            {
                int index = 0;
                foreach (object item in items)
                {
                    result.AddRange(ReadOnlySettings(item, path + "[" + index++ + "]"));
                }
            }
            else if (settings?.GetType().Assembly == typeof(PSStartTask).Assembly)
            {
                foreach (PropertyInfo property in settings.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    string name = path + "." + property.Name;
                    object value = property.GetValue(settings);
                    if (property.GetSetMethod() != null && Record.Exception(() => property.SetValue(settings, value)) is Exception error)
                    {
                        result.Add(name + ": " + error.InnerException.Message);
                    }

                    result.AddRange(ReadOnlySettings(value, name));
                }
            }

            return result;
        }

        private static FakeBatchService NewService()
        {
            // Don't print the request bodies containing the synthetic credentials.
            return new FakeBatchService(Mock.Of<ITestOutputHelper>(), onTrack2: true);
        }

        private static JObject CompareCreates(Func<NewBatchPoolCommand> create, Action<JObject> adaptExpected = null)
        {
            using (FakeBatchService service = NewService())
            {
                service.Handler.On("POST /pools", HttpStatusCode.Created);
                NewBatchPoolCommand cmdlet = create();
                Assert.Empty(service.Run(cmdlet));
                Assert.Null(CreatedClients.Track1(service.Context));
                JObject actual = AssertCreate(Assert.Single(service.Requests), track2: true);
                Mock.Get(cmdlet.CommandRuntime).Verify(r => r.WriteVerbose(It.Is<string>(line => line.EndsWith("Creating pool pool1"))), Times.Once);

                service.Context.OnTrack2 = false;
                NewBatchPoolCommand original = create();
                Assert.Empty(service.Run(original));
                JObject expected = AssertCreate(Assert.Single(service.Requests.Skip(1)), track2: false);
                Mock.Get(original.CommandRuntime).Verify(r => r.WriteVerbose(It.Is<string>(line => line.EndsWith("Creating pool pool1"))), Times.Once);
                adaptExpected?.Invoke(expected);
                FakeBatchService.AssertJson(expected.ToString(Formatting.None), actual);
                return actual;
            }
        }

        private static JObject AssertCreate(RecordedRequest request, bool track2)
        {
            string version = track2 ? FakeBatchService.Track2ApiVersion : FakeBatchService.Track1ApiVersion;
            Assert.Equal("POST", request.Method);
            Assert.Equal(FakeBatchService.AccountUrl + "/pools?api-version=" + version, request.Uri.AbsoluteUri);
            Assert.Equal("application/json; odata=minimalmetadata" + (track2 ? "" : "; charset=utf-8"), request.ContentHeaders["Content-Type"]);
            Assert.StartsWith("SharedKey account:", request.Authorization, StringComparison.Ordinal);
            Assert.True(Guid.TryParse(request.Headers["client-request-id"], out _));
            Assert.True(request.Headers.ContainsKey("ocp-date"));
            if (track2)
            {
                Assert.Equal("true", request.Headers["return-client-request-id"]);
                Assert.False(request.Headers.ContainsKey("Accept-Language"));
            }
            else
            {
                Assert.False(request.Headers.ContainsKey("return-client-request-id"));
                Assert.Equal("en-US", request.Headers["Accept-Language"]);
            }

            return Assert.IsType<JObject>(FakeBatchService.Body(request));
        }
    }
}
