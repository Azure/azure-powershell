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
using System.Net;
using Xunit;
using Xunit.Abstractions;
using T1 = Microsoft.Azure.Batch;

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
        private readonly ITestOutputHelper testOutput;

        public JobRequestTests(ITestOutputHelper testOutput)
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
        public void NewBatchJobSendsTheJobSettings(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs", HttpStatusCode.Created);

            Assert.Empty(service.Run(new NewBatchJobCommand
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
            }));

            service.AssertOnlyRequest("POST", "/jobs", body: @"{
                'id': 'job1', 'displayName': 'Job 1', 'priority': 100,
                'constraints': { 'maxWallClockTime': 'PT2H', 'maxTaskRetryCount': 3 },
                'commonEnvironmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                'poolInfo': { 'poolId': 'pool1' },
                'onAllTasksComplete': 'terminatejob', 'onTaskFailure': 'performexitoptionsjobaction',
                'metadata': [ { 'name': 'owner', 'value': 'batch' } ],
                'usesTaskDependencies': true
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobWithOnlyAPoolSendsTheDefaultPriorityAndNoTaskDependencies(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // -Priority isn't nullable and -UsesTaskDependencies is a switch, so both are always sent, here with the API's
            // default values.
            service.Handler.On("POST /jobs", HttpStatusCode.Created);

            Assert.Empty(service.Run(new NewBatchJobCommand { Id = "job1", PoolInformation = new PSPoolInformation { PoolId = "pool1" } }));

            service.AssertOnlyRequest("POST", "/jobs",
                body: "{ 'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobSendsAJobManagerTaskBuiltInPowerShell(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            Assert.Empty(service.Run(new NewBatchJobCommand { Id = "job1", PoolInformation = new PSPoolInformation { PoolId = "pool1" }, JobManagerTask = jobManager }));

            service.AssertOnlyRequest("POST", "/jobs", body: @"{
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobSendsPreparationAndReleaseTasksBuiltInPowerShell(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            Assert.Empty(service.Run(new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobPreparationTask = preparation,
                JobReleaseTask = release,
            }));

            service.AssertOnlyRequest("POST", "/jobs", body: @"{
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobSendsTheIdentityOfResourceFilesReadFromTheService(bool onTrack2)
        {
            // A resource file gets an identity only from the service (New-AzBatchResourceFile has no parameter for it).
            // New-AzBatchJob refuses the tasks of a job read from the service ("Write access is not allowed"), but takes
            // their resource files.
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("POST /jobs", HttpStatusCode.Created);
            PSCloudJob job1 = GetJob("job1");
            service.Context.OnTrack2 = onTrack2;

            // Submitting the bound task itself must still fail before any POST.
            Assert.Throws<InvalidOperationException>(() => service.Run(new NewBatchJobCommand
            {
                Id = "job2", PoolInformation = new PSPoolInformation { PoolId = "pool1" }, JobManagerTask = job1.JobManagerTask,
            }));

            Assert.Empty(service.Run(new NewBatchJobCommand
            {
                Id = "job2",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobManagerTask = new PSJobManagerTask("manager", "/bin/bash -c 'manage.sh'") { ResourceFiles = job1.JobManagerTask.ResourceFiles },
                JobPreparationTask = new PSJobPreparationTask("/bin/bash -c 'prepare.sh'") { ResourceFiles = job1.JobPreparationTask.ResourceFiles },
                JobReleaseTask = new PSJobReleaseTask("/bin/bash -c 'release.sh'") { ResourceFiles = job1.JobReleaseTask.ResourceFiles },
            }));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1", apiVersion: FakeBatchService.Track1ApiVersion),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs", apiVersion: onTrack2 ? FakeBatchService.Track2ApiVersion : FakeBatchService.Track1ApiVersion, body: @"{
                    'id': 'job2', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                    'jobManagerTask': { 'id': 'manager', 'commandLine': '/bin/bash -c \'manage.sh\'', 'resourceFiles': " + ManagerResourceFilesFromTheService + @" },
                    'jobPreparationTask': { 'commandLine': '/bin/bash -c \'prepare.sh\'', 'resourceFiles': " + PreparationResourceFilesFromTheService + @" },
                    'jobReleaseTask': { 'commandLine': '/bin/bash -c \'release.sh\'', 'resourceFiles': " + ReleaseResourceFilesFromTheService + @" }
                }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobSendsAnAutoPoolSpecification(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            Assert.Empty(service.Run(new NewBatchJobCommand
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
            }));

            service.AssertOnlyRequest("POST", "/jobs", body: @"{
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
        public void NewBatchJobPreservesLegacySettingsAndChoosesAgainForTheNextRecord()
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /jobs", HttpStatusCode.Created);
            var cmdlet = new NewBatchJobCommand
            {
                Id = "legacy",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobManagerTask = new PSJobManagerTask("manager", "run")
                {
                    AuthenticationTokenSettings = new PSAuthenticationTokenSettings { Access = AccessScope.Job },
                },
            };
            Assert.Empty(service.Run(cmdlet));
            Assert.Null(CreatedClients.Track2(service.Context));

            cmdlet.Id = "noValue";
            cmdlet.JobManagerTask = null;
            cmdlet.Metadata = new Hashtable { { "key", null } };
            Assert.Empty(service.Run(cmdlet));

            const string legacyPool = @"{ 'autoPoolSpecification': {
                'poolLifetimeOption': 'job', 'pool': { 'vmSize': 'small', 'resourceTags': { 'owner': 'batch' } }
            } }";
            using (var owner = new FakeBatchService(testOutput))
            {
                owner.Handler.On("GET /jobs/source", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'source', 'poolInfo': " + legacyPool + " }"));
                var source = Assert.IsType<PSCloudJob>(Assert.Single(owner.Run(new GetBatchJobCommand { Id = "source" })));
                cmdlet.Id = "copy";
                cmdlet.PoolInformation = source.PoolInformation;
                cmdlet.Metadata = null;
                Assert.Empty(service.Run(cmdlet));
                owner.AssertOnlyRequest("GET", "/jobs/source");
            }
            Assert.Null(CreatedClients.Track2(service.Context));

            cmdlet.Id = "ordinary";
            cmdlet.PoolInformation = new PSPoolInformation { PoolId = "pool1" };
            cmdlet.Metadata = new Hashtable { { "key", "" } };
            Assert.Empty(service.Run(cmdlet));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "POST", "/jobs", apiVersion: FakeBatchService.Track1ApiVersion, body: @"{
                    'id': 'legacy', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                    'jobManagerTask': { 'id': 'manager', 'commandLine': 'run', 'authenticationTokenSettings': { 'access': [ 'job' ] } }
                }"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs", apiVersion: FakeBatchService.Track1ApiVersion, body: @"{
                    'id': 'noValue', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                    'metadata': [ { 'name': 'key' } ]
                }"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs", apiVersion: FakeBatchService.Track1ApiVersion, body: @"{
                    'id': 'copy', 'priority': 0, 'usesTaskDependencies': false, 'poolInfo': " + legacyPool + " }"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs", apiVersion: FakeBatchService.Track2ApiVersion, body: @"{
                    'id': 'ordinary', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                    'metadata': [ { 'name': 'key', 'value': '' } ]
                }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("manager ID", "'jobManagerTask': { 'commandLine': 'run' }")]
        [InlineData("manager command", "'jobManagerTask': { 'id': 'manager' }")]
        [InlineData("preparation command", "'jobPreparationTask': {}")]
        [InlineData("release command", "'jobReleaseTask': {}")]
        [InlineData("on completion", "'onAllTasksComplete': 99")]
        [InlineData("on failure", "'onTaskFailure': 99")]
        public void NewBatchJobLeavesMissingTaskValuesAndUnnamedOptionsToBatch(string input, string sent)
        {
            NewBatchJobCommand create = input switch
            {
                "manager ID" => new NewBatchJobCommand { JobManagerTask = new PSJobManagerTask { CommandLine = "run" } },
                "manager command" => new NewBatchJobCommand { JobManagerTask = new PSJobManagerTask { Id = "manager" } },
                "preparation command" => new NewBatchJobCommand { JobPreparationTask = new PSJobPreparationTask() },
                "release command" => new NewBatchJobCommand { JobReleaseTask = new PSJobReleaseTask() },
                "on completion" => new NewBatchJobCommand { OnAllTasksComplete = (OnAllTasksComplete)99 },
                "on failure" => new NewBatchJobCommand { OnTaskFailure = (OnTaskFailure)99 },
                _ => throw new ArgumentOutOfRangeException(nameof(input)),
            };
            AssertJobStaysOnTrack1(create, sent);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("image", "'containerSettings': {}")]
        [InlineData("application", "'applicationPackageReferences': [ {} ]")]
        [InlineData("registry identity", "'containerSettings': { 'imageName': 'tools', 'registry': { 'identityReference': { 'resourceId': '' } } }")]
        [InlineData("file identity", "'resourceFiles': [ { 'httpUrl': 'https://account.example/a', 'filePath': 'a', 'identityReference': { 'resourceId': '' } } ]")]
        [InlineData("working directory", "'containerSettings': { 'imageName': 'tools', 'workingDirectory': 99 }")]
        [InlineData("scope", "'userIdentity': { 'autoUser': { 'scope': 99 } }")]
        [InlineData("elevation", "'userIdentity': { 'autoUser': { 'elevationLevel': 99 } }")]
        [InlineData("upload", "'outputFiles': [ { 'filePattern': 'a', 'destination': { 'container': { 'containerUrl': 'logs' } }, 'uploadOptions': { 'uploadCondition': 99 } } ]")]
        public void NewBatchJobKeepsUnrepresentableManagerSettingsOnTrack1(string input, string sent)
        {
            var manager = new PSJobManagerTask("manager", "run");
            switch (input)
            {
                case "image":
                    manager.ContainerSettings = new PSTaskContainerSettings(imageName: null);
                    break;
                case "application":
                    manager.ApplicationPackageReferences = new[] { new PSApplicationPackageReference() };
                    break;
                case "registry identity":
                    manager.ContainerSettings = new PSTaskContainerSettings("tools", registry: new PSContainerRegistry(
                        identityReference: new PSComputeNodeIdentityReference { ResourceId = "" }));
                    break;
                case "file identity":
                    manager.ResourceFiles = new[] { new PSResourceFile(T1.ResourceFile.FromUrl(
                        "https://account.example/a", new T1.ComputeNodeIdentityReference { ResourceId = "" }, "a")) };
                    break;
                case "working directory":
                    manager.ContainerSettings = new PSTaskContainerSettings("tools", workingDirectory: (ContainerWorkingDirectory)99);
                    break;
                case "scope":
                    manager.UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(scope: (AutoUserScope)99));
                    break;
                case "elevation":
                    manager.UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(elevationLevel: (ElevationLevel)99));
                    break;
                case "upload":
                    manager.OutputFiles = new[] { new PSOutputFile("a", new PSOutputFileDestination(
                        new PSOutputFileBlobContainerDestination("logs")), new PSOutputFileUploadOptions((OutputFileUploadCondition)99)) };
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(input));
            }
            AssertJobStaysOnTrack1(new NewBatchJobCommand { JobManagerTask = manager },
                "'jobManagerTask': { 'id': 'manager', 'commandLine': 'run', " + sent + " }");
        }

        private void AssertJobStaysOnTrack1(NewBatchJobCommand create, string sent)
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /jobs", HttpStatusCode.BadRequest, FakeBatchService.Json("{ 'code': 'InvalidPropertyValue' }"));
            create.Id = "job1";
            create.PoolInformation = new PSPoolInformation { PoolId = "pool1" };

            var error = Assert.Throws<BatchException>(() => service.Run(create));

            Assert.Equal("InvalidPropertyValue", error.RequestInformation.BatchError.Code);
            Assert.Null(CreatedClients.Track2(service.Context));
            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs", apiVersion: FakeBatchService.Track1ApiVersion,
                body: "{ 'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false, " + sent + " }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("application")]
        [InlineData("output")]
        [InlineData("resource")]
        [InlineData("mount")]
        public void NewBatchJobKeepsTheLocalTrack1ErrorForNullTaskListItems(string list)
        {
            service.Context.OnTrack2 = true;
            PSJobManagerTask manager = list switch
            {
                "application" => new PSJobManagerTask("manager", "run") { ApplicationPackageReferences = new PSApplicationPackageReference[] { null } },
                "output" => new PSJobManagerTask("manager", "run") { OutputFiles = new PSOutputFile[] { null } },
                "resource" => new PSJobManagerTask("manager", "run") { ResourceFiles = new PSResourceFile[] { null } },
                "mount" => new PSJobManagerTask("manager", "run")
                {
                    ContainerSettings = new PSTaskContainerSettings("tools") { ContainerHostBatchBindMounts = new PSContainerHostBatchBindMountEntry[] { null } },
                },
                _ => throw new ArgumentOutOfRangeException(nameof(list)),
            };

            // Track 1 fails while syncing the collection, before it can make an HTTP request.
            Assert.Throws<NullReferenceException>(() => service.Run(new NewBatchJobCommand
            {
                Id = "job1", PoolInformation = new PSPoolInformation { PoolId = "pool1" }, JobManagerTask = manager,
            }));
            Assert.NotNull(CreatedClients.Track1(service.Context));
            Assert.Null(CreatedClients.Track2(service.Context));
            Assert.Empty(service.Requests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchJobPreservesConstraintPrecisionAndEmptyCollections(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs", HttpStatusCode.Created);
            var blob = new PSOutputFileBlobContainerDestination("https://account.example/logs%2fone")
            {
                UploadHeaders = new List<PSHttpHeader> { new PSHttpHeader("x-ms-blob-content-type", "text/plain") },
            };
            Assert.Empty(service.Run(new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                Constraints = new PSJobConstraints(TimeSpan.MaxValue, -1),
                JobManagerTask = new PSJobManagerTask("manager", "run")
                {
                    Constraints = new PSTaskConstraints(TimeSpan.FromTicks(1), TimeSpan.Zero, 0),
                    EnvironmentSettings = new Hashtable(),
                    ResourceFiles = new List<PSResourceFile>(),
                    OutputFiles = new List<PSOutputFile>
                    {
                        new PSOutputFile("result", new PSOutputFileDestination(blob), new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskCompletion)),
                    },
                },
            }));

            service.AssertOnlyRequest("POST", "/jobs", body: @"{
                'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                'constraints': { 'maxWallClockTime': 'P10675199DT2H48M5.4775807S', 'maxTaskRetryCount': -1 },
                'jobManagerTask': {
                    'id': 'manager', 'commandLine': 'run', 'environmentSettings': [], 'resourceFiles': [],
                    'constraints': { 'maxWallClockTime': 'PT0.0000001S', 'retentionTime': 'PT0S', 'maxTaskRetryCount': 0 },
                    'outputFiles': [ { 'filePattern': 'result', 'uploadOptions': { 'uploadCondition': 'taskcompletion' },
                        'destination': { 'container': { 'containerUrl': 'https://account.example/logs%2fone', 'uploadHeaders': [] } } } ]
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobReportsTheConflictAfterALostResponseOnBothSdks()
        {
            FakeBatchService.AssertSameRetry(testOutput, () => new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobManagerTask = new PSJobManagerTask("manager", "run"),
            }, HttpStatusCode.Conflict, FakeBatchService.Json("{ 'code': 'JobExists', 'message': { 'lang': 'en-US', 'value': 'Already exists.' } }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchJobErrorsAreTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(testOutput, () => new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                JobManagerTask = new PSJobManagerTask("manager", "run"),
            });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, HttpStatusCode.Created)]
        [InlineData(true, HttpStatusCode.Created)]
        [InlineData(false, HttpStatusCode.Conflict)]
        [InlineData(true, HttpStatusCode.Conflict)]
        public void NewBatchJobFreezesTheAttachedSettingsEvenOnFailure(bool onTrack2, HttpStatusCode response)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs", response, FakeBatchService.Json("{ 'code': 'JobExists' }"));
            var create = new NewBatchJobCommand
            {
                Id = "job1",
                PoolInformation = new PSPoolInformation { PoolId = "pool1" },
                Constraints = new PSJobConstraints(maxTaskRetryCount: 2),
                JobPreparationTask = new PSJobPreparationTask("prepare"),
            };
            if (response == HttpStatusCode.Created)
            {
                Assert.Empty(service.Run(create));
            }
            else
            {
                Assert.Throws<BatchException>(() => service.Run(create));
            }

            Assert.Equal(onTrack2, CreatedClients.Track1(service.Context) == null);
            Assert.Throws<InvalidOperationException>(() => create.PoolInformation.PoolId = "pool2");
            Assert.Throws<InvalidOperationException>(() => create.Constraints.MaxTaskRetryCount = 3);
            Assert.Throws<InvalidOperationException>(() => service.Run(new NewBatchJobCommand
            {
                Id = "job2",
                PoolInformation = new PSPoolInformation { PoolId = "pool2" },
                JobPreparationTask = create.JobPreparationTask,
            }));
            service.AssertOnlyRequest("POST", "/jobs", body: @"{
                'id': 'job1', 'priority': 0, 'poolInfo': { 'poolId': 'pool1' }, 'usesTaskDependencies': false,
                'constraints': { 'maxTaskRetryCount': 2 }, 'jobPreparationTask': { 'commandLine': 'prepare' }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DisablingByIdUsesTheContextButSavingASelectedJobStillUsesItsOwnClient()
        {
            const string select = "id,poolInfo,priority";
            service.Context.OnTrack2 = true;
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'job1', 'poolInfo': { 'poolId': 'pool1' }, 'priority': 1 }"))
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            var job = Assert.IsType<PSCloudJob>(Assert.Single(service.Run(new GetBatchJobCommand { Id = "job1", Select = select })));

            using (var other = new FakeBatchService(testOutput, onTrack2: true))
            {
                other.Handler.On("POST /jobs/job1/disable", HttpStatusCode.Accepted);
                Assert.Empty(other.Run(new DisableBatchJobCommand { Id = job.Id, DisableJobOption = DisableJobOption.Requeue }));
                job.Priority = 200;
                job.NetworkConfiguration = new PSJobNetworkConfiguration(SubnetId);
                Assert.Empty(other.Run(new SetBatchJobCommand { Job = job }));

                other.AssertOnlyRequest("POST", "/jobs/job1/disable", body: "{ 'disableTasks': 'requeue' }");
            }

            // As today: no fetch, no unselected settings, no network edit, still a PUT.
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1", apiVersion: FakeBatchService.Track1ApiVersion,
                    query: new Dictionary<string, string> { { "$select", select } }),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1", apiVersion: FakeBatchService.Track1ApiVersion,
                    body: "{ 'priority': 200, 'poolInfo': { 'poolId': 'pool1' } }"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobSendsBackTheSettingsOfAJobReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("PUT /jobs/job1", HttpStatusCode.OK);
            PSCloudJob job = GetJob("job1");

            service.Run(new SetBatchJobCommand { Job = job });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1", body: UpdateOfTheJobFromTheService));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobSendsTheChangedPriorityConstraintsPoolAndMetadata(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobDropsAChangedNetworkConfiguration(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobLeavesOutConstraintsClearedAfterAFullRead(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void SetBatchJobAfterAPartialReadSendsTheSameWithOrWithoutAClear(bool clearConstraints, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchJobSendsBackTheAutoPoolSettingsThatPowerShellDoesNotShow(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests, service.AssertApiVersion);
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
        [InlineData(false, DisableJobOption.Requeue, "requeue")]
        [InlineData(true, DisableJobOption.Requeue, "requeue")]
        [InlineData(false, DisableJobOption.Terminate, "terminate")]
        [InlineData(true, DisableJobOption.Terminate, "terminate")]
        [InlineData(false, DisableJobOption.Wait, "wait")]
        [InlineData(true, DisableJobOption.Wait, "wait")]
        public void DisableBatchJobSendsEachOption(bool onTrack2, DisableJobOption option, string sent)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/disable", HttpStatusCode.Accepted);

            Assert.Empty(service.Run(new DisableBatchJobCommand { Id = "job1", DisableJobOption = option }));

            service.AssertOnlyRequest("POST", "/jobs/job1/disable", body: "{ 'disableTasks': '" + sent + "' }");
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
        public void DisableBatchJobKeepsAnUnnamedOptionNumericWithoutChangingTheNextRecord()
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /jobs/job1/disable", HttpStatusCode.Accepted);
            var cmdlet = new DisableBatchJobCommand { Id = "job1", DisableJobOption = (DisableJobOption)99 };

            Assert.Empty(service.Run(cmdlet));
            Assert.Null(CreatedClients.Track2(service.Context));
            cmdlet.DisableJobOption = DisableJobOption.Wait;
            Assert.Empty(service.Run(cmdlet));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/disable", body: "{ 'disableTasks': 99 }", apiVersion: FakeBatchService.Track1ApiVersion),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/disable", body: "{ 'disableTasks': 'wait' }", apiVersion: FakeBatchService.Track2ApiVersion));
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
        public void JobActionErrorsAreTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(testOutput, () => new DisableBatchJobCommand { Id = "job1", DisableJobOption = DisableJobOption.Wait });
        }

        private const string StatusPath = "/jobs/job1/jobpreparationandreleasetaskstatus";

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PreparationAndReleaseStatusGivesTheSameObjectsOnBothSdks()
        {
            string page = FakeBatchService.Json(@"{ 'value': [
                {
                    'nodeId': 'node1', 'poolId': 'pool1', 'nodeUrl': 'https://account/pools/pool1/nodes/node1',
                    'jobPreparationTaskExecutionInfo': {
                        'startTime': '2026-12-01T18:47:41.9485Z', 'endTime': '2026-12-01T18:47:42.144411Z',
                        'state': 'completed', 'exitCode': 0, 'result': 'success', 'retryCount': 2,
                        'lastRetryTime': '2026-12-01T18:47:42.0000001Z', 'taskRootDirectory': 'dir/prepare',
                        'taskRootDirectoryUrl': 'https://account/files/a%2fb',
                        'containerInfo': { 'containerId': 'c1', 'state': 'exited' }
                    },
                    'jobReleaseTaskExecutionInfo': {
                        'startTime': '2026-12-01T19:00:00Z', 'endTime': '2026-12-01T19:02:03Z',
                        'state': 'completed', 'exitCode': -1, 'result': 'failure',
                        'taskRootDirectory': 'dir/release', 'taskRootDirectoryUrl': 'https://account/files/release',
                        'containerInfo': { 'containerId': 'c2', 'state': 'exited', 'error': 'Failed' },
                        'failureInfo': { 'category': 'usererror', 'code': 'ExitCode', 'message': 'Nonzero',
                            'details': [ { 'name': 'exit', 'value': '-1' }, { 'name': 'other' } ] }
                    }
                },
                { 'nodeId': 'node2', 'jobPreparationTaskExecutionInfo': {
                    'state': 'completed', 'failureInfo': { 'category': 'servererror', 'details': [] } } },
                { 'nodeId': 'node3', 'jobReleaseTaskExecutionInfo': { 'state': 'running', 'startTime': '2026-12-01T20:00:00Z' } }
            ] }");

            using (var other = new FakeBatchService(testOutput, onTrack2: true))
            {
                service.Handler.OnPages("GET " + StatusPath, page);
                other.Handler.OnPages("GET " + StatusPath, page);
                var original = service.Run(new GetBatchJobPreparationAndReleaseTaskStatusCommand { Id = "job1" });
                var moved = other.Run(new GetBatchJobPreparationAndReleaseTaskStatusCommand { Id = "job1" });

                service.AssertOnlyRequest("GET", StatusPath);
                other.AssertOnlyRequest("GET", StatusPath);
                Assert.Empty(OutputComparer.Compare(original, moved, "status"));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false, 1)]
        [InlineData(true, 1)]
        [InlineData(false, 0)]
        [InlineData(true, 0)]
        public void StatusUsesOnlyTheJobsIdAndPagesUntilMaxCount(bool onTrack2, int maxCount)
        {
            service.Handler.On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
            PSCloudJob job = GetJob("job1");
            using (var other = new FakeBatchService(testOutput, onTrack2))
            {
                string version = onTrack2 ? FakeBatchService.Track2ApiVersion : FakeBatchService.Track1ApiVersion;
                string next = FakeBatchService.AccountUrl + StatusPath + "?api-version=" + version + "&$skiptoken=second";
                other.Handler.OnPages("GET " + StatusPath,
                    FakeBatchService.Json("{ 'value': [ { 'nodeId': 'z' } ], 'odata.nextLink': '" + next + "' }"),
                    FakeBatchService.Json("{ 'value': [ { 'nodeId': 'a' } ] }"));

                List<object> output = other.Run(new GetBatchJobPreparationAndReleaseTaskStatusCommand
                {
                    InputObject = job, MaxCount = maxCount, Filter = "poolId eq 'pool1'", Select = "nodeId,poolId",
                });

                service.AssertOnlyRequest("GET", "/jobs/job1");
                Assert.Equal(maxCount == 1 ? 1 : 2, other.Requests.Count);
                FakeBatchService.AssertSent(other.Requests[0], "GET", StatusPath, apiVersion: version,
                    query: new Dictionary<string, string> { { "$filter", "poolId eq 'pool1'" }, { "$select", "nodeId,poolId" } });
                Assert.Equal(other.Requests.Count, output.Count);
                Assert.Equal("z", Assert.IsType<PSJobPreparationAndReleaseTaskExecutionInformation>(output[0]).ComputeNodeId);
                if (maxCount == 0)
                {
                    FakeBatchService.AssertSent(other.Requests[1], "GET", StatusPath, apiVersion: version,
                        query: new Dictionary<string, string> { { "$skiptoken", "second" } });
                    Assert.Equal("a", Assert.IsType<PSJobPreparationAndReleaseTaskExecutionInformation>(output[1]).ComputeNodeId);
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListOfPreparationAndReleaseStatusStopsAfterAKeySwitch()
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, StatusPath,
                (account, maxCount) => new GetBatchJobPreparationAndReleaseTaskStatusCommand { Id = "job1", MaxCount = maxCount }, "{ 'nodeId': 'node1' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PreparationAndReleaseStatusErrorsAreTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(testOutput, () => new GetBatchJobPreparationAndReleaseTaskStatusCommand { Id = "job1" });

            using (var other = new FakeBatchService(testOutput, onTrack2: true))
            {
                Exception original = Record.Exception(() => service.Run(new GetBatchJobPreparationAndReleaseTaskStatusCommand { Id = "job1", Expand = "stats" }));
                Exception moved = Record.Exception(() => other.Run(new GetBatchJobPreparationAndReleaseTaskStatusCommand { Id = "job1", Expand = "stats" }));
                Assert.NotNull(original);
                Assert.IsType(original.GetType(), moved);
                Assert.Equal(original.Message, moved.Message);
                Assert.Empty(service.Requests);
                Assert.Empty(other.Requests);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void Track1CanAddATaskToAJobReadThroughTrack2()
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("POST /jobs/job1/tasks", HttpStatusCode.Created);
            PSCloudJob job = GetJob("job1");

            using (var other = new FakeBatchService(testOutput))
            {
                Assert.Empty(other.Run(new NewBatchTaskCommand { Job = job, Id = "task1", CommandLine = "run.sh" }));
                Assert.Empty(other.Requests);
            }

            Assert.Collection(service.Requests, service.AssertApiVersion,
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks", apiVersion: FakeBatchService.Track1ApiVersion,
                    body: "{ 'id': 'task1', 'commandLine': 'run.sh' }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchJobByIdSendsTheSelectAndExpand(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'id': 'job1', 'state': 'active',
                'stats': { 'url': 'https://account.westus.batch.azure.com/jobs/job1', 'startTime': '2026-11-30T08:00:00Z', 'lastUpdateTime': '2026-11-30T09:00:00Z',
                    'userCPUTime': 'PT10M', 'kernelCPUTime': 'PT1M', 'wallClockTime': 'PT1H', 'readIOps': 100, 'writeIOps': 50, 'readIOGiB': 0.5, 'writeIOGiB': 0.25,
                    'numSucceededTasks': 3, 'numFailedTasks': 1, 'numTaskRetries': 2, 'waitTime': 'PT5M' }
            }"));

            List<object> output = service.Run(new GetBatchJobCommand { Id = "job1", Select = "id,state,stats", Expand = "stats" });

            service.AssertOnlyRequest("GET", "/jobs/job1",
                query: new Dictionary<string, string> { { "$select", "id,state,stats" }, { "$expand", "stats" } });
            PSCloudJob job = Assert.IsType<PSCloudJob>(Assert.Single(output));
            Assert.Equal(("job1", JobState.Active, 3L, 1L), (job.Id, job.State, job.Statistics.SucceededTaskCount, job.Statistics.FailedTaskCount));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchJobSendsTheFilterSelectAndExpand(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // -MaxCount only limits what the cmdlet writes.
            service.Handler.On("GET /jobs", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'value': [ { 'id': 'job1', 'state': 'active' }, { 'id': 'job2', 'state': 'active' } ]
            }"));

            List<object> output = service.Run(new GetBatchJobCommand { Filter = "state eq 'active'", Select = "id,state", Expand = "stats", MaxCount = 1 });

            service.AssertOnlyRequest("GET", "/jobs",
                query: new Dictionary<string, string> { { "$filter", "state eq 'active'" }, { "$select", "id,state" }, { "$expand", "stats" } });
            Assert.Equal("job1", Assert.IsType<PSCloudJob>(Assert.Single(output)).Id);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchJobOfAJobScheduleSendsTheFilterAndTheJobCanBeSaved(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobschedules/schedule1/jobs", HttpStatusCode.OK, FakeBatchService.Json(@"{
                    'value': [ { 'id': 'schedule1:job-1', 'state': 'completed' } ]
                }"))
                .On("PUT /jobs/schedule1%3Ajob-1", HttpStatusCode.OK);

            List<object> output = service.Run(new GetBatchJobCommand { JobScheduleId = "schedule1", Filter = "state eq 'completed'" });

            service.AssertOnlyRequest("GET", "/jobschedules/schedule1/jobs",
                query: new Dictionary<string, string> { { "$filter", "state eq 'completed'" } });
            PSCloudJob job = Assert.IsType<PSCloudJob>(Assert.Single(output));
            Assert.Equal("schedule1:job-1", job.Id);

            // It's saved as any other job, by its own ID.
            service.Run(new SetBatchJobCommand { Job = job });

            FakeBatchService.AssertSent(service.Requests[1], "PUT", "/jobs/schedule1%3Ajob-1", body: "{}");
            service.AssertApiVersion(service.Requests[1]);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListOfTheJobsOfAJobScheduleStopsAfterAKeySwitch()
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, "/jobschedules/schedule1/jobs",
                (account, maxCount) => new GetBatchJobCommand { JobScheduleId = "schedule1", MaxCount = maxCount });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchJobOfAJobScheduleReadFromTheServiceSendsTheSelect(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobschedules/schedule1/jobs", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'schedule1:job-1' } ] }"))
                .On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json("{ 'id': 'schedule1', 'state': 'active' }"));
            PSCloudJobSchedule schedule = Assert.IsType<PSCloudJobSchedule>(Assert.Single(service.Run(new GetBatchJobScheduleCommand { Id = "schedule1" })));

            List<object> output = service.Run(new GetBatchJobCommand { JobSchedule = schedule, Select = "id" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1"),
                r => FakeBatchService.AssertSent(r, "GET", "/jobschedules/schedule1/jobs", query: new Dictionary<string, string> { { "$select", "id" } }));
            service.AssertApiVersion(service.Requests[1]);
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
