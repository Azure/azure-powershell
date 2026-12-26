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
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Management.Automation;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Tasks
{
    /// <summary>
    /// What the task cmdlets send to the Batch service.
    /// </summary>
    public class TaskRequestTests : RMTestBase, IDisposable
    {
        private const string IdentityId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity1";

        private const string Identity = "{ 'resourceId': '" + IdentityId + "' }";

        private readonly FakeBatchService service;

        public TaskRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskSendsTheTaskSettings()
        {
            // Built as a script does: resource files from New-AzBatchResourceFile, and an environment setting without a
            // value ([ordered]@{ A = '1'; B = $null }).
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task1",
                DisplayName = "Task 1",
                CommandLine = "/bin/bash -c 'run.sh'",
                ResourceFiles = new[]
                {
                    NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/run.sh", FilePath = "run.sh", FileMode = "0755" }),
                    NewResourceFile(new NewBatchResourceFileCommand { StorageContainerUrl = "https://account.blob.core.windows.net/container", FilePath = "inputs", BlobPrefix = "data/" }),
                    NewResourceFile(new NewBatchResourceFileCommand { AutoStorageContainerName = "container2" }),
                },
                EnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                AffinityInformation = new PSAffinityInformation("affinity1"),
                Constraints = new PSTaskConstraints(TimeSpan.FromHours(1), TimeSpan.FromDays(1), 2),
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Task, ElevationLevel.Admin)),
                ApplicationPackageReferences = new[] { new PSApplicationPackageReference { ApplicationId = "app1", Version = "1.0" } },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'displayName': 'Task 1', 'commandLine': '/bin/bash -c \'run.sh\'',
                'resourceFiles': [
                    { 'httpUrl': 'https://account.blob.core.windows.net/container/run.sh', 'filePath': 'run.sh', 'fileMode': '0755' },
                    { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'data/', 'filePath': 'inputs' },
                    { 'autoStorageContainerName': 'container2' }
                ],
                'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                'affinityInfo': { 'affinityId': 'affinity1' },
                'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P1D', 'maxTaskRetryCount': 2 },
                'userIdentity': { 'autoUser': { 'scope': 'task', 'elevationLevel': 'admin' } },
                'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' } ]
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskWithOnlyAnIdAndACommandLineSendsNothingElse()
        {
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand { JobId = "job1", Id = "task1", CommandLine = "cmd /c echo hello" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks",
                body: "{ 'id': 'task1', 'commandLine': 'cmd /c echo hello' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("ids", "{ 'taskIds': [ 'task1', 'task2' ], 'taskIdRanges': [] }")]
        [InlineData("range", "{ 'taskIds': [], 'taskIdRanges': [ { 'start': 1, 'end': 10 } ] }")]
        public void NewBatchTaskSendsTheTasksItDependsOn(string kind, string dependsOn)
        {
            // -DependsOn takes Microsoft.Azure.Batch.TaskDependencies, which a script makes with its OnIds and OnIdRange
            // methods. Each sends the other list empty. The service takes dependencies only in a job that uses them.
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task3",
                CommandLine = "cmd /c echo done",
                DependsOn = kind == "ids" ? TaskDependencies.OnIds("task1", "task2") : TaskDependencies.OnIdRange(1, 10),
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks",
                body: "{ 'id': 'task3', 'commandLine': 'cmd /c echo done', 'dependsOn': " + dependsOn + " }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskSendsTheExitConditions()
        {
            // The service takes a job action only in a job whose onTaskFailure is performExitOptionsJobAction.
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task1",
                CommandLine = "/bin/bash -c 'run.sh'",
                ExitConditions = new PSExitConditions
                {
                    ExitCodes = new List<PSExitCodeMapping> { new PSExitCodeMapping(1, new PSExitOptions { JobAction = JobAction.Terminate }) },
                    ExitCodeRanges = new List<PSExitCodeRangeMapping>
                    {
                        new PSExitCodeRangeMapping(2, 10, new PSExitOptions { JobAction = JobAction.Disable, DependencyAction = DependencyAction.Block }),
                    },
                    PreProcessingError = new PSExitOptions { JobAction = JobAction.Terminate },
                    FileUploadError = new PSExitOptions { DependencyAction = DependencyAction.Satisfy },
                    Default = new PSExitOptions { JobAction = JobAction.None },
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': '/bin/bash -c \'run.sh\'',
                'exitConditions': {
                    'exitCodes': [ { 'code': 1, 'exitOptions': { 'jobAction': 'terminate' } } ],
                    'exitCodeRanges': [ { 'start': 2, 'end': 10, 'exitOptions': { 'jobAction': 'disable', 'dependencyAction': 'block' } } ],
                    'preProcessingError': { 'jobAction': 'terminate' },
                    'fileUploadError': { 'dependencyAction': 'satisfy' },
                    'default': { 'jobAction': 'none' }
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskSendsTheOutputFiles()
        {
            // Leaves out the upload headers, which this path sends as an empty list.
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task1",
                CommandLine = "/bin/bash -c 'run.sh'",
                OutputFile = new[]
                {
                    new PSOutputFile("logs/*.txt",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(
                            "https://account.blob.core.windows.net/logs", new PSComputeNodeIdentityReference { ResourceId = IdentityId }, "task1/logs")),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskCompletion)),
                    new PSOutputFile("result.json",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(
                            "https://account.blob.core.windows.net/results", new PSComputeNodeIdentityReference { ResourceId = IdentityId })),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskSuccess)),
                },
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': '/bin/bash -c \'run.sh\'',
                'outputFiles': [
                    { 'filePattern': 'logs/*.txt',
                        'destination': { 'container': { 'path': 'task1/logs', 'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': " + Identity + @" } },
                        'uploadOptions': { 'uploadCondition': 'taskcompletion' } },
                    { 'filePattern': 'result.json',
                        'destination': { 'container': { 'containerUrl': 'https://account.blob.core.windows.net/results', 'identityReference': " + Identity + @" } },
                        'uploadOptions': { 'uploadCondition': 'tasksuccess' } }
                ]
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskSendsContainerSettingsWithBindMountsAddedAfterwards()
        {
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);
            PSTaskContainerSettings containerSettings = new PSTaskContainerSettings("myregistry.azurecr.io/tools", "--rm",
                new PSContainerRegistry(registryServer: "myregistry.azurecr.io", identityReference: new PSComputeNodeIdentityReference { ResourceId = IdentityId }),
                ContainerWorkingDirectory.TaskWorkingDirectory);
            containerSettings.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Shared", IsReadOnly = true });
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Task" });

            service.Run(new NewBatchTaskCommand { JobId = "job1", Id = "task1", CommandLine = "/bin/bash -c 'run.sh'", ContainerSettings = containerSettings });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': '/bin/bash -c \'run.sh\'',
                'containerSettings': {
                    'containerRunOptions': '--rm', 'imageName': 'myregistry.azurecr.io/tools',
                    'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': " + Identity + @" },
                    'workingDirectory': 'taskWorkingDirectory',
                    'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task' } ]
                }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskSendsMultiInstanceSettings()
        {
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task1",
                CommandLine = "mpirun -np 3 app",
                MultiInstanceSettings = new PSMultiInstanceSettings("/bin/bash -c 'coordinate.sh'", 3)
                {
                    CommonResourceFiles = new List<PSResourceFile>
                    {
                        NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/coordinate.sh", FilePath = "coordinate.sh" }),
                    },
                },
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Pool, ElevationLevel.Admin)),
            });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': 'mpirun -np 3 app',
                'multiInstanceSettings': {
                    'numberOfInstances': 3, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                    'commonResourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/coordinate.sh', 'filePath': 'coordinate.sh' } ]
                },
                'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } }
            }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskSendsTheIdentityOfResourceFilesReadFromTheService()
        {
            // A resource file gets an identity only from the service (New-AzBatchResourceFile has no parameter for it).
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("POST /jobs/job1/tasks", HttpStatusCode.Created);
            PSCloudTask task1 = GetTask();

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task2",
                CommandLine = "mpirun -np 2 app",
                ResourceFiles = task1.ResourceFiles.ToArray(),
                MultiInstanceSettings = new PSMultiInstanceSettings("/bin/bash -c 'coordinate.sh'", 2) { CommonResourceFiles = task1.MultiInstanceSettings.CommonResourceFiles },
            });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks", body: @"{
                    'id': 'task2', 'commandLine': 'mpirun -np 2 app',
                    'resourceFiles': " + ResourceFilesFromTheService + @",
                    'multiInstanceSettings': {
                        'numberOfInstances': 2, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                        'commonResourceFiles': " + ResourceFilesFromTheService + @"
                    }
                }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskOnAJobReadFromTheServiceSendsTheTaskToThatJob()
        {
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("POST /jobs/job1/tasks", HttpStatusCode.Created);
            PSCloudJob job = GetJob();

            service.Run(new NewBatchTaskCommand { Job = job, Id = "task1", DisplayName = "Task 1", CommandLine = "cmd /c echo hello" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks",
                    body: "{ 'id': 'task1', 'displayName': 'Task 1', 'commandLine': 'cmd /c echo hello' }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void JobObjectAndMixedDependenciesReachTheSameSingleTaskRequest()
        {
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                Job = GetJob(),
                Id = "4",
                CommandLine = "echo done",
                DependsOn = new TaskDependencies(new[] { "1" }, new[] { new TaskIdRange(2, 3) })
            });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks",
                    body: @"{ 'id': '4', 'commandLine': 'echo done', 'dependsOn': {
                        'taskIds': [ '1' ], 'taskIdRanges': [ { 'start': 2, 'end': 3 } ] } }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionSendsEachTaskBuiltInPowerShell()
        {
            // The same settings as above, set on PSCloudTask objects as a script does. Container settings are in the next
            // test: the service takes them only in a pool with containers, and there every task needs them.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1", "task2", "task3"));
            PSCloudTask task1 = new PSCloudTask("task1", "/bin/bash -c 'run.sh'")
            {
                DisplayName = "Task 1",
                ResourceFiles = new List<PSResourceFile>
                {
                    NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/run.sh", FilePath = "run.sh", FileMode = "0755" }),
                    NewResourceFile(new NewBatchResourceFileCommand { StorageContainerUrl = "https://account.blob.core.windows.net/container", FilePath = "inputs", BlobPrefix = "data/" }),
                    NewResourceFile(new NewBatchResourceFileCommand { AutoStorageContainerName = "container2" }),
                },
                EnvironmentSettings = new OrderedDictionary { { "A", "1" }, { "B", null } },
                OutputFiles = new List<PSOutputFile>
                {
                    new PSOutputFile("logs/*.txt",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(
                            "https://account.blob.core.windows.net/logs", new PSComputeNodeIdentityReference { ResourceId = IdentityId }, "task1/logs")),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskFailure)),
                },
                ApplicationPackageReferences = new List<PSApplicationPackageReference> { new PSApplicationPackageReference { ApplicationId = "app1", Version = "1.0" } },
                ExitConditions = new PSExitConditions
                {
                    ExitCodes = new List<PSExitCodeMapping> { new PSExitCodeMapping(3, new PSExitOptions { DependencyAction = DependencyAction.Satisfy }) },
                    Default = new PSExitOptions { JobAction = JobAction.Terminate },
                },
                Constraints = new PSTaskConstraints(TimeSpan.FromMinutes(30), TimeSpan.FromDays(2), 1),
                UserIdentity = new PSUserIdentity("taskuser"),
                AffinityInformation = new PSAffinityInformation("affinity1"),
                DependsOn = new PSTaskDependencies(new[] { "task0" }, new[] { new TaskIdRange(1, 10) }),
            };
            PSCloudTask task2 = new PSCloudTask("task2", "mpirun -np 3 app")
            {
                MultiInstanceSettings = new PSMultiInstanceSettings("/bin/bash -c 'coordinate.sh'", 3)
                {
                    CommonResourceFiles = new List<PSResourceFile>
                    {
                        NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = "https://account.blob.core.windows.net/container/coordinate.sh", FilePath = "coordinate.sh" }),
                    },
                },
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Pool, ElevationLevel.Admin)),
            };
            PSCloudTask task3 = new PSCloudTask("task3", "cmd /c echo hello");

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = new[] { task1, task2, task3 } });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/addtaskcollection", body: @"{ 'value': [
                {
                    'id': 'task1', 'displayName': 'Task 1', 'commandLine': '/bin/bash -c \'run.sh\'',
                    'exitConditions': {
                        'exitCodes': [ { 'code': 3, 'exitOptions': { 'dependencyAction': 'satisfy' } } ],
                        'default': { 'jobAction': 'terminate' }
                    },
                    'resourceFiles': [
                        { 'httpUrl': 'https://account.blob.core.windows.net/container/run.sh', 'filePath': 'run.sh', 'fileMode': '0755' },
                        { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'data/', 'filePath': 'inputs' },
                        { 'autoStorageContainerName': 'container2' }
                    ],
                    'outputFiles': [
                        { 'filePattern': 'logs/*.txt',
                            'destination': { 'container': { 'path': 'task1/logs', 'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': " + Identity + @" } },
                            'uploadOptions': { 'uploadCondition': 'taskfailure' } }
                    ],
                    'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                    'affinityInfo': { 'affinityId': 'affinity1' },
                    'constraints': { 'maxWallClockTime': 'PT30M', 'retentionTime': 'P2D', 'maxTaskRetryCount': 1 },
                    'userIdentity': { 'username': 'taskuser' },
                    'dependsOn': { 'taskIds': [ 'task0' ], 'taskIdRanges': [ { 'start': 1, 'end': 10 } ] },
                    'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' } ]
                },
                {
                    'id': 'task2', 'commandLine': 'mpirun -np 3 app',
                    'multiInstanceSettings': {
                        'numberOfInstances': 3, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                        'commonResourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/coordinate.sh', 'filePath': 'coordinate.sh' } ]
                    },
                    'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } }
                },
                { 'id': 'task3', 'commandLine': 'cmd /c echo hello' }
            ] }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionSendsContainerSettingsWithBindMountsAddedAfterwards()
        {
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1", "task2"));
            PSTaskContainerSettings withBindMounts = new PSTaskContainerSettings("ubuntu");
            withBindMounts.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            withBindMounts.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Task", IsReadOnly = true });
            PSCloudTask task1 = new PSCloudTask("task1", "/bin/bash -c 'run.sh'") { ContainerSettings = withBindMounts };
            PSCloudTask task2 = new PSCloudTask("task2", "/bin/bash -c 'run.sh'")
            {
                ContainerSettings = new PSTaskContainerSettings("ubuntu", "--rm", workingDirectory: ContainerWorkingDirectory.ContainerImageDefault),
            };

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = new[] { task1, task2 } });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/addtaskcollection", body: @"{ 'value': [
                { 'id': 'task1', 'commandLine': '/bin/bash -c \'run.sh\'',
                    'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'Task', 'isReadOnly': true } ] } },
                { 'id': 'task2', 'commandLine': '/bin/bash -c \'run.sh\'',
                    'containerSettings': { 'imageName': 'ubuntu', 'containerRunOptions': '--rm', 'workingDirectory': 'containerImageDefault' } }
            ] }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionSendsTheIdentityOfResourceFilesReadFromTheService()
        {
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task2"));
            PSCloudTask task1 = GetTask();
            PSCloudTask task2 = new PSCloudTask("task2", "mpirun -np 2 app")
            {
                ResourceFiles = task1.ResourceFiles,
                MultiInstanceSettings = new PSMultiInstanceSettings("/bin/bash -c 'coordinate.sh'", 2) { CommonResourceFiles = task1.MultiInstanceSettings.CommonResourceFiles },
            };

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = new[] { task2 } });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/addtaskcollection", body: @"{ 'value': [ {
                    'id': 'task2', 'commandLine': 'mpirun -np 2 app',
                    'resourceFiles': " + ResourceFilesFromTheService + @",
                    'multiInstanceSettings': {
                        'numberOfInstances': 2, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                        'commonResourceFiles': " + ResourceFilesFromTheService + @"
                    }
                } ] }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionOnAJobReadFromTheServiceSendsTheTasksToThatJob()
        {
            service.Handler
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                .On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1", "task2"));
            PSCloudJob job = GetJob();

            service.Run(new NewBatchTaskCommand { Job = job, Tasks = TwoTasks() });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionFailsWhenTheServiceRefusesATask()
        {
            // The service answers for each task. A task it refuses with a client error isn't sent again, and the cmdlet
            // fails with an error that names the task and the error code.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, FakeBatchService.Json(@"{ 'value': [
                { 'status': 'success', 'taskId': 'task1' },
                { 'status': 'clienterror', 'taskId': 'task2',
                    'error': { 'code': 'InvalidPropertyValue', 'message': { 'lang': 'en-US', 'value': 'The value provided for one of the properties in the request body is invalid.' } } }
            ] }"));

            Exception error = Assert.ThrowsAny<Exception>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() }));

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
            Assert.Contains("task2", error.Message);
            Assert.Contains("InvalidPropertyValue", error.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionFailsWhenTheServiceRefusesTheRequest()
        {
            // The whole request fails (here the job doesn't exist), so no task is added, and the cmdlet fails with an error
            // that carries the service's error code.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.NotFound, FakeBatchService.Json(@"{
                'code': 'JobNotFound', 'message': { 'lang': 'en-US', 'value': 'The specified job does not exist.' }
            }"));

            Exception error = Assert.ThrowsAny<Exception>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() }));

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
            Assert.Contains("JobNotFound", error.ToString());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionWritesNoErrorForATaskThatAlreadyExists()
        {
            // Microsoft.Azure.Batch counts a task the service says already exists as added.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, FakeBatchService.Json(@"{ 'value': [
                { 'status': 'success', 'taskId': 'task1' },
                { 'status': 'clienterror', 'taskId': 'task2', 'error': { 'code': 'TaskExists', 'message': { 'lang': 'en-US', 'value': 'The specified task already exists.' } } }
            ] }"));
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() };

            service.Run(cmdlet);

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
            Mock<ICommandRuntime> commandRuntime = Mock.Get(cmdlet.CommandRuntime);
            commandRuntime.Verify(r => r.WriteError(It.IsAny<ErrorRecord>()), Times.Never());
            commandRuntime.Verify(r => r.ThrowTerminatingError(It.IsAny<ErrorRecord>()), Times.Never());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchTaskSendsTheChangedConstraints()
        {
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("PUT /jobs/job1/tasks/task1", HttpStatusCode.OK);
            PSCloudTask task = GetTask();
            task.Constraints = new PSTaskConstraints(TimeSpan.FromHours(2), TimeSpan.FromDays(1), 5);

            service.Run(new SetBatchTaskCommand { Task = task });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1/tasks/task1",
                    body: "{ 'constraints': { 'maxWallClockTime': 'PT2H', 'retentionTime': 'P1D', 'maxTaskRetryCount': 5 } }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetBatchTaskSendsTheConstraintsOfAnUnchangedTask()
        {
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("PUT /jobs/job1/tasks/task1", HttpStatusCode.OK);
            PSCloudTask task = GetTask();

            service.Run(new SetBatchTaskCommand { Task = task });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1/tasks/task1",
                    body: "{ 'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P7D', 'maxTaskRetryCount': 3 } }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void StopBatchTaskSendsTheTerminate(bool readFromTheService)
        {
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("POST /jobs/job1/tasks/task1/terminate", HttpStatusCode.NoContent);

            service.Run(readFromTheService ? new StopBatchTaskCommand { Task = GetTask() } : new StopBatchTaskCommand { JobId = "job1", Id = "task1" });

            AssertSentAfterReading(readFromTheService, "POST", "/jobs/job1/tasks/task1/terminate");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void EnableBatchTaskSendsTheReactivate(bool readFromTheService)
        {
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("POST /jobs/job1/tasks/task1/reactivate", HttpStatusCode.NoContent);

            service.Run(readFromTheService ? new EnableBatchTaskCommand { Task = GetTask() } : new EnableBatchTaskCommand { JobId = "job1", Id = "task1" });

            AssertSentAfterReading(readFromTheService, "POST", "/jobs/job1/tasks/task1/reactivate");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void RemoveBatchTaskSendsTheDelete(bool readFromTheService)
        {
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("DELETE /jobs/job1/tasks/task1", HttpStatusCode.OK);

            service.Run(readFromTheService
                ? new RemoveBatchTaskCommand { InputObject = GetTask(), Force = true }
                : new RemoveBatchTaskCommand { JobId = "job1", Id = "task1", Force = true });

            AssertSentAfterReading(readFromTheService, "DELETE", "/jobs/job1/tasks/task1");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchTaskByIdSendsTheSelectAndExpand()
        {
            service.Handler.On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'id': 'task1', 'state': 'completed',
                'executionInfo': { 'startTime': '2026-11-30T08:00:00Z', 'endTime': '2026-11-30T08:10:00Z', 'exitCode': 0, 'retryCount': 0, 'requeueCount': 0, 'result': 'success' }
            }"));

            List<object> output = service.Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1", Select = "id,state,executionInfo", Expand = "stats" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobs/job1/tasks/task1",
                query: new Dictionary<string, string> { { "$select", "id,state,executionInfo" }, { "$expand", "stats" } });
            PSCloudTask task = Assert.IsType<PSCloudTask>(Assert.Single(output));
            Assert.Equal(("task1", TaskState.Completed, 0), (task.Id, task.State, task.ExecutionInformation.ExitCode));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1, 1, new[] { "task1" })]
        [InlineData(0, 2, new[] { "task1", "task2", "task3" })]
        public void GetBatchTaskSendsTheFilterSelectAndExpand(int maxCount, int pagesRead, string[] tasksWritten)
        {
            // -MaxCount isn't sent. The cmdlet stops reading pages once it has written -MaxCount tasks: -MaxCount 1 writes
            // one of the two tasks on the first page and doesn't read the second; 0 or less reads every page.
            const string NextLink = FakeBatchService.AccountUrl + "/jobs/job1/tasks?api-version=2024-07-01.20.0&$skiptoken=page2";
            service.Handler.OnPages("GET /jobs/job1/tasks",
                FakeBatchService.Json(@"{
                    'value': [ { 'id': 'task1', 'state': 'active' }, { 'id': 'task2', 'state': 'active' } ],
                    'odata.nextLink': '" + NextLink + @"'
                }"),
                FakeBatchService.Json("{ 'value': [ { 'id': 'task3', 'state': 'active' } ] }"));

            List<object> output = service.Run(new GetBatchTaskCommand { JobId = "job1", Filter = "state eq 'active'", Select = "id,state", Expand = "stats", MaxCount = maxCount });

            Assert.Equal(pagesRead, service.Requests.Count);
            FakeBatchService.AssertSent(service.Requests[0], "GET", "/jobs/job1/tasks",
                query: new Dictionary<string, string> { { "$filter", "state eq 'active'" }, { "$select", "id,state" }, { "$expand", "stats" } });
            if (pagesRead > 1)
            {
                // The second page is read from the service's link, exactly, with no body.
                RecordedRequest next = service.Requests[1];
                Assert.Equal("GET " + NextLink, next.Method + " " + next.Uri.AbsoluteUri);
                Assert.True(string.IsNullOrEmpty(next.Body), "Expected no body, sent " + next.Body);
            }

            Assert.Equal(tasksWritten, output.Select(o => Assert.IsType<PSCloudTask>(o).Id).ToArray());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchTaskOfAJobReadFromTheServiceSendsTheSelect()
        {
            service.Handler
                .On("GET /jobs/job1/tasks", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'task1', 'state': 'running' } ] }"))
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
            PSCloudJob job = GetJob();

            List<object> output = service.Run(new GetBatchTaskCommand { Job = job, Select = "id,state" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks", query: new Dictionary<string, string> { { "$select", "id,state" } }));
            Assert.Equal("task1", Assert.IsType<PSCloudTask>(Assert.Single(output)).Id);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchTaskCountSendsTheTaskCountsRequest()
        {
            service.Handler.On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, TaskCountsJson);

            List<object> output = service.Run(new GetBatchTaskCountCommand { JobId = "job1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobs/job1/taskcounts");
            PSTaskCounts counts = Assert.IsType<PSTaskCounts>(Assert.Single(output));
            Assert.Equal((1, 2, 7, 4, 3), (counts.Active, counts.Running, counts.Completed, counts.Succeeded, counts.Failed));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchTaskSlotCountSendsTheTaskCountsRequest()
        {
            service.Handler.On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, TaskCountsJson);

            List<object> output = service.Run(new GetBatchTaskSlotCountCommand { JobId = "job1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobs/job1/taskcounts");
            PSTaskSlotCounts counts = Assert.IsType<PSTaskSlotCounts>(Assert.Single(output));
            Assert.Equal((10, 20, 70, 40, 30), (counts.Active, counts.Running, counts.Completed, counts.Succeeded, counts.Failed));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void JobObjectKeepsTaskCountsDistinctFromSlotsInEveryState()
        {
            service.Handler
                .On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, TaskCountsJson)
                .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
            PSCloudJob job = GetJob();

            var counts = Assert.IsType<PSTaskCounts>(Assert.Single(service.Run(new GetBatchTaskCountCommand { Job = job })));
            var slots = Assert.IsType<PSTaskSlotCounts>(Assert.Single(service.Run(new GetBatchTaskSlotCountCommand { Job = job })));

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/taskcounts"),
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/taskcounts"));
            Assert.Equal((1, 2, 7, 4, 3), (counts.Active, counts.Running, counts.Completed, counts.Succeeded, counts.Failed));
            Assert.Equal((10, 20, 70, 40, 30), (slots.Active, slots.Running, slots.Completed, slots.Succeeded, slots.Failed));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchSubtaskSendsTheListSubtasks()
        {
            service.Handler.On("GET /jobs/job1/tasks/task1/subtasksinfo", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'value': [ { 'id': 1, 'state': 'completed', 'exitCode': 0, 'result': 'success' }, { 'id': 2, 'state': 'running' } ]
            }"));

            List<object> output = service.Run(new GetBatchSubtaskCommand { JobId = "job1", TaskId = "task1" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/jobs/job1/tasks/task1/subtasksinfo");
            Assert.Collection(output,
                o => Assert.Equal((1, SubtaskState.Completed), (Assert.IsType<PSSubtaskInformation>(o).Id, ((PSSubtaskInformation)o).State)),
                o => Assert.Equal((2, SubtaskState.Running), (Assert.IsType<PSSubtaskInformation>(o).Id, ((PSSubtaskInformation)o).State)));
        }

        private const string ResourceFilesFromTheService = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/container/file.txt', 'filePath': 'file.txt', 'identityReference': " + Identity + @" },
            { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'inputs/', 'identityReference': " + Identity + @" }
        ]";

        private const string TwoTasksJson = "{ 'value': [ { 'id': 'task1', 'commandLine': 'cmd /c echo 1' }, { 'id': 'task2', 'commandLine': 'cmd /c echo 2' } ] }";

        private static readonly string TaskCountsJson = FakeBatchService.Json(@"{
            'taskCounts': { 'active': 1, 'running': 2, 'completed': 7, 'succeeded': 4, 'failed': 3 },
            'taskSlotCounts': { 'active': 10, 'running': 20, 'completed': 70, 'succeeded': 40, 'failed': 30 }
        }");

        /// <summary>
        /// A task as the service returns it: a multi-instance task whose resource files have an identity.
        /// </summary>
        private static string TaskFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'task1',
                'url': 'https://account.westus.batch.azure.com/jobs/job1/tasks/task1',
                'eTag': '0x8DD12345678ABCD',
                'lastModified': '2026-11-30T08:00:00Z',
                'creationTime': '2026-11-30T08:00:00Z',
                'state': 'completed',
                'stateTransitionTime': '2026-11-30T08:10:00Z',
                'previousState': 'running',
                'previousStateTransitionTime': '2026-11-30T08:01:00Z',
                'displayName': 'Task 1',
                'commandLine': 'mpirun -np 2 app',
                'resourceFiles': " + ResourceFilesFromTheService + @",
                'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
                'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P7D', 'maxTaskRetryCount': 3 },
                'requiredSlots': 1,
                'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
                'multiInstanceSettings': { 'numberOfInstances': 2, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'', 'commonResourceFiles': " + ResourceFilesFromTheService + @" },
                'executionInfo': { 'startTime': '2026-11-30T08:01:00Z', 'endTime': '2026-11-30T08:10:00Z', 'exitCode': 1, 'retryCount': 3, 'requeueCount': 0, 'result': 'failure',
                    'failureInfo': { 'category': 'usererror', 'code': 'FailureExitCode', 'message': 'The task exited with an exit code representing a failure' } }
            }");
        }

        /// <summary>
        /// A job as the service returns it.
        /// </summary>
        private static string JobFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'job1',
                'url': 'https://account.westus.batch.azure.com/jobs/job1',
                'eTag': '0x8DD12345678ABCD',
                'lastModified': '2026-11-30T08:00:00Z',
                'creationTime': '2026-11-30T08:00:00Z',
                'state': 'active',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'priority': 0,
                'usesTaskDependencies': true,
                'poolInfo': { 'poolId': 'pool1' },
                'onAllTasksComplete': 'noaction',
                'onTaskFailure': 'noaction',
                'executionInfo': { 'startTime': '2026-11-30T08:00:00Z', 'poolId': 'pool1' }
            }");
        }

        /// <summary>
        /// The answer to adding a collection of tasks when the service adds each of them.
        /// </summary>
        private static string Added(params string[] taskIds)
        {
            return FakeBatchService.Json("{ 'value': [ " + string.Join(", ", taskIds.Select(id => "{ 'status': 'success', 'taskId': '" + id + "' }")) + " ] }");
        }

        private static PSCloudTask[] TwoTasks()
        {
            return new[] { new PSCloudTask("task1", "cmd /c echo 1"), new PSCloudTask("task2", "cmd /c echo 2") };
        }

        private PSCloudTask GetTask()
        {
            return Assert.IsType<PSCloudTask>(Assert.Single(service.Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1" })));
        }

        private PSCloudJob GetJob()
        {
            return Assert.IsType<PSCloudJob>(Assert.Single(service.Run(new GetBatchJobCommand { Id = "job1" })));
        }

        /// <summary>
        /// Checks that the cmdlet sent one request with no body, after the GET that read the task when it was given one.
        /// </summary>
        private void AssertSentAfterReading(bool readTheTask, string method, string path)
        {
            if (readTheTask)
            {
                Assert.Collection(service.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                    r => FakeBatchService.AssertSent(r, method, path));
            }
            else
            {
                FakeBatchService.AssertSent(Assert.Single(service.Requests), method, path);
            }
        }

        private static PSResourceFile NewResourceFile(NewBatchResourceFileCommand cmdlet)
        {
            return Assert.IsType<PSResourceFile>(Assert.Single(FakeBatchService.RunWithoutRequests(cmdlet)));
        }
    }
}
