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
using Microsoft.Azure.Management.Batch;
using Microsoft.Azure.Management.Internal.Resources;
using Microsoft.Azure.Management.Internal.Resources.Models;
using Microsoft.Azure.Test.HttpRecorder;
using Microsoft.WindowsAzure.Storage.Blob;
using Microsoft.WindowsAzure.Commands.Utilities.Common;
using System;
using System.Collections.Generic;
#if NETSTANDARD
using System.Threading.Tasks;
#else
using System.IO;
#endif
using System.Linq;
using System.Threading;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using Constants = Microsoft.Azure.Commands.Batch.Utils.Constants;
using BatchAccount = Microsoft.Azure.Management.Batch.Models.BatchAccount;
using BatchAccountCreateParameters = Microsoft.Azure.Management.Batch.Models.BatchAccountCreateParameters;
using BatchAccountKeys = Microsoft.Azure.Management.Batch.Models.BatchAccountKeys;
using ApplicationPackage = Microsoft.Azure.Management.Batch.Models.ApplicationPackage;
using System.Security.Policy;
using System.Management.Automation;


namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    /// <summary>
    /// Helper methods for the Batch cmdlet scenario tests
    /// </summary>
    public static class ScenarioTestHelpers
    {
        // We expect that the following pools be created, with a configuration like:
        // testPool:
        //  - 2 nodes
        //  - PAAS
        //  - A start task with: "cmd /c "echo hello""

        // testIaasPool
        //  - 1 node
        //  - IAAS (Ubuntu 18.04)

        internal const string SharedPool = "testPool";
        internal const string SharedIaasPool = "testIaasPool";

        // MPI requires a special pool configuration, so a dedicated pool is used.
        internal const string MpiPoolId = "mpiPool";

        internal const string BatchAccountName = "AZURE_BATCH_ACCOUNT";
        internal const string BatchAccountKey = "AZURE_BATCH_ACCESS_KEY";
        internal const string BatchAccountEndpoint = "AZURE_BATCH_ENDPOINT";
        internal const string BatchAccountResourceGroup = "AZURE_BATCH_RESOURCE_GROUP";

        // Only read while recording. A container URL with a SAS that allows writing, for the service log upload test.
        internal const string ServiceLogContainerUrl = "AZURE_BATCH_SERVICE_LOG_CONTAINER_URL";

        /// <summary>
        /// Creates an account and resource group for use with the Scenario tests
        /// </summary>
        public static BatchAccountContext CreateTestAccountAndResourceGroup(BatchTestRunner runner, string resourceGroupName, string accountName, string location)
        {
            runner.ResourceManagementClient.ResourceGroups.CreateOrUpdate(resourceGroupName, new ResourceGroup() { Location = location });
            BatchAccount createResponse = runner.BatchManagementClient.BatchAccount.Create(resourceGroupName, accountName, new BatchAccountCreateParameters() { Location = location });
            BatchAccountContext context = BatchAccountContext.ConvertAccountResourceToNewAccountContext(createResponse, null);
            BatchAccountKeys response = runner.BatchManagementClient.BatchAccount.GetKeys(resourceGroupName, accountName);
            context.PrimaryAccountKey = response.Primary;
            context.SecondaryAccountKey = response.Secondary;
            return context;
        }

        /// <summary>
        /// Cleans up an account and resource group used in a Scenario test.
        /// </summary>
        public static void CleanupTestAccount(BatchTestRunner runner, string resourceGroupName, string accountName)
        {
            runner.BatchManagementClient.BatchAccount.Delete(resourceGroupName, accountName);
            runner.ResourceManagementClient.ResourceGroups.Delete(resourceGroupName);
        }

        /// <summary>
        /// Creates a test pool for use in Scenario tests.
        /// </summary>
        public static void CreateTestPool(
            BatchTestRunner runner,
            BatchAccountContext context,
            string poolId,
            int? targetDedicated,
            int? targetLowPriority,
            StartTask startTask = null,
            UpgradePolicy upgradePolicy = null)
        {
            PSStartTask psStartTask = null;
            if (startTask != null)
            {
                psStartTask = new PSStartTask(startTask);
            }

            PSUpgradePolicy psUpgradePolicy = null;
            if (upgradePolicy != null)
            {
                psUpgradePolicy = new PSUpgradePolicy(upgradePolicy);
            }

            PSVirtualMachineConfiguration virtualMachineConfiguration = new PSVirtualMachineConfiguration(new PSImageReference("offer", "publisher", "sku"), "node agent");

            NewPoolParameters parameters = new NewPoolParameters(context, poolId)
            {
                VirtualMachineSize = "standard_d2ds_v5",
                VirtualMachineConfiguration = virtualMachineConfiguration,
                TargetDedicatedComputeNodes = targetDedicated,
                TargetLowPriorityComputeNodes = targetLowPriority,
                UpgradePolicy = psUpgradePolicy,
                StartTask = psStartTask,
                InterComputeNodeCommunicationEnabled = true
            };

            CreatePoolIfNotExists(runner, parameters);
        }

        /// <summary>
        /// Creates a test pool for use in Scenario tests.
        /// </summary>
        public static void CreateTestPoolVirtualMachine(
            BatchTestRunner runner,
            BatchAccountContext context,
            string poolId,
            int? targetDedicated,
            int? targetLowPriority,
            StartTask startTask = null,
            UpgradePolicy upgradePolicy = null,
            PSNetworkConfiguration networkConfiguration = null,
            PSImageReference imageReference = null,
            string nodeAgentSkuId = null,
            int taskSlotsPerNode = 1,
            bool failIfPoolExists = false,
            IList<PSVMExtension> extensions = null)
        {
            PSStartTask psStartTask = null;
            if (startTask != null)
            {
                psStartTask = new PSStartTask(startTask);
            }

            PSUpgradePolicy psUpgradePolicy = null;
            if (upgradePolicy != null)
            {
                psUpgradePolicy = new PSUpgradePolicy(upgradePolicy);
            }
            PSNetworkConfiguration pSNetworkConfiguration = null;
            if(networkConfiguration != null)
            {
                pSNetworkConfiguration = networkConfiguration;
            }


            string vmSize = "STANDARD_D2DS_V5";
            string publisher = "canonical";
            string offer = "ubuntu-24_04-lts";
            string sku = "server";
            string nodeAgent = "batch.node.ubuntu 24.04";

            imageReference = imageReference ?? new PSImageReference(offer: offer, publisher: publisher, sku: sku);
            PSVirtualMachineConfiguration vmConfiguration = new PSVirtualMachineConfiguration(imageReference, nodeAgentSkuId ?? nodeAgent);
            vmConfiguration.NodePlacementConfiguration = new PSNodePlacementConfiguration(NodePlacementPolicyType.Zonal);
            if (extensions != null)
            {
                vmConfiguration.Extensions = extensions;
            }
            
            NewPoolParameters parameters = new NewPoolParameters(context, poolId)
            {
                VirtualMachineSize = vmSize,
                VirtualMachineConfiguration = vmConfiguration,
                TargetDedicatedComputeNodes = targetDedicated,
                TargetLowPriorityComputeNodes = targetLowPriority,
                UpgradePolicy = psUpgradePolicy,
                StartTask = psStartTask,
                TaskSlotsPerNode = taskSlotsPerNode,
                InterComputeNodeCommunicationEnabled = true,
                NetworkConfiguration = pSNetworkConfiguration
            };

            if (failIfPoolExists)
            {
                CreateNewPool(runner, parameters);
            }
            else
            {
                CreatePoolIfNotExists(runner, parameters);
            }
        }


        public static void CreatePoolIfNotExists(
            BatchTestRunner runner,
            NewPoolParameters poolParameters)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);
            CreatePoolIfNotExists(client, poolParameters, runner.DeletePoolAfterRecording);
        }

        internal static void CreatePoolIfNotExists(
            BatchClient client,
            NewPoolParameters poolParameters,
            Action<string> deletePoolAfterRecording)
        {
            try
            {
                client.CreatePool(poolParameters);
            }
            catch (BatchException e)
            {
                if (e.RequestInformation.BatchError.Code != "PoolExists")
                {
                    throw;
                }

                // The pool was already there, so it isn't this test's to delete.
                return;
            }

            deletePoolAfterRecording(poolParameters.PoolId);
        }

        /// <summary>
        /// Creates a pool that only this test uses. Fails, before creating anything, if a pool with the ID is already
        /// there, so the test never submits work to, resizes or deletes a pool it didn't create. The check doesn't keep
        /// the ID for the test: a create that gets a conflict (HTTP status 409, for example PoolExists) fails, and the
        /// pool is never deleted.
        /// </summary>
        public static void CreateNewPool(
            BatchTestRunner runner,
            NewPoolParameters poolParameters)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);
            CreateNewPool(client, poolParameters, runner.DeletePoolAfterRecording);
        }

        internal static void CreateNewPool(
            BatchClient client,
            NewPoolParameters poolParameters,
            Action<string> deletePoolAfterRecording)
        {
            string poolId = poolParameters.PoolId;
            ListPoolOptions options = new ListPoolOptions(poolParameters.Context)
            {
                Filter = $"id eq '{poolId}'"
            };
            if (client.ListPools(options).Any())
            {
                throw new InvalidOperationException(
                    $"A pool with the ID '{poolId}' is already there, so the test stops before creating anything. Delete that pool, or wait until it is deleted, and run the test again.");
            }

            try
            {
                client.CreatePool(poolParameters);
            }
            catch (BatchException e) when (e.RequestInformation?.HttpStatusCode == System.Net.HttpStatusCode.Conflict)
            {
                throw new InvalidOperationException(
                    $"Creating the pool '{poolId}' got a conflict, so a pool with that ID isn't this test's. The test stops without deleting it.");
            }
            catch (BatchException e) when (IsClientError(e.RequestInformation?.HttpStatusCode))
            {
                // The service turned the create down: there's no pool.
                throw;
            }
            catch
            {
                // A timeout, a lost answer or a server error leaves open whether the service made the pool. Its ID was
                // free, so it's deleted after recording if it's there.
                deletePoolAfterRecording(poolId);
                throw;
            }

            deletePoolAfterRecording(poolId);
        }

        // An HTTP status from 400 to 499: the service's answer that it didn't do what was asked
        private static bool IsClientError(System.Net.HttpStatusCode? status)
        {
            return status.HasValue && (int)status.Value >= 400 && (int)status.Value < 500;
        }

        /// <summary>
        /// Creates an MPI pool.
        /// </summary>
        public static void CreateMpiPoolIfNotExists(BatchTestRunner runner, BatchAccountContext context, int targetDedicated = 3)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);
            ListPoolOptions listOptions = new ListPoolOptions(context)
            {
                PoolId = MpiPoolId
            };

            try
            {
                client.ListPools(listOptions);
                return; // The call returned without throwing an exception, so the pool exists
            }
            catch (BatchException ex)
            {
                if (ex.RequestInformation == null || ex.RequestInformation.BatchError == null ||
                    ex.RequestInformation.BatchError.Code != BatchErrorCodeStrings.PoolNotFound)
                {
                    throw;
                }
                // We got the pool not found error, so continue and create the pool
            }

            CreateTestPoolVirtualMachine(runner, context, MpiPoolId, targetDedicated, targetLowPriority: 0);
        }

        public static void WaitForSteadyPoolAllocation(BatchTestRunner runner, BatchAccountContext context, string poolId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListPoolOptions options = new ListPoolOptions(context)
            {
                PoolId = poolId
            };

            DateTime timeout = DateTime.Now.Add(GetTimeout(TimeSpan.FromMinutes(5)));
            PSCloudPool pool = client.ListPools(options).First();
            while (pool.AllocationState != AllocationState.Steady)
            {
                if (DateTime.Now > timeout)
                {
                    throw new TimeoutException("Timed out waiting for steady allocation state");
                }
                Sleep(5000);
                pool = client.ListPools(options).First();
            }
        }

        /// <summary>
        /// Gets the number of pools under the specified account
        /// </summary>
        public static int GetPoolCount(BatchTestRunner runner, BatchAccountContext context)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListPoolOptions options = new ListPoolOptions(context);

            return client.ListPools(options).Count();
        }


        /// <summary>
        /// Deletes a pool used in a Scenario test.
        /// </summary>
        public static void DeletePool(BatchTestRunner runner, BatchAccountContext context, string poolId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            client.DeletePool(context, poolId);
        }

        /// <summary>
        /// Creates a test job schedule for use in Scenario tests.
        /// </summary>
        public static void CreateTestJobSchedule(BatchTestRunner runner, BatchAccountContext context, string jobScheduleId, TimeSpan? recurrenceInterval)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            PSJobSpecification jobSpecification = new PSJobSpecification();
            jobSpecification.PoolInformation = new PSPoolInformation();
            jobSpecification.PoolInformation.PoolId = SharedPool;
            PSSchedule schedule = new PSSchedule();
            if (recurrenceInterval != null)
            {
                schedule = new PSSchedule();
                schedule.RecurrenceInterval = recurrenceInterval;
            }

            NewJobScheduleParameters parameters = new NewJobScheduleParameters(context, jobScheduleId)
            {
                JobSpecification = jobSpecification,
                Schedule = schedule
            };

            client.CreateJobSchedule(parameters);
        }

        /// <summary>
        /// Creates a test job for use in Scenario tests.
        /// </summary>
        public static void CreateTestJob(BatchTestRunner runner, BatchAccountContext context, string jobId, string poolId = SharedPool)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            PSPoolInformation poolInfo = new PSPoolInformation();
            poolInfo.PoolId = poolId;

            NewJobParameters parameters = new NewJobParameters(context, jobId)
            {
                PoolInformation = poolInfo
            };

            client.CreateJob(parameters);
        }

        /// <summary>
        /// Waits for a recent job on a job schedule and returns its id. If a previous job is specified, this method waits until a new job is created.
        /// </summary>
        public static string WaitForRecentJob(BatchTestRunner runner, BatchAccountContext context, string jobScheduleId, string previousJob = null)
        {
            DateTime timeout = DateTime.Now.Add(GetTimeout(TimeSpan.FromMinutes(2)));
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListJobScheduleOptions options = new ListJobScheduleOptions(context)
            {
                JobScheduleId = jobScheduleId,
                Filter = null,
                MaxCount = Constants.DefaultMaxCount
            };
            PSCloudJobSchedule jobSchedule = client.ListJobSchedules(options).First();

            while (jobSchedule.ExecutionInformation.RecentJob == null || string.Equals(jobSchedule.ExecutionInformation.RecentJob.Id, previousJob, StringComparison.OrdinalIgnoreCase))
            {
                if (DateTime.Now > timeout)
                {
                    throw new TimeoutException("Timed out waiting for recent job");
                }
                Sleep(5000);
                jobSchedule = client.ListJobSchedules(options).First();
            }
            return jobSchedule.ExecutionInformation.RecentJob.Id;
        }

        /// <summary>
        /// Creates a test task for use in Scenario tests.
        /// </summary>
        public static void CreateTestTask(BatchTestRunner runner, BatchAccountContext context, string jobId, string taskId, string cmdLine = "cmd /c dir /s", int numInstances = 0)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            PSMultiInstanceSettings multiInstanceSettings = null;
            if (numInstances > 1)
            {
                multiInstanceSettings = new PSMultiInstanceSettings("/bin/bash -c 'echo coordinating'", numInstances);
            }

            NewTaskParameters parameters = new NewTaskParameters(context, jobId, null, taskId)
            {
                CommandLine = cmdLine,
                MultiInstanceSettings = multiInstanceSettings,
                UserIdentity = new PSUserIdentity(new PSAutoUserSpecification(AutoUserScope.Task, numInstances <= 1 ? ElevationLevel.Admin : ElevationLevel.NonAdmin))
            };

            client.CreateTask(parameters);
        }

        /// <summary>
        /// Waits for the specified task to complete
        /// </summary>
        public static void WaitForTaskCompletion(BatchTestRunner runner, BatchAccountContext context, string jobId, string taskId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListTaskOptions options = new ListTaskOptions(context, jobId, null)
            {
                TaskId = taskId
            };
            IEnumerable<PSCloudTask> tasks = client.ListTasks(options);

            // Save time by not waiting during playback scenarios
            if (HttpMockServer.Mode == HttpRecorderMode.Record)
            {
                TaskStateMonitor monitor = context.BatchOMClient.Utilities.CreateTaskStateMonitor();
                monitor.WaitAll(tasks.Select(t => t.omObject), TaskState.Completed, TimeSpan.FromMinutes(10), null);
            }
        }

        /// <summary>
        /// Waits for the job to complete
        /// </summary>
        public static PSCloudJob WaitForJobCompletion(BatchTestRunner runner, BatchAccountContext context, string jobId, string taskId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            PSCloudJob job = client.ListJobs(new ListJobOptions(context)).First(cloudJob => cloudJob.Id == jobId);

            DateTime timeout = DateTime.Now.AddMinutes(10);

            while (job.State != Azure.Batch.Common.JobState.Completed && DateTime.Now < timeout)
            {
                job = client.ListJobs(new ListJobOptions(context)).First(cloudJob => cloudJob.Id == jobId);

                TestMockSupport.Delay(20000);
            }
            
            return job;
        }

        /// <summary>
        /// Gets the id of the compute node that the specified task completed on. Returns null if the task isn't complete.
        /// </summary>
        public static string GetTaskComputeNodeId(BatchTestRunner runner, BatchAccountContext context, string jobId, string taskId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListTaskOptions options = new ListTaskOptions(context, jobId, null)
            {
                TaskId = taskId
            };
            PSCloudTask task = client.ListTasks(options).First();

            return task.ComputeNodeInformation == null ? null : task.ComputeNodeInformation.ComputeNodeId;
        }

        /// <summary>
        /// Deletes a job schedule used in a Scenario test.
        /// </summary>
        public static void DeleteJobSchedule(BatchTestRunner runner, BatchAccountContext context, string jobScheduleId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            client.DeleteJobSchedule(context, jobScheduleId);
        }

        /// <summary>
        /// Deletes a job used in a Scenario test.
        /// </summary>
        public static void DeleteJob(BatchTestRunner runner, BatchAccountContext context, string jobId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            client.DeleteJob(context, jobId);
        }

        /// <summary>
        /// Terminates a job
        /// </summary>
        public static void TerminateJob(BatchTestRunner runner, BatchAccountContext context, string jobId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            TerminateJobParameters parameters = new TerminateJobParameters(context, jobId, null);

            client.TerminateJob(parameters);
        }

        /// <summary>
        /// Gets the id of a compute node in the specified pool
        /// </summary>
        public static string GetComputeNodeId(BatchTestRunner runner, BatchAccountContext context, string poolId, int index = 0)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListComputeNodeOptions options = new ListComputeNodeOptions(context, poolId, null);
            List<PSComputeNode> computeNodes = client.ListComputeNodes(options).ToList();
            return computeNodes[index].Id;
        }

        /// <summary>
        /// Waits for a compute node to get to the idle state
        /// </summary>
        public static void WaitForIdleComputeNode(BatchTestRunner runner, BatchAccountContext context, string poolId, string computeNodeId)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ListComputeNodeOptions options = new ListComputeNodeOptions(context, poolId, null)
            {
                ComputeNodeId = computeNodeId,
                Select = "id,state"
            };

            DateTime timeout = DateTime.Now.Add(GetTimeout(TimeSpan.FromMinutes(10)));
            PSComputeNode computeNode = client.ListComputeNodes(options).First();
            while (computeNode.State != ComputeNodeState.Idle)
            {
                if (DateTime.Now > timeout)
                {
                    throw new TimeoutException("Timed out waiting for idle compute node");
                }

                Sleep(5000);
                computeNode = client.ListComputeNodes(options).First();
            }
        }

        /// <summary>
        /// Creates a compute node user for use in Scenario tests.
        /// </summary>
        public static void CreateComputeNodeUser(BatchTestRunner runner, BatchAccountContext context, string poolId, string computeNodeId, string computeNodeUserName)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            NewComputeNodeUserParameters parameters = new NewComputeNodeUserParameters(context, poolId, computeNodeId, null)
            {
                ComputeNodeUserName = computeNodeUserName,
                Password = "Password1234!",
            };

            client.CreateComputeNodeUser(parameters);
        }

        /// <summary>
        /// Deletes a compute node user for use in Scenario tests.
        /// </summary>
        public static void DeleteComputeNodeUser(BatchTestRunner runner, BatchAccountContext context, string poolId, string computeNodeId, string computeNodeUserName)
        {
            BatchClient client = new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient);

            ComputeNodeUserOperationParameters parameters = new ComputeNodeUserOperationParameters(context, poolId, computeNodeId, computeNodeUserName);

            client.DeleteComputeNodeUser(parameters);
        }

        /// <summary>
        /// Uploads an application package to Storage
        /// </summary>
        public static ApplicationPackage CreateApplicationPackage(BatchTestRunner runner, BatchAccountContext context, string applicationName, string version, string filePath)
        {
            ApplicationPackage applicationPackage = null;

            if (HttpMockServer.Mode == HttpRecorderMode.Record)
            {
                applicationPackage = CreateAndUploadApplicationPackage(
                    runner.BatchManagementClient,
                    context.ResourceGroupName,
                    context.AccountName,
                    applicationName,
                    version,
                    filePath);
            }

            return applicationPackage;
        }

        /// <summary>
        /// Creates an application package and uploads the file to the package's storage URL, which has a SAS. The error text
        /// and error code of either service can repeat the URL or part of its signature, so in any mode but playback (Record
        /// and None reach the services) an error here has only the operation, the error type and the HTTP status. In
        /// playback the error is passed on unchanged. Tests pass <paramref name="uploadFile"/> to fail the upload without a
        /// network call.
        /// </summary>
        internal static ApplicationPackage CreateAndUploadApplicationPackage(IBatchManagementClient client, string resourceGroupName, string accountName, string applicationName, string version, string filePath, Func<Uri, string, Task> uploadFile = null)
        {
            ApplicationPackage applicationPackage;
            try
            {
                applicationPackage = client.ApplicationPackage.Create(resourceGroupName, accountName, applicationName, version);
            }
            catch (Exception e) when (HttpMockServer.Mode != HttpRecorderMode.Playback)
            {
                throw ErrorWithoutServiceText("ApplicationPackage.Create", e);
            }

            try
            {
                Uri storageUrl = new Uri(applicationPackage.StorageUrl);
                Task.Run(() => (uploadFile ?? UploadToBlob)(storageUrl, filePath)).GetAwaiter().GetResult();
            }
            catch (Exception e) when (HttpMockServer.Mode != HttpRecorderMode.Playback)
            {
                throw ErrorWithoutServiceText("CloudBlockBlob.UploadFromFileAsync", e);
            }

            return applicationPackage;
        }

        private static readonly Func<Uri, string, Task> UploadToBlob = (storageUrl, filePath) => new CloudBlockBlob(storageUrl).UploadFromFileAsync(filePath);

        // A new error without the caught one as its inner error: that error's message, error code and inner errors can have
        // the URL or part of it.
        private static InvalidOperationException ErrorWithoutServiceText(string operation, Exception error)
        {
            string status = "(none)";
            for (Exception e = error; e != null; e = e.InnerException)
            {
                if (e is Microsoft.Rest.Azure.CloudException cloudError && cloudError.Response != null)
                {
                    status = ((int)cloudError.Response.StatusCode).ToString();
                    break;
                }

                if (e is Microsoft.WindowsAzure.Storage.StorageException storageError && storageError.RequestInformation?.HttpStatusCode > 0)
                {
                    status = storageError.RequestInformation.HttpStatusCode.ToString();
                    break;
                }
            }

            return new InvalidOperationException($"{operation} failed with {error.GetType().Name}: HTTP status {status}.");
        }

        /// <summary>
        /// Deletes an application used in a Scenario test.
        /// </summary>
        public static void DeleteApplication(BatchTestRunner runner, BatchAccountContext context, string applicationName)
        {
            DeleteApplication(new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient), context.ResourceGroupName, context.AccountName, applicationName);
        }

        /// <summary>
        /// Deletes an application package used in a Scenario test.
        /// </summary>
        public static void DeleteApplicationPackage(BatchTestRunner runner, BatchAccountContext context, string applicationName, string version)
        {
            DeleteApplicationPackage(new BatchClient(runner.BatchManagementClient, runner.ResourceManagementClient), context.ResourceGroupName, context.AccountName, applicationName, version);
        }

        // An application or package that isn't there counts as deleted. In any mode but playback, a failed delete gives only
        // the operation, the error type and the HTTP status, as the create and the upload do: its error can repeat the
        // service's text too.
        internal static void DeleteApplication(BatchClient client, string resourceGroupName, string accountName, string applicationName)
        {
            try
            {
                client.DeleteApplication(resourceGroupName, accountName, applicationName);
            }
            catch (Exception e) when (IsNotFound(e))
            {
            }
            catch (Exception e) when (HttpMockServer.Mode != HttpRecorderMode.Playback)
            {
                throw ErrorWithoutServiceText("Application.Delete", e);
            }
        }

        internal static void DeleteApplicationPackage(BatchClient client, string resourceGroupName, string accountName, string applicationName, string version)
        {
            try
            {
                client.DeleteApplicationPackage(resourceGroupName, accountName, applicationName, version);
            }
            catch (Exception e) when (IsNotFound(e))
            {
            }
            catch (Exception e) when (HttpMockServer.Mode != HttpRecorderMode.Playback)
            {
                throw ErrorWithoutServiceText("ApplicationPackage.Delete", e);
            }
        }

        // A pool that isn't there, or is being deleted already, counts as deleted, as in BatchTestRunner.Dispose. Its error
        // comes from the Batch service, which doesn't send the package's upload URL, so other errors go on unchanged.
        internal static void DeletePoolIfExists(BatchClient client, BatchAccountContext context, string poolId)
        {
            try
            {
                client.DeletePool(context, poolId);
            }
            catch (BatchException e) when (e.RequestInformation?.BatchError?.Code == BatchErrorCodeStrings.PoolNotFound
                || e.RequestInformation?.BatchError?.Code == BatchErrorCodeStrings.PoolBeingDeleted)
            {
            }
        }

        /// <summary>
        /// Runs each clean-up step, also after one fails, and then throws the first failure, if any.
        /// </summary>
        public static void CleanUp(params Action[] steps)
        {
            Exception firstFailure = null;
            foreach (Action step in steps)
            {
                try
                {
                    step();
                }
                catch (Exception e)
                {
                    firstFailure = firstFailure ?? e;
                }
            }

            if (firstFailure != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstFailure).Throw();
            }
        }

        private static bool IsNotFound(Exception error)
        {
            for (Exception e = error; e != null; e = e.InnerException)
            {
                if (e is Microsoft.Rest.Azure.CloudException cloudError && cloudError.Response != null)
                {
                    return cloudError.Response.StatusCode == System.Net.HttpStatusCode.NotFound;
                }
            }

            return false;
        }

        /// <summary>
        /// Creates an application package and uploads the file to it, for a test that deletes the package and its
        /// application when it ends. Fails, before creating anything, if the application is already there. The check
        /// doesn't keep the name for the test: a create that gets a conflict (HTTP status 409) fails and deletes nothing.
        /// Does nothing in playback, where the script's calls come from the recording; in None mode BatchTestRunner
        /// doesn't load the Batch account, so the test runs in Record or Playback mode only. The service's text can repeat
        /// the package's storage URL, which has a SAS: if a step fails, this throws an error with only the step, the
        /// error type and the HTTP status. Before that, after a create whose result isn't clear (a timeout, a lost
        /// answer or a server error) or a failed upload, it attempts to delete the version and the application by ID.
        /// </summary>
        public static void CreateNewApplicationPackage(BatchTestRunner runner, BatchAccountContext context, string applicationName, string version, string filePath)
        {
            if (HttpMockServer.Mode == HttpRecorderMode.Playback)
            {
                return;
            }

            if (HttpMockServer.Mode != HttpRecorderMode.Record)
            {
                throw new InvalidOperationException("This test runs in Record or Playback mode only, not in None mode.");
            }

            CreateNewApplicationPackage(runner.BatchManagementClient, context.ResourceGroupName, context.AccountName, applicationName, version, filePath, UploadFile);
        }

        internal static void CreateNewApplicationPackage(
            IBatchManagementClient client,
            string resourceGroupName,
            string accountName,
            string applicationName,
            string version,
            string filePath,
            Action<Uri, string> uploadFile)
        {
            bool applicationIsThere;
            try
            {
                client.Application.Get(resourceGroupName, accountName, applicationName);
                applicationIsThere = true;
            }
            catch (Exception e) when (StatusOf(e) == 404)
            {
                applicationIsThere = false;
            }
            catch (Exception e)
            {
                throw ErrorWithStatusOnly("Application.Get", e);
            }

            if (applicationIsThere)
            {
                throw new InvalidOperationException(
                    $"An application with the name '{applicationName}' is already there, so the test stops before creating anything. Delete that application and run the test again.");
            }

            ApplicationPackage applicationPackage;
            try
            {
                applicationPackage = client.ApplicationPackage.Create(resourceGroupName, accountName, applicationName, version);
            }
            catch (Exception e) when (StatusOf(e) == 409)
            {
                throw new InvalidOperationException(
                    $"Creating version '{version}' of the application '{applicationName}' got a conflict, so it isn't this test's. The test stops without deleting anything.");
            }
            catch (Exception e) when (StatusOf(e) is int status && status >= 400 && status < 500)
            {
                // The service turned the create down: there's nothing to delete.
                throw ErrorWithStatusOnly("ApplicationPackage.Create", e);
            }
            catch (Exception e)
            {
                // A timeout, a lost answer or a server error leaves open whether the service made the package and the
                // application, whose name was free.
                throw DeleteAfterFailure(client, resourceGroupName, accountName, applicationName, version, ErrorWithStatusOnly("ApplicationPackage.Create", e));
            }

            try
            {
                uploadFile(new Uri(applicationPackage.StorageUrl), filePath);
            }
            catch (Exception e)
            {
                throw DeleteAfterFailure(client, resourceGroupName, accountName, applicationName, version, ErrorWithStatusOnly("The upload of the package file", e));
            }
        }

        // Deletes the package and the application, each on its own, and returns the error to throw.
        private static InvalidOperationException DeleteAfterFailure(
            IBatchManagementClient client,
            string resourceGroupName,
            string accountName,
            string applicationName,
            string version,
            InvalidOperationException error)
        {
            bool packageDeleted = DeleteForCleanUp(() => client.ApplicationPackage.Delete(resourceGroupName, accountName, applicationName, version));
            bool applicationDeleted = DeleteForCleanUp(() => client.Application.Delete(resourceGroupName, accountName, applicationName));
            if (packageDeleted && applicationDeleted)
            {
                return error;
            }

            return new InvalidOperationException(
                $"{error.Message} Deleting the version '{version}' and the application '{applicationName}' failed too, so they may be there. " +
                "Delete them by hand only if you can confirm this run created them; otherwise leave them.");
        }

        // A delete that finds nothing (HTTP 404) counts as done.
        private static bool DeleteForCleanUp(Action delete)
        {
            try
            {
                delete();
                return true;
            }
            catch (Exception e) when (StatusOf(e) == 404)
            {
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The HTTP status of the service's answer in an error from Resource Manager or Storage, or null
        private static int? StatusOf(Exception error)
        {
            for (Exception e = error; e != null; e = e.InnerException)
            {
                if (e is Microsoft.Rest.Azure.CloudException cloudError && cloudError.Response != null)
                {
                    return (int)cloudError.Response.StatusCode;
                }

                if (e is Microsoft.WindowsAzure.Storage.StorageException storageError && storageError.RequestInformation?.HttpStatusCode > 0)
                {
                    return storageError.RequestInformation.HttpStatusCode;
                }
            }

            return null;
        }

        // A new error, without the caught one as its inner error: the service's text, its error code too, can repeat the
        // storage URL or part of its signature.
        private static InvalidOperationException ErrorWithStatusOnly(string step, Exception error)
        {
            Exception shown = error is AggregateException aggregate && aggregate.InnerExceptions.Count == 1 ? aggregate.InnerException : error;
            string status = StatusOf(error)?.ToString() ?? "(none)";
            return new InvalidOperationException($"{step} failed with {shown.GetType().Name}: HTTP status {status}.");
        }

        private static void UploadFile(Uri storageUrl, string filePath)
        {
            CloudBlockBlob blob = new CloudBlockBlob(storageUrl);
#if NETSTANDARD
            Task.Run(() => blob.UploadFromFileAsync(filePath)).Wait();
#else
            blob.UploadFromFile(filePath, FileMode.Open);
#endif
        }

        /// <summary>
        /// Sleep method used for Scenario Tests. Only sleep when recording.
        /// </summary>
        private static void Sleep(int milliseconds)
        {
            if (HttpMockServer.Mode == HttpRecorderMode.Record)
            {
                Thread.Sleep(milliseconds);
            }
        }

        private static TimeSpan GetTimeout(TimeSpan timeout)
        {
            if (HttpMockServer.Mode == HttpRecorderMode.Playback)
            {
                return TimeSpan.FromHours(3);
            }

            return timeout;
        }
    }
}
