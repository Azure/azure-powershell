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
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Jobs
{
    /// <summary>
    /// What the job cmdlets send to the Batch service.
    /// </summary>
    public class JobRequestTests : RMTestBase, IDisposable
    {
        private const string UserAssignedIdentities = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/";

        private const string IdentityId = UserAssignedIdentities + "identity1";

        private const string Identity = "{ 'resourceId': '" + IdentityId + "' }";

        private const string SubnetId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/subnet1";

        private const string UbuntuImage = "'imageReference': { 'publisher': 'canonical', 'offer': 'ubuntu-24_04-lts', 'sku': 'server', 'version': 'latest' }, 'nodeAgentSKUId': 'batch.node.ubuntu 24.04'";

        private readonly FakeBatchService service;

        public JobRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobSendsTheJobSettings()
        {
            service.Handler.On("POST /jobs", HttpStatusCode.Created);

            service.Run(new NewBatchJobCommand
            {
                Id = "job1",
                DisplayName = "Job 1",
                Priority = 100,
                Constraints = new PSJobConstraints(TimeSpan.FromHours(2), 3),
                CommonEnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                Metadata = new Hashtable { { "owner", "batch" } },
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                UsesTaskDependencies = true,
                OnAllTasksComplete = OnAllTasksComplete.TerminateJob,
                OnTaskFailure = OnTaskFailure.PerformExitOptionsJobAction,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs", body: @"{
                'id': 'job1', 'displayName': 'Job 1', 'priority': 100,
                'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
                'commonEnvironmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                'poolInfo': { 'poolId': 'pool1' },
                'onAllTasksComplete': 'terminatejob', 'onTaskFailure': 'performexitoptionsjobaction',
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
                'usesTaskDependencies': true
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobWithOnlyAPoolSendsTheDefaultPriorityAndNoTaskDependencies()
        {
            // -Priority isn't nullable and -UsesTaskDependencies is a switch, so both are always sent, here with the API's
            // default values.
            service.Handler.On("POST /jobs", HttpStatusCode.Created);

            service.Run(new NewBatchJobCommand { Id = "job1", PoolInformation = new PSPoolInformation { PoolId = "pool1" } });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs",
                body: "{ 'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobSendsAJobManagerTaskBuiltInPowerShell()
        {
            // Built as a script does: resource files from New-AzBatchResourceFile, an environment setting without a value
            // ([ordered]@{ A = '1'; B = $null }), and bind mounts added after the container settings were made. Leaves out
            // the output files' upload headers, which this path sends as an empty list.
            service.Handler.On("POST /jobs", HttpStatusCode.Created);
            PSTaskContainerSettings containerSettings = new PSTaskContainerSettings("myregistry.azurecr.io/tools", "--rm",
                new PSContainerRegistry(registryServer: "myregistry.azurecr.io", identityReference: new PSComputeNodeIdentityReference { ResourceId = IdentityId }),
                ContainerWorkingDirectory.TaskWorkingDirectory);
            containerSettings.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Shared", IsReadOnly = true });
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Task" });
            PSJobManagerTask jobManager = new PSJobManagerTask("manager", "/bin/bash -c 'manage.sh'")
            {
                DisplayName = "Job manager",
                ContainerSettings = containerSettings,
                ResourceFiles = new List<PSResourceFile>
                {
                    NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/manage.sh", FilePath = "manage.sh", FileMode = "0755" }),
                    NewResourceFile(new NewBatchResourceFileCommand { StorageContainerUrl = "https://account.blob.core.windows.net/container", FilePath = "inputs", BlobPrefix = "data/" }),
                    NewResourceFile(new NewBatchResourceFileCommand { AutoStorageContainerName = "container2" }),
                },
                OutputFiles = new List<PSOutputFile>
                {
                    new PSOutputFile("logs/*.txt",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(
                            "https://account.blob.core.windows.net/logs", new PSComputeNodeIdentityReference { ResourceId = IdentityId }, "job1/logs")),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskCompletion)),
                    new PSOutputFile("result.json",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination("https://account.blob.core.windows.net/results?sv=2024-11-04&sig=not-a-real-signature")),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskSuccess)),
                },
                EnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                Constraints = new PSTaskConstraints(TimeSpan.FromHours(1), TimeSpan.FromDays(1), 2),
                RequiredSlots = 2,
                KillJobOnCompletion = true,
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Task, ElevationLevel.Admin)),
                // RunExclusive and AllowLowPriorityNode differ, so a mix-up of the two fails the test.
                RunExclusive = true,
                ApplicationPackageReferences = new List<PSApplicationPackageReference> { new PSApplicationPackageReference { ApplicationId = "app1", Version = "1.0" } },
                AllowLowPriorityNode = false,
            };

            service.Run(new NewBatchJobCommand { Id = "job1", PoolInformation = new PSPoolInformation { PoolId = "pool1" }, JobManagerTask = jobManager });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs", body: @"{
                'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                'jobManagerTask': {
                    'id': 'manager', 'displayName': 'Job manager', 'commandLine': '/bin/bash -c \'manage.sh\'',
                    'containerSettings': {
                        'containerRunOptions': '--rm', 'imageName': 'myregistry.azurecr.io/tools',
                        'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': " + Identity + @" },
                        'workingDirectory': 'taskWorkingDirectory',
                        'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task' } ]
                    },
                    'resourceFiles': [
                        { 'httpUrl': 'https://account.blob.core.windows.net/container/manage.sh', 'filePath': 'manage.sh', 'fileMode': '0755' },
                        { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'data/', 'filePath': 'inputs' },
                        { 'autoStorageContainerName': 'container2' }
                    ],
                    'outputFiles': [
                        { 'filePattern': 'logs/*.txt',
                            'destination': { 'container': { 'path': 'job1/logs', 'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': " + Identity + @" } },
                            'uploadOptions': { 'uploadCondition': 'taskcompletion' } },
                        { 'filePattern': 'result.json',
                            'destination': { 'container': { 'containerUrl': 'https://account.blob.core.windows.net/results?sv=2024-11-04&sig=not-a-real-signature' } },
                            'uploadOptions': { 'uploadCondition': 'tasksuccess' } }
                    ],
                    'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                    'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P1D', 'maxTaskRetryCount': 2 },
                    'requiredSlots': 2,
                    'killJobOnCompletion': true,
                    'userIdentity': { 'autoUser': { 'scope': 'task', 'elevationLevel': 'admin' } },
                    'runExclusive': true,
                    'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' } ],
                    'allowLowPriorityNode': false
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobSendsPreparationAndReleaseTasksBuiltInPowerShell()
        {
            service.Handler.On("POST /jobs", HttpStatusCode.Created);
            PSJobPreparationTask preparation = new PSJobPreparationTask("/bin/bash -c 'prepare.sh'")
            {
                Id = "prepare",
                ContainerSettings = ContainerSettingsWithBindMountsAddedAfterwards("JobPrep"),
                ResourceFiles = new List<PSResourceFile>
                {
                    NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/prepare.sh", FilePath = "prepare.sh" }),
                },
                EnvironmentSettings = new OrderedDictionary { { "C", "3" }, { "D", null } },
                Constraints = new PSTaskConstraints(TimeSpan.FromMinutes(30), TimeSpan.FromDays(2), 1),
                WaitForSuccess = true,
                RerunOnComputeNodeRebootAfterSuccess = false,
                UserIdentity = new PSUserIdentity("taskuser"),
            };
            PSJobReleaseTask release = new PSJobReleaseTask("/bin/bash -c 'release.sh'")
            {
                Id = "release",
                ContainerSettings = ContainerSettingsWithBindMountsAddedAfterwards("Task"),
                ResourceFiles = new List<PSResourceFile>
                {
                    NewResourceFile(new NewBatchResourceFileCommand { AutoStorageContainerName = "scripts", BlobPrefix = "release/" }),
                },
                EnvironmentSettings = new OrderedDictionary { { "E", null } },
                MaxWallClockTime = TimeSpan.FromMinutes(15),
                RetentionTime = TimeSpan.FromHours(12),
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Pool, ElevationLevel.NonAdmin)),
            };

            service.Run(new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobPreparationTask = preparation,
                JobReleaseTask = release,
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs", body: @"{
                'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                'jobPreparationTask': {
                    'id': 'prepare', 'commandLine': '/bin/bash -c \'prepare.sh\'',
                    'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'JobPrep', 'isReadOnly': true } ] },
                    'resourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/prepare.sh', 'filePath': 'prepare.sh' } ],
                    'environmentSettings': [ { 'name': 'C', 'value': '3' }, { 'name': 'D' } ],
                    'constraints': { 'maxWallClockTime': 'PT30M', 'retentionTime': 'P2D', 'maxTaskRetryCount': 1 },
                    'waitForSuccess': true,
                    'userIdentity': { 'username': 'taskuser' },
                    'rerunOnNodeRebootAfterSuccess': false
                },
                'jobReleaseTask': {
                    'id': 'release', 'commandLine': '/bin/bash -c \'release.sh\'',
                    'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'Task', 'isReadOnly': true } ] },
                    'resourceFiles': [ { 'autoStorageContainerName': 'scripts', 'blobPrefix': 'release/' } ],
                    'environmentSettings': [ { 'name': 'E' } ],
                    'maxWallClockTime': 'PT15M',
                    'retentionTime': 'PT12H',
                    'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'nonadmin' } }
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobSendsTheIdentityOfResourceFilesReadFromTheService()
        {
            // A resource file gets an identity only from the service (New-AzBatchResourceFile has no parameter for it).
            // New-AzBatchJob refuses the tasks of a job read from the service ("Write access is not allowed"), but takes
            // their resource files.
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("POST /jobs", HttpStatusCode.Created);
            PSCloudJob job1 = GetJob("job1");

            service.Run(new NewBatchJobCommand
            {
                Id = "job2",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobManagerTask = new PSJobManagerTask("manager", "/bin/bash -c 'manage.sh'") { ResourceFiles = job1.JobManagerTask.ResourceFiles },
                JobPreparationTask = new PSJobPreparationTask("/bin/bash -c 'prepare.sh'") { ResourceFiles = job1.JobPreparationTask.ResourceFiles },
                JobReleaseTask = new PSJobReleaseTask("/bin/bash -c 'release.sh'") { ResourceFiles = job1.JobReleaseTask.ResourceFiles },
            });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs", body: @"{
                    'id': 'job2', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                    'jobManagerTask': { 'id': 'manager', 'commandLine': '/bin/bash -c \'manage.sh\'', 'resourceFiles': " + ManagerResourceFilesFromTheService + @" },
                    'jobPreparationTask': { 'commandLine': '/bin/bash -c \'prepare.sh\'', 'resourceFiles': " + PreparationResourceFilesFromTheService + @" },
                    'jobReleaseTask': { 'commandLine': '/bin/bash -c \'release.sh\'', 'resourceFiles': " + ReleaseResourceFilesFromTheService + @" }
                }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobSendsAnAutoPoolSpecification()
        {
            // Leaves out what this path sends wrong today: public IP address IDs, an extension's provisionAfterExtensions and
            // mount configurations (sent as empty lists), and a user's Windows settings (dropped).
            service.Handler.On("POST /jobs", HttpStatusCode.Created);
            PSVirtualMachineConfiguration configuration = UbuntuConfiguration();
            configuration.ContainerConfiguration = new PSContainerConfiguration { Type = "dockerCompatible", ContainerImageNames = new List<string> { "ubuntu" } };
            configuration.Extensions = new List<PSVMExtension>
            {
                new PSVMExtension("monitor", "Microsoft.Azure.Monitor", "AzureMonitorLinuxAgent") { TypeHandlerVersion = "1.0", AutoUpgradeMinorVersion = true },
            };
            PSPoolSpecification pool = new PSPoolSpecification
            {
                DisplayName = "Auto pool",
                VirtualMachineSize = "standard_d2s_v3",
                VirtualMachineConfiguration = configuration,
                TaskSlotsPerNode = 2,
                TaskSchedulingPolicy = new PSTaskSchedulingPolicy(ComputeNodeFillType.Pack),
                ResizeTimeout = TimeSpan.FromMinutes(20),
                TargetDedicatedComputeNodes = 2,
                TargetLowPriorityComputeNodes = 1,
                InterComputeNodeCommunicationEnabled = false,
                NetworkConfiguration = new PSNetworkConfiguration
                {
                    SubnetId = SubnetId,
                    PublicIPAddressConfiguration = new PSPublicIPAddressConfiguration(IPAddressProvisioningType.NoPublicIPAddresses),
                },
                StartTask = new PSStartTask("/bin/bash -c 'setup.sh'")
                {
                    ContainerSettings = ContainerSettingsWithBindMountsAddedAfterwards("Startup"),
                    EnvironmentSettings = new OrderedDictionary { { "F", "6" }, { "G", null } },
                    UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Pool, ElevationLevel.Admin)),
                    WaitForSuccess = true,
                },
                ApplicationPackageReferences = new List<PSApplicationPackageReference>
                {
                    new PSApplicationPackageReference { ApplicationId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Batch/batchAccounts/account/applications/app1", Version = "1.0" },
                },
                UserAccounts = new List<PSUserAccount> { new PSUserAccount("linuxuser", "not-a-real-password", ElevationLevel.Admin, new PSLinuxUserConfiguration(1001, 1002)) },
                Metadata = new Hashtable { { "pool", "auto" } },
                UpgradePolicy = new PSUpgradePolicy(UpgradeMode.Manual),
            };

            service.Run(new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation
                {
                    AutoPoolSpecification = new PSAutoPoolSpecification
                    {
                        AutoPoolIdPrefix = "auto",
                        PoolLifetimeOption = PoolLifetimeOption.Job,
                        KeepAlive = false,
                        PoolSpecification = pool,
                    },
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs", body: @"{
                'id': 'job1', 'priority': 0, 'usesTaskDependencies': false,
                'poolInfo': { 'autoPoolSpecification': {
                    'autoPoolIdPrefix': 'auto', 'poolLifetimeOption': 'job', 'keepAlive': false,
                    'pool': {
                        'displayName': 'Auto pool', 'vmSize': 'standard_d2s_v3',
                        'virtualMachineConfiguration': { " + UbuntuImage + @",
                            'containerConfiguration': { 'type': 'dockerCompatible', 'containerImageNames': [ 'ubuntu' ] },
                            'extensions': [ { 'name': 'monitor', 'publisher': 'Microsoft.Azure.Monitor', 'type': 'AzureMonitorLinuxAgent',
                                'typeHandlerVersion': '1.0', 'autoUpgradeMinorVersion': true } ]
                        },
                        'taskSlotsPerNode': 2, 'taskSchedulingPolicy': { 'nodeFillType': 'pack' }, 'resizeTimeout': 'PT20M',
                        'targetDedicatedNodes': 2, 'targetLowPriorityNodes': 1, 'enableInterNodeCommunication': false,
                        'networkConfiguration': { 'subnetId': '" + SubnetId + @"', 'publicIPAddressConfiguration': { 'provision': 'nopublicipaddresses' } },
                        'startTask': {
                            'commandLine': '/bin/bash -c \'setup.sh\'',
                            'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'Startup', 'isReadOnly': true } ] },
                            'environmentSettings': [ { 'name': 'F', 'value': '6' }, { 'name': 'G' } ],
                            'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
                            'waitForSuccess': true
                        },
                        'applicationPackageReferences': [ { 'applicationId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Batch/batchAccounts/account/applications/app1', 'version': '1.0' } ],
                        'userAccounts': [ { 'name': 'linuxuser', 'password': 'not-a-real-password', 'elevationLevel': 'admin', 'linuxUserConfiguration': { 'uid': 1001, 'gid': 1002 } } ],
                        'metadata': [ { 'name': 'pool', 'value': 'auto' } ],
                        'upgradePolicy': { 'mode': 'manual' }
                    }
                } }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobSendsBackTheSettingsOfAJobReadFromTheService()
        {
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1");

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1", body: UpdateOfTheJobFromTheService));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobSendsTheChangedPriorityConstraintsPoolAndMetadata()
        {
            // The pool can change only while the job is disabled.
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService("disabled"))
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1");
            job.Priority = -200;
            job.MaxParallelTasks = 8;
            job.AllowTaskPreemption = false;
            job.Constraints = new PSJobConstraints(TimeSpan.FromHours(4), -1);
            job.OnAllTasksComplete = OnAllTasksComplete.TerminateJob;
            job.PoolInformation = new PSPoolInformation { PoolId = "pool2" };
            job.Metadata = new Hashtable { { "owner", "jobs team" } };

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1", body: @"{
                    'priority': -200, 'maxParallelTasks': 8, 'allowTaskPreemption': false,
                    'constraints': { 'maxWallClockTime': 'PT4H', 'maxTaskRetryCount': -1 },
                    'poolInfo': { 'poolId': 'pool2' },
                    'metadata': [ { 'name': 'owner', 'value': 'jobs team' } ],
                    'onAllTasksComplete': 'terminatejob'
                }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobDropsAChangedNetworkConfiguration()
        {
            // Set-AzBatchJob sends the job update (PUT), which has no network configuration in this API version, so the
            // change is dropped without an error.
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1");
            job.NetworkConfiguration = new PSJobNetworkConfiguration(SubnetId.Replace("subnet1", "subnet2"), skipWithdrawFromVNet: false);

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1", body: UpdateOfTheJobFromTheService));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobLeavesOutConstraintsClearedAfterAFullRead()
        {
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1");
            job.Constraints = null;

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1", body: @"{
                    'priority': 100, 'maxParallelTasks': 4, 'allowTaskPreemption': true,
                    'poolInfo': { 'poolId': 'pool1' },
                    'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
                    'onAllTasksComplete': 'noaction'
                }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobAfterAPartialReadSendsTheSameWithOrWithoutAClear(bool clearConstraints)
        {
            // Today's behavior, not necessarily wanted: the update replaces the job, and it leaves out the settings that
            // weren't read in the same way as one the script cleared.
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json(
                    "{ 'id': 'job1', 'poolInfo': { 'poolId': 'pool1' }, 'metadata': [ { 'name': 'label', 'value': 'before' } ] }"))
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1", "id,poolInfo,metadata");
            job.Metadata["label"] = "after";
            if (clearConstraints)
            {
                job.Constraints = null;
            }

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1", query: new Dictionary<string, string> { { "$select", "id,poolInfo,metadata" } }),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1",
                    body: "{ 'poolInfo': { 'poolId': 'pool1' }, 'metadata': [ { 'name': 'label', 'value': 'after' } ] }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchJobSendsBackTheAutoPoolSettingsThatPowerShellDoesNotShow()
        {
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json(
                    "{ 'id': 'job1', 'priority': 0, 'poolInfo': " + AutoPoolFromTheService + ", 'metadata': [ { 'name': 'label', 'value': 'before' } ] }"))
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1");
            job.Metadata["label"] = "after";

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1",
                    body: "{ 'priority': 0, 'poolInfo': " + AutoPoolFromTheService + ", 'metadata': [ { 'name': 'label', 'value': 'after' } ] }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StopBatchJobSendsTheTerminateReason()
        {
            service.Handler.On("POST /jobs/job1/terminate", HttpStatusCode.Accepted);

            service.Run(new StopBatchJobCommand { Id = "job1", TerminateReason = "No longer needed" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/terminate", body: "{ 'terminateReason': 'No longer needed' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void StopBatchJobWithoutAReasonSendsNoBody()
        {
            service.Handler.On("POST /jobs/job1/terminate", HttpStatusCode.Accepted);

            service.Run(new StopBatchJobCommand { Id = "job1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/terminate");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(DisableJobOption.Requeue, "requeue")]
        [InlineData(DisableJobOption.Terminate, "terminate")]
        [InlineData(DisableJobOption.Wait, "wait")]
        public void DisableBatchJobSendsEachOption(DisableJobOption option, string sent)
        {
            service.Handler.On("POST /jobs/job1/disable", HttpStatusCode.Accepted);

            service.Run(new DisableBatchJobCommand { Id = "job1", DisableJobOption = option });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/disable", body: "{ 'disableTasks': '" + sent + "' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EnableBatchJobSendsTheEnable()
        {
            service.Handler.On("POST /jobs/job1/enable", HttpStatusCode.Accepted);

            service.Run(new EnableBatchJobCommand { Id = "job1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/enable");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchJobSendsTheDelete()
        {
            service.Handler.On("DELETE /jobs/job1", HttpStatusCode.Accepted);

            service.Run(new RemoveBatchJobCommand { Id = "job1", Force = true });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "DELETE", "/jobs/job1");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchJobByIdSendsTheSelectAndExpand()
        {
            service.Handler.On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'id': 'job1', 'state': 'active',
                'stats': { 'url': 'https://account.westus.batch.azure.com/jobs/job1', 'startTime': '2026-11-30T08:00:00Z', 'lastUpdateTime': '2026-11-30T09:00:00Z',
                    'userCPUTime': 'PT10M', 'kernelCPUTime': 'PT1M', 'wallClockTime': 'PT1H', 'readIOps': 100, 'writeIOps': 50, 'readIOGiB': 0.5, 'writeIOGiB': 0.25,
                    'numSucceededTasks': 3, 'numFailedTasks': 1, 'numTaskRetries': 2, 'waitTime': 'PT5M' }
            }"));

            List<object> output = service.Run(new GetBatchJobCommand { Id = "job1", Select = "id,state,stats", Expand = "stats" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobs/job1",
                query: new Dictionary<string, string> { { "$select", "id,state,stats" }, { "$expand", "stats" } });
            PSCloudJob job = Assert.IsType<PSCloudJob>(Assert.Single(output));
            Assert.Equal(("job1", JobState.Active, 3L, 1L), (job.Id, job.State, job.Statistics.SucceededTaskCount, job.Statistics.FailedTaskCount));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchJobSendsTheFilterSelectAndExpand()
        {
            // -MaxCount only limits what the cmdlet writes.
            service.Handler.On("GET /jobs", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'value': [ { 'id': 'job1', 'state': 'active' }, { 'id': 'job2', 'state': 'active' } ]
            }"));

            List<object> output = service.Run(new GetBatchJobCommand { Filter = "state eq 'active'", Select = "id,state", Expand = "stats", MaxCount = 1 });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobs",
                query: new Dictionary<string, string> { { "$filter", "state eq 'active'" }, { "$select", "id,state" }, { "$expand", "stats" } });
            Assert.Equal("job1", Assert.IsType<PSCloudJob>(Assert.Single(output)).Id);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchJobOfAJobScheduleSendsTheFilter()
        {
            service.Handler.On("GET /jobschedules/schedule1/jobs", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'value': [ { 'id': 'schedule1:job-1', 'state': 'completed' } ]
            }"));

            List<object> output = service.Run(new GetBatchJobCommand { JobScheduleId = "schedule1", Filter = "state eq 'completed'" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobschedules/schedule1/jobs",
                query: new Dictionary<string, string> { { "$filter", "state eq 'completed'" } });
            Assert.Equal("schedule1:job-1", Assert.IsType<PSCloudJob>(Assert.Single(output)).Id);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchJobOfAJobScheduleReadFromTheServiceSendsTheSelect()
        {
            service.Handler
                .On("GET /jobschedules/schedule1/jobs", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'schedule1:job-1' } ] }"))
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'schedule1', 'state': 'active' }"));
            PSCloudJobSchedule schedule = Assert.IsType<PSCloudJobSchedule>(Assert.Single(service.Run(new GetBatchJobScheduleCommand { Id = "schedule1" })));

            List<object> output = service.Run(new GetBatchJobCommand { JobSchedule = schedule, Select = "id" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1"),
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1/jobs", query: new Dictionary<string, string> { { "$select", "id" } }));
            Assert.Equal("schedule1:job-1", Assert.IsType<PSCloudJob>(Assert.Single(output)).Id);
        }

        // The resource files of JobFromTheService's tasks. Each task has its own files, and each file its own identity, named
        // after where it's used, so a file sent with the wrong task or the wrong identity fails the test.
        private const string ManagerResourceFilesFromTheService = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/container/manage.sh', 'filePath': 'manage.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-script' } },
            { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'manager/', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"manager-inputs' } }
        ]";

        private const string PreparationResourceFilesFromTheService = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/container/prepare.sh', 'filePath': 'prepare.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"preparation-script' } },
            { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'preparation/', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"preparation-inputs' } }
        ]";

        private const string ReleaseResourceFilesFromTheService = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/container/release.sh', 'filePath': 'release.sh', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"release-script' } },
            { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'release/', 'identityReference': { 'resourceId': '" + UserAssignedIdentities + @"release-inputs' } }
        ]";

        // Certificate references, the target node communication mode and resource tags have no PowerShell property.
        private const string AutoPoolFromTheService = @"{ 'autoPoolSpecification': {
            'autoPoolIdPrefix': 'auto', 'poolLifetimeOption': 'job', 'keepAlive': false,
            'pool': {
                'vmSize': 'standard_d2s_v3',
                'virtualMachineConfiguration': { " + UbuntuImage + @" },
                'targetDedicatedNodes': 1,
                'certificateReferences': [ { 'thumbprint': '0123456789abcdef0123456789abcdef01234567', 'thumbprintAlgorithm': 'sha1', 'storeLocation': 'currentuser', 'storeName': 'My', 'visibility': [ 'task' ] } ],
                'targetNodeCommunicationMode': 'simplified',
                'resourceTags': { 'costCenter': 'batch' }
            }
        } }";

        // What Set-AzBatchJob sends for JobFromTheService when nothing changed.
        private const string UpdateOfTheJobFromTheService = @"{
            'priority': 100, 'maxParallelTasks': 4, 'allowTaskPreemption': true,
            'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
            'poolInfo': { 'poolId': 'pool1' },
            'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
            'onAllTasksComplete': 'noaction'
        }";

        /// <summary>
        /// A job as the service returns it, with a job manager, preparation and release tasks whose resource files have an
        /// identity, and settings the update can't change.
        /// </summary>
        private static string JobFromTheService(string state = "active")
        {
            return FakeBatchService.Json(@"{
                'id': 'job1',
                'url': 'https://account.westus.batch.azure.com/jobs/job1',
                'eTag': '0x8DD12345678ABCD',
                'lastModified': '2026-11-30T08:00:00Z',
                'creationTime': '2026-11-30T08:00:00Z',
                'state': '" + state + @"',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'displayName': 'Job 1',
                'priority': 100,
                'maxParallelTasks': 4,
                'allowTaskPreemption': true,
                'usesTaskDependencies': true,
                'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
                'jobManagerTask': { 'id': 'manager', 'commandLine': '/bin/bash -c \'manage.sh\'', 'resourceFiles': " + ManagerResourceFilesFromTheService + @",
                    'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ], 'killJobOnCompletion': true },
                'jobPreparationTask': { 'id': 'jobpreparation', 'commandLine': '/bin/bash -c \'prepare.sh\'', 'resourceFiles': " + PreparationResourceFilesFromTheService + @" },
                'jobReleaseTask': { 'id': 'jobrelease', 'commandLine': '/bin/bash -c \'release.sh\'', 'resourceFiles': " + ReleaseResourceFilesFromTheService + @" },
                'commonEnvironmentSettings': [ { 'name': 'C', 'value': '3' }, { 'name': 'D' } ],
                'poolInfo': { 'poolId': 'pool1' },
                'onAllTasksComplete': 'noaction',
                'onTaskFailure': 'performexitoptionsjobaction',
                'networkConfiguration': { 'subnetId': '" + SubnetId + @"', 'skipWithdrawFromVNet': true },
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
                'executionInfo': { 'startTime': '2026-11-30T08:00:00Z', 'poolId': 'pool1' }
            }");
        }

        private PSCloudJob GetJob(string id, string select = null)
        {
            return Assert.IsType<PSCloudJob>(Assert.Single(service.Run(new GetBatchJobCommand { Id = id, Select = select })));
        }

        private static PSTaskContainerSettings ContainerSettingsWithBindMountsAddedAfterwards(string source)
        {
            PSTaskContainerSettings containerSettings = new PSTaskContainerSettings("ubuntu");
            containerSettings.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = source, IsReadOnly = true });
            return containerSettings;
        }

        private static PSVirtualMachineConfiguration UbuntuConfiguration()
        {
            return new PSVirtualMachineConfiguration(new PSImageReference("ubuntu-24_04-lts", "canonical", "server", "latest"), "batch.node.ubuntu 24.04");
        }

        private static PSResourceFile NewResourceFile(NewBatchResourceFileCommand cmdlet)
        {
            return Assert.IsType<PSResourceFile>(Assert.Single(FakeBatchService.RunWithoutRequests(cmdlet)));
        }
    }
}
