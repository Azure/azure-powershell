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
using Microsoft.Rest;
using System;
using System.Collections.Generic;
using T1 = Microsoft.Azure.Batch;

namespace Microsoft.Azure.Commands.Batch.Models
{
    internal enum PSNodeFileType
    {
        PSNodeFileInstance,
        Task,
        ComputeNode
    }

    public class NodeFileOperationParameters : BatchClientParametersBase
    {
        public NodeFileOperationParameters(BatchAccountContext context, string jobId, string taskId, string poolId, string computeNodeId, string path,
            PSNodeFile nodeFile, IEnumerable<BatchClientBehavior> additionalBehaviors = null) : base(context, additionalBehaviors)
        {
            PSNodeFileType? nodeFileType = null;

            if (nodeFile != null)
            {
                nodeFileType = PSNodeFileType.PSNodeFileInstance;
            }
            else if (!string.IsNullOrWhiteSpace(path))
            {
                if (!string.IsNullOrWhiteSpace(jobId) && !string.IsNullOrWhiteSpace(taskId))
                {
                    nodeFileType = PSNodeFileType.Task;
                }
                else if (!string.IsNullOrWhiteSpace(poolId) && !string.IsNullOrWhiteSpace(computeNodeId))
                {
                    nodeFileType = PSNodeFileType.ComputeNode;
                }
            }

            if (nodeFileType == null)
            {
                throw new ArgumentException(Resources.NoNodeFile);
            }
            this.NodeFileType = nodeFileType.Value;

            this.JobId = jobId;
            this.TaskId = taskId;
            this.PoolId = poolId;
            this.ComputeNodeId = computeNodeId;
            this.Path = path;
            this.NodeFile = nodeFile;
            this.FileById = nodeFile == null ? this : nodeFile.Track2Source;
        }

        // A Track 2 file has no client or parent IDs of its own. Keep them from the lookup, not from its URL
        // (which can be absent or escaped) or from a later cmdlet's -BatchContext.
        internal NodeFileOperationParameters(Track2Owner owner, ListNodeFileOptions lookup, string path) : base(owner)
        {
            this.NodeFileType = lookup.NodeFileType;
            this.JobId = lookup.JobId;
            this.TaskId = lookup.TaskId;
            this.PoolId = lookup.PoolId;
            this.ComputeNodeId = lookup.ComputeNodeId;
            this.Path = path;
            this.FileById = this;
        }

        // Null only for a Track 1 file: use the operations on that file, never the supplied context.
        internal NodeFileOperationParameters FileById { get; }

        // For a .NET call, which stays on Track 1. A Track 2 file has no Track 1 client inside, so the error after a
        // change of KeyInUse has to come from here.
        internal T1.BatchClient Track1Client
        {
            get
            {
                if (this.Track2Owner == null)
                {
                    return this.Context.BatchOMClient;
                }

                lock (this.Context.ClientLock)
                {
                    if (this.Track2Owner.IsClosed)
                    {
                        Track2Errors.ThrowClosedClient();
                    }

                    return this.Context.BatchOMClient;
                }
            }
        }

        // The list model allows an absent name. Track 1 rejects it on use, before sending a file request.
        internal string RequiredPath => this.Path ?? throw new ValidationException(ValidationRules.CannotBeNull, "filePath");

        /// <summary>
        /// The id of the job containing the task.
        /// </summary>
        public string JobId { get; private set; }

        /// <summary>
        /// The id of the task.
        /// </summary>
        public string TaskId { get; private set; }

        /// <summary>
        /// The id of the pool containing the compute node.
        /// </summary>
        public string PoolId { get; private set; }

        /// <summary>
        /// The id of the compute node.
        /// </summary>
        public string ComputeNodeId { get; private set; }

        /// <summary>
        /// The path of the node file
        /// </summary>
        public string Path { get; private set; }

        /// <summary>
        /// The PSNodeFile object representing the target node file.
        /// </summary>
        public PSNodeFile NodeFile { get; private set; }

        /// <summary>
        /// Whether the node file is associated with a task, a compute node, or a PSNodeFile instance.
        /// </summary>
        internal PSNodeFileType NodeFileType { get; private set; }
    }
}
