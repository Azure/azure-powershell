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

using Azure.Core;
using Microsoft.Azure.Batch;
using Microsoft.Azure.Commands.Batch.Properties;
using Microsoft.Azure.Commands.Batch.Track2;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Protocol = Microsoft.Azure.Batch.Protocol;
using BatchRequests = Microsoft.Azure.Batch.Protocol.BatchRequests;
using NodeFile = Microsoft.Azure.Batch.NodeFile;
using RequestContext = Azure.RequestContext;
using RequestFailedException = Azure.RequestFailedException;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class BatchClient
    {
        /// <summary>
        /// Lists the node files matching the specified filter options.
        /// </summary>
        /// <param name="options">The options to use when querying for node files.</param>
        /// <returns>The node files matching the specified filter options.</returns>
        public IEnumerable<PSNodeFile> ListNodeFiles(ListNodeFileOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            switch (options.NodeFileType)
            {
                case PSNodeFileType.Task:
                    {
                        return ListNodeFilesByTask(options);
                    }
                case PSNodeFileType.ComputeNode:
                    {
                        return ListNodeFilesByComputeNode(options);
                    }
                default:
                    {
                        throw new ArgumentException(Resources.NoNodeFileParent);
                    }
            }
        }

        /// <summary>Reads a named file's properties or lists files using the account of the task or node.</summary>
        internal IEnumerable<PSNodeFile> ListNodeFilesThroughTrack2(ListNodeFileOptions options, CancellationToken cancellationToken)
        {
            bool task = options.NodeFileType == PSNodeFileType.Task;
            string id = task ? options.TaskId : options.ComputeNodeId;
            Track2Owner owner;
            if (!string.IsNullOrEmpty(options.Path))
            {
                WriteVerbose(string.Format(task ? Resources.GetNodeFileByTaskByName : Resources.GetNodeFileByComputeNodeByName, options.Path, id));
                owner = new Track2Owner(options.Context, withTrack1Objects: false);
                return new[] { ReadNodeFile(new NodeFileOperationParameters(owner, options, options.Path), cancellationToken) };
            }

            string filter = string.IsNullOrEmpty(options.Filter) ? null : options.Filter;
            string format = task
                ? (filter == null ? Resources.GetNodeFileByTaskNoFilter : Resources.GetNodeFileByTaskByOData)
                : (filter == null ? Resources.GetNodeFileByComputeNodeNoFilter : Resources.GetNodeFileByComputeNodeByOData);
            WriteVerbose(string.Format(format, id));

            owner = options.Track2Owner ?? new Track2Owner(options.Context, withTrack1Objects: false);
            var files = task
                ? owner.Client.GetTaskFiles(options.JobId, id, filter: filter, recursive: options.Recursive, cancellationToken: cancellationToken)
                : owner.Client.GetNodeFiles(options.PoolId, id, filter: filter, recursive: options.Recursive, cancellationToken: cancellationToken);
            return Track2Lists.WithMaxCount(files, file => Track2ModelMapper.ToPS(owner, options, file),
                options.MaxCount, () => WriteMaxCount(options.MaxCount));
        }

        // Lists the node files under a task.
        private IEnumerable<PSNodeFile> ListNodeFilesByTask(ListNodeFileOptions options)
        {
            // Get the single node file matching the specified file path
            if (!string.IsNullOrEmpty(options.Path))
            {
                WriteVerbose(string.Format(Resources.GetNodeFileByTaskByName, options.Path, options.TaskId));
                JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
                NodeFile nodeFile = jobOperations.GetNodeFile(options.JobId, options.TaskId, options.Path, options.AdditionalBehaviors);
                PSNodeFile psNodeFile = new PSNodeFile(nodeFile);
                return new PSNodeFile[] { psNodeFile };
            }
            // List node files using the specified filter
            else
            {
                string taskId = options.Task == null ? options.TaskId : options.Task.Id;
                ODATADetailLevel odata = null;
                string verboseLogString = null;
                if (!string.IsNullOrEmpty(options.Filter))
                {
                    verboseLogString = string.Format(Resources.GetNodeFileByTaskByOData, taskId);
                    odata = new ODATADetailLevel(filterClause: options.Filter);
                }
                else
                {
                    verboseLogString = string.Format(Resources.GetNodeFileByTaskNoFilter, taskId);
                }
                WriteVerbose(verboseLogString);

                IPagedEnumerable<NodeFile> nodeFiles = null;
                if (options.Task != null)
                {
                    nodeFiles = options.Task.omObject.ListNodeFiles(options.Recursive, odata, options.AdditionalBehaviors);
                }
                else
                {
                    JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
                    nodeFiles = jobOperations.ListNodeFiles(options.JobId, options.TaskId, options.Recursive, odata, options.AdditionalBehaviors);
                }
                Func<NodeFile, PSNodeFile> mappingFunction = f => { return new PSNodeFile(f); };
                return PSPagedEnumerable<PSNodeFile, NodeFile>.CreateWithMaxCount(
                    nodeFiles, mappingFunction, options.MaxCount, () => WriteMaxCount(options.MaxCount));
            }
        }

        // Lists the node files under a compute node.
        private IEnumerable<PSNodeFile> ListNodeFilesByComputeNode(ListNodeFileOptions options)
        {
            // Get the single node file matching the specified file path
            if (!string.IsNullOrEmpty(options.Path))
            {
                WriteVerbose(string.Format(Resources.GetNodeFileByComputeNodeByName, options.Path, options.ComputeNodeId));
                PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                NodeFile nodeFile = poolOperations.GetNodeFile(options.PoolId, options.ComputeNodeId, options.Path, options.AdditionalBehaviors);
                PSNodeFile psNodeFile = new PSNodeFile(nodeFile);
                return new PSNodeFile[] { psNodeFile };
            }
            // List node files using the specified filter
            else
            {
                string computeNodeId = options.ComputeNode == null ? options.ComputeNodeId : options.ComputeNode.Id;
                ODATADetailLevel odata = null;
                string verboseLogString = null;
                if (!string.IsNullOrEmpty(options.Filter))
                {
                    verboseLogString = string.Format(Resources.GetNodeFileByComputeNodeByOData, computeNodeId);
                    odata = new ODATADetailLevel(filterClause: options.Filter);
                }
                else
                {
                    verboseLogString = string.Format(Resources.GetNodeFileByComputeNodeNoFilter, computeNodeId);
                }
                WriteVerbose(verboseLogString);

                IPagedEnumerable<NodeFile> nodeFiles = null;
                if (options.ComputeNode != null)
                {
                    nodeFiles = options.ComputeNode.omObject.ListNodeFiles(options.Recursive, odata, options.AdditionalBehaviors);
                }
                else
                {
                    PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                    nodeFiles = poolOperations.ListNodeFiles(options.PoolId, options.ComputeNodeId, options.Recursive, odata, options.AdditionalBehaviors);
                }
                Func<NodeFile, PSNodeFile> mappingFunction = f => { return new PSNodeFile(f); };
                return PSPagedEnumerable<PSNodeFile, NodeFile>.CreateWithMaxCount(
                    nodeFiles, mappingFunction, options.MaxCount, () => WriteMaxCount(options.MaxCount));
            }
        }

        /// <summary>
        /// Deletes the specified file from its compute node.
        /// </summary>
        /// <param name="recursive">If the file-path parameter represents a directory instead of a file, you can set the optional 
        /// recursive parameter to true to delete the directory and all of the files and subdirectories in it. If recursive is false 
        /// then the directory must be empty or deletion will fail..</param>
        /// <param name="parameters">Specifies which node file to delete.</param>
        public void DeleteNodeFile(bool? recursive, NodeFileOperationParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException("parameters");
            }

            // A file read through Track 2 has no client of its own. Use its account and IDs with Track 1.
            NodeFileOperationParameters file = parameters.FileById ?? parameters;
            switch (file.NodeFileType)
            {
                case PSNodeFileType.Task:
                    {
                        JobOperations jobOperations = file.Track1Client.JobOperations;
                        jobOperations.DeleteNodeFile(file.JobId, file.TaskId, file.Path, recursive: recursive, additionalBehaviors: parameters.AdditionalBehaviors);
                        break;
                    }
                case PSNodeFileType.ComputeNode:
                    {
                        PoolOperations poolOperations = file.Track1Client.PoolOperations;
                        poolOperations.DeleteNodeFile(file.PoolId, file.ComputeNodeId, file.Path, recursive: recursive, additionalBehaviors: parameters.AdditionalBehaviors);
                        break;
                    }
                case PSNodeFileType.PSNodeFileInstance:
                    {
                        parameters.NodeFile.omObject.Delete(recursive: recursive, additionalBehaviors: parameters.AdditionalBehaviors);
                        break;
                    }
                default:
                    {
                        throw new ArgumentException(Resources.NoNodeFile);
                    }
            }
        }

        /// <summary>
        /// Downloads a node file using the specified options.
        /// </summary>
        /// <param name="options">The download options.</param>
        public void DownloadNodeFile(DownloadNodeFileOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            NodeFile nodeFile = null;
            switch (options.NodeFileType)
            {
                case PSNodeFileType.Task:
                    {
                        JobOperations jobOperations = options.Context.BatchOMClient.JobOperations;
                        nodeFile = jobOperations.GetNodeFile(options.JobId, options.TaskId, options.Path, options.AdditionalBehaviors);
                        break;
                    }
                case PSNodeFileType.ComputeNode:
                    {
                        PoolOperations poolOperations = options.Context.BatchOMClient.PoolOperations;
                        nodeFile = poolOperations.GetNodeFile(options.PoolId, options.ComputeNodeId, options.Path, options.AdditionalBehaviors);
                        break;
                    }
                case PSNodeFileType.PSNodeFileInstance:
                    {
                        nodeFile = options.NodeFile.omObject;
                        break;
                    }
                default:
                    {
                        throw new ArgumentException(Resources.NoNodeFile);
                    }
            }

            DownloadNodeFileByInstance(nodeFile, options);
        }

        private void DownloadNodeFileByInstance(NodeFile file, DownloadNodeFileOptions options)
        {
            NodeFileOperationParameters source = options.NodeFile?.Track2Source;
            string range = PrepareDownload(source == null ? file.Path : source.Path, options);
            // TODO: Update this to use the new built in support in the C# SDK when we update the C# SDK to 6.x or later
            Protocol.RequestInterceptor interceptor = new Protocol.RequestInterceptor(baseRequest =>
            {
                var fromTaskRequest = baseRequest as BatchRequests.FileGetFromTaskBatchRequest;
                if (fromTaskRequest != null && range != null)
                {
                    fromTaskRequest.Options.OcpRange = range;
                }

                var fromNodeRequest = baseRequest as BatchRequests.FileGetFromComputeNodeBatchRequest;
                if (fromNodeRequest != null && range != null)
                {
                    fromNodeRequest.Options.OcpRange = range;
                }
            });

            IEnumerable<BatchClientBehavior> behaviors = new BatchClientBehavior[] { interceptor };
            if (options.AdditionalBehaviors != null)
            {
                behaviors = behaviors.Union(options.AdditionalBehaviors);
            }

            using (FileStream destination = options.Stream == null ? new FileStream(options.DestinationPath, FileMode.Create) : null)
            {
                Stream stream = options.Stream ?? destination;
                if (source == null)
                {
                    file.CopyToStream(stream, additionalBehaviors: behaviors);
                }
                else if (source.NodeFileType == PSNodeFileType.Task)
                {
                    // A .NET call on a Track 2 file still uses Track 1, with no second HEAD.
                    source.Track1Client.JobOperations.CopyNodeFileContentToStream(
                        source.JobId, source.TaskId, source.Path, stream, additionalBehaviors: behaviors);
                }
                else
                {
                    source.Track1Client.PoolOperations.CopyNodeFileContentToStream(
                        source.PoolId, source.ComputeNodeId, source.Path, stream, additionalBehaviors: behaviors);
                }
            }
        }

        /// <summary>As on Track 1, look up a file specified by ID and write only after the entire GET succeeds.</summary>
        internal void DownloadNodeFileThroughTrack2(DownloadNodeFileOptions options, CancellationToken cancellationToken)
        {
            NodeFileOperationParameters file = options.FileById;
            if (options.NodeFile == null)
            {
                ReadNodeFile(file, cancellationToken);
            }

            string range = PrepareDownload(file.Path, options);
            var context = new RequestContext { CancellationToken = cancellationToken };
            var client = file.Track2Client;
            string path = file.RequiredPath;
            using (var response = Track2Errors.Call(() => file.NodeFileType == PSNodeFileType.Task
                ? client.GetTaskFile(file.JobId, file.TaskId, path, null, null, null, range, context)
                : client.GetNodeFile(file.PoolId, file.ComputeNodeId, path, null, null, null, range, context)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                using (FileStream local = options.Stream == null
                    ? new FileStream(options.DestinationPath, FileMode.Create, FileAccess.Write, FileShare.Read) : null)
                {
                    response.ContentStream?.CopyToAsync(options.Stream ?? local, 4096, cancellationToken).GetAwaiter().GetResult();
                }
            }
        }

        // The SDK's HEAD helper requires a creation time, which Linux omits. Read the headers through its pipeline.
        private static PSNodeFile ReadNodeFile(NodeFileOperationParameters file, CancellationToken cancellationToken)
        {
            var pipeline = file.Track2Client.Pipeline;
            using (HttpMessage message = pipeline.CreateMessage())
            {
                bool task = file.NodeFileType == PSNodeFileType.Task;
                Request request = message.Request;
                request.Method = RequestMethod.Head;
                request.Uri.Reset(new Uri(file.Context.TaskTenantUrl));
                request.Uri.AppendPath(task ? "/jobs/" : "/pools/", false);
                request.Uri.AppendPath(task ? file.JobId : file.PoolId);
                request.Uri.AppendPath(task ? "/tasks/" : "/nodes/", false);
                request.Uri.AppendPath(task ? file.TaskId : file.ComputeNodeId);
                request.Uri.AppendPath("/files/", false);
                request.Uri.AppendPath(file.RequiredPath);
                request.Uri.AppendQuery("api-version", "2025-06-01");
                request.Headers.SetValue("client-request-id", request.ClientRequestId);
                request.Headers.SetValue("Accept-Language", "en-US");

                Track2Errors.Call(() =>
                {
                    pipeline.Send(message, cancellationToken);
                    return message.Response.Status == 200 ? message.Response : throw new RequestFailedException(message.Response);
                });
                cancellationToken.ThrowIfCancellationRequested();
                return Track2ModelMapper.ToPS(file, message.Response.Headers);
            }
        }

        private string PrepareDownload(string path, DownloadNodeFileOptions options)
        {
            var range = options.Range;
            if (range != null)
            {
                WriteVerbose(string.Format(Resources.DownloadingNodeFileByteRange, range.Start, range.End));
            }
            if (options.Stream == null)
            {
                WriteVerbose(string.Format(Resources.DownloadingNodeFile, path, options.DestinationPath));
            }
            return range == null ? null : $"bytes={range.Start}-{range.End}";
        }
    }
}
