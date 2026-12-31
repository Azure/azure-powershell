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
using RequestContext = Azure.RequestContext;
using Response = Azure.Response;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class BatchClient
    {
        /// <summary>
        /// Lists the compute node extensions matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for compute node extensions.</param>
        /// <returns>The compute node extensions matching the specified filter options.</returns>
        public IEnumerable<PSNodeVMExtension> ListComputeNodeExtension(ListComputeNodeExtensionParameters options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            string poolId = options.Pool == null ? options.PoolId : options.Pool.Id;
            if (string.IsNullOrEmpty(poolId))
            {
                throw new ArgumentNullException("options.PoolId");
            }

            string nodeId = options.ComputeNodeId;
            if (string.IsNullOrEmpty(options.ComputeNodeId))
            {
                throw new ArgumentNullException("options.ComputeNodeId");
            }

            PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;

            string extensionName = options.ExtensionName;
            if (!string.IsNullOrEmpty(options.ExtensionName))
            {
                // Get the single compute node extension matching the specified id.
                return GetExtensionByName(poolId, nodeId, extensionName, poolOperations, options);
            }
            else
            {
                // List compute nodes on the specified pool and compute node.
                return ListExtensions(poolId, nodeId, poolOperations, options);
            }
        }

        /// <summary>
        /// Does the same as <see cref="ListComputeNodeExtension"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options to use when querying for compute node extensions.</param>
        /// <param name="stopToken">Ends each call when the cmdlet is stopped.</param>
        /// <returns>The compute node extensions matching the specified filter options.</returns>
        internal IEnumerable<PSNodeVMExtension> ListComputeNodeExtensionThroughTrack2(ListComputeNodeExtensionParameters options, CancellationToken stopToken)
        {
            string poolId = options.Pool == null ? options.PoolId : options.Pool.Id;
            if (string.IsNullOrEmpty(poolId))
            {
                throw new ArgumentNullException("options.PoolId");
            }

            string nodeId = options.ComputeNodeId;
            if (string.IsNullOrEmpty(nodeId))
            {
                throw new ArgumentNullException("options.ComputeNodeId");
            }

            T2.BatchClient client = options.Context.Track2Client;
            string extensionName = options.ExtensionName;
            if (!string.IsNullOrEmpty(extensionName))
            {
                WriteVerbose(string.Format(Resources.GetComputeNodeExtensionByName, extensionName, nodeId, poolId));
                IList<string> select = Track2Lists.ToClauseList(options.Select);
                RequestContext call = new RequestContext { CancellationToken = stopToken };
                Response answer = Track2Errors.Call(() => client.GetNodeExtension(poolId, nodeId, extensionName, null, null, select, call));
                return new[] { Track2ModelMapper.ToPS(Track2ModelMapper.ReadAsTrack1<T1P.NodeVMExtension>(answer, hasExtensionSettings: true)) };
            }

            WriteVerbose(string.Format(Resources.GetComputeNodeExtensions, poolId, nodeId));
            // -Select isn't sent for a list, as with Track 1.
            return Track2Lists.WithMaxCount(
                Track2ModelMapper.ReadAsTrack1<T2.BatchNodeVMExtension, T1P.NodeVMExtension>(
                    client.GetNodeExtensions(poolId, nodeId, cancellationToken: stopToken), hasExtensionSettings: true),
                Track2ModelMapper.ToPS,
                options.MaxCount,
                () => WriteMaxCount(options.MaxCount));
        }

        private IEnumerable<PSNodeVMExtension> GetExtensionByName(string poolId, string nodeId, string extensionName, PoolOperations poolOperations, ListComputeNodeExtensionParameters options)
        {
            WriteVerbose(string.Format(Resources.GetComputeNodeExtensionByName, extensionName, nodeId, poolId));

            ODATADetailLevel getDetailLevel = new ODATADetailLevel(selectClause: options.Select);
            NodeVMExtension extension = poolOperations.GetComputeNodeExtension(poolId, nodeId, extensionName, detailLevel: getDetailLevel, additionalBehaviors: options.AdditionalBehaviors);
            PSNodeVMExtension psExtension = new PSNodeVMExtension(extension);

            return new PSNodeVMExtension[] { psExtension };
        }

        private IEnumerable<PSNodeVMExtension> ListExtensions(string poolId, string nodeId, PoolOperations poolOperations, ListComputeNodeExtensionParameters options)
        {
            WriteVerbose(string.Format(Resources.GetComputeNodeExtensions, poolId, nodeId));

            IPagedEnumerable<NodeVMExtension> extensions = poolOperations.ListComputeNodeExtensions(poolId, nodeId, options.AdditionalBehaviors);
            return PSPagedEnumerable<PSNodeVMExtension, NodeVMExtension>.CreateWithMaxCount
            (
                extensions,
                e => { return new PSNodeVMExtension(e); },
                options.MaxCount,
                () => WriteMaxCount(options.MaxCount)
            );
        }
    }
}
