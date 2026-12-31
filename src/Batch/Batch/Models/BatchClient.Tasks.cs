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
using Microsoft.Azure.Commands.Batch.Properties;
using Microsoft.Azure.Commands.Batch.Track2;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class BatchClient
    {
        /// <summary>
        /// Lists the tasks matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for tasks.</param>
        /// <returns>The tasks matching the specified filter options.</returns>
        public IEnumerable<PSCloudTask> ListTasks(ListTaskOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            // Get the single task matching the specified id
            if (!string.IsNullOrEmpty(options.TaskId))
            {
                WriteVerbose(string.Format(Resources.GetTaskById, options.TaskId, options.JobId));
                JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
                ODATADetailLevel getDetailLevel = new ODATADetailLevel(selectClause: options.Select, expandClause: options.Expand);
                CloudTask task = jobOperations.GetTask(options.JobId, options.TaskId, detailLevel: getDetailLevel, additionalBehaviors: options.AdditionalBehaviors);
                PSCloudTask psTask = new PSCloudTask(task);
                return new PSCloudTask[] { psTask };
            }
            // List tasks using the specified filter
            else
            {
                string jobId = options.Job == null ? options.JobId : options.Job.Id;
                string verboseLogString = null;
                ODATADetailLevel listDetailLevel = new ODATADetailLevel(selectClause: options.Select, expandClause: options.Expand);
                if (!string.IsNullOrEmpty(options.Filter))
                {
                    verboseLogString = string.Format(Resources.GetTaskByOData, jobId);
                    listDetailLevel.FilterClause = options.Filter;
                }
                else
                {
                    verboseLogString = string.Format(Resources.GetTaskNoFilter, jobId);
                }
                WriteVerbose(verboseLogString);

                IPagedEnumerable<CloudTask> tasks = null;
                if (options.Job != null)
                {
                    tasks = options.Job.omObject.ListTasks(listDetailLevel, options.AdditionalBehaviors);
                }
                else
                {
                    JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
                    tasks = jobOperations.ListTasks(options.JobId, listDetailLevel, options.AdditionalBehaviors);
                }
                Func<CloudTask, PSCloudTask> mappingFunction = t => { return new PSCloudTask(t); };
                return PSPagedEnumerable<PSCloudTask, CloudTask>.CreateWithMaxCount(
                    tasks, mappingFunction, options.MaxCount, () => WriteMaxCount(options.MaxCount));
            }
        }

        /// <summary>
        /// Does the same as <see cref="ListTasks"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet, with the ID
        /// of the job or with a job that Track 2 read.
        /// </summary>
        /// <param name="options">The options to use when querying for tasks.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal IEnumerable<PSCloudTask> ListTasksThroughTrack2(ListTaskOptions options, CancellationToken stopToken)
        {
            IList<string> select = Track2Lists.ToClauseList(options.Select);
            IList<string> expand = Track2Lists.ToClauseList(options.Expand);
            JobOperationParameters job = options.JobById;
            Track2Owner owner;
            if (!string.IsNullOrEmpty(options.TaskId))
            {
                WriteVerbose(string.Format(Resources.GetTaskById, options.TaskId, job.JobId));
                owner = job.Track2Owner ?? new Track2Owner(job.Context);
                T1P.CloudTask task = Track2WithTrack1Json.Read<T1P.CloudTask>(
                    call => owner.Client.GetTask(job.JobId, options.TaskId, null, null, null, select, expand, call), stopToken);
                return new[] { ToPSCloudTask(task, owner, job.JobId) };
            }

            string filter = string.IsNullOrEmpty(options.Filter) ? null : options.Filter;
            WriteVerbose(string.Format(filter == null ? Resources.GetTaskNoFilter : Resources.GetTaskByOData, job.JobId));
            owner = job.Track2Owner ?? new Track2Owner(job.Context);
            return Track2Lists.WithMaxCount(
                Track2WithTrack1Json.List<T1P.CloudTask>(
                    call => owner.Client.GetTasks(job.JobId, null, null, null, filter, select, expand, call), stopToken),
                task => ToPSCloudTask(task, owner, job.JobId), options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        private static PSCloudTask ToPSCloudTask(T1P.CloudTask task, Track2Owner owner, string jobId)
        {
            return new PSCloudTask(owner.ToTrack1<T1P.CloudTask, CloudTask>(jobId, task), owner, jobId);
        }

        /// <summary>
        /// Get task counts for the specified job.
        /// </summary>
        /// <param name="options">Options for GetTaskCounts().</param>
        /// <returns>The task counts for the specified job.</returns>
        public PSTaskCounts GetTaskCounts(GetTaskCountsOptions options)
        {
            return new PSTaskCounts(GetTaskCountsResult(options).TaskCounts);
        }

        /// <summary>
        /// Get task slot counts for the specified job.
        /// </summary>
        /// <param name="options">Options for GetTaskSlotCounts().</param>
        /// <returns>The task slot counts for the specified job.</returns>
        public PSTaskSlotCounts GetTaskSlotCounts(GetTaskCountsOptions options)
        {
            return new PSTaskSlotCounts(GetTaskCountsResult(options).TaskSlotCounts);
        }

        /// <summary>
        /// Get task count results for the specified job.
        /// </summary>
        /// <param name="options">Options for GetTaskCountsResult().</param>
        /// <returns>The task count results for the specified job.</returns>
        internal TaskCountsResult GetTaskCountsResult(GetTaskCountsOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            string jobId = options.Job == null ? options.JobId : options.Job.Id;

            if (string.IsNullOrWhiteSpace(jobId))
            {
                throw new ArgumentNullException("jobId");
            }

            WriteVerbose(string.Format(Resources.GetTaskCounts, jobId));

            JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
            return jobOperations.GetJobTaskCounts(jobId, options.AdditionalBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="GetTaskCounts"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options that say which job.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal PSTaskCounts GetTaskCountsThroughTrack2(GetTaskCountsOptions options, CancellationToken stopToken)
        {
            return Track2ModelMapper.ToPS(GetTaskCountsResultThroughTrack2(options, stopToken).TaskCounts);
        }

        /// <summary>
        /// Does the same as <see cref="GetTaskSlotCounts"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options that say which job.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal PSTaskSlotCounts GetTaskSlotCountsThroughTrack2(GetTaskCountsOptions options, CancellationToken stopToken)
        {
            return Track2ModelMapper.ToPS(GetTaskCountsResultThroughTrack2(options, stopToken).TaskSlotCounts);
        }

        private T2.BatchTaskCountsResult GetTaskCountsResultThroughTrack2(GetTaskCountsOptions options, CancellationToken stopToken)
        {
            string jobId = options.Job == null ? options.JobId : options.Job.Id;

            if (string.IsNullOrWhiteSpace(jobId))
            {
                throw new ArgumentNullException("jobId");
            }

            WriteVerbose(string.Format(Resources.GetTaskCounts, jobId));
            T2.BatchClient client = options.Context.Track2Client;
            return Track2Errors.Call(() => client.GetJobTaskCounts(jobId, cancellationToken: stopToken)).Value;
        }

        /// <summary>
        /// Creates a new task.
        /// </summary>
        /// <param name="parameters">The parameters to use when creating the task.</param>
        public void CreateTask(NewTaskParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            CloudTask task = ToCloudTask(parameters);

            WriteVerbose(string.Format(Resources.CreatingTask, parameters.TaskId));
            if (parameters.Job != null)
            {
                parameters.Job.omObject.AddTask(task, parameters.AdditionalBehaviors);
            }
            else
            {
                JobOperations jobOperations = parameters.Context.BatchOMClient.JobOperations;
                jobOperations.AddTask(parameters.JobId, task, parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Does the same as <see cref="CreateTask"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet, with the
        /// ID of the job or with a job that Track 2 read.
        /// </summary>
        /// <param name="parameters">The parameters to use when creating the task.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void CreateTaskThroughTrack2(NewTaskParameters parameters, CancellationToken stopToken)
        {
            CloudTask task = ToCloudTask(parameters);

            WriteVerbose(string.Format(Resources.CreatingTask, parameters.TaskId));
            JobOperationParameters job = parameters.JobById;
            T2.BatchClient client = job.Track2Client;
            T2.BatchTaskCreateOptions options = Track2ModelMapper.ToTrack2(task);
            Track2ModelMapper.FreezeTrack1Settings(task);
            Track2Errors.Call(() => client.CreateTask(job.JobId, options, cancellationToken: stopToken));
        }

        private static CloudTask ToCloudTask(NewTaskParameters parameters)
        {
            CloudTask task = new CloudTask(parameters.TaskId, parameters.CommandLine);
            task.DisplayName = parameters.DisplayName;

            if (parameters.AuthenticationTokenSettings != null)
            {
                task.AuthenticationTokenSettings = parameters.AuthenticationTokenSettings.omObject;
            }

            if (parameters.UserIdentity != null)
            {
                task.UserIdentity = parameters.UserIdentity.omObject;
            }

            if (parameters.EnvironmentSettings != null)
            {
                task.EnvironmentSettings = new List<EnvironmentSetting>();
                foreach (DictionaryEntry d in parameters.EnvironmentSettings)
                {
                    EnvironmentSetting setting = new EnvironmentSetting(d.Key.ToString(), d.Value?.ToString());
                    task.EnvironmentSettings.Add(setting);
                }
            }

            if (parameters.ResourceFiles != null)
            {
                task.ResourceFiles = parameters.ResourceFiles.Select(file => file.omObject).ToList();
            }

            if (parameters.AffinityInformation != null)
            {
                task.AffinityInformation = parameters.AffinityInformation.omObject;
            }

            if (parameters.Constraints != null)
            {
                task.Constraints = parameters.Constraints.omObject;
            }

            if (parameters.DependsOn != null)
            {
                task.DependsOn = parameters.DependsOn;
            }

            if (parameters.MultiInstanceSettings != null)
            {
                Utils.Utils.MultiInstanceSettingsSyncCollections(parameters.MultiInstanceSettings);
                task.MultiInstanceSettings = parameters.MultiInstanceSettings.omObject;
            }

            if (parameters.ApplicationPackageReferences != null)
            {
                task.ApplicationPackageReferences = parameters.ApplicationPackageReferences.ToList().ConvertAll(apr => apr.omObject);
            }

            if (parameters.ExitConditions != null)
            {
                Utils.Utils.ExitConditionsSyncCollections(parameters.ExitConditions);
                task.ExitConditions = parameters.ExitConditions.omObject;
            }

            if (parameters.OutputFiles != null)
            {
                task.OutputFiles = parameters.OutputFiles.ToList().ConvertAll(outputFile => outputFile.omObject);
            }

            Utils.Utils.TaskContainerSettingsSyncCollections(parameters.ContainerSettings);
            task.ContainerSettings = parameters.ContainerSettings?.omObject;

            return task;
        }

        /// <summary>
        /// Adds a collection of tasks
        /// </summary>
        /// <param name="parameters">The parameters to use when creating the tasks.</param>
        public void AddTaskCollection(NewBulkTaskParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            IEnumerable<CloudTask> taskCollection = parameters.Tasks.Select(ToCloudTask);

            JobOperations jobOperations = parameters.Context.BatchOMClient.JobOperations;
            string jobId = parameters.Job == null ? parameters.JobId : parameters.Job.Id;

            jobOperations.AddTask(jobId, taskCollection, additionalBehaviors: parameters.AdditionalBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="AddTaskCollection"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="parameters">The parameters to use when creating the tasks.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal void AddTaskCollectionThroughTrack2(NewBulkTaskParameters parameters, CancellationToken stopToken)
        {
            T2.BatchClient client = parameters.Context.Track2Client;
            string jobId = parameters.Job == null ? parameters.JobId : parameters.Job.Id;

            IEnumerable<CloudTask> tasks = parameters.Tasks.Select(task =>
            {
                stopToken.ThrowIfCancellationRequested();
                return ToCloudTask(task);
            });
            Track2TaskCollection.Add(client, jobId, tasks, stopToken);
        }

        private static CloudTask ToCloudTask(PSCloudTask task)
        {
            Utils.Utils.CloudTaskSyncCollections(task);
            return task.omObject;
        }

        /// <summary>
        /// Commits changes to a PSCloudTask object to the Batch Service.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="task">The PSCloudTask object representing the task to update.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void UpdateTask(BatchAccountContext context, PSCloudTask task, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (task == null)
            {
                throw new ArgumentNullException("task");
            }

            WriteVerbose(string.Format(Resources.UpdatingTask, task.Id));

            task.omObject.Commit(additionBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="UpdateTask"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet, with a task
        /// that Track 2 read. Only the constraints go out. Without them, the service sets its defaults.
        /// </summary>
        /// <param name="task">The PSCloudTask object representing the task to update.</param>
        /// <param name="source">The task by its IDs.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void UpdateTaskThroughTrack2(PSCloudTask task, TaskOperationParameters source, CancellationToken stopToken)
        {
            WriteVerbose(string.Format(Resources.UpdatingTask, task.Id));

            Track2ModelMapper.FreezeTrack1Settings(task.omObject);
            T2.BatchTask changes = new T2.BatchTask { Constraints = Track2ModelMapper.ToTrack2(task.Constraints) };
            T2.BatchClient client = source.Track2Client;
            Track2Errors.Call(() => client.ReplaceTask(source.JobId, source.TaskId, changes, cancellationToken: stopToken));
        }

        /// <summary>
        /// Deletes the specified task.
        /// </summary>
        /// <param name="parameters">The parameters indicating which task to delete.</param>
        public void DeleteTask(TaskOperationParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            if (parameters.Task != null)
            {
                parameters.Task.omObject.Delete(parameters.AdditionalBehaviors);
            }
            else
            {
                JobOperations jobOperations = parameters.Context.BatchOMClient.JobOperations;
                jobOperations.DeleteTask(parameters.JobId, parameters.TaskId, parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Terminates the specified task.
        /// </summary>
        /// <param name="parameters">The parameters indicating which task to terminate.</param>
        public void TerminateTask(TaskOperationParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            WriteVerbose(string.Format(Resources.TerminateTask, parameters.Task == null ? parameters.TaskId : parameters.Task.Id));

            if (parameters.Task != null)
            {
                parameters.Task.omObject.Terminate(parameters.AdditionalBehaviors);
            }
            else
            {
                JobOperations jobOperations = parameters.Context.BatchOMClient.JobOperations;
                jobOperations.TerminateTask(parameters.JobId, parameters.TaskId, parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Lists the subtasks matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for subtasks.</param>
        /// <returns>The subtasks matching the specified filter options.</returns>
        public IEnumerable<PSSubtaskInformation> ListSubtasks(ListSubtaskOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            string taskId = options.Task == null ? options.TaskId : options.Task.Id;
            string verboseLogString = string.Format(Resources.GetSubtaskNoFilter, taskId);
            WriteVerbose(verboseLogString);

            IPagedEnumerable<SubtaskInformation> subtasks = null;
            if (options.Task != null)
            {
                subtasks = options.Task.omObject.ListSubtasks(additionalBehaviors: options.AdditionalBehaviors);
            }
            else
            {
                JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
                subtasks = jobOperations.ListSubtasks(options.JobId, options.TaskId, additionalBehaviors: options.AdditionalBehaviors);
            }
            Func<SubtaskInformation, PSSubtaskInformation> mappingFunction = s => { return new PSSubtaskInformation(s); };
            return PSPagedEnumerable<PSSubtaskInformation, SubtaskInformation>.CreateWithMaxCount(
                subtasks, mappingFunction, options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        /// <summary>
        /// Does the same as <see cref="ListSubtasks"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet, with
        /// the IDs of the job and the task, or a task that Track 2 read.
        /// </summary>
        /// <param name="options">The options that say which task, and how many subtasks.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal IEnumerable<PSSubtaskInformation> ListSubtasksThroughTrack2(ListSubtaskOptions options, CancellationToken stopToken)
        {
            TaskOperationParameters task = options.TaskById;
            WriteVerbose(string.Format(Resources.GetSubtaskNoFilter, task.TaskId));
            return Track2Lists.WithMaxCount(task.Track2Client.GetSubTasks(task.JobId, task.TaskId, cancellationToken: stopToken),
                Track2ModelMapper.ToPS, options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        /// <summary>
        /// Reactivates a task, allowing it to run again even if its retry count has been exhausted.
        /// </summary>
        /// <param name="parameters">The parameters indicating which task to reactivate.</param>
        public void ReactivateTask(TaskOperationParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            if (parameters.Task != null)
            {
                WriteVerbose(string.Format(Resources.ReactivateTask, parameters.Task.Id));
                parameters.Task.omObject.Reactivate(parameters.AdditionalBehaviors);
            }
            else
            {
                WriteVerbose(string.Format(Resources.ReactivateTask, parameters.TaskId));
                JobOperations jobOperations = parameters.Context.BatchOMClient.JobOperations;
                jobOperations.ReactivateTask(parameters.JobId, parameters.TaskId, parameters.AdditionalBehaviors);
            }
        }
    }
}
