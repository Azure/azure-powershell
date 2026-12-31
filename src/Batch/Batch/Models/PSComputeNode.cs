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
using Microsoft.Azure.Commands.Batch.Track2;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class PSComputeNode
    {
        private readonly ComputeNodeOperationParameters track2Source;

        /// <summary>
        /// A node that Track 2 (Azure.Compute.Batch) read. Its <paramref name="omObject"/> is the node that Track 1 makes from the
        /// same answer.
        /// </summary>
        internal PSComputeNode(ComputeNode omObject, Track2Owner owner, string poolId)
            : this(omObject)
        {
            this.track2Source = string.IsNullOrWhiteSpace(this.Id) ? null : new ComputeNodeOperationParameters(owner, poolId, this.Id);
        }

        /// <summary>
        /// This node by its IDs, for a call to Track 2 that goes to the node's owner. Null if the call has to go through Track 1:
        /// Track 1 read the node, -Select left out its ID, or KeyInUse of its context was changed. Track 1 has the error for the
        /// last two.
        /// </summary>
        internal ComputeNodeOperationParameters Track2Source => this.track2Source?.Track2Owner.IsClosed == false ? this.track2Source : null;
    }
}
