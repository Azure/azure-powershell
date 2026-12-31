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
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Net.Http;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.JobSchedules
{
    /// <summary>
    /// What the job schedule cmdlets send to the Batch service.
    /// </summary>
    public class JobScheduleRequestTests : RMTestBase, IDisposable
    {
        private const string UserAssignedIdentities = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/";

        private const string IdentityId = UserAssignedIdentities + "identity1";

        private const string Identity = "{ 'resourceId': '" + IdentityId + "' }";

        private const string SubnetId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/subnet1";

        private readonly FakeBatchService service;
        private readonly ITestOutputHelper testOutput;

        public JobScheduleRequestTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobScheduleSendsTheScheduleAndJobSpecification(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            // A script usually starts a schedule from a local time, such as (Get-Date).AddDays(1); it is sent in UTC. The
            // conversion is only checked where the local time zone isn't UTC, as on our dev machines (CI may run in UTC).
            DateTime doNotRunUntil = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Local);

            Assert.Empty(service.Run(new NewBatchJobScheduleCommand
            {
                Id = "schedule1",
                DisplayName = "Schedule 1",
                Schedule = new PSSchedule
                {
                    DoNotRunUntil = doNotRunUntil,
                    DoNotRunAfter = new DateTime(2027, 1, 1, 8, 0, 0, DateTimeKind.Utc),
                    StartWindow = TimeSpan.FromHours(1),
                    RecurrenceInterval = TimeSpan.FromDays(1),
                },
                JobSpecification = new PSJobSpecification
                {
                    DisplayName = "Daily job",
                    Priority = 100,
                    MaxParallelTasks = 4,
                    // AllowTaskPreemption and UsesTaskDependencies differ, so a mix-up of the two fails the test.
                    AllowTaskPreemption = false,
                    UsesTaskDependencies = true,
                    OnAllTasksComplete = OnAllTasksComplete.TerminateJob,
                    OnTaskFailure = OnTaskFailure.PerformExitOptionsJobAction,
                    NetworkConfiguration = new PSJobNetworkConfiguration(SubnetId, skipWithdrawFromVNet: true),
                    Constraints = new PSJobConstraints(TimeSpan.FromHours(2), 3),
                    CommonEnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                    Metadata = new Hashtable { { "kind", "daily" } },
                    PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                },
                Metadata = new Hashtable { { "owner", "batch" } },
            }));

            string format = onTrack2 ? "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'" : "yyyy-MM-dd'T'HH:mm:ss'Z'";
            string sentDoNotRunUntil = doNotRunUntil.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture);
            string sentDoNotRunAfter = onTrack2 ? "2027-01-01T08:00:00.0000000Z" : "2027-01-01T08:00:00Z";
            service.AssertOnlyRequest("POST", "/jobschedules", body: @"{
                'id': 'schedule1', 'displayName': 'Schedule 1',
                'schedule': { 'doNotRunUntil': '" + sentDoNotRunUntil + @"', 'doNotRunAfter': '" + sentDoNotRunAfter + @"', 'startWindow': 'PT1H', 'recurrenceInterval': 'P1D' },
                'jobSpecification': {
                    'displayName': 'Daily job', 'priority': 100, 'maxParallelTasks': 4, 'allowTaskPreemption': false, 'usesTaskDependencies': true,
                    'onAllTasksComplete': 'terminatejob', 'onTaskFailure': 'performexitoptionsjobaction',
                    'networkConfiguration': { 'subnetId': '" + SubnetId + @"', 'skipWithdrawFromVNet': true },
                    'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
                    'commonEnvironmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                    'poolInfo': { 'poolId': 'pool1' },
                    'metadata': [ { 'name': 'kind', 'value': 'daily' } ]
                },
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ]
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobScheduleSendsTheTasksOfTheJobSpecificationBuiltInPowerShell(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // Built as a script does: resource files from New-AzBatchResourceFile, environment settings without a value, and
            // bind mounts added after the container settings were made.
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            PSJobSpecification jobSpecification = new PSJobSpecification
            {
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobManagerTask = new PSJobManagerTask("manager", "/bin/bash -c 'manage.sh'")
                {
                    ContainerSettings = ContainerSettingsWithBindMountsAddedAfterwards("Shared"),
                    ResourceFiles = new List<PSResourceFile>
                    {
                        NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/manage.sh", FilePath = "manage.sh", FileMode = "0755" }),
                    },
                    OutputFiles = new List<PSOutputFile>
                    {
                        new PSOutputFile("logs/*.txt",
                            new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(
                                "https://account.blob.core.windows.net/logs", new PSComputeNodeIdentityReference { ResourceId = IdentityId }, "logs")),
                            new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskFailure)),
                    },
                    EnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                    Constraints = new PSTaskConstraints(maxTaskRetryCount: 1),
                    KillJobOnCompletion = false,
                    UserIdentity = new PSUserIdentity("taskuser"),
                    ApplicationPackageReferences = new List<PSApplicationPackageReference> { new PSApplicationPackageReference { ApplicationId = "app1" } },
                },
                JobPreparationTask = new PSJobPreparationTask("/bin/bash -c 'prepare.sh'")
                {
                    ContainerSettings = ContainerSettingsWithBindMountsAddedAfterwards("JobPrep"),
                    ResourceFiles = new List<PSResourceFile>
                    {
                        NewResourceFile(new NewBatchResourceFileCommand { StorageContainerUrl = "https://account.blob.core.windows.net/container", BlobPrefix = "prepare/" }),
                    },
                    EnvironmentSettings = new OrderedDictionary { { "C", null } },
                    WaitForSuccess = true,
                },
                JobReleaseTask = new PSJobReleaseTask("/bin/bash -c 'release.sh'")
                {
                    ContainerSettings = ContainerSettingsWithBindMountsAddedAfterwards("Task"),
                    ResourceFiles = new List<PSResourceFile> { NewResourceFile(new NewBatchResourceFileCommand { AutoStorageContainerName = "scripts" }) },
                    EnvironmentSettings = new OrderedDictionary { { "D", null } },
                },
            };

            Assert.Empty(service.Run(new NewBatchJobScheduleCommand
            {
                Id = "schedule1",
                Schedule = new PSSchedule { RecurrenceInterval = TimeSpan.FromHours(6) },
                JobSpecification = jobSpecification,
            }));

            service.AssertOnlyRequest("POST", "/jobschedules", body: @"{
                'id': 'schedule1',
                'schedule': { 'recurrenceInterval': 'PT6H' },
                'jobSpecification': {
                    'poolInfo': { 'poolId': 'pool1' },
                    'jobManagerTask': {
                        'id': 'manager', 'commandLine': '/bin/bash -c \'manage.sh\'',
                        'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true } ] },
                        'resourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/manage.sh', 'filePath': 'manage.sh', 'fileMode': '0755' } ],
                        'outputFiles': [ { 'filePattern': 'logs/*.txt',
                            'destination': { 'container': { 'path': 'logs', 'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': " + Identity + @" } },
                            'uploadOptions': { 'uploadCondition': 'taskfailure' } } ],
                        'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                        'constraints': { 'maxTaskRetryCount': 1 },
                        'killJobOnCompletion': false,
                        'userIdentity': { 'username': 'taskuser' },
                        'applicationPackageReferences': [ { 'applicationId': 'app1' } ]
                    },
                    'jobPreparationTask': {
                        'commandLine': '/bin/bash -c \'prepare.sh\'',
                        'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'JobPrep', 'isReadOnly': true } ] },
                        'resourceFiles': [ { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'prepare/' } ],
                        'environmentSettings': [ { 'name': 'C' } ],
                        'waitForSuccess': true
                    },
                    'jobReleaseTask': {
                        'commandLine': '/bin/bash -c \'release.sh\'',
                        'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'Task', 'isReadOnly': true } ] },
                        'resourceFiles': [ { 'autoStorageContainerName': 'scripts' } ],
                        'environmentSettings': [ { 'name': 'D' } ]
                    }
                }
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobScheduleSendsAnAutoPoolSpecification(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            PSVirtualMachineConfiguration configuration = new PSVirtualMachineConfiguration(
                new PSImageReference("ubuntu-24_04-lts", "canonical", "server", "latest"), "batch.node.ubuntu 24.04")
            {
                DataDisks = new List<PSDataDisk> { new PSDataDisk(0, 128) },
            };
            PSPoolSpecification pool = new PSPoolSpecification
            {
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = configuration,
                TaskSlotsPerNode = 4,
                AutoScaleEnabled = true,
                AutoScaleFormula = "$TargetDedicatedNodes=min(2, $PendingTasks.GetSample(1));",
                AutoScaleEvaluationInterval = TimeSpan.FromMinutes(10),
                StartTask = new PSStartTask("/bin/bash -c 'setup.sh'")
                {
                    ResourceFiles = new List<PSResourceFile>
                    {
                        NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/setup.sh", FilePath = "setup.sh" }),
                    },
                    EnvironmentSettings = new OrderedDictionary { { "E", null } },
                    MaxTaskRetryCount = 2,
                },
                Metadata = new Hashtable { { "pool", "daily" } },
            };

            Assert.Empty(service.Run(new NewBatchJobScheduleCommand
            {
                Id = "schedule1",
                Schedule = new PSSchedule { RecurrenceInterval = TimeSpan.FromDays(1) },
                JobSpecification = new PSJobSpecification
                {
                    PoolInformation = new PSPoolInformation
                    {
                        AutoPoolSpecification = new PSAutoPoolSpecification
                        {
                            AutoPoolIdPrefix = "daily",
                            PoolLifetimeOption = PoolLifetimeOption.JobSchedule,
                            KeepAlive = true,
                            PoolSpecification = pool,
                        },
                    },
                },
            }));

            service.AssertOnlyRequest("POST", "/jobschedules", body: @"{
                'id': 'schedule1',
                'schedule': { 'recurrenceInterval': 'P1D' },
                'jobSpecification': { 'poolInfo': { 'autoPoolSpecification': {
                    'autoPoolIdPrefix': 'daily', 'poolLifetimeOption': 'jobschedule', 'keepAlive': true,
                    'pool': {
                        'vmSize': 'standard_d2s_v3',
                        'virtualMachineConfiguration': {
                            'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest' },
                            'nodeAgentSKUId': 'batch.node.ubuntu 24.04',
                            'dataDisks': [ { 'lun': 0, 'diskSizeGB': 128 } ]
                        },
                        'taskSlotsPerNode': 4,
                        'enableAutoScale': true,
                        'autoScaleFormula': '$TargetDedicatedNodes=min(2, $PendingTasks.GetSample(1));',
                        'autoScaleEvaluationInterval': 'PT10M',
                        'startTask': {
                            'commandLine': '/bin/bash -c \'setup.sh\'',
                            'resourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/setup.sh', 'filePath': 'setup.sh' } ],
                            'environmentSettings': [ { 'name': 'E' } ],
                            'maxTaskRetryCount': 2
                        },
                        'metadata': [ { 'name': 'pool', 'value': 'daily' } ]
                    }
                } } }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobScheduleRetriesTheSameRequestAfterServiceUnavailable()
        {
            service.Context.OnTrack2 = true;
            service.Context.ConfigureTrack2 = options =>
            {
                options.Retry.MaxRetries = 1;
                options.Retry.Delay = TimeSpan.FromMilliseconds(1);
            };
            service.Handler.On("POST /jobschedules", () => new HttpResponseMessage(
                service.Requests.Count == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.Created)
            {
                Content = new StringContent("{}"),
            });

            Assert.Empty(service.Run(new NewBatchJobScheduleCommand
            {
                Id = "schedule1",
                Schedule = new PSSchedule { RecurrenceInterval = TimeSpan.FromHours(1) },
                JobSpecification = new PSJobSpecification { PoolInformation = new PSPoolInformation { PoolId = "pool1" } },
            }));

            Assert.Equal(2, service.Requests.Count);
            Assert.All(service.Requests, r => FakeBatchService.AssertSent(r, "POST", "/jobschedules", apiVersion: FakeBatchService.Track2ApiVersion,
                body: "{ 'id': 'schedule1', 'schedule': { 'recurrenceInterval': 'PT1H' }, 'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' } } }"));
            Assert.Null(CreatedClients.Track1(service.Context));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobScheduleErrorsAreTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(testOutput, () => new NewBatchJobScheduleCommand
            {
                Id = "schedule1",
                Schedule = new PSSchedule { RecurrenceInterval = TimeSpan.FromHours(1) },
                JobSpecification = new PSJobSpecification { PoolInformation = new PSPoolInformation { PoolId = "pool1" } },
            });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, "2026-12-30T09:08:07.12Z")]
        [InlineData(true, "2026-12-30T09:08:07.1200000Z")]
        public void NewBatchJobScheduleKeepsUnspecifiedTimesInUtcAndExactDurations(bool onTrack2, string until)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            var schedule = new PSSchedule
            {
                DoNotRunUntil = new DateTime(2026, 12, 30, 9, 8, 7, 120, DateTimeKind.Unspecified),
                DoNotRunAfter = new DateTime(2027, 1, 31, 4, 3, 2, DateTimeKind.Unspecified).AddTicks(1),
                RecurrenceInterval = new TimeSpan(1, 2, 3, 4).Add(TimeSpan.FromTicks(5)),
                StartWindow = TimeSpan.FromTicks(7),
            };
            var spec = new PSJobSpecification
            {
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                Constraints = new PSJobConstraints(TimeSpan.FromTicks(9), -1),
                CommonEnvironmentSettings = new Hashtable(),
                Metadata = new Hashtable(),
            };

            Assert.Empty(service.Run(new NewBatchJobScheduleCommand { Id = "schedule1", Schedule = schedule, JobSpecification = spec }));

            service.AssertOnlyRequest("POST", "/jobschedules", body: @"{
                'id': 'schedule1',
                'schedule': { 'doNotRunUntil': '" + until + @"', 'doNotRunAfter': '2027-01-31T04:03:02.0000001Z',
                    'recurrenceInterval': 'P1DT2H3M4.0000005S', 'startWindow': 'PT0.0000007S' },
                'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' }, 'commonEnvironmentSettings': [], 'metadata': [],
                    'constraints': { 'maxWallClockTime': 'PT0.0000009S', 'maxTaskRetryCount': -1 } }
            }");
            Assert.Equal(onTrack2, CreatedClients.Track1(service.Context) == null);
            Assert.Throws<InvalidOperationException>(() => schedule.DoNotRunUntil = null);
            Assert.Throws<InvalidOperationException>(() => spec.Priority = 1);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobScheduleStillSendsTheConstructorOwnedAutoPoolListsEmpty(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            var pool = new PSPoolInformation
            {
                AutoPoolSpecification = new PSAutoPoolSpecification
                {
                    PoolLifetimeOption = PoolLifetimeOption.JobSchedule,
                    PoolSpecification = new PSPoolSpecification
                    {
                        VirtualMachineSize = "standard_d2s_v3",
                        Metadata = new Hashtable { { "key", "value" } },
                        ApplicationPackageReferences = new List<PSApplicationPackageReference> { new PSApplicationPackageReference { ApplicationId = "app" } },
                    },
                },
            };

            // Unlike assigning PoolInformation, the constructor keeps only the underlying SDK object, whose lists are empty.
            Assert.Empty(service.Run(new NewBatchJobScheduleCommand
            {
                Id = "schedule1", Schedule = new PSSchedule(), JobSpecification = new PSJobSpecification(pool),
            }));

            service.AssertOnlyRequest("POST", "/jobschedules", body: @"{
                'id': 'schedule1', 'schedule': {}, 'jobSpecification': { 'poolInfo': { 'autoPoolSpecification': {
                    'poolLifetimeOption': 'jobschedule', 'pool': { 'vmSize': 'standard_d2s_v3', 'metadata': [], 'applicationPackageReferences': [] }
                } } }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobScheduleKeepsEvenAnEmptyTokenScopeOnTrack1BeforeSending()
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            var create = new NewBatchJobScheduleCommand
            {
                Id = "legacy",
                Schedule = new PSSchedule(),
                JobSpecification = new PSJobSpecification
                {
                    PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                    JobManagerTask = new PSJobManagerTask("manager", "run")
                    {
                        AuthenticationTokenSettings = new PSAuthenticationTokenSettings { Access = AccessScope.None },
                    },
                },
            };

            Assert.Empty(service.Run(create));
            Assert.Null(CreatedClients.Track2(service.Context));
            create.Id = "ordinary";
            create.JobSpecification = new PSJobSpecification { PoolInformation = new PSPoolInformation { PoolId = "pool2" } };
            Assert.Empty(service.Run(create));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "POST", "/jobschedules", apiVersion: FakeBatchService.Track1ApiVersion, body: @"{
                    'id': 'legacy', 'schedule': {}, 'jobSpecification': {
                        'poolInfo': { 'poolId': 'pool1' },
                        'jobManagerTask': { 'id': 'manager', 'commandLine': 'run', 'authenticationTokenSettings': { 'access': [] } }
                    }
                }"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobschedules", apiVersion: FakeBatchService.Track2ApiVersion, body: @"{
                    'id': 'ordinary', 'schedule': {}, 'jobSpecification': { 'poolInfo': { 'poolId': 'pool2' } }
                }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("pool", "'jobSpecification': {}")]
        [InlineData("subnet", "'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' }, 'networkConfiguration': {} }")]
        [InlineData("schedule metadata", "'metadata': [ { 'name': 'key' } ], 'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' } }")]
        [InlineData("job metadata", "'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' }, 'metadata': [ { 'name': 'key' } ] }")]
        [InlineData("on completion", "'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' }, 'onAllTasksComplete': 99 }")]
        [InlineData("on failure", "'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' }, 'onTaskFailure': 99 }")]
        public void NewBatchJobScheduleLeavesMissingValuesAndUnnamedOptionsToBatch(string input, string sent)
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /jobschedules", HttpStatusCode.BadRequest, FakeBatchService.Json("{ 'code': 'InvalidPropertyValue' }"));
            var job = new PSJobSpecification { PoolInformation = new PSPoolInformation { PoolId = "pool1" } };
            var create = new NewBatchJobScheduleCommand { Id = "schedule1", Schedule = new PSSchedule(), JobSpecification = job };
            switch (input)
            {
                case "pool":
                    job.PoolInformation = null;
                    break;
                case "subnet":
                    job.NetworkConfiguration = new PSJobNetworkConfiguration(subnetId: null);
                    break;
                case "schedule metadata":
                    create.Metadata = new Hashtable { { "key", null } };
                    break;
                case "job metadata":
                    job.Metadata = new Hashtable { { "key", null } };
                    break;
                case "on completion":
                    job.OnAllTasksComplete = (OnAllTasksComplete)99;
                    break;
                case "on failure":
                    job.OnTaskFailure = (OnTaskFailure)99;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(input));
            }

            var error = Assert.Throws<BatchException>(() => service.Run(create));

            Assert.Equal("InvalidPropertyValue", error.RequestInformation.BatchError.Code);
            Assert.Null(CreatedClients.Track2(service.Context));
            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules", apiVersion: FakeBatchService.Track1ApiVersion,
                body: "{ 'id': 'schedule1', 'schedule': {}, " + sent + " }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobScheduleCopiesTheTasksAndUploadHeadersOfAReadSpecification(bool onTrack2)
        {
            service.Handler.On("GET /jobschedules/schedule1", HttpStatusCode.OK, ScheduleFromTheService());
            PSCloudJobSchedule original = GetSchedule("schedule1");
            using (var other = new FakeBatchService(testOutput, onTrack2))
            {
                other.Handler.On("POST /jobschedules", HttpStatusCode.Created);

                Assert.Empty(other.Run(new NewBatchJobScheduleCommand
                {
                    Id = "schedule2", Schedule = new PSSchedule(), JobSpecification = original.JobSpecification,
                }));

                service.AssertOnlyRequest("GET", "/jobschedules/schedule1");
                other.AssertOnlyRequest("POST", "/jobschedules", body: @"{
                    'id': 'schedule2', 'schedule': {}, 'jobSpecification': " + JobSpecificationFromTheService + @"
                }");
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobScheduleSendsBackAScheduleReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, ScheduleFromTheService())
                .On("PUT /jobschedules/schedule1", HttpStatusCode.OK);
            PSCloudJobSchedule schedule = GetSchedule("schedule1");

            service.Run(new SetBatchJobScheduleCommand { JobSchedule = schedule });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobschedules/schedule1", body: @"{
                    'schedule': " + ScheduleOfTheScheduleFromTheService + @",
                    'jobSpecification': " + JobSpecificationFromTheService + @",
                    'metadata': [ { 'name': 'owner', 'value': 'batch' } ]
                }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobScheduleSendsTheChangedScheduleJobSpecificationAndMetadata(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, ScheduleFromTheService())
                .On("PUT /jobschedules/schedule1", HttpStatusCode.OK);
            PSCloudJobSchedule schedule = GetSchedule("schedule1");
            schedule.Schedule.RecurrenceInterval = TimeSpan.FromHours(12);
            schedule.Schedule.DoNotRunAfter = null;
            schedule.JobSpecification.Priority = 200;
            schedule.JobSpecification.CommonEnvironmentSettings.Remove("B");
            schedule.JobSpecification.JobManagerTask.CommandLine = "/bin/bash -c 'manage.sh --changed'";
            schedule.JobSpecification.JobManagerTask.EnvironmentSettings.Add("G", null);
            schedule.JobSpecification.JobManagerTask.ResourceFiles.RemoveAt(1);
            schedule.Metadata = new Hashtable { { "owner", "schedules team" } };

            service.Run(new SetBatchJobScheduleCommand { JobSchedule = schedule });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobschedules/schedule1", body: @"{
                    'schedule': { 'doNotRunUntil': '2026-12-02T08:00:00Z', 'startWindow': 'PT1H', 'recurrenceInterval': 'PT12H' },
                    'jobSpecification': {
                        'priority': 200, 'maxParallelTasks': 4, 'allowTaskPreemption': true, 'displayName': 'Daily job', 'usesTaskDependencies': false,
                        'onAllTasksComplete': 'terminatejob', 'onTaskFailure': 'performexitoptionsjobaction',
                        'networkConfiguration': { 'subnetId': '" + SubnetId + @"', 'skipWithdrawFromVNet': true },
                        'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
                        'jobManagerTask': {
                            'id': 'manager', 'displayName': 'Job manager', 'commandLine': '/bin/bash -c \'manage.sh --changed\'',
                            'containerSettings': " + ManagerContainerSettingsFromTheService + @",
                            'resourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/manage.sh', 'filePath': 'manage.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-script' } } ],
                            'outputFiles': " + OutputFilesFromTheService + @",
                            'environmentSettings': [ { 'name': 'C', 'value': '3' }, { 'name': 'D' }, { 'name': 'G' } ],
                            'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P1D', 'maxTaskRetryCount': 2 },
                            'requiredSlots': 1, 'killJobOnCompletion': true,
                            'userIdentity': { 'autoUser': { 'scope': 'task', 'elevationLevel': 'admin' } },
                            'runExclusive': false,
                            'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' } ],
                            'allowLowPriorityNode': true
                        },
                        'jobPreparationTask': " + PreparationTaskFromTheService + @",
                        'jobReleaseTask': " + ReleaseTaskFromTheService + @",
                        'commonEnvironmentSettings': [ { 'name': 'A', 'value': '1' } ],
                        'poolInfo': { 'poolId': 'pool1' },
                        'metadata': [ { 'name': 'kind', 'value': 'daily' } ]
                    },
                    'metadata': [ { 'name': 'owner', 'value': 'schedules team' } ]
                }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobScheduleLeavesOutMetadataClearedAfterAFullRead(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, ScheduleFromTheService())
                .On("PUT /jobschedules/schedule1", HttpStatusCode.OK);
            PSCloudJobSchedule schedule = GetSchedule("schedule1");
            schedule.Metadata = null;

            service.Run(new SetBatchJobScheduleCommand { JobSchedule = schedule });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobschedules/schedule1",
                    body: "{ 'schedule': " + ScheduleOfTheScheduleFromTheService + ", 'jobSpecification': " + JobSpecificationFromTheService + " }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void SetBatchJobScheduleAfterAPartialReadSendsTheSameWithOrWithoutAClear(bool clearMetadata, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // Today's behavior, not necessarily wanted: the update replaces the schedule, and it leaves out metadata that
            // wasn't read in the same way as metadata the script cleared.
            service.Handler
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json(
                    "{ 'id': 'schedule1', 'schedule': { 'recurrenceInterval': 'P1D' }, 'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' } } }"))
                .On("PUT /jobschedules/schedule1", HttpStatusCode.OK);
            PSCloudJobSchedule schedule = GetSchedule("schedule1", "id,schedule,jobSpecification");
            schedule.Schedule.RecurrenceInterval = TimeSpan.FromHours(12);
            if (clearMetadata)
            {
                schedule.Metadata = null;
            }

            service.Run(new SetBatchJobScheduleCommand { JobSchedule = schedule });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1", query: new Dictionary<string, string> { { "$select", "id,schedule,jobSpecification" } }),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobschedules/schedule1",
                    body: "{ 'schedule': { 'recurrenceInterval': 'PT12H' }, 'jobSpecification': { 'poolInfo': { 'poolId': 'pool1' } } }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobScheduleSendsBackTheAutoPoolSettingsThatPowerShellDoesNotShow(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            const string specification = "'schedule': { 'recurrenceInterval': 'P1D' }, 'jobSpecification': { 'poolInfo': " + AutoPoolFromTheService + " }";
            service.Handler
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json(
                    "{ 'id': 'schedule1', " + specification + ", 'metadata': [ { 'name': 'label', 'value': 'before' } ] }"))
                .On("PUT /jobschedules/schedule1", HttpStatusCode.OK);
            PSCloudJobSchedule schedule = GetSchedule("schedule1");
            schedule.Metadata["label"] = "after";

            service.Run(new SetBatchJobScheduleCommand { JobSchedule = schedule });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobschedules/schedule1",
                    body: "{ " + specification + ", 'metadata': [ { 'name': 'label', 'value': 'after' } ] }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StopBatchJobScheduleSendsTheTerminate()
        {
            service.Handler.On("POST /jobschedules/schedule1/terminate", HttpStatusCode.Accepted);

            service.Run(new StopBatchJobScheduleCommand { Id = "schedule1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules/schedule1/terminate");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DisableBatchJobScheduleSendsTheDisable()
        {
            service.Handler.On("POST /jobschedules/schedule1/disable", HttpStatusCode.NoContent);

            service.Run(new DisableBatchJobScheduleCommand { Id = "schedule1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules/schedule1/disable");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnableBatchJobScheduleSendsTheEnable()
        {
            service.Handler.On("POST /jobschedules/schedule1/enable", HttpStatusCode.NoContent);

            service.Run(new EnableBatchJobScheduleCommand { Id = "schedule1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules/schedule1/enable");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchJobScheduleSendsTheDelete()
        {
            service.Handler.On("DELETE /jobschedules/schedule1", HttpStatusCode.Accepted);

            service.Run(new RemoveBatchJobScheduleCommand { Id = "schedule1", Force = true });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "DELETE", "/jobschedules/schedule1");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchJobScheduleByIdSendsTheSelectAndExpand(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'id': 'schedule1', 'state': 'active',
                'stats': { 'url': 'https://account.westus.batch.azure.com/jobschedules/schedule1', 'startTime': '2026-11-30T08:00:00Z', 'lastUpdateTime': '2026-11-30T09:00:00Z',
                    'userCPUTime': 'PT10M', 'kernelCPUTime': 'PT1M', 'wallClockTime': 'PT1H', 'readIOps': 100, 'writeIOps': 50, 'readIOGiB': 0.5, 'writeIOGiB': 0.25,
                    'numSucceededTasks': 6, 'numFailedTasks': 0, 'numTaskRetries': 1, 'waitTime': 'PT5M' }
            }"));

            List<object> output = service.Run(new GetBatchJobScheduleCommand { Id = "schedule1", Select = "id,state,stats", Expand = "stats" });

            service.AssertOnlyRequest("GET", "/jobschedules/schedule1",
                query: new Dictionary<string, string> { { "$select", "id,state,stats" }, { "$expand", "stats" } });
            PSCloudJobSchedule schedule = Assert.IsType<PSCloudJobSchedule>(Assert.Single(output));
            Assert.Equal(("schedule1", JobScheduleState.Active, 6L), (schedule.Id, schedule.State, schedule.Statistics.SucceededTaskCount));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchJobScheduleSendsTheFilterSelectAndExpand(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // -MaxCount only limits what the cmdlet writes.
            service.Handler.On("GET /jobschedules", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'value': [ { 'id': 'schedule1', 'state': 'disabled' }, { 'id': 'schedule2', 'state': 'disabled' } ]
            }"));

            List<object> output = service.Run(new GetBatchJobScheduleCommand { Filter = "state eq 'disabled'", Select = "id,state", Expand = "stats", MaxCount = 1 });

            service.AssertOnlyRequest("GET", "/jobschedules",
                query: new Dictionary<string, string> { { "$filter", "state eq 'disabled'" }, { "$select", "id,state" }, { "$expand", "stats" } });
            Assert.Equal("schedule1", Assert.IsType<PSCloudJobSchedule>(Assert.Single(output)).Id);
        }

        // Certificate references, the target node communication mode and resource tags have no PowerShell property.
        private const string AutoPoolFromTheService = @"{ 'autoPoolSpecification': {
            'autoPoolIdPrefix': 'auto', 'poolLifetimeOption': 'jobschedule', 'keepAlive': false,
            'pool': {
                'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': {
                    'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest' }, 'nodeAgentSKUId': 'batch.node.ubuntu 24.04'
                },
                'targetDedicatedNodes': 1,
                'certificateReferences': [ { 'thumbprint': '0123456789abcdef0123456789abcdef01234567', 'thumbprintAlgorithm': 'sha1', 'storeLocation': 'currentuser', 'storeName': 'My', 'visibility': [ 'task' ] } ],
                'targetNodeCommunicationMode': 'simplified',
                'resourceTags': { 'costCenter': 'batch' }
            }
        } }";

        private const string ScheduleOfTheScheduleFromTheService =
            "{ 'doNotRunUntil': '2026-12-02T08:00:00Z', 'doNotRunAfter': '2027-01-01T08:00:00Z', 'startWindow': 'PT1H', 'recurrenceInterval': 'P1D' }";

        // The tasks of ScheduleFromTheService each have their own container settings, resource files and user, and each
        // identity is named after where it's used, so a value sent with the wrong task, file or registry fails a test.
        private const string ManagerContainerSettingsFromTheService = @"{
            'imageName': 'ubuntu',
            'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-registry' } },
            'workingDirectory': 'taskWorkingDirectory',
            'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task', 'isReadOnly': false } ]
        }";

        private const string ManagerResourceFilesFromTheService = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/container/manage.sh', 'filePath': 'manage.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-script' } },
            { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'manager/', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-inputs' } }
        ]";

        private const string OutputFilesFromTheService = @"[ {
            'filePattern': 'logs/*.txt',
            'destination': { 'container': { 'path': 'logs', 'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-logs' },
                'uploadHeaders': [ { 'name': 'x-ms-blob-content-type', 'value': 'text/plain' } ] } },
            'uploadOptions': { 'uploadCondition': 'taskcompletion' }
        } ]";

        private const string PreparationTaskFromTheService = @"{
            'id': 'jobpreparation', 'commandLine': '/bin/bash -c \'prepare.sh\'',
            'containerSettings': {
                'imageName': 'ubuntu',
                'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"preparation-registry' } },
                'workingDirectory': 'taskWorkingDirectory',
                'containerHostBatchBindMounts': [ { 'source': 'JobPrep', 'isReadOnly': false }, { 'source': 'Applications', 'isReadOnly': true } ]
            },
            'resourceFiles': [
                { 'httpUrl': 'https://account.blob.core.windows.net/container/prepare.sh', 'filePath': 'prepare.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"preparation-script' } },
                { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'preparation/', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"preparation-inputs' } }
            ],
            'environmentSettings': [ { 'name': 'E' } ],
            'constraints': { 'maxWallClockTime': 'PT30M', 'retentionTime': 'P2D', 'maxTaskRetryCount': 1 },
            'waitForSuccess': true,
            'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
            'rerunOnNodeRebootAfterSuccess': true
        }";

        private const string ReleaseTaskFromTheService = @"{
            'id': 'jobrelease', 'commandLine': '/bin/bash -c \'release.sh\'',
            'containerSettings': {
                'imageName': 'ubuntu',
                'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"release-registry' } },
                'workingDirectory': 'taskWorkingDirectory',
                'containerHostBatchBindMounts': [ { 'source': 'VfsMounts', 'isReadOnly': true }, { 'source': 'Startup', 'isReadOnly': false } ]
            },
            'resourceFiles': [
                { 'httpUrl': 'https://account.blob.core.windows.net/container/release.sh', 'filePath': 'release.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"release-script' } },
                { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'release/', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"release-inputs' } }
            ],
            'environmentSettings': [ { 'name': 'F' } ],
            'maxWallClockTime': 'PT15M',
            'retentionTime': 'P7D',
            'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'nonadmin' } }
        }";

        // The job specification of ScheduleFromTheService: tasks with an identity on their resource files, registry and
        // output files, bind mounts, upload headers and environment settings without a value. allowTaskPreemption and
        // usesTaskDependencies differ, and so do the job manager's runExclusive and allowLowPriorityNode, so a mix-up of
        // either pair fails a test.
        private const string JobSpecificationFromTheService = @"{
            'priority': 100, 'maxParallelTasks': 4, 'allowTaskPreemption': true, 'displayName': 'Daily job', 'usesTaskDependencies': false,
            'onAllTasksComplete': 'terminatejob', 'onTaskFailure': 'performexitoptionsjobaction',
            'networkConfiguration': { 'subnetId': '" + SubnetId + @"', 'skipWithdrawFromVNet': true },
            'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
            'jobManagerTask': {
                'id': 'manager', 'displayName': 'Job manager', 'commandLine': '/bin/bash -c \'manage.sh\'',
                'containerSettings': " + ManagerContainerSettingsFromTheService + @",
                'resourceFiles': " + ManagerResourceFilesFromTheService + @",
                'outputFiles': " + OutputFilesFromTheService + @",
                'environmentSettings': [ { 'name': 'C', 'value': '3' }, { 'name': 'D' } ],
                'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P1D', 'maxTaskRetryCount': 2 },
                'requiredSlots': 1, 'killJobOnCompletion': true,
                'userIdentity': { 'autoUser': { 'scope': 'task', 'elevationLevel': 'admin' } },
                'runExclusive': false,
                'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' } ],
                'allowLowPriorityNode': true
            },
            'jobPreparationTask': " + PreparationTaskFromTheService + @",
            'jobReleaseTask': " + ReleaseTaskFromTheService + @",
            'commonEnvironmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
            'poolInfo': { 'poolId': 'pool1' },
            'metadata': [ { 'name': 'kind', 'value': 'daily' } ]
        }";

        /// <summary>
        /// A job schedule as the service returns it. Its next run is one recurrence after doNotRunUntil, so the update can't
        /// send one for the other unnoticed.
        /// </summary>
        private static string ScheduleFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'schedule1',
                'url': 'https://account.westus.batch.azure.com/jobschedules/schedule1',
                'eTag': '0x8DD12345678ABCD',
                'lastModified': '2026-11-30T08:00:00Z',
                'creationTime': '2026-11-30T08:00:00Z',
                'state': 'active',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'displayName': 'Schedule 1',
                'schedule': " + ScheduleOfTheScheduleFromTheService + @",
                'jobSpecification': " + JobSpecificationFromTheService + @",
                'executionInfo': { 'nextRunTime': '2026-12-03T08:00:00Z',
                    'recentJob': { 'id': 'schedule1:job-1', 'url': 'https://account.westus.batch.azure.com/jobs/schedule1:job-1' } },
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ]
            }");
        }

        private PSCloudJobSchedule GetSchedule(string id, string select = null)
        {
            return Assert.IsType<PSCloudJobSchedule>(Assert.Single(service.Run(new GetBatchJobScheduleCommand { Id = id, Select = select })));
        }

        private static PSTaskContainerSettings ContainerSettingsWithBindMountsAddedAfterwards(string source)
        {
            PSTaskContainerSettings containerSettings = new PSTaskContainerSettings("ubuntu");
            containerSettings.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = source, IsReadOnly = true });
            return containerSettings;
        }

        private static PSResourceFile NewResourceFile(NewBatchResourceFileCommand cmdlet)
        {
            return Assert.IsType<PSResourceFile>(Assert.Single(FakeBatchService.RunWithoutRequests(cmdlet)));
        }
    }
}
