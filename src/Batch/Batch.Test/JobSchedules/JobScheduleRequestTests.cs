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
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Net;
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

        public JobScheduleRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobScheduleSendsTheScheduleAndJobSpecification()
        {
            service.Handler.On("POST /jobschedules", HttpStatusCode.Created);
            // A script usually starts a schedule from a local time, such as (Get-Date).AddDays(1); it is sent in UTC. The
            // conversion is only checked where the local time zone isn't UTC, as on our dev machines (CI may run in UTC).
            DateTime doNotRunUntil = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Local);

            service.Run(new NewBatchJobScheduleCommand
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
            });

            string sentDoNotRunUntil = doNotRunUntil.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules", body: @"{
                'id': 'schedule1', 'displayName': 'Schedule 1',
                'schedule': { 'doNotRunUntil': '" + sentDoNotRunUntil + @"', 'doNotRunAfter': '2027-01-01T08:00:00Z', 'startWindow': 'PT1H', 'recurrenceInterval': 'P1D' },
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

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobScheduleSendsTheTasksOfTheJobSpecificationBuiltInPowerShell()
        {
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

            service.Run(new NewBatchJobScheduleCommand
            {
                Id = "schedule1",
                Schedule = new PSSchedule { RecurrenceInterval = TimeSpan.FromHours(6) },
                JobSpecification = jobSpecification,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules", body: @"{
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

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobScheduleSendsAnAutoPoolSpecification()
        {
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

            service.Run(new NewBatchJobScheduleCommand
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
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobschedules", body: @"{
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
        public void SetBatchJobScheduleSendsBackAScheduleReadFromTheService()
        {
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
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobScheduleSendsTheChangedScheduleJobSpecificationAndMetadata()
        {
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
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobScheduleLeavesOutMetadataClearedAfterAFullRead()
        {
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
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobScheduleAfterAPartialReadSendsTheSameWithOrWithoutAClear(bool clearMetadata)
        {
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
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobScheduleSendsBackTheAutoPoolSettingsThatPowerShellDoesNotShow()
        {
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

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchJobScheduleByIdSendsTheSelectAndExpand()
        {
            service.Handler.On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'id': 'schedule1', 'state': 'active',
                'stats': { 'url': 'https://account.westus.batch.azure.com/jobschedules/schedule1', 'startTime': '2026-11-30T08:00:00Z', 'lastUpdateTime': '2026-11-30T09:00:00Z',
                    'userCPUTime': 'PT10M', 'kernelCPUTime': 'PT1M', 'wallClockTime': 'PT1H', 'readIOps': 100, 'writeIOps': 50, 'readIOGiB': 0.5, 'writeIOGiB': 0.25,
                    'numSucceededTasks': 6, 'numFailedTasks': 0, 'numTaskRetries': 1, 'waitTime': 'PT5M' }
            }"));

            List<object> output = service.Run(new GetBatchJobScheduleCommand { Id = "schedule1", Select = "id,state,stats", Expand = "stats" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobschedules/schedule1",
                query: new Dictionary<string, string> { { "$select", "id,state,stats" }, { "$expand", "stats" } });
            PSCloudJobSchedule schedule = Assert.IsType<PSCloudJobSchedule>(Assert.Single(output));
            Assert.Equal(("schedule1", JobScheduleState.Active, 6L), (schedule.Id, schedule.State, schedule.Statistics.SucceededTaskCount));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchJobScheduleSendsTheFilterSelectAndExpand()
        {
            // -MaxCount only limits what the cmdlet writes.
            service.Handler.On("GET /jobschedules", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'value': [ { 'id': 'schedule1', 'state': 'disabled' }, { 'id': 'schedule2', 'state': 'disabled' } ]
            }"));

            List<object> output = service.Run(new GetBatchJobScheduleCommand { Filter = "state eq 'disabled'", Select = "id,state", Expand = "stats", MaxCount = 1 });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobschedules",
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
