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
using Microsoft.Azure.Commands.Batch.Track2;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;
using WaitUntil = Azure.WaitUntil;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class BatchClient
    {
        /// <summary>
        /// Lists the pools matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for pools.</param>
        /// <returns>The pools matching the specified filter options.</returns>
        public IEnumerable<PSCloudPool> ListPools(ListPoolOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            // Get the single pool matching the specified id
            if (!string.IsNullOrWhiteSpace(options.PoolId))
            {
                WriteVerbose(string.Format(Resources.GetPoolById, options.PoolId));
                PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                ODATADetailLevel getDetailLevel = new ODATADetailLevel(selectClause: options.Select, expandClause: options.Expand);
                CloudPool pool = poolOperations.GetPool(options.PoolId, detailLevel: getDetailLevel, additionalBehaviors: options.AdditionalBehaviors);
                PSCloudPool psPool = new PSCloudPool(pool);
                return new PSCloudPool[] { psPool };
            }
            // List pools using the specified filter
            else
            {
                string verboseLogString = null;
                ODATADetailLevel listDetailLevel = new ODATADetailLevel(selectClause: options.Select, expandClause: options.Expand);
                if (!string.IsNullOrEmpty(options.Filter))
                {
                    verboseLogString = Resources.GetPoolByOData;
                    listDetailLevel.FilterClause = options.Filter;
                }
                else
                {
                    verboseLogString = Resources.GetPoolNoFilter;
                }
                WriteVerbose(verboseLogString);

                PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                IPagedEnumerable<CloudPool> pools = poolOperations.ListPools(listDetailLevel, options.AdditionalBehaviors);
                Func<CloudPool, PSCloudPool> mappingFunction = p => { return new PSCloudPool(p); };
                return PSPagedEnumerable<PSCloudPool, CloudPool>.CreateWithMaxCount(
                    pools, mappingFunction, options.MaxCount, () => WriteMaxCount(options.MaxCount));
            }
        }

        /// <summary>
        /// Does the same as <see cref="ListPools"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options to use when querying for pools.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal IEnumerable<PSCloudPool> ListPoolsThroughTrack2(ListPoolOptions options, CancellationToken stopToken)
        {
            IList<string> select = Track2Lists.ToClauseList(options.Select);
            IList<string> expand = Track2Lists.ToClauseList(options.Expand);
            Track2Owner owner;
            if (!string.IsNullOrWhiteSpace(options.PoolId))
            {
                WriteVerbose(string.Format(Resources.GetPoolById, options.PoolId));
                owner = new Track2Owner(options.Context);
                T1P.CloudPool pool = Track2WithTrack1Json.Read<T1P.CloudPool>(
                    call => owner.Client.GetPool(options.PoolId, null, null, null, select, expand, call), stopToken);
                return new[] { ToPSCloudPool(pool, owner) };
            }

            string filter = string.IsNullOrEmpty(options.Filter) ? null : options.Filter;
            WriteVerbose(filter == null ? Resources.GetPoolNoFilter : Resources.GetPoolByOData);
            owner = new Track2Owner(options.Context);
            return Track2Lists.WithMaxCount(
                Track2WithTrack1Json.List<T1P.CloudPool>(
                    call => owner.Client.GetPools(null, null, null, filter, select, expand, call), stopToken),
                pool => ToPSCloudPool(pool, owner), options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        private static PSCloudPool ToPSCloudPool(T1P.CloudPool pool, Track2Owner owner)
        {
            return new PSCloudPool(owner.ToTrack1<T1P.CloudPool, CloudPool>(pool), owner);
        }

        /// <summary>
        /// Creates a new pool.
        /// </summary>
        /// <param name="parameters">The parameters to use when creating the pool.</param>
        public void CreatePool(NewPoolParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;

            CloudPool pool = poolOperations.CreatePool();
            pool.Id = parameters.PoolId;
            pool.VirtualMachineSize = parameters.VirtualMachineSize;
            pool.DisplayName = parameters.DisplayName;
            pool.ResizeTimeout = parameters.ResizeTimeout;
            pool.TaskSlotsPerNode = parameters.TaskSlotsPerNode;
            pool.InterComputeNodeCommunicationEnabled = parameters.InterComputeNodeCommunicationEnabled;

            if (!string.IsNullOrEmpty(parameters.AutoScaleFormula))
            {
                pool.AutoScaleEnabled = true;
                pool.AutoScaleEvaluationInterval = parameters.AutoScaleEvaluationInterval;
                pool.AutoScaleFormula = parameters.AutoScaleFormula;
            }
            else if (parameters.TargetDedicatedComputeNodes.HasValue || parameters.TargetLowPriorityComputeNodes.HasValue)
            {
                pool.TargetDedicatedComputeNodes = parameters.TargetDedicatedComputeNodes;
                pool.TargetLowPriorityComputeNodes = parameters.TargetLowPriorityComputeNodes;
            }

            if (parameters.UpgradePolicy != null)
            {
                pool.UpgradePolicy = parameters.UpgradePolicy.omObject;
            }

            if (parameters.TaskSchedulingPolicy != null)
            {
                pool.TaskSchedulingPolicy = parameters.TaskSchedulingPolicy.omObject;
            }

            if (parameters.StartTask != null)
            {
                Utils.Utils.StartTaskSyncCollections(parameters.StartTask);
                pool.StartTask = parameters.StartTask.omObject;
            }

            if (parameters.Metadata != null)
            {
                pool.Metadata = new List<MetadataItem>();
                foreach (DictionaryEntry m in parameters.Metadata)
                {
                    pool.Metadata.Add(new MetadataItem(m.Key.ToString(), m.Value?.ToString()));
                }
            }

            if (parameters.ApplicationPackageReferences != null)
            {
                pool.ApplicationPackageReferences = parameters.ApplicationPackageReferences.ToList().ConvertAll(apr => apr.omObject);
            }

            if (parameters.VirtualMachineConfiguration != null)
            {
                Utils.Utils.VirtualMachineConfigurationSyncCollections(parameters.VirtualMachineConfiguration);
                pool.VirtualMachineConfiguration = parameters.VirtualMachineConfiguration.omObject;
            }

            if (parameters.NetworkConfiguration != null)
            {
                pool.NetworkConfiguration = parameters.NetworkConfiguration.omObject;
            }

            if (parameters.MountConfiguration != null)
            {
                pool.MountConfiguration = new List<MountConfiguration>();
                foreach (PSMountConfiguration m in parameters.MountConfiguration)
                {
                    pool.MountConfiguration.Add(m.omObject);
                }
            }

            if (parameters.UserAccounts != null)
            {
                pool.UserAccounts = parameters.UserAccounts.ToList().ConvertAll(user => user.omObject);
            }

            WriteVerbose(string.Format(Resources.CreatingPool, parameters.PoolId));
            pool.Commit(parameters.AdditionalBehaviors);
        }

        /// <summary>As with CloudPool.Commit, the settings become read-only even if Batch rejects the pool.</summary>
        internal void CreatePoolThroughTrack2(NewPoolParameters parameters, CancellationToken stopToken)
        {
            var client = parameters.Context.Track2Client;
            var pool = Track2ModelMapper.ToTrack2(parameters);
            WriteVerbose(string.Format(Resources.CreatingPool, parameters.PoolId));
            Track2ModelMapper.FreezePoolSettings(parameters);
            Track2Errors.Call(() => client.CreatePool(pool, cancellationToken: stopToken));
        }

        /// <summary>
        /// Commits changes to a PSCloudPool object to the Batch Service.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="pool">The PSCloudPool object representing the pool to update.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void UpdatePool(BatchAccountContext context, PSCloudPool pool, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (pool == null)
            {
                throw new ArgumentNullException("pool");
            }

            WriteVerbose(string.Format(Resources.UpdatingPool, pool.Id));

            Utils.Utils.BoundPoolSyncCollections(pool);
            pool.omObject.Commit(additionBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="UpdatePool"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet, with a pool
        /// that Track 2 read.
        /// </summary>
        /// <param name="pool">The PSCloudPool object representing the pool to update.</param>
        /// <param name="owner">The owner of the pool.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void UpdatePoolThroughTrack2(PSCloudPool pool, Track2Owner owner, CancellationToken stopToken)
        {
            WriteVerbose(string.Format(Resources.UpdatingPool, pool.Id));

            Utils.Utils.BoundPoolSyncCollections(pool);
            Track2WithTrack1Json.Save<T1P.PoolUpdatePropertiesParameter, T1P.PoolUpdatePropertiesOptions, T1P.PoolUpdatePropertiesHeaders>(
                pool.omObject.Commit, (body, call) => owner.Client.ReplacePoolProperties(pool.Id, body, context: call), stopToken);
        }

        /// <summary>
        /// Deletes the specified pool.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="poolId">The id of the pool to delete.</param>
        /// <param name="additionBehaviors">Additional client behaviors to perform.</param>
        public void DeletePool(BatchAccountContext context, string poolId, IEnumerable<BatchClientBehavior> additionBehaviors = null)
        {
            if (string.IsNullOrWhiteSpace(poolId))
            {
                throw new ArgumentNullException("poolId");
            }

            PoolOperations poolOperations = context.BatchOMClient.PoolOperations;
            poolOperations.DeletePool(poolId, additionBehaviors);
        }

        /// <summary>
        /// Resizes the specified pool.
        /// </summary>
        /// <param name="parameters">The parameters to use when resizing the pool.</param>
        public void ResizePool(PoolResizeParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.ResizingPool, poolId, parameters.TargetDedicatedComputeNodes, parameters.TargetLowPriorityComputeNodes));
            PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
            poolOperations.ResizePool(
                poolId,
                parameters.TargetDedicatedComputeNodes,
                parameters.TargetLowPriorityComputeNodes,
                parameters.ResizeTimeout,
                parameters.ComputeNodeDeallocationOption,
                parameters.AdditionalBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="ResizePool"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet. It
        /// doesn't wait for the end of the resize either.
        /// </summary>
        /// <param name="parameters">The parameters to use when resizing the pool.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void ResizePoolThroughTrack2(PoolResizeParameters parameters, CancellationToken stopToken)
        {
            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.ResizingPool, poolId, parameters.TargetDedicatedComputeNodes, parameters.TargetLowPriorityComputeNodes));
            T2.BatchClient client = parameters.Context.Track2Client;
            T2.BatchPoolResizeOptions options = new T2.BatchPoolResizeOptions
            {
                TargetDedicatedNodes = parameters.TargetDedicatedComputeNodes,
                TargetLowPriorityNodes = parameters.TargetLowPriorityComputeNodes,
                ResizeTimeout = parameters.ResizeTimeout,
                NodeDeallocationOption = Track2Enums.ToTrack2OrNull<T2.BatchNodeDeallocationOption>(parameters.ComputeNodeDeallocationOption),
            };
            Track2Errors.Call(() => client.ResizePool(WaitUntil.Started, poolId, options, cancellationToken: stopToken));
        }

        /// <summary>
        /// Stops the resize operation on the specified pool.
        /// </summary>
        /// <param name="context">The account to use.</param>
        /// <param name="poolId">The id of the pool.</param>
        /// <param name="additionalBehaviors">Additional client behaviors to perform.</param>
        public void StopResizePool(BatchAccountContext context, string poolId, IEnumerable<BatchClientBehavior> additionalBehaviors = null)
        {
            if (string.IsNullOrWhiteSpace(poolId))
            {
                throw new ArgumentNullException("poolId");
            }

            WriteVerbose(string.Format(Resources.StopResizingPool, poolId));
            PoolOperations poolOperations = context.BatchOMClient.PoolOperations;
            poolOperations.StopResizePool(poolId, additionalBehaviors);
        }

        /// <summary>
        /// Enables automatic scaling on the specified pool.
        /// </summary>
        /// <param name="parameters">The parameters specifying the pool and autoscale parameters.</param>
        public void EnableAutoScale(EnableAutoScaleParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.EnableAutoScale, poolId, parameters.AutoScaleFormula));
            PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
            poolOperations.EnableAutoScale(poolId, parameters.AutoScaleFormula, parameters.AutoScaleEvaluationInterval,
                parameters.AdditionalBehaviors);
        }

        /// <summary>
        /// Does the same as <see cref="EnableAutoScale"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="parameters">The parameters specifying the pool and autoscale parameters.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal void EnableAutoScaleThroughTrack2(EnableAutoScaleParameters parameters, CancellationToken stopToken)
        {
            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.EnableAutoScale, poolId, parameters.AutoScaleFormula));
            T2.BatchClient client = parameters.Context.Track2Client;
            T2.BatchPoolEnableAutoScaleOptions options = new T2.BatchPoolEnableAutoScaleOptions
            {
                AutoScaleFormula = parameters.AutoScaleFormula,
                AutoScaleEvaluationInterval = parameters.AutoScaleEvaluationInterval,
            };
            Track2Errors.Call(() => client.EnablePoolAutoScale(poolId, options, cancellationToken: stopToken));
        }

        /// <summary>
        /// Disables automatic scaling on the specified pool.
        /// </summary>
        /// <param name="parameters">The parameters specifying the target pool.</param>
        public void DisableAutoScale(PoolOperationParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.DisableAutoScale, poolId));
            PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
            poolOperations.DisableAutoScale(poolId, parameters.AdditionalBehaviors);
        }

        /// <summary>
        /// Gets the result of evaluating an automatic scaling formula on the specified pool.
        /// </summary>
        /// <param name="parameters">The parameters specifying the pool and autoscale formula.</param>
        public PSAutoScaleRun EvaluateAutoScale(EvaluateAutoScaleParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.EvaluateAutoScale, poolId, parameters.AutoScaleFormula));
            PoolOperations poolOperations = parameters.Context.BatchOMClient.PoolOperations;
            AutoScaleRun evaluation = poolOperations.EvaluateAutoScale(poolId, parameters.AutoScaleFormula, parameters.AdditionalBehaviors);
            return new PSAutoScaleRun(evaluation);
        }

        /// <summary>
        /// Does the same as <see cref="EvaluateAutoScale"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="parameters">The parameters specifying the pool and autoscale formula.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal PSAutoScaleRun EvaluateAutoScaleThroughTrack2(EvaluateAutoScaleParameters parameters, CancellationToken stopToken)
        {
            string poolId = parameters.Pool == null ? parameters.PoolId : parameters.Pool.Id;

            WriteVerbose(string.Format(Resources.EvaluateAutoScale, poolId, parameters.AutoScaleFormula));
            T2.BatchClient client = parameters.Context.Track2Client;
            T2.BatchPoolEvaluateAutoScaleOptions options = new T2.BatchPoolEvaluateAutoScaleOptions(parameters.AutoScaleFormula);
            T2.AutoScaleRun evaluation = Track2Errors.Call(() => client.EvaluatePoolAutoScale(poolId, options, cancellationToken: stopToken)).Value;
            return Track2ModelMapper.ToPS(evaluation);
        }

        /// <summary>
        /// Lists the usage metrics, aggregated by pool across individual time intervals, for the specified account.
        /// </summary>
        /// <param name="options">The options to use when aggregating usage for pools.</param>
        public IEnumerable<PSPoolUsageMetrics> ListPoolUsageMetrics(ListPoolUsageOptions options)
        {
            string verboseLogString = null;
            ODATADetailLevel detailLevel = null;

            if (!string.IsNullOrEmpty(options.Filter))
            {
                verboseLogString = Resources.GetPoolUsageMetricsByFilter;
                detailLevel = new ODATADetailLevel(filterClause: options.Filter);
            }
            else
            {
                verboseLogString = Resources.GetPoolUsageMetricsByNoFilter;
            }

            PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
            IPagedEnumerable<PoolUsageMetrics> poolUsageMetrics =
                poolOperations.ListPoolUsageMetrics(options.StartTime, options.EndTime, detailLevel, options.AdditionalBehaviors);

            return PSPagedEnumerable<PSPoolUsageMetrics, PoolUsageMetrics>.CreateWithMaxCount(
                poolUsageMetrics, p => new PSPoolUsageMetrics(p), Int32.MaxValue, () => WriteVerbose(verboseLogString));
        }

        /// <summary>
        /// Lists the pool node counts matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when listing pool node counts.</param>
        /// <returns>The pool node counts matching the specified filter.</returns>
        public IEnumerable<PSPoolNodeCounts> ListPoolNodeCounts(ListPoolNodeCountsOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            string filter = PoolNodeCountsFilter(options);
            ODATADetailLevel detailLevel = filter == null ? null : new ODATADetailLevel(filter);

            IPagedEnumerable<PoolNodeCounts> poolNodeCounts = options.Context.BatchOMClient.PoolOperations.ListPoolNodeCounts(
                detailLevel, options.AdditionalBehaviors);

            Func<PoolNodeCounts, PSPoolNodeCounts> mappingFunction = p => { return new PSPoolNodeCounts(p); };

            return PSPagedEnumerable<PSPoolNodeCounts, PoolNodeCounts>.CreateWithMaxCount(poolNodeCounts, mappingFunction,
                options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        /// <summary>
        /// Does the same as <see cref="ListPoolNodeCounts"/>, but through Track 2 (Azure.Compute.Batch) and only for the cmdlet.
        /// </summary>
        /// <param name="options">The options to use when listing pool node counts.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal IEnumerable<PSPoolNodeCounts> ListPoolNodeCountsThroughTrack2(ListPoolNodeCountsOptions options, CancellationToken stopToken)
        {
            return Track2Lists.WithMaxCount(
                options.Context.Track2Client.GetPoolNodeCounts(filter: PoolNodeCountsFilter(options), cancellationToken: stopToken),
                Track2ModelMapper.ToPS, options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        /// <summary>
        /// The filter that both SDKs send, or null for all pools. A pool object without an ID gives a filter too, so that not
        /// every pool is listed.
        /// </summary>
        private static string PoolNodeCountsFilter(ListPoolNodeCountsOptions options)
        {
            const string filterStringFormat = "(poolId eq '{0}')";

            if (!string.IsNullOrEmpty(options.PoolId))
            {
                return string.Format(filterStringFormat, options.PoolId);
            }

            return options.Pool == null ? null : string.Format(filterStringFormat, options.Pool.Id);
        }
    }
}
