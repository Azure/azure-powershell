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

using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Track2;
using System.Management.Automation;
using Constants = Microsoft.Azure.Commands.Batch.Utils.Constants;
using Microsoft.WindowsAzure.Commands.Common.CustomAttributes;

namespace Microsoft.Azure.Commands.Batch
{
    [Cmdlet("Set", ResourceManager.Common.AzureRMConstants.AzurePrefix + "BatchPool"), OutputType(typeof(void))]
    public class SetBatchPoolCommand : BatchObjectModelCmdletBase
    {
        [Parameter(Position = 0, Mandatory = true, ValueFromPipeline = true,
            HelpMessage = "The PSCloudPool object with changes to commit to the Batch Service.")]
        [ValidateNotNullOrEmpty]
        public PSCloudPool Pool { get; set; }

        protected override void ExecuteCmdletImpl()
        {
            // Both go to the account that the pool was read from, whatever context this cmdlet has.
            Track2Owner owner = this.Pool?.Track2Owner;
            if (owner != null && this.UseTrack2())
            {
                this.BatchClient.UpdatePoolThroughTrack2(this.Pool, owner, this.StopToken);
            }
            else
            {
                this.BatchClient.UpdatePool(this.BatchContext, this.Pool, this.AdditionalBehaviors);
            }
        }
    }
}
