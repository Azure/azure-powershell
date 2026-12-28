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
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Files
{
    /// <summary>
    /// What the node file cmdlets send to the Batch service.
    /// </summary>
    public class NodeFileRequestTests : RMTestBase, IDisposable
    {
        private const string TaskFiles = "/jobs/job1/tasks/task1/files";

        private const string NodeFiles = "/pools/pool1/nodes/node1/files";

        // A file path is one segment of the URL, so its "/" is sent escaped.
        private const string TaskFile = TaskFiles + "/wd%2Fstdout.txt";

        private const string NodeFile = NodeFiles + "/startup%2Fstdout.txt";

        // The URLs of those files as the service gives them in the ocp-batch-file-url header: the whole URL percent-encoded,
        // as in the FileTests recordings.
        private const string TaskFileUrl = "https%3A%2F%2Faccount.westus.batch.azure.com%2Fjobs%2Fjob1%2Ftasks%2Ftask1%2Ffiles%2Fwd%2Fstdout.txt";

        private const string NodeFileUrl = "https%3A%2F%2Faccount.westus.batch.azure.com%2Fpools%2Fpool1%2Fnodes%2Fnode1%2Ffiles%2Fstartup%2Fstdout.txt";

        private const string Content = "Hello from the task\n";

        private readonly FakeBatchService service;

        public NodeFileRequestTests(ITestOutputHelper testOutput)
        {
            service = new FakeBatchService(testOutput);
        }

        public void Dispose()
        {
            service.Dispose();
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void GetBatchNodeFileWithAPathSendsAHeadAndWritesTheFileFromTheHeaders(string parent)
        {
            string path = parent == "task" ? TaskFile : NodeFile;
            string url = parent == "task" ? TaskFileUrl : NodeFileUrl;
            service.Handler.On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(url));

            List<object> output = service.Run(parent == "task"
                ? new GetBatchNodeFileCommand { JobId = "job1", TaskId = "task1", Path = "wd/stdout.txt" }
                : new GetBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1", Path = "startup/stdout.txt" });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "HEAD", path);
            PSNodeFile file = Assert.IsType<PSNodeFile>(Assert.Single(output));
            Assert.Equal(parent == "task" ? "wd/stdout.txt" : "startup/stdout.txt", file.Path);
            Assert.Equal(url, file.Url);
            Assert.False(file.IsDirectory);
            Assert.Equal(20, file.Properties.ContentLength);
            Assert.Equal("text/plain", file.Properties.ContentType);
            Assert.Equal(new DateTime(2026, 11, 30, 7, 0, 0, DateTimeKind.Utc), file.Properties.CreationTime?.ToUniversalTime());
            Assert.Equal(new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc), file.Properties.LastModified.ToUniversalTime());
            Assert.Equal("0100644", file.Properties.FileMode);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", null, false, "false")]
        [InlineData("task", "startswith(name,'wd')", true, "true")]
        [InlineData("node", null, true, "true")]
        [InlineData("node", "startswith(name,'startup')", false, "false")]
        public void GetBatchNodeFileSendsTheFilterAndRecursive(string parent, string filter, bool recursive, string sentRecursive)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            service.Handler.OnPages("GET " + files, FilesPage(files, null, "stdout.txt"));
            GetBatchNodeFileCommand cmdlet = parent == "task"
                ? new GetBatchNodeFileCommand { JobId = "job1", TaskId = "task1" }
                : new GetBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1" };
            cmdlet.Filter = filter;
            cmdlet.Recursive = recursive;

            List<object> output = service.Run(cmdlet);

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", files, query: Query(sentRecursive, filter));
            Assert.Equal("stdout.txt", Assert.IsType<PSNodeFile>(Assert.Single(output)).Path);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchNodeFileOfAPipedTaskListsItsFiles()
        {
            // The first route that matches wins, so the files go before the task.
            service.Handler
                .OnPages("GET " + TaskFiles, FilesPage(TaskFiles, null, "stdout.txt", "stderr.txt"))
                .On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService());
            PSCloudTask task = Assert.IsType<PSCloudTask>(Assert.Single(service.Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1" })));

            List<object> output = service.Run(new GetBatchNodeFileCommand { Task = task, Filter = "startswith(name,'std')" });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => FakeBatchService.AssertSent(r, "GET", TaskFiles, query: Query("false", "startswith(name,'std')")));
            Assert.Equal(new[] { "stdout.txt", "stderr.txt" }, output.Cast<PSNodeFile>().Select(f => f.Path));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchNodeFileOfAPipedComputeNodeListsItsFiles()
        {
            // The first route that matches wins, so the files go before the node.
            service.Handler
                .OnPages("GET " + NodeFiles, FilesPage(NodeFiles, null, "startup/stdout.txt", "startup/stderr.txt"))
                .On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, ComputeNodeFromTheService());
            PSComputeNode node = Assert.IsType<PSComputeNode>(Assert.Single(service.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1" })));

            List<object> output = service.Run(new GetBatchNodeFileCommand { ComputeNode = node, Recursive = true });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1"),
                r => FakeBatchService.AssertSent(r, "GET", NodeFiles, query: Query("true")));
            Assert.Equal(new[] { "startup/stdout.txt", "startup/stderr.txt" }, output.Cast<PSNodeFile>().Select(f => f.Path));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", null, 1, 1000)]
        [InlineData("task", 2, 1, 2)]
        [InlineData("task", 1001, 2, 1001)]
        [InlineData("task", 0, 3, 1003)]
        [InlineData("task", -1, 3, 1003)]
        [InlineData("node", null, 1, 1000)]
        [InlineData("node", 2, 1, 2)]
        [InlineData("node", 1001, 2, 1001)]
        [InlineData("node", 0, 3, 1003)]
        [InlineData("node", -1, 3, 1003)]
        public void GetBatchNodeFileReadsPagesOnlyUntilItHasMaxCountFiles(string parent, int? maxCount, int pagesRead, int filesWritten)
        {
            // -MaxCount isn't sent. The service answers up to 1,000 files a page, and the cmdlet stops reading pages once it
            // has -MaxCount files: 1,000 when it isn't given, all of them when it's 0 or less.
            string files = parent == "task" ? TaskFiles : NodeFiles;
            string[] nextLinks =
            {
                FakeBatchService.AccountUrl + files + "?api-version=2024-07-01.20.0&recursive=false&$skiptoken=page2",
                FakeBatchService.AccountUrl + files + "?api-version=2024-07-01.20.0&recursive=false&$skiptoken=page3",
            };
            service.Handler.OnPages("GET " + files,
                FilesPage(files, nextLinks[0], Enumerable.Range(1, 1000).Select(i => "file" + i + ".txt").ToArray()),
                FilesPage(files, nextLinks[1], "file1001.txt", "file1002.txt"),
                FilesPage(files, null, "file1003.txt"));
            GetBatchNodeFileCommand cmdlet = parent == "task"
                ? new GetBatchNodeFileCommand { JobId = "job1", TaskId = "task1" }
                : new GetBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1" };
            if (maxCount.HasValue)
            {
                cmdlet.MaxCount = maxCount.Value;
            }

            List<object> output = service.Run(cmdlet);

            Assert.Equal(pagesRead, service.Requests.Count);
            FakeBatchService.AssertSent(service.Requests[0], "GET", files, query: Query("false"));
            for (int page = 2; page <= pagesRead; page++)
            {
                // The next page is read from the service's link, exactly, with no body.
                RecordedRequest request = service.Requests[page - 1];
                Assert.Equal("GET " + nextLinks[page - 2], request.Method + " " + request.Uri.AbsoluteUri);
                Assert.True(string.IsNullOrEmpty(request.Body), "Expected no body, sent " + request.Body);
            }

            Assert.Equal(filesWritten, output.Count);
            Assert.Equal("file" + filesWritten + ".txt", Assert.IsType<PSNodeFile>(output.Last()).Path);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void GetBatchNodeFileContentToAStreamSendsAHeadThenAGet(string parent)
        {
            string path = parent == "task" ? TaskFile : NodeFile;
            service.Handler
                .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(parent == "task" ? TaskFileUrl : NodeFileUrl))
                .On("GET " + path, HttpStatusCode.OK, Content);
            // The stream already holds an earlier download and is at its end, as when a caller writes several files to one
            // stream. The earlier text is longer than the file, so writing from the start would leave some of it behind.
            string earlier = "Output of an earlier download\n";
            using (MemoryStream stream = new MemoryStream())
            {
                byte[] earlierBytes = Encoding.UTF8.GetBytes(earlier);
                stream.Write(earlierBytes, 0, earlierBytes.Length);
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                cmdlet.DestinationStream = stream;

                List<object> output = service.Run(cmdlet);

                Assert.Collection(service.Requests,
                    r => FakeBatchService.AssertSent(r, "HEAD", path),
                    r => FakeBatchService.AssertSent(r, "GET", path));
                Assert.All(service.Requests, r => Assert.DoesNotContain("ocp-range", r.Headers));
                Assert.Empty(output);
                // The file is written where the stream is, after what it holds, which is kept. The stream is neither closed
                // nor rewound.
                Assert.Equal(earlier + Content, Encoding.UTF8.GetString(stream.ToArray()));
                Assert.True(stream.CanRead);
                Assert.Equal(stream.Length, stream.Position);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", 10L, null, "bytes=10-9223372036854775807")]
        [InlineData("task", null, 99L, "bytes=0-99")]
        [InlineData("task", 10L, 99L, "bytes=10-99")]
        [InlineData("node", 10L, null, "bytes=10-9223372036854775807")]
        [InlineData("node", null, 99L, "bytes=0-99")]
        [InlineData("node", 10L, 99L, "bytes=10-99")]
        public void GetBatchNodeFileContentSendsTheByteRangeWithTheGet(string parent, long? start, long? end, string sentRange)
        {
            // Without -ByteRangeEnd the end sent is the largest long; without -ByteRangeStart the start sent is 0.
            string path = parent == "task" ? TaskFile : NodeFile;
            service.Handler
                .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(parent == "task" ? TaskFileUrl : NodeFileUrl))
                .On("GET " + path, HttpStatusCode.OK, Content);
            using (MemoryStream stream = new MemoryStream())
            {
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                cmdlet.DestinationStream = stream;
                cmdlet.ByteRangeStart = start;
                cmdlet.ByteRangeEnd = end;

                service.Run(cmdlet);

                Assert.Collection(service.Requests,
                    r =>
                    {
                        FakeBatchService.AssertSent(r, "HEAD", path);
                        Assert.DoesNotContain("ocp-range", r.Headers);
                    },
                    r =>
                    {
                        FakeBatchService.AssertSent(r, "GET", path);
                        Assert.Equal(sentRange, Assert.Contains("ocp-range", r.Headers));
                    });
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void GetBatchNodeFileContentToADestinationPathWritesTheFile(string parent)
        {
            string path = parent == "task" ? TaskFile : NodeFile;
            service.Handler
                .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(parent == "task" ? TaskFileUrl : NodeFileUrl))
                .On("GET " + path, HttpStatusCode.OK, Content);
            string folder = Path.Combine(Path.GetTempPath(), "NodeFileRequestTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                cmdlet.DestinationPath = Path.Combine(folder, "stdout.txt");

                List<object> output = service.Run(cmdlet);

                Assert.Collection(service.Requests,
                    r => FakeBatchService.AssertSent(r, "HEAD", path),
                    r => FakeBatchService.AssertSent(r, "GET", path));
                Assert.Empty(output);
                Assert.Equal(Content, File.ReadAllText(Path.Combine(folder, "stdout.txt")));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void GetBatchNodeFileContentOfAPipedFileSendsOnlyTheGet(string parent)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            string path = parent == "task" ? TaskFile : NodeFile;
            // The first route that matches wins, so the file goes before the list.
            service.Handler
                .On("GET " + path, HttpStatusCode.OK, Content)
                .OnPages("GET " + files, FilesPage(files, null, parent == "task" ? "wd/stdout.txt" : "startup/stdout.txt"));
            PSNodeFile file = Assert.IsType<PSNodeFile>(Assert.Single(service.Run(NewListingCommand(parent))));
            using (MemoryStream stream = new MemoryStream())
            {
                service.Run(new GetBatchNodeFileContentCommand { InputObject = file, DestinationStream = stream });

                Assert.Collection(service.Requests,
                    r => FakeBatchService.AssertSent(r, "GET", files, query: Query("true")),
                    r => FakeBatchService.AssertSent(r, "GET", path));
                Assert.Equal(Content, Encoding.UTF8.GetString(stream.ToArray()));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", "wd/stdout.txt", false, TaskFile, "false")]
        [InlineData("task", "wd", true, TaskFiles + "/wd", "true")]
        [InlineData("node", "startup/stdout.txt", false, NodeFile, "false")]
        [InlineData("node", "startup", true, NodeFiles + "/startup", "true")]
        public void RemoveBatchNodeFileSendsTheDelete(string parent, string path, bool recursive, string sentPath, string sentRecursive)
        {
            service.Handler.On("DELETE " + sentPath, HttpStatusCode.OK);

            service.Run(parent == "task"
                ? new RemoveBatchNodeFileCommand { JobId = "job1", TaskId = "task1", Path = path, Recursive = recursive, Force = true }
                : new RemoveBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1", Path = path, Recursive = recursive, Force = true });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "DELETE", sentPath, query: Query(sentRecursive));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void RemoveBatchNodeFileOfAPipedFileSendsTheDelete(string parent)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            string path = parent == "task" ? TaskFile : NodeFile;
            service.Handler
                .On("DELETE " + path, HttpStatusCode.OK)
                .OnPages("GET " + files, FilesPage(files, null, parent == "task" ? "wd/stdout.txt" : "startup/stdout.txt"));
            PSNodeFile file = Assert.IsType<PSNodeFile>(Assert.Single(service.Run(NewListingCommand(parent))));

            service.Run(new RemoveBatchNodeFileCommand { InputObject = file, Force = true });

            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", files, query: Query("true")),
                r => FakeBatchService.AssertSent(r, "DELETE", path, query: Query("false")));
        }

        private static GetBatchNodeFileCommand NewListingCommand(string parent)
        {
            return parent == "task"
                ? new GetBatchNodeFileCommand { JobId = "job1", TaskId = "task1", Recursive = true }
                : new GetBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1", Recursive = true };
        }

        private static GetBatchNodeFileContentCommand NewGetBatchNodeFileContentCommand(string parent)
        {
            return parent == "task"
                ? new GetBatchNodeFileContentCommand { JobId = "job1", TaskId = "task1", Path = "wd/stdout.txt" }
                : new GetBatchNodeFileContentCommand { PoolId = "pool1", ComputeNodeId = "node1", Path = "startup/stdout.txt" };
        }

        /// <summary>
        /// The query of a listing or a delete: recursive is always sent, $filter only when there is one.
        /// </summary>
        private static Dictionary<string, string> Query(string recursive, string filter = null)
        {
            Dictionary<string, string> query = new Dictionary<string, string> { { "recursive", recursive } };
            if (filter != null)
            {
                query.Add("$filter", filter);
            }

            return query;
        }

        /// <summary>
        /// The headers the service answers a file's HEAD with: the properties of a file that holds <see cref="Content"/>.
        /// </summary>
        private static Dictionary<string, string> FileHeaders(string url)
        {
            return new Dictionary<string, string>
            {
                { "ocp-creation-time", "Mon, 30 Nov 2026 07:00:00 GMT" },
                { "Last-Modified", "Mon, 30 Nov 2026 08:00:00 GMT" },
                { "ocp-batch-file-isdirectory", "False" },
                { "ocp-batch-file-url", url },
                { "ocp-batch-file-mode", "0100644" },
                { "Content-Type", "text/plain" },
                { "Content-Length", "20" },
            };
        }

        /// <summary>
        /// A page of a file listing as the service returns it, with the link to the next page if there is one.
        /// </summary>
        private static string FilesPage(string files, string nextLink, params string[] names)
        {
            IEnumerable<string> entries = names.Select(name => @"{
                'name': '" + name + "', 'url': '" + FakeBatchService.AccountUrl + files + "/" + name + @"', 'isDirectory': false,
                'properties': { 'lastModified': '2026-11-30T08:00:00Z', 'contentLength': 20, 'contentType': 'text/plain', 'fileMode': '0100644' }
            }");
            return FakeBatchService.Json("{ 'value': [ " + string.Join(", ", entries) + " ]"
                + (nextLink == null ? string.Empty : ", 'odata.nextLink': '" + nextLink + "'") + " }");
        }

        private static string TaskFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'task1',
                'url': 'https://account.westus.batch.azure.com/jobs/job1/tasks/task1',
                'eTag': '0x8DD12345678ABCD',
                'creationTime': '2026-11-30T08:00:00Z',
                'lastModified': '2026-11-30T08:00:00Z',
                'state': 'completed',
                'stateTransitionTime': '2026-11-30T08:05:00Z',
                'commandLine': '/bin/bash -c \'echo hello\'',
                'nodeInfo': { 'poolId': 'pool1', 'nodeId': 'node1' }
            }");
        }

        private static string ComputeNodeFromTheService()
        {
            return FakeBatchService.Json(@"{
                'id': 'node1',
                'url': 'https://account.westus.batch.azure.com/pools/pool1/nodes/node1',
                'state': 'idle',
                'schedulingState': 'enabled',
                'stateTransitionTime': '2026-11-30T08:00:00Z',
                'vmSize': 'standard_d2s_v3',
                'ipAddress': '10.0.0.4',
                'isDedicated': true
            }");
        }
    }
}
