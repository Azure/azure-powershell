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
using System.Collections.Generic;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public class JobOperationParameters : BatchClientParametersBase
    {
        public JobOperationParameters(BatchAccountContext context, string jobId, PSCloudJob job,
            IEnumerable<BatchClientBehavior> additionalBehaviors = null) : base(context, additionalBehaviors)
        {
            if (string.IsNullOrWhiteSpace(jobId) && job == null)
            {
                throw new ArgumentNullException(Resources.NoJob);
            }

            this.JobId = jobId;
            this.Job = job;
            Track2Owner owner = job?.Track2Owner;
            this.JobById = job == null ? this : owner == null ? null : new JobOperationParameters(owner, job.Id);
        }

        private JobOperationParameters(Track2Owner owner, string jobId) : base(owner)
        {
            this.JobId = jobId;
            this.JobById = this;
        }

        /// <summary>
        /// The id of the job.
        /// </summary>
        public string JobId { get; private set; }

        /// <summary>
        /// The PSCloudJob object representing the target job.
        /// </summary>
        public PSCloudJob Job { get; private set; }

        /// <summary>
        /// The job by its ID, for a call to Track 2 (Azure.Compute.Batch) that goes to the owner of the job. Null if the call has to
        /// go through the Track 1 object inside <see cref="Job"/>.
        /// </summary>
        internal JobOperationParameters JobById { get; }
    }
}
