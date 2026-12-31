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
using Microsoft.Azure.Commands.Batch.Track2.Workarounds;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Threading;
using RequestContext = Azure.RequestContext;
using Response = Azure.Response;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;
using WaitUntil = Azure.WaitUntil;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class BatchClient
    {
        /// <summary>
        /// Lists the compute nodes matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for compute nodes.</param>
        /// <returns>The compute nodes matching the specified filter options.</returns>
        public IEnumerable<PSComputeNode> ListComputeNodes(ListComputeNodeOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            string poolId = options.Pool == null ? options.PoolId : options.Pool.Id;

            // Get the single compute node matching the specified id
            if (!string.IsNullOrEmpty(options.ComputeNodeId))
            {
                WriteVerbose(string.Format(Resources.GetComputeNodeById, options.ComputeNodeId, poolId));
                PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                ODATADetailLevel getDetailLevel = new ODATADetailLevel(selectClause: options.Select);
                ComputeNode computeNode = poolOperations.GetComputeNode(poolId, options.ComputeNodeId, detailLevel: getDetailLevel, additionalBehaviors: options.AdditionalBehaviors);
                PSComputeNode psComputeNode = new PSComputeNode(computeNode);
                return new PSComputeNode[] { psComputeNode };
            }
            // List compute nodes using the specified filter
            else
            {
                string verboseLogString = null;
                ODATADetailLevel listDetailLevel = new ODATADetailLevel(selectClause: options.Select);
                if (!string.IsNullOrEmpty(options.Filter))
                {
                    verboseLogString = string.Format(Resources.GetComputeNodeByOData, poolId);
                    listDetailLevel.FilterClause = options.Filter;
                }
                else
                {
                    verboseLogString = string.Format(Resources.GetComputeNodeNoFilter, poolId);
                }
                WriteVerbose(verboseLogString);

                PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                IPagedEnumerable<ComputeNode> computeNodes = poolOperations.ListComputeNodes(poolId, listDetailLevel, options.AdditionalBehaviors);
                return PSPagedEnumerable<PSComputeNode, ComputeNode>.CreateWithMaxCount
                (
                    computeNodes,
                    c => { return new PSComputeNode(c); },
                    options.MaxCount,
                    () => WriteMaxCount(options.MaxCount)
                );
            }
        }

        /// <summary>
        /// Does the same as <see cref="ListComputeNodes"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options to use when querying for compute nodes.</param>
        /// <param name="stopToken">Ends each call when the cmdlet is stopped.</param>
        /// <returns>The compute nodes matching the specified filter options.</returns>
        internal IEnumerable<PSComputeNode> ListComputeNodesThroughTrack2(ListComputeNodeOptions options, CancellationToken stopToken)
        {
            string poolId = options.Pool == null ? options.PoolId : options.Pool.Id;
            string nodeId = options.ComputeNodeId;
            IList<string> select = Track2Lists.ToClauseList(options.Select);
            Track2Owner owner;

            if (!string.IsNullOrEmpty(nodeId))
            {
                WriteVerbose(string.Format(Resources.GetComputeNodeById, nodeId, poolId));
                owner = new Track2Owner(options.Context);
                RequestContext call = new RequestContext { CancellationToken = stopToken };
                Response answer = Track2Errors.Call(() => owner.Client.GetNode(poolId, nodeId, null, null, select, call));
                return new[] { ToPSComputeNode(Track2ModelMapper.ReadAsTrack1<T1P.ComputeNode>(answer), owner, poolId) };
            }

            string filter = string.IsNullOrEmpty(options.Filter) ? null : options.Filter;
            WriteVerbose(string.Format(filter == null ? Resources.GetComputeNodeNoFilter : Resources.GetComputeNodeByOData, poolId));
            owner = new Track2Owner(options.Context);
            return Track2Lists.WithMaxCount(
                Track2ModelMapper.ReadAsTrack1<T2.BatchNode, T1P.ComputeNode>(
                    owner.Client.GetNodes(poolId, filter: filter, select: select, cancellationToken: stopToken)),
                node => ToPSComputeNode(node, owner, poolId),
                options.MaxCount,
                () => WriteMaxCount(options.MaxCount));
        }

        private static PSComputeNode ToPSComputeNode(T1P.ComputeNode node, Track2Owner owner, string poolId)
        {
            return new PSComputeNode(owner.ToTrack1<T1P.ComputeNode, ComputeNode>(poolId, node), owner, poolId);
        }

        /// <summary>
        /// Removes the specified compute nodes from the specified pool.
        /// </summary>
        /// <param name="parameters">The parameters specifying the pool and the compute nodes.</param>
        public void RemoveComputeNodesFromPool(RemoveComputeNodeParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            if (parameters.ComputeNode != null)
            {
                parameters.ComputeNode.omObject.RemoveFromPool(parameters.DeallocationOption, parameters.ResizeTimeout, parameters.AdditionalBehaviors);
            }
            else
            {
                PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
                poolOperations.RemoveFromPool(parameters.PoolId, parameters.ComputeNodeIds, parameters.DeallocationOption, parameters.ResizeTimeout, parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Does the same as <see cref="RemoveComputeNodesFromPool"/>, but through Track 2 (Azure.Compute.Batch) and only for the
        /// cmdlet. It doesn't wait until the nodes are gone either.
        /// </summary>
        /// <param name="parameters">The parameters specifying the pool and the compute nodes.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void RemoveComputeNodesFromPoolThroughTrack2(RemoveComputeNodeParameters parameters, CancellationToken stopToken)
        {
            RemoveComputeNodeParameters nodes = parameters.NodesById;
            T2.BatchClient client = nodes.Track2Client;
            T2.BatchNodeRemoveOptions options = new T2.BatchNodeRemoveOptions(nodes.ComputeNodeIds)
            {
                NodeDeallocationOption = Track2Enums.ToTrack2OrNull<T2.BatchNodeDeallocationOption>(parameters.DeallocationOption),
                ResizeTimeout = parameters.ResizeTimeout,
            };
            // RemoveNodes of Azure.Compute.Batch 1.0.0 and 1.1.0 ignores the token. So Ctrl+C still waits for the call, as with Track 1.
            Track2Errors.Call(() => client.RemoveNodes(WaitUntil.Started, nodes.PoolId, options, cancellationToken: stopToken));
        }

        /// <summary>
        /// Reboots the specified compute node.
        /// </summary>
        /// <param name="parameters">The parameters specifying the compute node to reboot and the reboot option.</param>
        public void RebootComputeNode(RebootComputeNodeParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string computeNodeId = parameters.ComputeNode == null ? parameters.ComputeNodeId : parameters.ComputeNode.Id;
            WriteVerbose(string.Format(Resources.RebootComputeNode, computeNodeId));

            if (parameters.ComputeNode != null)
            {
                parameters.ComputeNode.omObject.Reboot(parameters.RebootOption, parameters.AdditionalBehaviors);
            }
            else
            {
                PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
                poolOperations.Reboot(parameters.PoolId, parameters.ComputeNodeId, parameters.RebootOption, parameters.AdditionalBehaviors);
            }
        }


        /// <summary>
        /// Reinstalls the operating system on the specified compute node.
        /// </summary>
        /// <param name="parameters">The parameters specifying the compute node to reimage and the reimage option.</param>
        public void ReimageComputeNode(ReimageComputeNodeParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string computeNodeId = parameters.ComputeNode == null ? parameters.ComputeNodeId : parameters.ComputeNode.Id;
            WriteVerbose(string.Format(Resources.ReimageComputeNode, computeNodeId));

            if (parameters.ComputeNode != null)
            {
                parameters.ComputeNode.omObject.Reimage(parameters.ReimageOption, parameters.AdditionalBehaviors);
            }
            else
            {
                PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
                poolOperations.Reimage(parameters.PoolId, parameters.ComputeNodeId, parameters.ReimageOption, parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Enables task scheduling on the specified compute node.
        /// </summary>
        /// <param name="parameters">The parameters specifying the compute node.</param>
        public void EnableComputeNodeScheduling(ComputeNodeOperationParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string computeNodeId = parameters.ComputeNode == null ? parameters.ComputeNodeId : parameters.ComputeNode.Id;
            WriteVerbose(string.Format(Resources.EnableComputeNodeScheduling, computeNodeId));

            if (parameters.ComputeNode != null)
            {
                parameters.ComputeNode.omObject.EnableScheduling(parameters.AdditionalBehaviors);
            }
            else
            {
                PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
                poolOperations.EnableComputeNodeScheduling(parameters.PoolId, parameters.ComputeNodeId, parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Disables task scheduling on the specified compute node.
        /// </summary>
        /// <param name="parameters">The parameters specifying the compute node.</param>
        public void DisableComputeNodeScheduling(DisableComputeNodeSchedulingParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string computeNodeId = parameters.ComputeNode == null ? parameters.ComputeNodeId : parameters.ComputeNode.Id;
            WriteVerbose(string.Format(Resources.DisableComputeNodeScheduling, computeNodeId));

            if (parameters.ComputeNode != null)
            {
                parameters.ComputeNode.omObject.DisableScheduling(parameters.DisableSchedulingOption, parameters.AdditionalBehaviors);
            }
            else
            {
                PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
                poolOperations.DisableComputeNodeScheduling(parameters.PoolId, parameters.ComputeNodeId, parameters.DisableSchedulingOption,
                    parameters.AdditionalBehaviors);
            }
        }

        /// <summary>
        /// Get the settings required for remote login to a compute node
        /// </summary>
        /// <returns>The remote login settings for this compute node.</returns>
        public PSRemoteLoginSettings ListComputeNodeRemoteLoginSettings(ComputeNodeOperationParameters parameters)
        {
            RemoteLoginSettings remoteLoginSettings;

            if (parameters.ComputeNode != null)
            {
                remoteLoginSettings = parameters.ComputeNode.omObject.GetRemoteLoginSettings(parameters.AdditionalBehaviors);
            }
            else
            {
                PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
                remoteLoginSettings = poolOperations.GetRemoteLoginSettings(parameters.PoolId, parameters.ComputeNodeId, parameters.AdditionalBehaviors);
            }

            PSRemoteLoginSettings psRemoteLoginSettings = new PSRemoteLoginSettings(remoteLoginSettings);
            return psRemoteLoginSettings;
        }

        /// <summary>
        /// Does the same as <see cref="ListComputeNodeRemoteLoginSettings"/>, but through Track 2 (Azure.Compute.Batch) and only for
        /// the cmdlet.
        /// </summary>
        /// <param name="parameters">The parameters specifying the compute node.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal PSRemoteLoginSettings ListComputeNodeRemoteLoginSettingsThroughTrack2(ComputeNodeOperationParameters parameters, CancellationToken stopToken)
        {
            ComputeNodeOperationParameters node = parameters.NodeById;
            T2.BatchClient client = node.Track2Client;
            RequestContext call = new RequestContext { CancellationToken = stopToken };
            Response answer = Track2Errors.Call(() => client.GetNodeRemoteLoginSettings(node.PoolId, node.ComputeNodeId, null, null, call));
            return Track2ModelMapper.ToPS(Track2ModelMapper.ReadAsTrack1<T1P.ComputeNodeGetRemoteLoginSettingsResult>(answer));
        }

        public PSStartComputeNodeServiceLogUploadResult StartComputeNodeServiceLogUpload(StartComputeNodeServiceLogUploadParameters parameters)
        {
            UploadBatchServiceLogsResult result = null;

            if (parameters.ComputeNode != null)
            {
                result = parameters.ComputeNode.omObject.UploadComputeNodeBatchServiceLogs(
                    parameters.ContainerUrl,
                    parameters.StartTime,
                    parameters.EndTime,
                    parameters.AdditionalBehaviors);
            }
            else
            {
                result = parameters.Context.BatchOMClient.PoolOperations.UploadComputeNodeBatchServiceLogs(
                    parameters.PoolId,
                    parameters.ComputeNodeId,
                    parameters.ContainerUrl,
                    parameters.StartTime,
                    parameters.EndTime,
                    parameters.AdditionalBehaviors);
            }

            return new PSStartComputeNodeServiceLogUploadResult(result);
        }

        /// <summary>
        /// Does the same as <see cref="StartComputeNodeServiceLogUpload"/>, but through Track 2 (Azure.Compute.Batch) and only for the
        /// cmdlet. The container URL has a signature that allows writing, so it goes out exactly as typed.
        /// </summary>
        /// <param name="parameters">The parameters specifying the compute node, the container and the time range.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal PSStartComputeNodeServiceLogUploadResult StartComputeNodeServiceLogUploadThroughTrack2(StartComputeNodeServiceLogUploadParameters parameters,
            CancellationToken stopToken)
        {
            ComputeNodeOperationParameters node = parameters.NodeById;
            T2.BatchClient client = node.Track2Client;
            T2.UploadBatchServiceLogsOptions options = new T2.UploadBatchServiceLogsOptions(
                Track2Workarounds.ToExactUrl(parameters.ContainerUrl),
                Track2ModelMapper.ToDateTimeOffset(parameters.StartTime))
            {
                EndTime = parameters.EndTime.HasValue ? Track2ModelMapper.ToDateTimeOffset(parameters.EndTime.Value) : (DateTimeOffset?)null,
            };
            T2.UploadBatchServiceLogsResult result = Track2Errors.Call(
                () => client.UploadNodeLogs(node.PoolId, node.ComputeNodeId, options, cancellationToken: stopToken)).Value;
            return Track2ModelMapper.ToPS(result);
        }
    }
}
