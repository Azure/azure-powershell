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
using Microsoft.Azure.Commands.Batch.Properties;
using System;
using System.Collections.Generic;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public class RemoveComputeNodeParameters : BatchClientParametersBase
    {
        public RemoveComputeNodeParameters(BatchAccountContext context, string poolId, string[] computeNodeIds, PSComputeNode computeNode,
            IEnumerable<BatchClientBehavior> additionalBehaviors = null) : base(context, additionalBehaviors)
        {
            if ((string.IsNullOrWhiteSpace(poolId) || computeNodeIds == null) && computeNode == null)
            {
                throw new ArgumentNullException(Resources.NoComputeNode);
            }

            this.PoolId = poolId;
            this.ComputeNodeIds = computeNodeIds;
            this.ComputeNode = computeNode;
            ComputeNodeOperationParameters node = computeNode?.Track2Source;
            this.NodesById = computeNode == null ? this : node == null ? null : new RemoveComputeNodeParameters(node);
        }

        private RemoveComputeNodeParameters(ComputeNodeOperationParameters node) : base(node.Track2Owner)
        {
            this.PoolId = node.PoolId;
            this.ComputeNodeIds = new[] { node.ComputeNodeId };
            this.NodesById = this;
        }

        /// <summary>
        /// The id of the pool containing the compute nodes.
        /// </summary>
        public string PoolId { get; private set; }

        /// <summary>
        /// The ids of the compute nodes to remove.
        /// </summary>
        public string[] ComputeNodeIds { get; private set; }

        /// <summary>
        /// The PSComputeNode object representing the compute node to remove.
        /// </summary>
        public PSComputeNode ComputeNode { get; private set; }

        /// <summary>
        /// The nodes by their IDs, for a call to Track 2 (Azure.Compute.Batch) that goes to the owner of the node. Null if the call has
        /// to go through the Track 1 object inside <see cref="ComputeNode"/>.
        /// </summary>
        internal RemoveComputeNodeParameters NodesById { get; }

        /// <summary>
        /// Specifies when nodes may be removed from the pool.
        /// </summary>
        public ComputeNodeDeallocationOption? DeallocationOption { get; set; }

        /// <summary>
        /// Specifies the timeout for removal of compute nodes from the pool. The default value is 10 minutes. The minimum value is 5 minutes.
        /// </summary>
        public TimeSpan? ResizeTimeout { get; set; }
    }
}
