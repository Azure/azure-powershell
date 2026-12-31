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

using System.Collections;
using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Track2;
using System.Management.Automation;
using Constants = Microsoft.Azure.Commands.Batch.Utils.Constants;
using System.Collections.Generic;
using Microsoft.WindowsAzure.Commands.Common.CustomAttributes;

namespace Microsoft.Azure.Commands.Batch
{
    [Cmdlet("New", ResourceManager.Common.AzureRMConstants.AzurePrefix + "BatchJob"), OutputType(typeof(void))]
    public class NewBatchJobCommand : BatchObjectModelCmdletBase
    {
        [Parameter(Position = 0, Mandatory = true, ValueFromPipelineByPropertyName = true,
            HelpMessage = "The id of the job to create.")]
        [ValidateNotNullOrEmpty]
        public string Id { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        [Alias("CommonEnvironmentSetting")]
        public IDictionary CommonEnvironmentSettings { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public string DisplayName { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public PSJobConstraints Constraints { get; set; }

        [CmdletParameterBreakingChangeWithVersion("JobManagerTask", "18.0.0", "5.0.0", ChangeDescription = "The Batch service retired task authentication tokens on 30 September 2024, so the AuthenticationTokenSettings property of PSJobManagerTask is being deprecated.")]
        [Parameter]
        [ValidateNotNullOrEmpty]
        public PSJobManagerTask JobManagerTask { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public PSJobPreparationTask JobPreparationTask { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public PSJobReleaseTask JobReleaseTask { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public IDictionary Metadata { get; set; }

        [Parameter(Mandatory = true, HelpMessage = "The pool information for the job.")]
        [ValidateNotNullOrEmpty]
        public PSPoolInformation PoolInformation { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public int Priority { get; set; }

        [Parameter]
        public SwitchParameter UsesTaskDependencies { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public OnTaskFailure? OnTaskFailure { get; set; }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public OnAllTasksComplete? OnAllTasksComplete { get; set; }

        protected override void ExecuteCmdletImpl()
        {
            NewJobParameters parameters = new NewJobParameters(this.BatchContext, this.Id, this.AdditionalBehaviors)
            {
                CommonEnvironmentSettings = this.CommonEnvironmentSettings,
                DisplayName = this.DisplayName,
                Constraints = this.Constraints,
                JobManagerTask = this.JobManagerTask,
                JobPreparationTask = this.JobPreparationTask,
                JobReleaseTask = this.JobReleaseTask,
                Metadata = this.Metadata,
                PoolInformation = this.PoolInformation,
                Priority = this.Priority,
                UsesTaskDependencies = this.UsesTaskDependencies.IsPresent,
                OnAllTasksComplete = this.OnAllTasksComplete,
                OnTaskFailure = this.OnTaskFailure,
            };

            if (this.UseTrack2() && Track2ModelMapper.CanCreateJob(parameters))
            {
                BatchClient.CreateJobThroughTrack2(parameters, this.StopToken);
            }
            else
            {
                BatchClient.CreateJob(parameters);
            }
        }
    }
}
