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
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Net;
using Xunit;
using Xunit.Abstractions;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    public class Track2PoolMapperTests : RMTestBase
    {
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AutoPoolKeepsExplicitSwitchesAndTheExistingCollectionSyncRules()
        {
            using (FakeBatchService service = new FakeBatchService(Mock.Of<ITestOutputHelper>()))
            {
                service.Handler.On("POST /jobs", HttpStatusCode.Created);
                Assert.Empty(service.Run(new NewBatchJobCommand { Id = "job1", PoolInformation = NewAutoPool() }));
                RecordedRequest old = Assert.Single(service.Requests);
                Assert.Equal(FakeBatchService.AccountUrl + "/jobs?api-version=2024-07-01.20.0", old.Uri.AbsoluteUri);

                PSPoolInformation info = NewAutoPool();
                Assert.True(Track2ModelMapper.CanMapPoolInformation(info));
                Utils.Utils.PoolInformationSyncCollections(info);
                service.Context.Track2Client.CreateJob(new T2.BatchJobCreateOptions("job1", Track2ModelMapper.ToTrack2(info))
                {
                    Priority = 0,
                    UsesTaskDependencies = false,
                });
                RecordedRequest current = Assert.Single(service.Requests.Skip(1));
                Assert.Equal(FakeBatchService.AccountUrl + "/jobs?api-version=2025-06-01", current.Uri.AbsoluteUri);
                FakeBatchService.AssertSent(current, "POST", "/jobs", old.Body);
                JToken pool = FakeBatchService.Body(current).SelectToken("poolInfo.autoPoolSpecification.pool");
                Assert.Null(pool["enableInterNodeCommunication"]);
                Assert.False((bool)pool["enableAutoScale"]);
                FakeBatchService.AssertJson("[]", pool["mountConfiguration"]);
                Assert.Null(pool.SelectToken("userAccounts[0].windowsUserConfiguration"));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("'certificateReferences':[]")]
        [InlineData("'targetNodeCommunicationMode':'simplified'")]
        [InlineData("'resourceTags':{'owner':'test'}")]
        public void AReadAutoPoolWithOldOnlySettingsRequiresTrack1(string setting)
        {
            using (FakeBatchService service = new FakeBatchService(Mock.Of<ITestOutputHelper>()))
            {
                service.Handler.On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json(
                    "{'id':'job1','poolInfo':{'autoPoolSpecification':{'poolLifetimeOption':'job','pool':{'vmSize':'small'," + setting + "}}}}"));
                PSPoolInformation info = new PSCloudJob(service.Context.BatchOMClient.JobOperations.GetJob("job1")).PoolInformation;
                Assert.False(Track2ModelMapper.CanMapPoolInformation(info));
                Assert.Throws<InvalidOperationException>(() => Track2ModelMapper.ToTrack2(info));
                Assert.Equal("GET", Assert.Single(service.Requests).Method);
            }
        }

        private static PSPoolInformation NewAutoPool()
        {
            return new PSPoolInformation
            {
                AutoPoolSpecification = new PSAutoPoolSpecification
                {
                    PoolLifetimeOption = PoolLifetimeOption.JobSchedule,
                    AutoPoolIdPrefix = "nightly",
                    KeepAlive = false,
                    PoolSpecification = new PSPoolSpecification
                    {
                        VirtualMachineSize = "standard_d2s_v3",
                        TargetDedicatedComputeNodes = 0,
                        AutoScaleEnabled = false,
                        MountConfiguration = new[] { new PSMountConfiguration(new PSNfsMountConfiguration("10.0.0.4:/exports", "data")) },
                        UserAccounts = new[]
                        {
                            new PSUserAccount("worker", "synthetic", windowsUserConfiguration: new PSWindowsUserConfiguration(LoginMode.Interactive)),
                        },
                    },
                },
            };
        }
    }
}
