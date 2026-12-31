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

using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using Xunit;
using Xunit.Abstractions;
using BatchErrorException = Microsoft.Azure.Batch.Protocol.Models.BatchErrorException;
using HttpPipelinePosition = Azure.Core.HttpPipelinePosition;
using RetryPolicyProvider = Microsoft.Azure.Batch.RetryPolicyProvider;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// Shared checks for objects that one cmdlet reads and another saves. A script must see the same object and a save must
    /// send the same bytes on both SDKs. The derived class supplies the cmdlets and the sample object.
    /// </summary>
    public abstract class Track2ReadAndSaveTests : RMTestBase
    {
        private readonly ITestOutputHelper testOutput;

        protected Track2ReadAndSaveTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
        }

        /// <summary>
        /// The kind of object that the derived class is for, with its cmdlets.
        /// </summary>
        protected abstract Kind Objects { get; }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ReadingGivesTheSameObjectsOnBothSdks()
        {
            Kind kind = this.Objects;
            // With everything, with only an ID, and as after a -Select without the ID.
            string[] items = { kind.Json, "{ 'id': 'item1' }", "{ 'state': 'active' }" };
            foreach (string item in items)
            {
                using (FakeBatchService track1 = NewService(kind, onTrack2: false, json: item))
                using (FakeBatchService track2 = NewService(kind, onTrack2: true, json: item))
                {
                    AssertSame(kind, new List<object> { Read(track1, kind) }, new List<object> { Read(track2, kind) });
                    track2.AssertOnlyRequest("GET", kind.ListPath + "/item1");
                }
            }

            using (FakeBatchService track1 = NewService(kind, onTrack2: false))
            using (FakeBatchService track2 = NewService(kind, onTrack2: true))
            {
                string page = FakeBatchService.Json("{ 'value': [ " + string.Join(", ", items) + " ] }");
                track1.Handler.On("GET " + kind.ListPath, HttpStatusCode.OK, page);
                track2.Handler.On("GET " + kind.ListPath, HttpStatusCode.OK, page);

                List<object> objects = track1.Run(kind.NewGet(null, 0));
                Assert.Equal(items.Length, objects.Count);
                Assert.All(kind.NotShown(objects[0]), setting => Assert.NotNull(setting));
                AssertSame(kind, objects, track2.Run(kind.NewGet(null, 0)));
                track2.AssertOnlyRequest("GET", kind.ListPath);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void AListFollowsTheServicesLinkUntilMaxCount(bool onTrack2)
        {
            Kind kind = this.Objects;
            string nextLink = FakeBatchService.AccountUrl + kind.ListPath + "?api-version=" + FakeBatchService.Track1ApiVersion + "&$skiptoken=a%2Bb%3D";
            foreach ((int maxCount, int pages, int written) in new[] { (1, 1, 1), (2, 1, 2), (3, 2, 3), (0, 2, 3) })
            {
                using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2))
                {
                    service.Handler.OnPages("GET " + kind.ListPath,
                        FakeBatchService.Json("{ 'value': [ { 'id': 'item1' }, { 'id': 'item2' } ], 'odata.nextLink': '" + nextLink + "' }"),
                        FakeBatchService.Json("{ 'value': [ { 'id': 'item3' } ] }"));

                    Assert.Equal(written, service.Run(kind.NewGet(null, maxCount)).Count);

                    Assert.Equal(pages, service.Requests.Count);
                    Assert.All(service.Requests, service.AssertApiVersion);
                    if (pages == 2)
                    {
                        Assert.Equal("GET " + nextLink, service.Requests[1].Method + " " + service.Requests[1].Uri.AbsoluteUri);
                    }
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AValueThatTrack1CannotReadIsTheSameErrorBeforeAnythingIsWritten()
        {
            Kind kind = this.Objects;
            const string Unknown = "{ 'id': 'item1', 'state': 'new' }";
            foreach (string id in new[] { "item1", null })
            {
                List<SerializationException> errors = new List<SerializationException>();
                foreach (bool onTrack2 in new[] { false, true })
                {
                    using (FakeBatchService service = NewService(kind, onTrack2, json: Unknown))
                    {
                        service.Handler.On("GET " + kind.ListPath, HttpStatusCode.OK,
                            FakeBatchService.Json("{ 'value': [ { 'id': 'item0', 'state': 'active' }, " + Unknown + " ] }"));
                        List<object> output = new List<object>();
                        errors.Add(Assert.Throws<SerializationException>(() => service.Run(kind.NewGet(id, 1), output)));
                        Assert.Empty(output);
                        service.AssertApiVersion(Assert.Single(service.Requests));
                    }
                }

                Assert.Equal(errors[0].Message, errors[1].Message);
                Assert.Equal(errors[0].Content, errors[1].Content);
                Assert.Equal(errors[0].InnerException.Message, errors[1].InnerException.Message);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorOfAReadIsTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(this.testOutput, () => this.Objects.NewGet("item1", 0));
            FakeBatchService.AssertSameError(this.testOutput, () => this.Objects.NewGet(null, 0));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ASaveSendsTheSameBytesOnBothSdks()
        {
            Kind kind = this.Objects;
            foreach ((string json, bool change) in new[] { (kind.JsonToSave, false), (kind.JsonToSave, true), ("{ 'id': 'item1' }", false) })
            {
                List<RecordedRequest> saves = new List<RecordedRequest>();
                // The last one is .NET code: it calls the public method, which is Track 1, with an object that Track 2 read.
                foreach ((bool readOnTrack2, bool saveOnTrack2) in new[] { (false, false), (true, true), (true, false) })
                {
                    using (FakeBatchService service = NewService(kind, readOnTrack2, json: json))
                    {
                        object item = Read(service, kind);
                        if (change)
                        {
                            kind.Change(item);
                        }

                        if (readOnTrack2 && !saveOnTrack2)
                        {
                            kind.SaveFromDotNet(service.Context, item);
                        }
                        else
                        {
                            Assert.Empty(service.Run(kind.NewSet(item)));
                        }

                        Assert.Equal(2, service.Requests.Count);
                        Assert.Equal(saveOnTrack2, FakeBatchService.IsFromTrack2(service.Requests[1]));
                        saves.Add(service.Requests[1]);
                    }
                }

                Assert.Equal(kind.ReadAndSave("item1").Last(), Sent(saves[0]));
                AssertSameSaves(saves);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnObjectFromTheSecondPageIsSavedAsOneThatWasReadByItsId()
        {
            Kind kind = this.Objects;
            // With everything, and as after -Select id,metadata.
            foreach (string json in new[] { kind.JsonToSave, "{ 'id': 'item1', 'metadata': " + Metadata + " }" })
            {
                List<RecordedRequest> saves = new List<RecordedRequest>();
                foreach ((bool fromList, bool onTrack2) in new[] { (false, false), (true, false), (true, true) })
                {
                    using (FakeBatchService service = NewService(kind, onTrack2, json: json))
                    using (FakeBatchService caller = new FakeBatchService(this.testOutput, onTrack2: true))
                    {
                        string nextLink = FakeBatchService.AccountUrl + kind.ListPath + "?api-version=" + FakeBatchService.Track1ApiVersion + "&$skiptoken=page2";
                        service.Handler.OnPages("GET " + kind.ListPath,
                            FakeBatchService.Json("{ 'value': [ { 'id': 'item0' } ], 'odata.nextLink': '" + nextLink + "' }"),
                            FakeBatchService.Json("{ 'value': [ " + json + " ] }"));
                        object item = fromList ? service.Run(kind.NewGet(null, 0)).Last() : Read(service, kind);

                        Assert.Empty(caller.Run(kind.NewSet(item)));

                        Assert.Empty(caller.Requests);
                        Assert.Equal(fromList ? 3 : 2, service.Requests.Count);
                        Assert.All(service.Requests, service.AssertApiVersion);
                        saves.Add(service.Requests.Last());
                    }
                }

                Assert.Equal(kind.ReadAndSave("item1").Last(), Sent(saves[0]));
                AssertSameSaves(saves);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorOfASaveIsTheSameOnBothSdks()
        {
            Kind kind = this.Objects;
            List<BatchException> errors = new List<BatchException>();
            foreach (bool onTrack2 in new[] { false, true })
            {
                using (FakeBatchService service = NewService(kind, onTrack2, saveAnswer: HttpStatusCode.Conflict))
                {
                    object item = Read(service, kind);
                    errors.Add(Assert.Throws<BatchException>(() => service.Run(kind.NewSet(item))));
                    Assert.All(service.Requests, service.AssertApiVersion);
                }
            }

            Assert.Contains("TestConflict", errors[0].Message);
            Assert.Equal(errors[0].Message, errors[1].Message);
            BatchErrorException below1 = Assert.IsType<BatchErrorException>(errors[0].InnerException);
            BatchErrorException below2 = Assert.IsType<BatchErrorException>(errors[1].InnerException);
            Assert.Equal(below1.Response.Content, below2.Response.Content);
            Assert.Equal(below1.Request.RequestUri, below2.Request.RequestUri);
            Assert.Equal(below1.Request.Content, below2.Request.Content);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void ASaveIsSentAgainAfterALostAnswer(bool onTrack2)
        {
            Kind kind = this.Objects;
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2))
            {
                // Both SDKs try 7 times, as for customers, but hardly wait in between.
                TimeSpan wait = TimeSpan.FromMilliseconds(1);
                service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.LinearRetryProvider(wait, 6));
                service.Context.ConfigureTrack2 = options =>
                {
                    options.Retry.MaxRetries = 6;
                    options.Retry.Delay = wait;
                };
                service.Handler
                    .On("GET ", HttpStatusCode.OK, FakeBatchService.Json(kind.JsonToSave))
                    .On(kind.SaveMethod, () => service.Requests.Count == 2
                        ? throw new HttpRequestException("The connection was closed.")
                        : new HttpResponseMessage(kind.SaveAnswer));

                Assert.Empty(service.Run(kind.NewSet(Read(service, kind))));

                Assert.Equal(3, service.Requests.Count);
                Assert.All(service.Requests, service.AssertApiVersion);
                AssertSameSaves(service.Requests.Skip(1).ToList());
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void ASavedObjectIsReadOnlyEvenIfTheServiceRefusedIt(bool onTrack2)
        {
            Kind kind = this.Objects;
            foreach (bool refused in new[] { false, true })
            {
                using (FakeBatchService service = NewService(kind, onTrack2, saveAnswer: refused ? HttpStatusCode.Conflict : (HttpStatusCode?)null))
                {
                    object item = Read(service, kind);
                    if (refused)
                    {
                        Assert.Throws<BatchException>(() => service.Run(kind.NewSet(item)));
                    }
                    else
                    {
                        service.Run(kind.NewSet(item));
                    }

                    Assert.Throws<InvalidOperationException>(() => kind.Change(item));
                    Assert.Throws<InvalidOperationException>(() => service.Run(kind.NewSet(item)));
                    Assert.Equal(2, service.Requests.Count);
                    Assert.All(service.Requests, service.AssertApiVersion);
                }
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void AnObjectReadWithoutItsIdCannotBeSaved(bool onTrack2)
        {
            Kind kind = this.Objects;
            using (FakeBatchService service = NewService(kind, onTrack2, json: "{ 'state': 'active' }"))
            {
                object item = Read(service, kind);

                ValidationException error = Assert.Throws<ValidationException>(() => service.Run(kind.NewSet(item)));

                Assert.Equal(kind.IdName, error.Target);
                service.AssertApiVersion(Assert.Single(service.Requests));
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EachObjectInAPipeIsSavedInItsAccountAndOnItsSdk()
        {
            Kind kind = this.Objects;
            using (FakeBatchService first = NewService(kind, onTrack2: true, id: "a1"))
            using (FakeBatchService second = NewService(kind, onTrack2: false, id: "b1"))
            using (FakeBatchService caller = NewService(kind, onTrack2: true))
            {
                AnswerWith(first, kind, "{ 'id': 'a2' }", "a2");
                object[] items = { Read(first, kind, "a1"), Read(second, kind, "b1"), Read(first, kind, "a2") };

                // PowerShell uses one cmdlet for the whole pipe.
                BatchObjectModelCmdletBase set = kind.NewSet(null);
                foreach (object item in items)
                {
                    kind.SetInput(set, item);
                    Assert.Empty(caller.Run(set));
                }

                Assert.Empty(caller.Requests);
                Assert.Equal(new[] { kind.ReadAndSave("a1")[0], kind.ReadAndSave("a2")[0], kind.ReadAndSave("a1")[1], kind.ReadAndSave("a2")[1] }, first.Requests.Select(Sent));
                Assert.Equal(kind.ReadAndSave("b1"), second.Requests.Select(Sent));
                Assert.All(first.Requests, first.AssertApiVersion);
                Assert.All(second.Requests, second.AssertApiVersion);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnObjectReadBeforeAKeySwitchCannotBeSaved()
        {
            Kind kind = this.Objects;
            FakeBatchService.AssertClosedAfterAKeySwitch(this.testOutput, service =>
            {
                AnswerWith(service, kind, kind.JsonToSave, "item1");
                return Read(service, kind);
            }, kind.NewSet);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListStopsAfterAKeySwitch()
        {
            Kind kind = this.Objects;
            FakeBatchService.AssertAListStopsAfterAKeySwitch(this.testOutput, kind.ListPath, (service, maxCount) => kind.NewGet(null, maxCount));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CtrlCCanEndASave()
        {
            Kind kind = this.Objects;
            using (FakeBatchService service = NewService(kind, onTrack2: true))
            {
                FakeBatchService.CallToken callToken = new FakeBatchService.CallToken();
                service.Context.ConfigureTrack2 = options => options.AddPolicy(callToken, HttpPipelinePosition.PerCall);
                BatchObjectModelCmdletBase set = kind.NewSet(Read(service, kind));

                service.Run(set);

                Assert.Equal(2, service.Requests.Count);
                Assert.Equal(set.StopToken, callToken.Value);
            }
        }

        private FakeBatchService NewService(Kind kind, bool onTrack2, string json = null, string id = "item1", HttpStatusCode? saveAnswer = null)
        {
            FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2);
            // Track 2 doesn't try again here either.
            service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.NoRetryProvider());
            AnswerWith(service, kind, json ?? kind.JsonToSave.Replace("'id': 'item1'", "'id': '" + id + "'"), id, saveAnswer);
            return service;
        }

        private static void AnswerWith(FakeBatchService service, Kind kind, string json, string id, HttpStatusCode? saveAnswer = null)
        {
            string conflict = FakeBatchService.Json("{ 'code': 'TestConflict', 'message': { 'lang': 'en-US', 'value': 'Not now.' } }");
            string[] readAndSave = kind.ReadAndSave(id);
            service.Handler
                .On(readAndSave[1], saveAnswer ?? kind.SaveAnswer, saveAnswer == HttpStatusCode.Conflict ? conflict : null)
                .On(readAndSave[0], HttpStatusCode.OK, FakeBatchService.Json(json), new Dictionary<string, string> { { "ETag", "0x8DD12345678ABCD" } });
        }

        private static object Read(FakeBatchService service, Kind kind, string id = "item1")
        {
            return Assert.Single(service.Run(kind.NewGet(id, 0)));
        }

        private static string Sent(RecordedRequest request)
        {
            return request.Method + " " + FakeBatchService.Path(request);
        }

        /// <summary>
        /// Checks that all these saves are the same request, down to the bytes of the body, and that none has a condition such as
        /// If-Match, although the object came with an ETag.
        /// </summary>
        private static void AssertSameSaves(List<RecordedRequest> saves)
        {
            Assert.NotEmpty(saves[0].BodyBytes);
            Assert.All(saves, save =>
            {
                Assert.Equal(saves[0].Method + " " + saves[0].Uri, save.Method + " " + save.Uri);
                Assert.Equal(saves[0].BodyBytes, save.BodyBytes);
                Assert.StartsWith("application/json; odata=minimalmetadata", save.ContentHeaders["Content-Type"]);
                Assert.DoesNotContain(save.Headers.Keys, header => header.StartsWith("If-", StringComparison.OrdinalIgnoreCase));
            });
        }

        private static void AssertSame(Kind kind, List<object> track1, List<object> track2)
        {
            Assert.Empty(OutputComparer.Compare(track1, track2, "output"));
            Assert.Empty(OutputComparer.Compare(track1.Select(kind.NotShown).ToList(), track2.Select(kind.NotShown).ToList(), "not shown"));
        }

        /// <summary>
        /// One kind of object with its cmdlets.
        /// </summary>
        protected sealed class Kind
        {
            /// <summary>The path of the list. The path of an object has its ID after it.</summary>
            public string ListPath { get; init; }

            public string SaveMethod { get; init; } = "PUT";

            /// <summary>What the path of a save has after the ID.</summary>
            public string SavePath { get; init; } = string.Empty;

            public HttpStatusCode SaveAnswer { get; init; } = HttpStatusCode.OK;

            /// <summary>The name of the ID in Track 1's error for a missing one.</summary>
            public string IdName { get; init; }

            /// <summary>An object with every property that the service returns.</summary>
            public string Json { get; init; }

            /// <summary>
            /// The same without a container configuration. Today, a job or a job schedule can't be saved if its auto pool has one: the
            /// save writes lists in it that can't be changed once they come from the service.
            /// </summary>
            public string JsonToSave => Json.Replace(ContainerConfiguration, string.Empty);

            /// <summary>Gives the settings without a PowerShell property, or what they're in. A save can send some of them.</summary>
            public Func<object, object[]> NotShown { get; init; }

            /// <summary>Changes a setting that a save sends.</summary>
            public Action<object> Change { get; init; }

            /// <summary>The Get- cmdlet for an ID, or for the list if that's null, and -MaxCount.</summary>
            public Func<string, int, BatchObjectModelCmdletBase> NewGet { get; init; }

            public Func<object, BatchObjectModelCmdletBase> NewSet { get; init; }

            public Action<BatchObjectModelCmdletBase, object> SetInput { get; init; }

            /// <summary>Saves an object as a customer's own .NET code can do it.</summary>
            public Action<BatchAccountContext, object> SaveFromDotNet { get; init; }

            /// <summary>The method and the path of the read by ID, and of the save.</summary>
            public string[] ReadAndSave(string id)
            {
                return new[] { "GET " + ListPath + "/" + id, SaveMethod + " " + ListPath + "/" + id + SavePath };
            }
        }

        private const string Identity = "{ 'resourceId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity1' }";

        // The SDK's own classes can't read the second link. The third one looks like a mark of Track2Workarounds, but it isn't one.
        private const string ResourceFiles = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/files/run.sh?sv=2024-11-04&sig=a%2Bb%3D', 'filePath': 'run.sh', 'fileMode': '0755' },
            { 'httpUrl': 'https://', 'filePath': 'no-host' },
            { 'storageContainerUrl': 'https://exact-text.azure-powershell.invalid/QQ', 'blobPrefix': 'in/', 'identityReference': " + Identity + @" },
            { 'autoStorageContainerName': 'files' }
        ]";

        private const string ContainerSettings = @"{
            'containerRunOptions': '--rm', 'imageName': 'tools', 'workingDirectory': 'taskWorkingDirectory',
            'registry': { 'username': 'user1', 'registryServer': 'myregistry.azurecr.io' },
            'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task' } ]
        }";

        private const string EnvironmentSettings = "[ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ]";

        private const string Packages = "[ { 'applicationId': 'app1', 'version': '1.0' }, { 'applicationId': 'app2' } ]";

        // The second value has characters that JSON or UTF-8 writes in more than one way.
        protected const string Metadata = @"[ { 'name': 'owner', 'value': 'batch' }, { 'name': 'text', 'value': 'M\u00fcller & \u65e5\u672c \ud83d\ude80 <a/b> \u0022c\\d\u0022' }, { 'name': 'empty', 'value': '' } ]";

        private const string ContainerConfiguration = @"'containerConfiguration': { 'type': 'dockercompatible', 'containerImageNames': [ 'tools' ],
                    'containerRegistries': [ { 'registryServer': 'myregistry.azurecr.io', 'identityReference': " + Identity + @" } ] },";

        // What a pool and the pool of an auto pool have in common. Certificate references, the target node communication mode and
        // resource tags have no PowerShell property. The settings of an extension can be any JSON.
        protected const string PoolSettings = @"
            'displayName': 'Pool 1', 'vmSize': 'standard_d2s_v3',
            'virtualMachineConfiguration': {
                'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest', 'exactVersion': '24.04.202612010',
                    'virtualMachineImageId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Compute/galleries/gallery1/images/image1',
                    'sharedGalleryImageId': '/sharedGalleries/gallery1/images/image1/versions/latest', 'communityGalleryImageId': '/communityGalleries/gallery1/images/image1/versions/latest' },
                'nodeAgentSKUId': 'batch.node.ubuntu 24.04', 'licenseType': 'RHEL_BYOS', 'windowsConfiguration': { 'enableAutomaticUpdates': false },
                'dataDisks': [ { 'lun': 0, 'caching': 'readwrite', 'diskSizeGB': 128, 'storageAccountType': 'premium_lrs' } ],
                " + ContainerConfiguration + @"
                'diskEncryptionConfiguration': { 'targets': [ 'osdisk', 'temporarydisk' ] }, 'nodePlacementConfiguration': { 'policy': 'zonal' },
                'extensions': [
                    { 'name': 'script', 'publisher': 'Microsoft.Azure.Extensions', 'type': 'CustomScript', 'typeHandlerVersion': '2.1', 'autoUpgradeMinorVersion': true, 'enableAutomaticUpgrade': false,
                        'settings': { 'command': 'echo 1', 'count': 3, 'ratio': 0.5, 'on': true, 'files': [ 'a', 1, null ], 'at': '2026-12-01T08:00:00Z', 'azure-powershell-json:x': 'azure-powershell-json:5' },
                        'provisionAfterExtensions': [ 'list' ] },
                    { 'name': 'list', 'publisher': 'Contoso', 'type': 'Other', 'settings': [ 1, 'two' ] }
                ],
                'osDisk': { 'ephemeralOSDiskSettings': { 'placement': 'CacheDisk' }, 'caching': 'readonly', 'diskSizeGB': 64, 'writeAcceleratorEnabled': false,
                    'managedDisk': { 'storageAccountType': 'standardssd_lrs', 'securityProfile': { 'securityEncryptionType': 'VMGuestStateOnly' } } },
                'securityProfile': { 'securityType': 'trustedLaunch', 'encryptionAtHost': true, 'uefiSettings': { 'secureBootEnabled': true, 'vTpmEnabled': true } },
                'serviceArtifactReference': { 'id': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Compute/galleries/gallery1/serviceArtifacts/artifact1/vmArtifactsProfiles/profile1' }
            },
            'taskSlotsPerNode': 4, 'taskSchedulingPolicy': { 'nodeFillType': 'pack' }, 'resizeTimeout': 'PT15M', 'targetDedicatedNodes': 2, 'targetLowPriorityNodes': 1,
            'enableAutoScale': true, 'autoScaleFormula': '$TargetDedicatedNodes=1;', 'autoScaleEvaluationInterval': 'PT10M', 'enableInterNodeCommunication': false,
            'networkConfiguration': {
                'subnetId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/subnet1',
                'dynamicVNetAssignmentScope': 'job', 'enableAcceleratedNetworking': true,
                'endpointConfiguration': { 'inboundNATPools': [ { 'name': 'ssh', 'protocol': 'tcp', 'backendPort': 22, 'frontendPortRangeStart': 40000, 'frontendPortRangeEnd': 40100,
                    'networkSecurityGroupRules': [ { 'priority': 150, 'access': 'allow', 'sourceAddressPrefix': '*', 'sourcePortRanges': [ '1-22', '443' ] } ] } ] },
                'publicIPAddressConfiguration': { 'provision': 'usermanaged',
                    'ipAddressIds': [ '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Network/publicIPAddresses/ip1' ] }
            },
            'startTask': { 'commandLine': 'start.sh', 'containerSettings': " + ContainerSettings + @", 'resourceFiles': " + ResourceFiles + @", 'environmentSettings': " + EnvironmentSettings + @",
                'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } }, 'maxTaskRetryCount': 2, 'waitForSuccess': true },
            'certificateReferences': [ { 'thumbprint': '0123456789abcdef0123456789abcdef01234567', 'thumbprintAlgorithm': 'sha1', 'storeLocation': 'localmachine', 'storeName': 'My', 'visibility': [ 'starttask', 'task' ] } ],
            'applicationPackageReferences': " + Packages + @",
            'userAccounts': [ { 'name': 'user1', 'elevationLevel': 'admin', 'linuxUserConfiguration': { 'uid': 1001, 'gid': 1002 } }, { 'name': 'user2', 'windowsUserConfiguration': { 'loginMode': 'interactive' } } ],
            'metadata': " + Metadata + @",
            'mountConfiguration': [
                { 'azureBlobFileSystemConfiguration': { 'accountName': 'account', 'containerName': 'data', 'blobfuseOptions': '-o ro', 'relativeMountPath': 'blob', 'identityReference': " + Identity + @" } },
                { 'nfsMountConfiguration': { 'source': 'server:/share', 'relativeMountPath': 'nfs', 'mountOptions': '-o ro' } },
                { 'cifsMountConfiguration': { 'username': 'user1', 'source': '//server/share', 'relativeMountPath': 'cifs', 'mountOptions': '-o ro' } },
                { 'azureFileShareConfiguration': { 'accountName': 'account', 'azureFileUrl': 'https://account.file.core.windows.net/share', 'relativeMountPath': 'files', 'mountOptions': '-o ro' } }
            ],
            'targetNodeCommunicationMode': 'simplified', 'resourceTags': { 'costCenter': 'batch' },
            'upgradePolicy': { 'mode': 'rolling',
                'automaticOSUpgradePolicy': { 'disableAutomaticRollback': true, 'enableAutomaticOSUpgrade': true, 'useRollingUpgradePolicy': true, 'osRollingUpgradeDeferral': true },
                'rollingUpgradePolicy': { 'enableCrossZoneUpgrade': true, 'maxBatchInstancePercent': 20, 'maxUnhealthyInstancePercent': 21, 'maxUnhealthyUpgradedInstancePercent': 22,
                    'pauseTimeBetweenBatches': 'PT5S', 'prioritizeUnhealthyInstances': true, 'rollbackFailedInstancesOnPolicyBreach': true } }";

        // What a job and the jobs of a job schedule have in common.
        protected const string JobSettings = @"
            'displayName': 'Job 1', 'priority': 100, 'maxParallelTasks': 4, 'allowTaskPreemption': true, 'usesTaskDependencies': true,
            'constraints': { 'maxWallClockTime': 'P10675199DT2H48M5.4775807S', 'maxTaskRetryCount': 3 },
            'jobManagerTask': { 'id': 'manager', 'displayName': 'Manager', 'commandLine': 'manage.sh', 'containerSettings': " + ContainerSettings + @", 'resourceFiles': " + ResourceFiles + @",
                'outputFiles': [ { 'filePattern': '*.txt', 'uploadOptions': { 'uploadCondition': 'taskcompletion' }, 'destination': { 'container': { 'path': 'logs',
                    'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': " + Identity + @", 'uploadHeaders': [ { 'name': 'x-ms-blob-content-type', 'value': 'text/plain' } ] } } } ],
                'environmentSettings': " + EnvironmentSettings + @", 'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P7D', 'maxTaskRetryCount': -1 }, 'requiredSlots': 2,
                'killJobOnCompletion': true, 'userIdentity': { 'username': 'user1' }, 'runExclusive': false, 'applicationPackageReferences': " + Packages + @",
                'authenticationTokenSettings': { 'access': [ 'job' ] }, 'allowLowPriorityNode': true },
            'jobPreparationTask': { 'id': 'prepare', 'commandLine': 'prepare.sh', 'containerSettings': " + ContainerSettings + @", 'resourceFiles': " + ResourceFiles + @", 'environmentSettings': " + EnvironmentSettings + @",
                'constraints': { 'retentionTime': 'PT0S', 'maxTaskRetryCount': 0 }, 'waitForSuccess': false, 'userIdentity': { 'autoUser': { 'scope': 'task', 'elevationLevel': 'nonadmin' } }, 'rerunOnNodeRebootAfterSuccess': true },
            'jobReleaseTask': { 'id': 'release', 'commandLine': 'release.sh', 'containerSettings': " + ContainerSettings + @", 'resourceFiles': " + ResourceFiles + @", 'environmentSettings': " + EnvironmentSettings + @",
                'maxWallClockTime': 'PT15M', 'retentionTime': 'P1D', 'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } } },
            'commonEnvironmentSettings': " + EnvironmentSettings + @",
            'poolInfo': { 'poolId': 'pool1', 'autoPoolSpecification': { 'autoPoolIdPrefix': 'auto', 'poolLifetimeOption': 'job', 'keepAlive': true, 'pool': { " + PoolSettings + @" } } },
            'onAllTasksComplete': 'terminatejob', 'onTaskFailure': 'performexitoptionsjobaction',
            'networkConfiguration': { 'subnetId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/subnet1', 'skipWithdrawFromVNet': true },
            'metadata': " + Metadata;

        protected const string Header = @"
            'id': 'item1', 'url': 'https://account.westus.batch.azure.com/items/item1', 'eTag': '0x8DD12345678ABCD', 'lastModified': '2026-11-30T08:00:00.1234567Z',
            'creationTime': '2026-11-30T08:00:00Z', 'state': 'active', 'stateTransitionTime': '2026-11-30T08:01:00.5Z'";

        // The new SDK would read the GiB as float, and lose digits.
        protected const string TaskStatistics = @"{
            'url': 'https://account.westus.batch.azure.com/items/item1/stats', 'startTime': '2026-11-30T08:01:00Z', 'lastUpdateTime': '2026-11-30T08:10:00Z',
            'userCPUTime': 'PT1.5S', 'kernelCPUTime': 'PT0.25S', 'wallClockTime': 'PT9M', 'waitTime': 'PT1M', 'readIOps': 123456789012, 'writeIOps': 5,
            'readIOGiB': 2.123456789012, 'writeIOGiB': 0.000000001, 'numSucceededTasks': 3, 'numFailedTasks': 1, 'numTaskRetries': 2
        }";
    }
}
