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
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Management.Automation;
using System.Net;
using System.Net.Http;
using System.Text;
using Xunit;
using Xunit.Abstractions;
using RequestFailedException = Azure.RequestFailedException;

namespace Microsoft.Azure.Commands.Batch.Test.Tasks
{
    /// <summary>
    /// What the task cmdlets send to the Batch service.
    /// </summary>
    public class TaskRequestTests : RMTestBase, IDisposable
    {
        private const string IdentityId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity1";

        private const string Identity = "{ 'resourceId': '" + IdentityId + "' }";

        private const string RegistryPassword = "not-a-real-password";

        private readonly ITestOutputHelper testOutput;

        private readonly FakeBatchService service;

        public TaskRequestTests(ITestOutputHelper testOutput)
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
        public void NewBatchTaskSendsTheTaskSettings(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: @"{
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskWithOnlyAnIdAndACommandLineSendsNothingElse(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand { JobId = "job1", Id = "task1", CommandLine = "cmd /c echo hello" });

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks",
                body: "{ 'id': 'task1', 'commandLine': 'cmd /c echo hello' }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("ids", "{ 'taskIds': [ 'task1', 'task2' ], 'taskIdRanges': [] }", false)]
        [InlineData("ids", "{ 'taskIds': [ 'task1', 'task2' ], 'taskIdRanges': [] }", true)]
        [InlineData("range", "{ 'taskIds': [], 'taskIdRanges': [ { 'start': 1, 'end': 10 } ] }", false)]
        [InlineData("range", "{ 'taskIds': [], 'taskIdRanges': [ { 'start': 1, 'end': 10 } ] }", true)]
        public void NewBatchTaskSendsTheTasksItDependsOn(string kind, string dependsOn, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks",
                body: "{ 'id': 'task3', 'commandLine': 'cmd /c echo done', 'dependsOn': " + dependsOn + " }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskSendsTheExitConditions(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: @"{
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskSendsTheOutputFiles(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: @"{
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskSendsContainerSettingsWithBindMountsAddedAfterwards(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);
            PSTaskContainerSettings containerSettings = new PSTaskContainerSettings("myregistry.azurecr.io/tools", "--rm",
                new PSContainerRegistry(registryServer: "myregistry.azurecr.io", identityReference: new PSComputeNodeIdentityReference { ResourceId = IdentityId }),
                ContainerWorkingDirectory.TaskWorkingDirectory);
            containerSettings.ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>();
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Shared", IsReadOnly = true });
            containerSettings.ContainerHostBatchBindMounts.Add(new PSContainerHostBatchBindMountEntry { Source = "Task" });

            service.Run(new NewBatchTaskCommand { JobId = "job1", Id = "task1", CommandLine = "/bin/bash -c 'run.sh'", ContainerSettings = containerSettings });

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': '/bin/bash -c \'run.sh\'',
                'containerSettings': {
                    'containerRunOptions': '--rm', 'imageName': 'myregistry.azurecr.io/tools',
                    'registry': { 'registryServer': 'myregistry.azurecr.io', 'identityReference': " + Identity + @" },
                    'workingDirectory': 'taskWorkingDirectory',
                    'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task' } ]
                }
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskSendsMultiInstanceSettings(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': 'mpirun -np 3 app',
                'multiInstanceSettings': {
                    'numberOfInstances': 3, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                    'commonResourceFiles': [ { 'httpUrl': 'https://account.blob.core.windows.net/container/coordinate.sh', 'filePath': 'coordinate.sh' } ]
                },
                'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } }
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskSendsTheIdentityOfResourceFilesReadFromTheService(bool onTrack2)
        {
            // A resource file gets an identity only from the service (New-AzBatchResourceFile has no parameter for it).
            service.Context.OnTrack2 = onTrack2;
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
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks", apiVersion: ApiVersion(onTrack2), body: @"{
                    'id': 'task2', 'commandLine': 'mpirun -np 2 app',
                    'resourceFiles': " + ResourceFilesFromTheService + @",
                    'multiInstanceSettings': {
                        'numberOfInstances': 2, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                        'commonResourceFiles': " + ResourceFilesFromTheService + @"
                    }
                }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskSendsLinksExactlyAsTyped(bool onTrack2)
        {
            // .NET's Uri would change each of these, and a changed signature no longer works.
            const string Signed = "HTTPS://Account.blob.core.windows.net:443/container/a b%2fc/\u00fc.txt?sv=2024-11-04&sig=a%2Bb%2fc%3d&x=[1]";
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = "task1",
                CommandLine = "run.sh",
                ResourceFiles = new[]
                {
                    NewResourceFile(new NewBatchResourceFileCommand { HttpUrl = Signed, FilePath = "a.txt" }),
                    NewResourceFile(new NewBatchResourceFileCommand { StorageContainerUrl = Signed }),
                },
                OutputFile = new[]
                {
                    new PSOutputFile("*.txt", new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(Signed)),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskCompletion)),
                },
                ContainerSettings = new PSTaskContainerSettings("tools", registry: new PSContainerRegistry("user1", RegistryPassword, "MyRegistry.azurecr.io")),
            });

            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: @"{
                'id': 'task1', 'commandLine': 'run.sh',
                'resourceFiles': [ { 'httpUrl': '" + Signed + @"', 'filePath': 'a.txt' }, { 'storageContainerUrl': '" + Signed + @"' } ],
                'outputFiles': [
                    { 'filePattern': '*.txt', 'destination': { 'container': { 'containerUrl': '" + Signed + @"' } }, 'uploadOptions': { 'uploadCondition': 'taskcompletion' } }
                ],
                'containerSettings': { 'imageName': 'tools', 'registry': { 'username': 'user1', 'password': '" + RegistryPassword + @"', 'registryServer': 'MyRegistry.azurecr.io' } }
            }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("tokens", "'commandLine': 'run.sh', 'authenticationTokenSettings': { 'access': [ 'job' ] }")]
        [InlineData("no command line", null)]
        [InlineData("no affinity ID", "'commandLine': 'run.sh', 'affinityInfo': {}")]
        [InlineData("no application ID", "'commandLine': 'run.sh', 'applicationPackageReferences': [ { 'version': '1.0' } ]")]
        [InlineData("no image", "'commandLine': 'run.sh', 'containerSettings': { 'containerRunOptions': '--rm' }")]
        [InlineData("no coordination command line", "'commandLine': 'run.sh', 'multiInstanceSettings': { 'numberOfInstances': 2 }")]
        [InlineData("empty identity", "'commandLine': 'run.sh', 'containerSettings': { 'imageName': 'tools', 'registry': { 'identityReference': { 'resourceId': '' } } }")]
        [InlineData("option without a name", "'commandLine': 'run.sh', 'exitConditions': { 'default': { 'jobAction': 99 } }")]
        public void NewBatchTaskStaysOnTrack1WithWhatTrack2CannotSend(string what, string settings)
        {
            // Nothing is left out in silence: the service gets today's request, and its error says what's wrong.
            service.Context.OnTrack2 = true;
            service.Handler
                .On("POST /jobs/job1/tasks", HttpStatusCode.Created)
                .On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task2", "task1"));
            PSCloudTask task = TaskWithWhatTrack2CannotSend(what);

            service.Run(new NewBatchTaskCommand
            {
                JobId = "job1",
                Id = task.Id,
                CommandLine = task.CommandLine,
                AuthenticationTokenSettings = task.AuthenticationTokenSettings,
                AffinityInformation = task.AffinityInformation,
                ApplicationPackageReferences = task.ApplicationPackageReferences?.ToArray(),
                ContainerSettings = task.ContainerSettings,
                ExitConditions = task.ExitConditions,
                MultiInstanceSettings = task.MultiInstanceSettings,
                OutputFile = task.OutputFiles?.ToArray(),
                ResourceFiles = task.ResourceFiles?.ToArray(),
            });

            // One such task keeps all of them on Track 1.
            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = new[] { new PSCloudTask("task2", "run.sh"), TaskWithWhatTrack2CannotSend(what) } });

            string taskJson = "{ 'id': 'task1'" + (settings == null ? string.Empty : ", " + settings) + " }";
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks", apiVersion: FakeBatchService.Track1ApiVersion, body: taskJson),
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/addtaskcollection", apiVersion: FakeBatchService.Track1ApiVersion,
                    body: "{ 'value': [ { 'id': 'task2', 'commandLine': 'run.sh' }, " + taskJson + " ] }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SettingsOfASentTaskAreReadOnlyEvenIfTheServiceRefusedIt(bool onTrack2)
        {
            // Microsoft.Azure.Batch does that before it sends them.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Conflict, FakeBatchService.Json("{ 'code': 'TaskExists' }"));
            PSTaskConstraints constraints = new PSTaskConstraints(maxTaskRetryCount: 1);
            Assert.Throws<BatchException>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Id = "task1", CommandLine = "run.sh", Constraints = constraints }));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => constraints.MaxTaskRetryCount = 2);

            Assert.Equal("This object is in an invalid state.  Write access is not allowed.", error.Message);
            service.AssertOnlyRequest("POST", "/jobs/job1/tasks", body: "{ 'id': 'task1', 'commandLine': 'run.sh', 'constraints': { 'maxTaskRetryCount': 1 } }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskReportsTaskExistsAfterALostAnswer()
        {
            FakeBatchService.AssertSameRetry(testOutput, () => NewCmdlet("New-AzBatchTask"), HttpStatusCode.Conflict,
                FakeBatchService.Json("{ 'code': 'TaskExists', 'message': { 'lang': 'en-US', 'value': 'The specified task already exists.' } }"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskOnAJobReadThroughTrack1StaysOnTrack1AndInItsAccount()
        {
            using (FakeBatchService other = new FakeBatchService(testOutput))
            {
                other.Handler
                    .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService())
                    .On("POST /jobs/job1/tasks", HttpStatusCode.Created);
                PSCloudJob job = GetJob(other);
                service.Context.OnTrack2 = true;

                service.Run(new NewBatchTaskCommand { Job = job, Id = "task1", CommandLine = "run.sh" });

                Assert.Empty(service.Requests);
                Assert.Collection(other.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                    r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks", apiVersion: FakeBatchService.Track1ApiVersion,
                        body: "{ 'id': 'task1', 'commandLine': 'run.sh' }"));
            }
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void JobObjectAndMixedDependenciesReachTheSameSingleTaskRequest(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests.Skip(1), service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionSendsEachTaskBuiltInPowerShell(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: @"{ 'value': [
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionSendsContainerSettingsWithBindMountsAddedAfterwards(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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

            service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: @"{ 'value': [
                { 'id': 'task1', 'commandLine': '/bin/bash -c \'run.sh\'',
                    'containerSettings': { 'imageName': 'ubuntu', 'containerHostBatchBindMounts': [ { 'source': 'Task', 'isReadOnly': true } ] } },
                { 'id': 'task2', 'commandLine': '/bin/bash -c \'run.sh\'',
                    'containerSettings': { 'imageName': 'ubuntu', 'containerRunOptions': '--rm', 'workingDirectory': 'containerImageDefault' } }
            ] }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionSendsTheIdentityOfResourceFilesReadFromTheService(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
                r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/addtaskcollection", apiVersion: ApiVersion(onTrack2), body: @"{ 'value': [ {
                    'id': 'task2', 'commandLine': 'mpirun -np 2 app',
                    'resourceFiles': " + ResourceFilesFromTheService + @",
                    'multiInstanceSettings': {
                        'numberOfInstances': 2, 'coordinationCommandLine': '/bin/bash -c \'coordinate.sh\'',
                        'commonResourceFiles': " + ResourceFilesFromTheService + @"
                    }
                } ] }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionOnAJobFromAnotherAccountSendsTheTasksToTheAccountOfTheContext(bool onTrack2)
        {
            // Unlike with one task, only the job's ID is used here.
            using (FakeBatchService other = new FakeBatchService(testOutput))
            {
                other.Handler.On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
                PSCloudJob job = GetJob(other);
                service.Context.OnTrack2 = onTrack2;
                service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1", "task2"));

                service.Run(new NewBatchTaskCommand { Job = job, Tasks = TwoTasks() });

                service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
                Assert.Single(other.Requests);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionSendsEmptyLists(bool onTrack2)
        {
            // The upload headers aren't empty here, but both SDKs send an empty list.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1"));
            PSCloudTask task = new PSCloudTask("task1", "run.sh")
            {
                RequiredSlots = 2,
                ResourceFiles = new List<PSResourceFile>(),
                EnvironmentSettings = new OrderedDictionary(),
                ApplicationPackageReferences = new List<PSApplicationPackageReference>(),
                OutputFiles = new List<PSOutputFile>
                {
                    new PSOutputFile("*.txt",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination("https://account.blob.core.windows.net/logs")
                        {
                            UploadHeaders = new List<PSHttpHeader> { new PSHttpHeader("x-ms-blob-content-type", "text/plain") },
                        }),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskCompletion)),
                },
                ExitConditions = new PSExitConditions { ExitCodes = new List<PSExitCodeMapping>(), ExitCodeRanges = new List<PSExitCodeRangeMapping>() },
                MultiInstanceSettings = new PSMultiInstanceSettings("coordinate.sh") { CommonResourceFiles = new List<PSResourceFile>() },
                ContainerSettings = new PSTaskContainerSettings("tools") { ContainerHostBatchBindMounts = new List<PSContainerHostBatchBindMountEntry>() },
                DependsOn = new PSTaskDependencies(null, null),
            };

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = new[] { task } });

            service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: @"{ 'value': [ {
                'id': 'task1', 'commandLine': 'run.sh', 'requiredSlots': 2,
                'resourceFiles': [], 'environmentSettings': [], 'applicationPackageReferences': [],
                'outputFiles': [
                    { 'filePattern': '*.txt', 'destination': { 'container': { 'containerUrl': 'https://account.blob.core.windows.net/logs', 'uploadHeaders': [] } },
                        'uploadOptions': { 'uploadCondition': 'taskcompletion' } }
                ],
                'exitConditions': { 'exitCodes': [], 'exitCodeRanges': [] },
                'multiInstanceSettings': { 'coordinationCommandLine': 'coordinate.sh', 'commonResourceFiles': [] },
                'containerSettings': { 'imageName': 'tools', 'containerHostBatchBindMounts': [] },
                'dependsOn': { 'taskIds': [], 'taskIdRanges': [] }
            } ] }");
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionSendsUpTo100TasksInARequestAndTriesServerErrorsAgainAtTheEnd(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            AnswerAddedTasks(service, (request, id) => (request == 1 && id == "task5") || (request <= 3 && id == "task7") ? "servererror" : "success");

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = Tasks(201) });

            AssertTasksSent(onTrack2, Enumerable.Range(1, 100), Enumerable.Range(101, 100), new[] { 201, 5, 7 }, new[] { 7 });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionHalvesARequestThatIsTooLarge(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            AnswerAddedTasks(service, (request, id) => request <= 2 ? null : "success");

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = Tasks(5) });

            // The tasks of a request that was too large go to the end, and the limit never grows again.
            AssertTasksSent(onTrack2, Enumerable.Range(1, 5), new[] { 1, 2 }, new[] { 3 }, new[] { 4 }, new[] { 5 }, new[] { 1 }, new[] { 2 });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionFindsTheTaskOfEachResultInAnyOrder(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            Dictionary<(int, string), string> results = new Dictionary<(int, string), string>
            {
                { (1, "task3"), "exists" }, { (1, "task5"), "servererror" }, { (1, "task7"), "servererror" },
                { (3, "task5"), "servererror" }, { (3, "task7"), "clienterror" },
            };
            AnswerAddedTasks(service, (request, id) => results.TryGetValue((request, id), out string result) ? result : "success", lastTaskFirst: true);
            PSCloudTask[] tasks = Tasks(201);

            ParallelOperationsException error = Assert.Throws<ParallelOperationsException>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = tasks }));

            // Only the two tasks with a server error are sent again, in the order of their results. After the refusal, nothing is.
            AssertTasksSent(onTrack2, Enumerable.Range(1, 100), Enumerable.Range(101, 100), new[] { 201, 7, 5 });
            AddTaskResult refused = Assert.IsType<AddTaskCollectionTerminatedException>(Assert.Single(error.InnerExceptions)).AddTaskResult;
            Assert.Same(tasks[6].omObject, refused.Task);
            Assert.Equal(("task7", AddTaskStatus.ClientError, 1), (refused.TaskId, refused.Status, refused.RetryCount));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("{}", false)]
        [InlineData("{}", true)]
        [InlineData("{ 'value': null }", false)]
        [InlineData("{ 'value': null }", true)]
        public void NewBatchTaskCollectionFailsWhenTheAnswerHasNoResults(string answer, bool onTrack2)
        {
            // Nobody knows then which of the 100 tasks were added. So they aren't sent again, and the last one isn't sent.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.OnPages("POST /jobs/job1/addtaskcollection", FakeBatchService.Json(answer), Added("task101"));

            ParallelOperationsException error = Assert.Throws<ParallelOperationsException>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = Tasks(101) }));

            AssertTasksSent(onTrack2, Enumerable.Range(1, 100));
            // Not a helpful one, but today's.
            Assert.IsType<NullReferenceException>(Assert.Single(error.InnerExceptions));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionGoesOnAfterAnEmptyListOfResults(bool onTrack2)
        {
            // Unlike an answer without the list. Neither SDK checks that there's a result for each task.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added());

            service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = Tasks(101) });

            AssertTasksSent(onTrack2, Enumerable.Range(1, 100), new[] { 101 });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionStaysOnTrack1ForATaskInTheSecondRequest()
        {
            // It's decided before the first request. Later, 100 tasks would be added already.
            service.Context.OnTrack2 = true;
            AnswerAddedTasks(service, (request, id) => "success");
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = Tasks(102) };
            cmdlet.Tasks[100] = TaskWithWhatTrack2CannotSend("tokens");
            cmdlet.Tasks[100].Id = "task101";

            service.Run(cmdlet);

            AssertTasksSent(false, Enumerable.Range(1, 100), new[] { 101, 102 });
            Assert.Null(CreatedClients.Track2(service.Context));

            // The choice isn't kept for the next record.
            service.Requests.Clear();
            cmdlet.Tasks = TwoTasks();
            service.Run(cmdlet);
            AssertTasksSent(true, new[] { 1, 2 });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionAcceptsTaskExistsAfterALostAnswer()
        {
            FakeBatchService.AssertSameRetry(testOutput, () => new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() },
                HttpStatusCode.OK, FakeBatchService.Json(@"{ 'value': [
                    { 'status': 'clienterror', 'taskId': 'task1', 'error': { 'code': 'TaskExists' } },
                    { 'status': 'clienterror', 'taskId': 'task2', 'error': { 'code': 'TaskExists' } }
                ] }"));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("refused after a server error")]
        [InlineData("refused request")]
        [InlineData("one task too large")]
        [InlineData("no answer")]
        [InlineData("result for another task")]
        [InlineData("same ID twice")]
        [InlineData("job without its ID")]
        [InlineData("task read from the service")]
        [InlineData("task added before")]
        public void NewBatchTaskCollectionFailsWithTheSameErrorOnBothSdks(string what)
        {
            using (FakeBatchService track1 = new FakeBatchService(testOutput))
            using (FakeBatchService track2 = new FakeBatchService(testOutput, onTrack2: true))
            {
                AssertSameException(FailToAddTasks(track1, what), FailToAddTasks(track2, what));

                Assert.Equal(track1.Requests.Count, track2.Requests.Count);
                foreach ((RecordedRequest request1, RecordedRequest request2) in track1.Requests.Zip(track2.Requests))
                {
                    FakeBatchService.AssertSent(request2, request1.Method, FakeBatchService.Path(request1),
                        body: string.IsNullOrEmpty(request1.Body) ? null : request1.Body,
                        query: FakeBatchService.Query(request1).Where(parameter => parameter.Key != "api-version"));
                    track1.AssertApiVersion(request1);
                    // A job used as input can be read by either SDK.
                    if (FakeBatchService.Path(request2) == "/jobs/job1" && !FakeBatchService.IsFromTrack2(request2))
                    {
                        track1.AssertApiVersion(request2);
                    }
                    else
                    {
                        track2.AssertApiVersion(request2);
                    }
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchTaskCollectionKeepsTheStackOfAnErrorWithoutAnAnswer()
        {
            // As on Windows PowerShell 5.1 without a connection: the SDK's error has no answer inside, so it isn't converted.
            RequestFailedException noAnswer = new RequestFailedException("The remote name could not be resolved.", new WebException());
            service.Context.OnTrack2 = true;
            service.Handler.OnNoAnswer("POST /jobs/job1/addtaskcollection", () => noAnswer);

            ParallelOperationsException error = Assert.Throws<ParallelOperationsException>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() }));

            Assert.Same(noAnswer, Assert.Single(error.InnerExceptions));
            // The SDK's method that sent the request.
            Assert.Contains(".CreateTaskCollection(", noAnswer.StackTrace);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CtrlCEndsNewBatchTaskCollectionThatWouldTryAgainForever()
        {
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() };
            service.Context.OnTrack2 = true;
            AnswerAddedTasks(service, (request, id) =>
            {
                if (request == 3 && id == "task1")
                {
                    CtrlC.Press(cmdlet);
                }

                // If Ctrl+C doesn't end it, the refusal does.
                return request <= 3 ? "servererror" : "clienterror";
            });

            Assert.ThrowsAny<OperationCanceledException>(() => service.Run(cmdlet));

            Assert.Equal(3, service.Requests.Count);
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1)]
        [InlineData(2)]
        public void CtrlCEndsNewBatchTaskCollectionBeforeTheFirstRequest(int read)
        {
            // Each task is read twice before that: to choose the SDK, and to put it in the queue. With very many tasks, both take
            // a while. Here Ctrl+C comes while the first task is read, so the second one isn't read any more.
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() };
            service.Context.OnTrack2 = true;
            int readsOfTheFirst = 0;
            int readsOfTheSecond = 0;
            cmdlet.Tasks[0].ResourceFiles = new WatchedList<PSResourceFile>(() =>
            {
                if (++readsOfTheFirst == read)
                {
                    CtrlC.Press(cmdlet);
                }
            });
            cmdlet.Tasks[1].ResourceFiles = new WatchedList<PSResourceFile>(() => readsOfTheSecond++);

            Assert.ThrowsAny<OperationCanceledException>(() => service.Run(cmdlet));

            Assert.Equal((read, read - 1), (readsOfTheFirst, readsOfTheSecond));
            Assert.Empty(service.Requests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void CtrlCWhileCheckingTheLastTaskStartsNeitherSdk(bool needsTrack1)
        {
            service.Context.OnTrack2 = true;
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1", "task2"));
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() };
            cmdlet.Tasks[1].ResourceFiles = new WatchedList<PSResourceFile>(() => CtrlC.Press(cmdlet));
            if (needsTrack1)
            {
                cmdlet.Tasks[1].ResourceFiles.Add(null);
            }

            Assert.ThrowsAny<OperationCanceledException>(() => service.Run(cmdlet));

            Assert.Empty(service.Requests);
            Assert.Null(CreatedClients.Track1(service.Context));
            Assert.Null(CreatedClients.Track2(service.Context));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionFailsWhenTheServiceRefusesATask(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // The service answers for each task. A task it refuses with a client error isn't sent again, and the cmdlet
            // fails with an error that names the task and the error code.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, FakeBatchService.Json(@"{ 'value': [
                { 'status': 'success', 'taskId': 'task1' },
                { 'status': 'clienterror', 'taskId': 'task2',
                    'error': { 'code': 'InvalidPropertyValue', 'message': { 'lang': 'en-US', 'value': 'The value provided for one of the properties in the request body is invalid.' } } }
            ] }"));

            Exception error = Assert.ThrowsAny<Exception>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() }));

            service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
            Assert.Contains("task2", error.Message);
            Assert.Contains("InvalidPropertyValue", error.Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionFailsWhenTheServiceRefusesTheRequest(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // The whole request fails (here the job doesn't exist), so no task is added, and the cmdlet fails with an error
            // that carries the service's error code.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.NotFound, FakeBatchService.Json(@"{
                'code': 'JobNotFound', 'message': { 'lang': 'en-US', 'value': 'The specified job does not exist.' }
            }"));

            Exception error = Assert.ThrowsAny<Exception>(() => service.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() }));

            service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
            Assert.Contains("JobNotFound", error.ToString());
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void NewBatchTaskCollectionWritesNoErrorForATaskThatAlreadyExists(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // Microsoft.Azure.Batch counts a task the service says already exists as added.
            service.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, FakeBatchService.Json(@"{ 'value': [
                { 'status': 'success', 'taskId': 'task1' },
                { 'status': 'clienterror', 'taskId': 'task2', 'error': { 'code': 'TaskExists', 'message': { 'lang': 'en-US', 'value': 'The specified task already exists.' } } }
            ] }"));
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() };

            service.Run(cmdlet);

            service.AssertOnlyRequest("POST", "/jobs/job1/addtaskcollection", body: TwoTasksJson);
            Mock<ICommandRuntime> commandRuntime = Mock.Get(cmdlet.CommandRuntime);
            commandRuntime.Verify(r => r.WriteError(It.IsAny<ErrorRecord>()), Times.Never());
            commandRuntime.Verify(r => r.ThrowTerminatingError(It.IsAny<ErrorRecord>()), Times.Never());
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchTaskSendsTheChangedConstraints(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests, service.AssertApiVersion);
            // A saved task can't be changed again.
            Assert.Throws<InvalidOperationException>(() => task.Constraints.MaxTaskRetryCount = 6);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchTaskSendsTheConstraintsOfAnUnchangedTask(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                .On("PUT /jobs/job1/tasks/task1", HttpStatusCode.OK);
            PSCloudTask task = GetTask();

            service.Run(new SetBatchTaskCommand { Task = task });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1/tasks/task1", body: UnchangedConstraints));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("removed", false)]
        [InlineData("removed", true)]
        [InlineData("not read", false)]
        [InlineData("not read", true)]
        public void SetBatchTaskWithoutConstraintsSendsNone(string constraints, bool onTrack2)
        {
            // The service then sets its defaults, also if -Select just left them out.
            string select = constraints == "removed" ? null : "id";
            service.Context.OnTrack2 = onTrack2;
            service.Handler
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, select == null ? TaskFromTheService() : FakeBatchService.Json("{ 'id': 'task1' }"))
                .On("PUT /jobs/job1/tasks/task1", HttpStatusCode.OK);
            PSCloudTask task = GetTask(select: select);
            if (select == null)
            {
                task.Constraints = null;
            }

            service.Run(new SetBatchTaskCommand { Task = task });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1",
                    query: select == null ? null : new Dictionary<string, string> { { "$select", select } }),
                r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1/tasks/task1", body: "{}"));
            Assert.All(service.Requests, service.AssertApiVersion);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SetBatchTaskFailsForATaskThatWasNeverAdded(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => service.Run(new SetBatchTaskCommand { Task = new PSCloudTask("task1", "run.sh") }));

            Assert.Equal("This operation is forbidden on unbound objects.", error.Message);
            Assert.Empty(service.Requests);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorOfSetBatchTaskIsTheSameOnBothSdks()
        {
            List<string> errors = new List<string>();
            foreach (bool onTrack2 in new[] { false, true })
            {
                using (FakeBatchService target = new FakeBatchService(testOutput, onTrack2))
                {
                    target.Handler
                        .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                        .On("PUT /jobs/job1/tasks/task1", HttpStatusCode.Conflict, FakeBatchService.Json("{ 'code': 'TaskCompleted', 'message': { 'lang': 'en-US', 'value': 'The specified task is already completed.' } }"));
                    PSCloudTask task = GetTask(target);

                    BatchException error = Assert.Throws<BatchException>(() => target.Run(new SetBatchTaskCommand { Task = task }));
                    errors.Add(FakeBatchService.TextWithoutStack(error));
                    Assert.Null(Assert.IsType<Microsoft.Azure.Batch.Protocol.Models.BatchErrorException>(error.InnerException).InnerException);
                    Assert.Collection(target.Requests,
                        r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                        r => FakeBatchService.AssertSent(r, "PUT", "/jobs/job1/tasks/task1", body: UnchangedConstraints));
                    Assert.All(target.Requests, target.AssertApiVersion);
                }
            }

            Assert.Contains("TaskCompleted", errors[0]);
            Assert.Equal(errors[0], errors[1]);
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

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchTaskByIdSendsTheSelectAndExpand(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, FakeBatchService.Json(@"{
                'id': 'task1', 'state': 'completed',
                'executionInfo': { 'startTime': '2026-11-30T08:00:00Z', 'endTime': '2026-11-30T08:10:00Z', 'exitCode': 0, 'retryCount': 0, 'requeueCount': 0, 'result': 'success' }
            }"));

            List<object> output = service.Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1", Select = "id,state,executionInfo", Expand = "stats" });

            service.AssertOnlyRequest("GET", "/jobs/job1/tasks/task1",
                query: new Dictionary<string, string> { { "$select", "id,state,executionInfo" }, { "$expand", "stats" } });
            PSCloudTask task = Assert.IsType<PSCloudTask>(Assert.Single(output));
            Assert.Equal(("task1", TaskState.Completed, 0), (task.Id, task.State, task.ExecutionInformation.ExitCode));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1, 1, new[] { "task1" }, false)]
        [InlineData(1, 1, new[] { "task1" }, true)]
        [InlineData(0, 2, new[] { "task1", "task2", "task3" }, false)]
        [InlineData(0, 2, new[] { "task1", "task2", "task3" }, true)]
        public void GetBatchTaskSendsTheFilterSelectAndExpand(int maxCount, int pagesRead, string[] tasksWritten, bool onTrack2)
        {
            // -MaxCount isn't sent. The cmdlet stops reading pages once it has written -MaxCount tasks: -MaxCount 1 writes
            // one of the two tasks on the first page and doesn't read the second; 0 or less reads every page.
            string nextLink = FakeBatchService.AccountUrl + "/jobs/job1/tasks?api-version=" + FakeBatchService.Track1ApiVersion + "&$skiptoken=page2";
            service.Context.OnTrack2 = onTrack2;
            service.Handler.OnPages("GET /jobs/job1/tasks",
                FakeBatchService.Json(@"{
                    'value': [ { 'id': 'task1', 'state': 'active' }, { 'id': 'task2', 'state': 'active' } ],
                    'odata.nextLink': '" + nextLink + @"'
                }"),
                FakeBatchService.Json("{ 'value': [ { 'id': 'task3', 'state': 'active' } ] }"));

            List<object> output = service.Run(new GetBatchTaskCommand { JobId = "job1", Filter = "state eq 'active'", Select = "id,state", Expand = "stats", MaxCount = maxCount });

            Assert.Equal(pagesRead, service.Requests.Count);
            Assert.All(service.Requests, service.AssertApiVersion);
            FakeBatchService.AssertSent(service.Requests[0], "GET", "/jobs/job1/tasks",
                query: new Dictionary<string, string> { { "$filter", "state eq 'active'" }, { "$select", "id,state" }, { "$expand", "stats" } });
            if (pagesRead > 1)
            {
                // The second page is read from the service's link, exactly, with no body.
                RecordedRequest next = service.Requests[1];
                Assert.Equal("GET " + nextLink, next.Method + " " + next.Uri.AbsoluteUri);
                Assert.True(string.IsNullOrEmpty(next.Body), "Expected no body, sent " + next.Body);
            }

            Assert.Equal(tasksWritten, output.Select(o => Assert.IsType<PSCloudTask>(o).Id).ToArray());
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchTaskOfAJobReadThroughTrack1StaysOnTrack1AndInItsAccount(bool onTrack2)
        {
            using (FakeBatchService other = new FakeBatchService(testOutput))
            {
                other.Handler
                    .On("GET /jobs/job1/tasks", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'task1', 'state': 'running' } ] }"))
                    .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
                PSCloudJob job = GetJob(other);
                service.Context.OnTrack2 = onTrack2;

                List<object> output = service.Run(new GetBatchTaskCommand { Job = job, Select = "id,state" });

                Assert.Empty(service.Requests);
                Assert.Collection(other.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks", query: new Dictionary<string, string> { { "$select", "id,state" } }));
                Assert.All(other.Requests, other.AssertApiVersion);
                Assert.Equal("task1", Assert.IsType<PSCloudTask>(Assert.Single(output)).Id);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TasksOfAJobReadThroughTrack2UseTrack2AndTheAccountOfTheJob()
        {
            using (FakeBatchService other = new FakeBatchService(testOutput, onTrack2: true))
            {
                other.Handler
                    .On("POST /jobs/job1/tasks/task1/terminate", HttpStatusCode.NoContent)
                    .On("POST /jobs/job1/tasks", HttpStatusCode.Created)
                    .On("GET /jobs/job1/tasks", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'task1' } ] }"))
                    .On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
                PSCloudJob job = GetJob(other);
                service.Context.OnTrack2 = true;

                service.Run(new NewBatchTaskCommand { Job = job, Id = "task1", CommandLine = "run.sh" });
                List<object> output = service.Run(new GetBatchTaskCommand { Job = job, Filter = "state eq 'active'", Select = "id" });
                service.Run(new StopBatchTaskCommand { Task = Assert.IsType<PSCloudTask>(Assert.Single(output)) });

                Assert.Empty(service.Requests);
                Assert.Collection(other.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1"),
                    r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks", body: "{ 'id': 'task1', 'commandLine': 'run.sh' }"),
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks",
                        query: new Dictionary<string, string> { { "$filter", "state eq 'active'" }, { "$select", "id" } }),
                    // Stop-AzBatchTask still uses the Track 1 task inside.
                    r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks/task1/terminate", apiVersion: FakeBatchService.Track1ApiVersion));
                Assert.All(other.Requests.Skip(1).Take(2), other.AssertApiVersion);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchTask")]
        [InlineData("New-AzBatchTask")]
        public void NothingIsSentForAJobReadBeforeAKeySwitch(string name)
        {
            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, ReadJob, job => name == "Get-AzBatchTask"
                ? new GetBatchTaskCommand { Job = (PSCloudJob)job, Filter = "state eq 'active'" }
                : (BatchObjectModelCmdletBase)new NewBatchTaskCommand { Job = (PSCloudJob)job, Id = "task1", CommandLine = "run.sh" });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void AListOfTasksStopsAfterAKeySwitch(bool ofAJobReadFromTheService)
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, "/jobs/job1/tasks", (account, maxCount) => ofAJobReadFromTheService
                ? new GetBatchTaskCommand { Job = ReadJob(account), MaxCount = maxCount }
                : new GetBatchTaskCommand { JobId = "job1", MaxCount = maxCount });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("everything", FullTaskJson)]
        [InlineData("empty lists and objects", @"{ 'id': 'task1', 'state': 'active', 'nodeInfo': {}, 'constraints': {}, 'exitConditions': {}, 'containerSettings': { 'imageName': 'tools', 'containerHostBatchBindMounts': [] },
            'executionInfo': { 'retryCount': 0, 'requeueCount': 0 }, 'dependsOn': { 'taskIds': [], 'taskIdRanges': [] }, 'multiInstanceSettings': { 'coordinationCommandLine': 'run.sh', 'commonResourceFiles': [] },
            'resourceFiles': [], 'outputFiles': [], 'environmentSettings': [], 'applicationPackageReferences': [] }")]
        [InlineData("only the ID", "{ 'id': 'task1' }")]
        [InlineData("no ID", "{ 'displayName': 'Task 1' }")]
        public void GetBatchTaskWritesTheSameOnBothSdks(string what, string taskJson)
        {
            testOutput.WriteLine(what);
            string task = FakeBatchService.Json(taskJson);
            AssertSameOutput("GET /jobs/job1/tasks/task1", task, () => new GetBatchTaskCommand { JobId = "job1", Id = "task1" });
            AssertSameOutput("GET /jobs/job1/tasks", "{\"value\":[" + task + "," + TaskFromTheService() + "]}", () => new GetBatchTaskCommand { JobId = "job1" });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Set-AzBatchTask", false)]
        [InlineData("Set-AzBatchTask", true)]
        public void ATaskReadWithoutItsIdFailsAsBefore(string name, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, FakeBatchService.Json("{ 'state': 'running' }"));
            PSCloudTask task = GetTask(select: "state");

            Microsoft.Rest.ValidationException error = Assert.Throws<Microsoft.Rest.ValidationException>(() => service.Run(NewCmdlet(name, task)));

            Assert.Equal("taskId", error.Target);
            service.AssertOnlyRequest("GET", "/jobs/job1/tasks/task1", query: new Dictionary<string, string> { { "$select", "state" } });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ATaskReadThroughTrack2StillWorksWhereTrack1IsUsed()
        {
            using (FakeBatchService other = new FakeBatchService(testOutput, onTrack2: true))
            {
                other.Handler
                    .On("GET /jobs/job1/tasks/task1/files", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'name': 'stdout.txt' } ] }"))
                    .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService())
                    .On("POST /jobs/job1/tasks/task1/terminate", HttpStatusCode.NoContent);
                PSCloudTask task = GetTask(other);
                service.Context.OnTrack2 = true;

                List<object> files = service.Run(new GetBatchNodeFileCommand { Task = task });
                // A customer's own .NET code can call this.
                new Models.BatchClient().TerminateTask(new TaskOperationParameters(service.Context, null, null, task));

                Assert.Equal("stdout.txt", Assert.IsType<PSNodeFile>(Assert.Single(files)).Path);
                Assert.Empty(service.Requests);
                Assert.Collection(other.Requests,
                    other.AssertApiVersion,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1/files",
                        query: new Dictionary<string, string> { { "recursive", "false" } }, apiVersion: ApiVersion(FakeBatchService.IsFromTrack2(r))),
                    r => FakeBatchService.AssertSent(r, "POST", "/jobs/job1/tasks/task1/terminate", apiVersion: FakeBatchService.Track1ApiVersion));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchTaskCountSendsTheTaskCountsRequest(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, TaskCountsJson);

            List<object> output = service.Run(new GetBatchTaskCountCommand { JobId = "job1" });

            service.AssertOnlyRequest("GET", "/jobs/job1/taskcounts");
            PSTaskCounts counts = Assert.IsType<PSTaskCounts>(Assert.Single(output));
            Assert.Equal((1, 2, 7, 4, 3), (counts.Active, counts.Running, counts.Completed, counts.Succeeded, counts.Failed));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchTaskSlotCountSendsTheTaskCountsRequest(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, TaskCountsJson);

            List<object> output = service.Run(new GetBatchTaskSlotCountCommand { JobId = "job1" });

            service.AssertOnlyRequest("GET", "/jobs/job1/taskcounts");
            PSTaskSlotCounts counts = Assert.IsType<PSTaskSlotCounts>(Assert.Single(output));
            Assert.Equal((10, 20, 70, 40, 30), (counts.Active, counts.Running, counts.Completed, counts.Succeeded, counts.Failed));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void JobObjectKeepsTaskCountsDistinctFromSlotsInEveryState(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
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
            Assert.All(service.Requests.Skip(1), service.AssertApiVersion);
            Assert.Equal((1, 2, 7, 4, 3), (counts.Active, counts.Running, counts.Completed, counts.Succeeded, counts.Failed));
            Assert.Equal((10, 20, 70, 40, 30), (slots.Active, slots.Running, slots.Completed, slots.Succeeded, slots.Failed));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void TaskCountsOfAJobFromAnotherAccountComeFromTheAccountOfTheContext(bool onTrack2)
        {
            // Unlike most other cmdlets that take a job, these two use only its ID.
            using (FakeBatchService other = new FakeBatchService(testOutput))
            {
                other.Handler.On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
                PSCloudJob job = GetJob(other);
                service.Context.OnTrack2 = onTrack2;
                service.Handler.On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, TaskCountsJson);

                service.Run(new GetBatchTaskCountCommand { Job = job });
                service.Run(new GetBatchTaskSlotCountCommand { Job = job });

                Assert.Collection(service.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/taskcounts", apiVersion: ApiVersion(onTrack2)),
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/taskcounts", apiVersion: ApiVersion(onTrack2)));
                Assert.Single(other.Requests);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void GetBatchTaskSlotCountFailsWithoutSlotCountsInTheAnswer(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1/taskcounts", HttpStatusCode.OK, FakeBatchService.Json("{ 'taskCounts': { 'active': 1 } }"));

            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => service.Run(new GetBatchTaskSlotCountCommand { JobId = "job1" }));

            Assert.Equal("omObject", error.ParamName);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(1000, 3, false)]
        [InlineData(1000, 3, true)]
        [InlineData(1, 1, false)]
        [InlineData(1, 1, true)]
        [InlineData(0, 3, false)]
        [InlineData(0, 3, true)]
        public void GetBatchSubtaskSendsTheListSubtasks(int maxCount, int written, bool onTrack2)
        {
            // -MaxCount isn't sent. 0 or less means all.
            service.Context.OnTrack2 = onTrack2;
            service.Handler.On("GET /jobs/job1/tasks/task1/subtasksinfo", HttpStatusCode.OK, SubtasksJson);

            List<object> output = service.Run(new GetBatchSubtaskCommand { JobId = "job1", TaskId = "task1", MaxCount = maxCount });

            service.AssertOnlyRequest("GET", "/jobs/job1/tasks/task1/subtasksinfo");
            Assert.Equal(new int?[] { 1, 2, 3 }.Take(written), output.Select(o => Assert.IsType<PSSubtaskInformation>(o).Id));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchSubtaskWritesTheSameOnBothSdks()
        {
            AssertSameOutput("GET /jobs/job1/tasks/task1/subtasksinfo", SubtasksJson, () => new GetBatchSubtaskCommand { JobId = "job1", TaskId = "task1" });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchSubtask", "GET", "/subtasksinfo", HttpStatusCode.OK, false)]
        [InlineData("Get-AzBatchSubtask", "GET", "/subtasksinfo", HttpStatusCode.OK, true)]
        [InlineData("Set-AzBatchTask", "PUT", "", HttpStatusCode.OK, false)]
        [InlineData("Set-AzBatchTask", "PUT", "", HttpStatusCode.OK, true)]
        public void ATaskStaysOnItsSdkAndInItsAccount(string name, string method, string path, HttpStatusCode answer, bool readThroughTrack2)
        {
            using (FakeBatchService other = new FakeBatchService(testOutput, readThroughTrack2))
            {
                other.Handler
                    .On(method + " /jobs/job1/tasks/task1" + path, answer, method == "GET" ? FakeBatchService.Json("{ 'value': [] }") : null)
                    .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService());
                PSCloudTask task = GetTask(other);
                service.Context.OnTrack2 = true;

                service.Run(NewCmdlet(name, task));

                Assert.Empty(service.Requests);
                Assert.Collection(other.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                    r => FakeBatchService.AssertSent(r, method, "/jobs/job1/tasks/task1" + path, body: method == "PUT" ? UnchangedConstraints : null));
                Assert.All(other.Requests, other.AssertApiVersion);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchSubtask")]
        [InlineData("Set-AzBatchTask")]
        public void NothingIsSentForATaskReadBeforeAKeySwitch(string name)
        {
            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, account =>
            {
                account.Handler.On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService());
                return GetTask(account);
            }, task => NewCmdlet(name, (PSCloudTask)task));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchTaskCount")]
        [InlineData("Get-AzBatchTaskSlotCount")]
        [InlineData("Get-AzBatchSubtask")]
        [InlineData("New-AzBatchTask")]
        [InlineData("Get-AzBatchTask")]
        [InlineData("Get-AzBatchTask -Id")]
        public void AnErrorIsTheSameOnBothSdks(string name)
        {
            FakeBatchService.AssertSameError(testOutput, () => NewCmdlet(name));
        }

        /// <summary>
        /// The cmdlet with this name for task1 in job1: with the IDs, or with the task if there is one.
        /// </summary>
        private static BatchObjectModelCmdletBase NewCmdlet(string name, PSCloudTask task = null)
        {
            string jobId = task == null ? "job1" : null;
            string taskId = task == null ? "task1" : null;
            switch (name)
            {
                case "Get-AzBatchTaskCount": return new GetBatchTaskCountCommand { JobId = jobId };
                case "Get-AzBatchTaskSlotCount": return new GetBatchTaskSlotCountCommand { JobId = jobId };
                case "Get-AzBatchSubtask": return new GetBatchSubtaskCommand { JobId = jobId, TaskId = taskId, Task = task };
                case "Set-AzBatchTask": return new SetBatchTaskCommand { Task = task };
                case "Get-AzBatchTask": return new GetBatchTaskCommand { JobId = jobId, Filter = "state eq 'active'" };
                case "Get-AzBatchTask -Id": return new GetBatchTaskCommand { JobId = jobId, Id = taskId };
                case "New-AzBatchTask": return new NewBatchTaskCommand { JobId = jobId, Id = taskId, CommandLine = "run.sh", EnvironmentSettings = new OrderedDictionary { { "A", "1" } } };
                default: throw new ArgumentException(name);
            }
        }

        /// <summary>
        /// Runs a cmdlet on each SDK against the same answer, and compares everything it writes, down to the types.
        /// </summary>
        private void AssertSameOutput(string methodAndPath, string answer, Func<BatchObjectModelCmdletBase> newCmdlet)
        {
            using (FakeBatchService track1 = new FakeBatchService(testOutput))
            using (FakeBatchService track2 = new FakeBatchService(testOutput, onTrack2: true))
            {
                track1.Handler.On(methodAndPath, HttpStatusCode.OK, answer);
                track2.Handler.On(methodAndPath, HttpStatusCode.OK, answer);

                List<object> output1 = track1.Run(newCmdlet());
                List<object> output2 = track2.Run(newCmdlet());

                Assert.NotEmpty(output1);
                Assert.Empty(OutputComparer.Compare(output1, output2, "output"));
                track2.AssertApiVersion(Assert.Single(track2.Requests));
            }
        }

        // With every property, with empty objects and an empty list, and with nothing but the required ones.
        private static readonly string SubtasksJson = FakeBatchService.Json(@"{ 'value': [
            { 'id': 1, 'startTime': '2026-11-30T08:01:00.1234567Z', 'endTime': '2026-11-30T08:10:00Z', 'exitCode': 3, 'result': 'failure',
                'state': 'completed', 'stateTransitionTime': '2026-11-30T08:10:00Z', 'previousState': 'running', 'previousStateTransitionTime': '2026-11-30T08:01:00Z',
                'containerInfo': { 'containerId': 'container1', 'state': 'exited', 'error': 'out of memory' },
                'failureInfo': { 'category': 'UserError', 'code': 'FailureExitCode', 'message': 'The task failed', 'details': [ { 'name': 'Message', 'value': 'Exit code 3' }, { 'name': 'Other' } ] },
                'nodeInfo': { 'affinityId': 'TVM:node1', 'nodeUrl': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1', 'poolId': 'pool1', 'nodeId': 'node1',
                    'taskRootDirectory': 'workitems/job1/job-1/task1', 'taskRootDirectoryUrl': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1/files/workitems/job1/job-1/task1' } },
            { 'id': 2, 'state': 'running', 'nodeInfo': {}, 'containerInfo': {}, 'failureInfo': { 'category': 'ServerError', 'details': [] } },
            { 'id': 3, 'state': 'preparing' }
        ] }");

        private const string ResourceFilesFromTheService = @"[
            { 'httpUrl': 'https://account.blob.core.windows.net/container/file.txt', 'filePath': 'file.txt', 'identityReference': " + Identity + @" },
            { 'storageContainerUrl': 'https://account.blob.core.windows.net/container', 'blobPrefix': 'inputs/', 'identityReference': " + Identity + @" }
        ]";

        // The constraints of TaskFromTheService, as Set-AzBatchTask sends them.
        private const string UnchangedConstraints = "{ 'constraints': { 'maxWallClockTime': 'PT1H', 'retentionTime': 'P7D', 'maxTaskRetryCount': 3 } }";

        // A task with every property, spelled as Batch sends them. The new SDK reads the read and write GiB as float, which would lose digits. Batch
        // only returns the authentication token settings with Track 1's API version.
        private const string FullTaskJson = @"{
            'id': 'task1', 'displayName': 'Task 1', 'url': 'https://account.westus.batch.azure.com/jobs/job1/tasks/task1', 'eTag': '0x8DD12345678ABCD',
            'lastModified': '2026-11-30T08:00:00.1234567Z', 'creationTime': '2026-11-30T08:00:00Z', 'state': 'completed', 'stateTransitionTime': '2026-11-30T08:10:00Z',
            'previousState': 'running', 'previousStateTransitionTime': '2026-11-30T08:01:00Z', 'commandLine': 'mpirun -np 2 app',
            'exitConditions': {
                'exitCodes': [ { 'code': 1, 'exitOptions': { 'jobAction': 'terminate', 'dependencyAction': 'block' } } ],
                'exitCodeRanges': [ { 'start': 2, 'end': 9, 'exitOptions': { 'dependencyAction': 'satisfy' } } ],
                'preProcessingError': { 'jobAction': 'none' }, 'fileUploadError': { 'jobAction': 'disable' }, 'default': { 'jobAction': 'terminate' }
            },
            'containerSettings': { 'containerRunOptions': '--rm', 'imageName': 'tools', 'registry': { 'username': 'user1', 'registryServer': 'myregistry.azurecr.io' },
                'workingDirectory': 'taskWorkingDirectory', 'containerHostBatchBindMounts': [ { 'source': 'Shared', 'isReadOnly': true }, { 'source': 'Task' } ] },
            'resourceFiles': " + ResourceFilesFromTheService + @",
            'outputFiles': [ { 'filePattern': '*.txt',
                'destination': { 'container': { 'path': 'logs', 'containerUrl': 'https://account.blob.core.windows.net/logs', 'identityReference': " + Identity + @",
                    'uploadHeaders': [ { 'name': 'x-ms-blob-content-type', 'value': 'text/plain' }, { 'name': 'x-ms-blob-cache-control' } ] } },
                'uploadOptions': { 'uploadCondition': 'taskcompletion' } } ],
            'environmentSettings': [ { 'name': 'A', 'value': '1' }, { 'name': 'B' } ],
            'affinityInfo': { 'affinityId': 'TVM:node1' },
            'constraints': { 'maxWallClockTime': 'P10675199DT2H48M5.4775807S', 'retentionTime': 'P7D', 'maxTaskRetryCount': -1 },
            'requiredSlots': 2,
            'userIdentity': { 'autoUser': { 'scope': 'pool', 'elevationLevel': 'admin' } },
            'multiInstanceSettings': { 'numberOfInstances': 2, 'coordinationCommandLine': 'coordinate.sh', 'commonResourceFiles': " + ResourceFilesFromTheService + @" },
            'dependsOn': { 'taskIds': [ 'task0' ], 'taskIdRanges': [ { 'start': 1, 'end': 10 } ] },
            'applicationPackageReferences': [ { 'applicationId': 'app1', 'version': '1.0' }, { 'applicationId': 'app2' } ],
            'authenticationTokenSettings': { 'access': [ 'job' ] },
            'executionInfo': { 'startTime': '2026-11-30T08:01:00.5Z', 'endTime': '2026-11-30T08:10:00Z', 'exitCode': 1, 'result': 'Failure', 'retryCount': 3, 'lastRetryTime': '2026-11-30T08:05:00Z',
                'requeueCount': 1, 'lastRequeueTime': '2026-11-30T08:03:00Z', 'containerInfo': { 'containerId': 'container1', 'state': 'exited', 'error': 'out of memory' },
                'failureInfo': { 'category': 'UserError', 'code': 'FailureExitCode', 'message': 'The task failed', 'details': [ { 'name': 'Message', 'value': 'Exit code 1' } ] } },
            'nodeInfo': { 'affinityId': 'TVM:node1', 'nodeUrl': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1', 'poolId': 'pool1', 'nodeId': 'node1',
                'taskRootDirectory': 'workitems/job1/job-1/task1', 'taskRootDirectoryUrl': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1/files/workitems/job1/job-1/task1' },
            'stats': { 'url': 'https://account.westus.batch.azure.com/jobs/job1/tasks/task1/stats', 'startTime': '2026-11-30T08:01:00Z', 'lastUpdateTime': '2026-11-30T08:10:00Z',
                'userCPUTime': 'PT1.5S', 'kernelCPUTime': 'PT0.25S', 'wallClockTime': 'PT9M', 'waitTime': 'PT1M',
                'readIOps': 123456789012, 'writeIOps': 5, 'readIOGiB': 2.123456789012, 'writeIOGiB': 0.000000001 }
        }";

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

        private static PSCloudTask[] Tasks(int count)
        {
            return Enumerable.Range(1, count).Select(n => new PSCloudTask("task" + n, "run.sh")).ToArray();
        }

        /// <summary>
        /// Answers each request that adds tasks as the service does, with a result for each task in it. The test gives the status
        /// for the number of the request and the ID of the task: also "exists" for a task that's in the job already, or null for a
        /// request that's too large. The service can answer in any order, for example with the last task first.
        /// </summary>
        private static void AnswerAddedTasks(FakeBatchService target, Func<int, string, string> status, bool lastTaskFirst = false)
        {
            int request = 0;
            target.Handler.On("POST /jobs/job1/addtaskcollection", () =>
            {
                request++;
                List<string> results = new List<string>();
                foreach (string id in SentTaskIds(target.Requests.Last()))
                {
                    string result = status(request, id);
                    if (result == null)
                    {
                        return Answer(HttpStatusCode.RequestEntityTooLarge, "{ 'code': 'RequestBodyTooLarge', 'message': { 'lang': 'en-US', 'value': 'The request body is too large.' } }");
                    }

                    bool exists = result == "exists";
                    results.Add("{ 'status': '" + (exists ? "clienterror" : result) + "', 'taskId': '" + id + "'" + (result == "success" ? string.Empty
                        : ", 'error': { 'code': '" + (exists ? "TaskExists" : "TestError") + "', 'message': { 'lang': 'en-US', 'value': 'Not now.' }, 'values': [ { 'key': 'Reason', 'value': 'A test.' } ] }") + " }");
                }

                if (lastTaskFirst)
                {
                    results.Reverse();
                }

                return Answer(HttpStatusCode.OK, "{ 'value': [ " + string.Join(", ", results) + " ] }");
            });
        }

        private static HttpResponseMessage Answer(HttpStatusCode status, string json)
        {
            return new HttpResponseMessage(status) { Content = new StringContent(FakeBatchService.Json(json), Encoding.UTF8, "application/json") };
        }

        private static IEnumerable<string> SentTaskIds(RecordedRequest request)
        {
            return FakeBatchService.Body(request)["value"].Select(task => (string)task["id"]);
        }

        /// <summary>
        /// Checks that each request had exactly these tasks, by the numbers in their IDs and in this order, and came from the
        /// chosen SDK.
        /// </summary>
        private void AssertTasksSent(bool onTrack2, params IEnumerable<int>[] requests)
        {
            Assert.Equal(requests.Select(numbers => string.Join(" ", numbers.Select(n => "task" + n))), service.Requests.Select(r => string.Join(" ", SentTaskIds(r))));
            Assert.All(service.Requests, r => Assert.Equal("/jobs/job1/addtaskcollection?api-version=" + ApiVersion(onTrack2), r.Uri.PathAndQuery));
        }

        /// <summary>
        /// Runs New-AzBatchTask -Tasks into an error, and returns the error.
        /// </summary>
        private static Exception FailToAddTasks(FakeBatchService target, string what)
        {
            NewBatchTaskCommand cmdlet = new NewBatchTaskCommand { JobId = "job1", Tasks = TwoTasks() };
            switch (what)
            {
                case "refused after a server error":
                    AnswerAddedTasks(target, (request, id) => id == "task1" ? "success" : request == 1 ? "servererror" : "clienterror");
                    break;
                case "refused request":
                    target.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.NotFound,
                        FakeBatchService.Json("{ 'code': 'JobNotFound', 'message': { 'lang': 'en-US', 'value': 'The specified job does not exist.' } }"));
                    break;
                case "one task too large":
                    AnswerAddedTasks(target, (request, id) => null);
                    break;
                case "no answer":
                    target.Handler.OnNoAnswer("POST /jobs/job1/addtaskcollection", () => new HttpRequestException("No such host is known."));
                    target.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.NoRetryProvider());
                    break;
                case "result for another task":
                    target.Handler.On("POST /jobs/job1/addtaskcollection", HttpStatusCode.OK, Added("task1", "task3"));
                    break;
                case "same ID twice":
                    cmdlet.Tasks = TwoTasks().Concat(TwoTasks()).ToArray();
                    break;
                case "job without its ID":
                    target.Handler.On("GET /jobs/job1", HttpStatusCode.OK, FakeBatchService.Json("{ 'state': 'active' }"));
                    cmdlet.JobId = null;
                    cmdlet.Job = Assert.IsType<PSCloudJob>(Assert.Single(target.Run(new GetBatchJobCommand { Id = "job1", Select = "state" })));
                    break;
                case "task read from the service":
                    target.Handler.On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService());
                    cmdlet.Tasks = new[] { Assert.IsType<PSCloudTask>(Assert.Single(target.Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1" }))) };
                    break;
                case "task added before":
                    AnswerAddedTasks(target, (request, id) => "success");
                    target.Run(new NewBatchTaskCommand { JobId = "job1", Tasks = cmdlet.Tasks });
                    break;
                default:
                    throw new ArgumentException(what);
            }

            return Assert.ThrowsAny<Exception>(() => target.Run(cmdlet));
        }

        /// <summary>
        /// Compares two errors of New-AzBatchTask -Tasks, with everything that a script can read from them.
        /// </summary>
        private static void AssertSameException(Exception track1, Exception track2)
        {
            Assert.Equal(track1.GetType(), track2.GetType());
            Assert.Equal(FakeBatchService.TextWithoutStack(track1), FakeBatchService.TextWithoutStack(track2));
            if (track1 is ParallelOperationsException several)
            {
                Exception one = Assert.Single(several.InnerExceptions);
                AssertSameException(one, Assert.Single(((ParallelOperationsException)track2).InnerExceptions));
            }
            else if (track1 is AddTaskCollectionTerminatedException refused)
            {
                AddTaskResult result1 = refused.AddTaskResult;
                AddTaskResult result2 = ((AddTaskCollectionTerminatedException)track2).AddTaskResult;
                Assert.Equal((result1.ToString(), result1.RetryCount, result1.Task.Id), (result2.ToString(), result2.RetryCount, result2.Task.Id));
            }
            else if (track1 is BatchException answer)
            {
                BatchException answer2 = (BatchException)track2;
                Assert.Null(Assert.IsType<Microsoft.Azure.Batch.Protocol.Models.BatchErrorException>(answer2.InnerException).InnerException);
                Assert.Equal((answer.RequestInformation.HttpStatusCode, answer.RequestInformation.BatchError.Code, answer.RequestInformation.BatchError.Message.Value),
                    (answer2.RequestInformation.HttpStatusCode, answer2.RequestInformation.BatchError.Code, answer2.RequestInformation.BatchError.Message.Value));
            }
        }

        private static PSCloudTask[] TwoTasks()
        {
            return new[] { new PSCloudTask("task1", "cmd /c echo 1"), new PSCloudTask("task2", "cmd /c echo 2") };
        }

        private PSCloudTask GetTask(FakeBatchService from = null, string select = null)
        {
            return Assert.IsType<PSCloudTask>(Assert.Single((from ?? service).Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1", Select = select })));
        }

        // Exercise the task's choice of SDK independently of how the job was read. Never repair a missing owner on a Track 2 read.
        private PSCloudJob GetJob(FakeBatchService from = null)
        {
            from = from ?? service;
            PSCloudJob job = Assert.IsType<PSCloudJob>(Assert.Single(from.Run(new GetBatchJobCommand { Id = "job1" })));
            RecordedRequest read = from.Requests.Last();
            FakeBatchService.AssertSent(read, "GET", "/jobs/job1", apiVersion: FakeBatchService.Track1ApiVersion);
            return from.Context.OnTrack2 && !FakeBatchService.IsFromTrack2(read) ? new PSCloudJob(job.omObject, new Track2Owner(from.Context)) : job;
        }

        private PSCloudJob ReadJob(FakeBatchService from)
        {
            from.Handler.On("GET /jobs/job1", HttpStatusCode.OK, JobFromTheService());
            return GetJob(from);
        }

        private static string ApiVersion(bool onTrack2)
        {
            return onTrack2 ? FakeBatchService.Track2ApiVersion : FakeBatchService.Track1ApiVersion;
        }

        private static PSCloudTask TaskWithWhatTrack2CannotSend(string what)
        {
            PSCloudTask task = new PSCloudTask("task1", what == "no command line" ? null : "run.sh");
            switch (what)
            {
                case "tokens": task.AuthenticationTokenSettings = new PSAuthenticationTokenSettings { Access = AccessScope.Job }; break;
                case "no command line": break;
                case "no affinity ID": task.AffinityInformation = new PSAffinityInformation((string)null); break;
                case "no application ID": task.ApplicationPackageReferences = new List<PSApplicationPackageReference> { new PSApplicationPackageReference { Version = "1.0" } }; break;
                case "no image": task.ContainerSettings = new PSTaskContainerSettings(null, "--rm"); break;
                case "no coordination command line": task.MultiInstanceSettings = new PSMultiInstanceSettings(null, 2); break;
                case "empty identity": task.ContainerSettings = new PSTaskContainerSettings("tools", registry: new PSContainerRegistry(identityReference: new PSComputeNodeIdentityReference { ResourceId = "" })); break;
                case "option without a name": task.ExitConditions = new PSExitConditions { Default = new PSExitOptions { JobAction = (JobAction)99 } }; break;
                default: throw new ArgumentException(what);
            }

            return task;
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

        /// <summary>
        /// A list that tells the test each time it's read.
        /// </summary>
        private sealed class WatchedList<T> : List<T>, IEnumerable<T>
        {
            private readonly Action onRead;

            public WatchedList(Action onRead)
            {
                this.onRead = onRead;
            }

            IEnumerator<T> IEnumerable<T>.GetEnumerator()
            {
                onRead();
                return GetEnumerator();
            }
        }
    }
}
