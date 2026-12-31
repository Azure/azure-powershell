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
using Microsoft.Azure.Commands.Batch.Models;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using Constants = Microsoft.Azure.Commands.Batch.Utils.Constants;

namespace Microsoft.Azure.Commands.Batch
{
    [Cmdlet("Get", ResourceManager.Common.AzureRMConstants.AzurePrefix + "BatchComputeNode", DefaultParameterSetName = Constants.ODataFilterParameterSet),OutputType(typeof(PSComputeNode))]
    public class GetBatchComputeNodeCommand : BatchObjectModelCmdletBase
    {
        // Batch refuses a name in -Select that the API version doesn't know. Only 2024-07-01.20.0 (Track 1) knows
        // certificateReferences, and only 2025-06-01 (Track 2) knows ipv6Address. PSComputeNode shows neither.
        private static readonly string[] SelectOnTrack1 = { "certificateReferences", "ipv6Address" };

        private int maxCount = Constants.DefaultMaxCount;

        [Parameter(Position = 0, ParameterSetName = Constants.IdParameterSet, Mandatory = true,
            ValueFromPipelineByPropertyName = true, HelpMessage = "The id of the pool.")]
        [Parameter(ParameterSetName = Constants.ODataFilterParameterSet, Mandatory = true,
            ValueFromPipelineByPropertyName = true)]
        [ValidateNotNullOrEmpty]
        public string PoolId { get; set; }

        [Parameter(Position = 1, ParameterSetName = Constants.IdParameterSet, ValueFromPipelineByPropertyName = true)]
        [ValidateNotNullOrEmpty]
        public string Id { get; set; }

        [Parameter(Position = 0, ParameterSetName = Constants.ParentObjectParameterSet, ValueFromPipeline = true)]
        [ValidateNotNullOrEmpty]
        public PSCloudPool Pool { get; set; }

        [Parameter(ParameterSetName = Constants.ODataFilterParameterSet)]
        [Parameter(ParameterSetName = Constants.ParentObjectParameterSet)]
        [ValidateNotNullOrEmpty]
        public string Filter { get; set; }

        [Parameter(ParameterSetName = Constants.ODataFilterParameterSet)]
        [Parameter(ParameterSetName = Constants.ParentObjectParameterSet)]
        public int MaxCount
        {
            get { return this.maxCount; }
            set { this.maxCount = value; }
        }

        [Parameter]
        [ValidateNotNullOrEmpty]
        public string Select { get; set; }

        protected override void ExecuteCmdletImpl()
        {
            ListComputeNodeOptions options = new ListComputeNodeOptions(this.BatchContext, this.PoolId, this.Pool, this.AdditionalBehaviors)
            {
                ComputeNodeId = this.Id,
                Filter = this.Filter,
                Select = this.Select,
                MaxCount = this.MaxCount
            };

            // Two things stay on Track 1. A pool read with -Select can be without its ID: Track 1 has the error for that. And the
            // names in SelectOnTrack1: Batch still accepts certificateReferences then, and still refuses ipv6Address.
            bool onTrack2 = this.UseTrack2()
                && (this.Pool == null || this.Pool.Id != null)
                && this.Select?.Split(',').Any(name => SelectOnTrack1.Contains(name.Trim())) != true;
            IEnumerable<PSComputeNode> computeNodes = onTrack2
                ? BatchClient.ListComputeNodesThroughTrack2(options, this.StopToken)
                : BatchClient.ListComputeNodes(options);

            // The enumerator will internally query the service in chunks. Using WriteObject with the enumerate flag will enumerate
            // the entire collection first and then write the items out one by one in a single group.  Using foreach, we can take 
            // advantage of the enumerator's behavior and write output to the pipeline in bursts.
            foreach (PSComputeNode computeNode in computeNodes)
            {
                WriteObject(computeNode);
            }
        }
    }
}
