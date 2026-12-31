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
using System.Threading;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class BatchClient
    {
        /// <summary>
        /// Lists the job schedules matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for job schedules.</param>
        /// <returns>The workitems matching the specified filter options.</returns>
        public IEnumerable<PSCloudJobSchedule> ListJobSchedules(ListJobScheduleOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            // Get the single job schedule matching the specified id
            if (!string.IsNullOrWhiteSpace(options.JobScheduleId))
            {
                WriteVerbose(string.Format(Resources.GetJobScheduleById, options.JobScheduleId));
                JobScheduleOperations jobScheduleOperations = options.Context.BatchOMClient.JobScheduleOperations;
                ODATADetailLevel getDetailLevel = new ODATADetailLevel(selectClause: options.Select, expandClause: options.Expand);
                CloudJobSchedule jobSchedule = jobScheduleOperations.GetJobSchedule(options.JobScheduleId, detailLevel: getDetailLevel, additionalBehaviors: options.AdditionalBehaviors);
                PSCloudJobSchedule psJobSchedule = new PSCloudJobSchedule(jobSchedule);
                return new PSCloudJobSchedule[] { psJobSchedule };
            }
            // List job schedules using the specified filter
            else
            {
                string verboseLogString = null;
                ODATADetailLevel listDetailLevel = new ODATADetailLevel(selectClause: options.Select, expandClause: options.Expand);
                if (!string.IsNullOrEmpty(options.Filter))
                {
                    verboseLogString = Resources.GetJobScheduleByOData;
                    listDetailLevel.FilterClause = options.Filter;
                }
                else
                {
                    verboseLogString = Resources.GetJobScheduleNoFilter;
                }
                WriteVerbose(verboseLogString);

                JobScheduleOperations jobScheduleOperations = options.Context.BatchOMClient.JobScheduleOperations;
                IPagedEnumerable<CloudJobSchedule> workItems = jobScheduleOperations.ListJobSchedules(listDetailLevel, options.AdditionalBehaviors);
                Func<CloudJobSchedule, PSCloudJobSchedule> mappingFunction = j => { return new PSCloudJobSchedule(j); };
                return PSPagedEnumerable<PSCloudJobSchedule, CloudJobSchedule>.CreateWithMaxCount(
                    workItems, mappingFunction, options.MaxCount, () => WriteMaxCount(options.MaxCount));
            }
        }

        /// <summary>
        /// Does the same as <see cref="ListJobSchedules"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options to use when querying for job schedules.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal IEnumerable<PSCloudJobSchedule> ListJobSchedulesThroughTrack2(ListJobScheduleOptions options, CancellationToken stopToken)
        {
            IList<string> select = Track2Lists.ToClauseList(options.Select);
            IList<string> expand = Track2Lists.ToClauseList(options.Expand);
            Track2Owner owner;
            if (!string.IsNullOrWhiteSpace(options.JobScheduleId))
            {
                WriteVerbose(string.Format(Resources.GetJobScheduleById, options.JobScheduleId));
                owner = new Track2Owner(options.Context);
                T1P.CloudJobSchedule jobSchedule = Track2WithTrack1Json.Read<T1P.CloudJobSchedule>(
                    call => owner.Client.GetJobSchedule(options.JobScheduleId, null, null, null, select, expand, call), stopToken);
                return new[] { ToPSCloudJobSchedule(jobSchedule, owner) };
            }

            string filter = string.IsNullOrEmpty(options.Filter) ? null : options.Filter;
            WriteVerbose(filter == null ? Resources.GetJobScheduleNoFilter : Resources.GetJobScheduleByOData);
            owner = new Track2Owner(options.Context);
            return Track2Lists.WithMaxCount(
                Track2WithTrack1Json.List<T1P.CloudJobSchedule>(
                    call => owner.Client.GetJobSchedules(null, null, null, filter, select, expand, call), stopToken),
                jobSchedule => ToPSCloudJobSchedule(jobSchedule, owner), options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        private static PSCloudJobSchedule ToPSCloudJobSchedule(T1P.CloudJobSchedule jobSchedule, Track2Owner owner)
        {
            return new PSCloudJobSchedule(owner.ToTrack1<T1P.CloudJobSchedule, CloudJobSchedule>(jobSchedule), owner);
        }

        /// <summary>
        /// Creates a new job schedule.
        /// </summary>
        /// <param name="parameters">The parameters to use when creating the job schedule.</param>
        public void CreateJobSchedule(NewJobScheduleParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            JobScheduleOperations jobScheduleOperations = parameters.Context.BatchOMClient.JobScheduleOperations;
            CloudJobSchedule jobSchedule = jobScheduleOperations.CreateJobSchedule();

            jobSchedule.Id = parameters.JobScheduleId;
            jobSchedule.DisplayName = parameters.DisplayName;

            if (parameters.Schedule != null)
            {
                jobSchedule.Schedule = parameters.Schedule.omObject;
            }

            if (parameters.JobSpecification != null)
            {
                Utils.Utils.JobSpecificationSyncCollections(parameters.JobSpecification);
                jobSchedule.JobSpecification = parameters.JobSpecification.omObject;
            }

            if (parameters.Metadata != null)
            {
                jobSchedule.Metadata = new List<MetadataItem>();
                foreach (DictionaryEntry d in parameters.Metadata)
                {
                    MetadataItem metadata = new MetadataItem(d.Key.ToString(), d.Value?.ToString());
                    jobSchedule.Metadata.Add(metadata);
                }
            }
            WriteVerbose(string.Format(Resources.CreatingJobSchedule, parameters.JobScheduleId));
            jobSchedule.Commit(parameters.AdditionalBehaviors);
        }

        /// <summary>As with CloudJobSchedule.Commit, both the schedule and the job specification become read-only.</summary>
        internal void CreateJobScheduleThroughTrack2(NewJobScheduleParameters parameters, CancellationToken stopToken)
        {
            T2.BatchClient client = parameters.Context.Track2Client;
            T2.BatchJobScheduleCreateOptions schedule = Track2ModelMapper.ToTrack2(parameters);
            WriteVerbose(string.Format(Resources.CreatingJobSchedule, parameters.JobScheduleId));
            Track2ModelMapper.FreezeJobScheduleSettings(parameters);
            Track2Errors.Call(() => client.CreateJobSchedule(schedule, cancellationToken: stopToken));
        }

        /// <summary>
        /// Commits changes to a PSCloudJobSchedule object to the Batch Service.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="jobSchedule">The PSCloudJobSchedule object representing the job schedule to update.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void UpdateJobSchedule(BatchAccountContext context, PSCloudJobSchedule jobSchedule, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (jobSchedule == null)
            {
                throw new ArgumentNullException("jobSchedule");
            }

            WriteVerbose(string.Format(Resources.UpdatingJobSchedule, jobSchedule.Id));

            Utils.Utils.BoundJobScheduleSyncCollections(jobSchedule);
            jobSchedule.omObject.Commit(additionBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="UpdateJobSchedule"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet, with a
        /// job schedule that Track 2 read.
        /// </summary>
        /// <param name="jobSchedule">The PSCloudJobSchedule object representing the job schedule to update.</param>
        /// <param name="owner">The owner of the job schedule.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void UpdateJobScheduleThroughTrack2(PSCloudJobSchedule jobSchedule, Track2Owner owner, CancellationToken stopToken)
        {
            WriteVerbose(string.Format(Resources.UpdatingJobSchedule, jobSchedule.Id));

            Utils.Utils.BoundJobScheduleSyncCollections(jobSchedule);
            Track2WithTrack1Json.Save<T1P.JobScheduleUpdateParameter, T1P.JobScheduleUpdateOptions, T1P.JobScheduleUpdateHeaders>(
                jobSchedule.omObject.Commit, (body, call) => owner.Client.ReplaceJobSchedule(jobSchedule.Id, body, context: call), stopToken);
        }

        /// <summary>
        /// Deletes the specified job schedule.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="jobScheduleId">The id of the job schedule to delete.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void DeleteJobSchedule(BatchAccountContext context, string jobScheduleId, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (string.IsNullOrWhiteSpace(jobScheduleId))
            {
                throw new ArgumentNullException("jobScheduleId");
            }

            JobScheduleOperations jobScheduleOperations = context.BatchOMClient.JobScheduleOperations;
            jobScheduleOperations.DeleteJobSchedule(jobScheduleId, additionBehaviors);
        }

        /// <summary>
        /// Enables the specified job schedule.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="jobScheduleId">The id of the job schedule to enable.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void EnableJobSchedule(BatchAccountContext context, string jobScheduleId, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (string.IsNullOrWhiteSpace(jobScheduleId))
            {
                throw new ArgumentNullException("jobScheduleId");
            }

            WriteVerbose(string.Format(Resources.EnableJobSchedule, jobScheduleId));

            JobScheduleOperations jobScheduleOperations = context.BatchOMClient.JobScheduleOperations;
            jobScheduleOperations.EnableJobSchedule(jobScheduleId, additionBehaviors);
        }

        /// <summary>
        /// Disables the specified job schedule.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="jobScheduleId">The id of the job schedule to disable.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void DisableJobSchedule(BatchAccountContext context, string jobScheduleId, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (string.IsNullOrWhiteSpace(jobScheduleId))
            {
                throw new ArgumentNullException("jobScheduleId");
            }

            WriteVerbose(string.Format(Resources.DisableJobSchedule, jobScheduleId));

            JobScheduleOperations jobScheduleOperations = context.BatchOMClient.JobScheduleOperations;
            jobScheduleOperations.DisableJobSchedule(jobScheduleId, additionBehaviors);
        }

        /// <summary>
        /// Terminates the specified job schedule.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="jobScheduleId">The id of the job schedule to terminate.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void TerminateJobSchedule(BatchAccountContext context, string jobScheduleId, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (string.IsNullOrWhiteSpace(jobScheduleId))
            {
                throw new ArgumentNullException("jobScheduleId");
            }

            WriteVerbose(string.Format(Resources.TerminateJobSchedule, jobScheduleId));

            JobScheduleOperations jobScheduleOperations = context.BatchOMClient.JobScheduleOperations;
            jobScheduleOperations.TerminateJobSchedule(jobScheduleId, additionBehaviors);
        }
    }
}
