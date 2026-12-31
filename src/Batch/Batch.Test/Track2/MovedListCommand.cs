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

using Microsoft.Azure.Commands.Batch.Track2;
using System.Collections.Generic;
using System.Linq;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// Stands for the cmdlets that use Track 2, in the tests of what they have in common. It lists the node agent SKUs through the
    /// SDK that the test's context allows. It can't ask UseTrack2, which keeps a class outside our module on Track 1.
    /// </summary>
    internal sealed class MovedListCommand : BatchObjectModelCmdletBase
    {
        public string Filter { get; set; }

        public int MaxCount { get; set; }

        protected override void ExecuteCmdletImpl()
        {
            IEnumerable<string> skus = this.BatchContext.AllowsTrack2
                ? Track2Lists.WithMaxCount(
                    this.BatchContext.Track2Client.GetSupportedImages(filter: this.Filter, cancellationToken: this.StopToken),
                    image => image.NodeAgentSkuId, this.MaxCount)
                : this.BatchClient.ListSupportedImages(this.BatchContext, this.Filter, this.MaxCount).Select(image => image.NodeAgentSkuId);

            foreach (string sku in skus)
            {
                WriteObject(sku);
            }
        }
    }
}
