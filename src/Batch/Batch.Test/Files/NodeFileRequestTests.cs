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
using Azure.Core.Pipeline;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.Azure.Commands.ResourceManager.Common;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using BatchErrorException = Microsoft.Azure.Batch.Protocol.Models.BatchErrorException;
using BatchException = Microsoft.Azure.Batch.Common.BatchException;
using RetryPolicyProvider = Microsoft.Azure.Batch.RetryPolicyProvider;

namespace Microsoft.Azure.Commands.Batch.Test.Files
{
    /// <summary>
    /// What the node file cmdlets send to the Batch service.
    /// </summary>
    public class NodeFileRequestTests : RMTestBase, IDisposable
    {
        private const string OldApi = "api-version=" + FakeBatchService.Track1ApiVersion;
        private const string NewApi = "api-version=" + FakeBatchService.Track2ApiVersion;
        private const string RequestId = "7d1e2f3a-8b9c-4d0e-a1f2-b3c4d5e6f701";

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

        private readonly ITestOutputHelper testOutput;
        private readonly FakeBatchService service;
        private readonly FakeBatchService track2;

        public NodeFileRequestTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
            service = new FakeBatchService(testOutput);
            track2 = new FakeBatchService(testOutput, onTrack2: true);
        }

        public void Dispose()
        {
            service.Dispose();
            track2.Dispose();
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void GetBatchNodeFileWithAPathSendsAHeadAndWritesTheFileFromTheHeaders(string parent)
        {
            string path = parent == "task" ? TaskFile : NodeFile;
            string url = parent == "task" ? TaskFileUrl : NodeFileUrl;
            string name = parent == "task" ? "wd/stdout.txt" : "startup/stdout.txt";
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(url));
            }

            PSNodeFile file = CompareHead(parent, name, path);

            Assert.Equal(url, file.Url);
            Assert.False(file.IsDirectory);
            Assert.Equal(20, file.Properties.ContentLength);
            Assert.Equal("text/plain", file.Properties.ContentType);
            Assert.Equal(new DateTime(2026, 11, 30, 7, 0, 0, DateTimeKind.Utc), file.Properties.CreationTime?.ToUniversalTime());
            Assert.Equal(new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc), file.Properties.LastModified.ToUniversalTime());
            Assert.Equal("0100644", file.Properties.FileMode);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AHeadKeepsTheLinuxFileModeEscapedUrlAndMissingCreationTime()
        {
            const string path = TaskFiles + "/wd%2Fa%20%2B%20b%23%25.txt";
            const string url = "https%3A%2F%2Faccount.westus.batch.azure.com%2Fjobs%2Fjob1%2Ftasks%2Ftask1%2Ffiles%2Fwd%252Fa%2520%252B%2520b%2523%2525.txt";
            Dictionary<string, string> headers = FileHeaders(url);
            headers.Remove("ocp-creation-time");
            headers["ocp-batch-file-mode"] = "0o100644";
            headers["Content-Length"] = "4294967297";
            headers["Content-Type"] = "text/plain; charset=utf-8";
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.On("HEAD " + path, HttpStatusCode.OK, headers: headers);
            }

            PSNodeFile file = CompareHead("task", "wd/a + b#%.txt", path);

            Assert.Equal(url, file.Url);
            Assert.Null(file.Properties.CreationTime);
            Assert.Equal("0o100644", file.Properties.FileMode);
            Assert.Equal(4294967297L, file.Properties.ContentLength);
            Assert.Equal("text/plain; charset=utf-8", file.Properties.ContentType);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ADirectoryHeadStillHasPropertiesEvenWhenMostHeadersAreMissing()
        {
            const string path = NodeFiles + "/startup%5Clogs";
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.On("HEAD " + path, () =>
                {
                    var response = new HttpResponseMessage { Content = new ByteArrayContent(Array.Empty<byte>()) };
                    response.Headers.Add("ocp-batch-file-isdirectory", "True");
                    return response;
                });
            }

            PSNodeFile file = CompareHead("node", @"startup\logs", path);

            Assert.True(file.IsDirectory);
            Assert.Null(file.Url);
            Assert.Null(file.Properties.CreationTime);
            Assert.Null(file.Properties.ContentType);
            Assert.Null(file.Properties.FileMode);
            Assert.Equal(0, file.Properties.ContentLength);
            Assert.Equal(default(DateTime), file.Properties.LastModified);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchNodeFileShowsOnlyStatusAndIdsForABodylessHeadError()
        {
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                MissingFile(account, "HEAD " + NodeFile);
                var cmdlet = new GetBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1", Path = "startup/stdout.txt" };

                BatchException error = Assert.Throws<BatchException>(() => account.Run(cmdlet));

                AssertMissingFileHead(error, account.Context.OnTrack2);
                AssertFileRead(Assert.Single(account.Requests), "HEAD", NodeFile, account.Context.OnTrack2 ? NewApi : OldApi);
            }
        }

        private PSNodeFile CompareHead(string parent, string name, string path)
        {
            PSNodeFile Read(FakeBatchService account)
            {
                var cmdlet = parent == "task"
                    ? new GetBatchNodeFileCommand { JobId = "job1", TaskId = "task1", Path = name }
                    : new GetBatchNodeFileCommand { PoolId = "pool1", ComputeNodeId = "node1", Path = name };

                PSNodeFile result = Assert.IsType<PSNodeFile>(Assert.Single(account.Run(cmdlet)));

                AssertFileRead(Assert.Single(account.Requests), "HEAD", path, account.Context.OnTrack2 ? NewApi : OldApi);
                Assert.Equal(name, result.Path);
                string from = parent == "task" ? "task \"task1\"" : "compute node \"node1\"";
                Assert.EndsWith("Getting node file \"" + name + "\" from " + from, Assert.Single(Verbose(cmdlet)));
                return result;
            }

            PSNodeFile old = Read(service);
            PSNodeFile moved = Read(track2);
            Assert.Empty(OutputComparer.Compare(old, moved, "file"));
            Assert.Null(CreatedClients.Track1(track2.Context));
            return moved;
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", null, false, "false")]
        [InlineData("task", "startswith(name,'wd')", true, "true")]
        [InlineData("task", "startswith(name,'wd/a + b&c%')", true, "true")]
        [InlineData("node", "", false, "false")]
        [InlineData("node", null, true, "true")]
        [InlineData("node", "startswith(name,'startup')", false, "false")]
        public void GetBatchNodeFileSendsTheFilterAndRecursive(string parent, string filter, bool recursive, string sentRecursive)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.OnPages("GET " + files, FilesPage(files, null, "stdout.txt"));
                GetBatchNodeFileCommand cmdlet = NewListingCommand(parent);
                cmdlet.Filter = filter;
                cmdlet.Recursive = recursive;

                List<object> output = account.Run(cmdlet);

                AssertListing(Assert.Single(account.Requests), files, sentRecursive, account.Context.OnTrack2, filter);
                Assert.Equal("stdout.txt", Assert.IsType<PSNodeFile>(Assert.Single(output)).Path);
                string verbose = string.IsNullOrEmpty(filter)
                    ? (parent == "task" ? "Getting all node files under task \"task1\"." : "Getting all node files from compute node \"node1\".")
                    : "Getting node files matching the specified OData filter from " + (parent == "task" ? "task \"task1\"." : "compute node \"node1\".");
                Assert.Collection(Verbose(cmdlet), first => Assert.EndsWith(verbose, first),
                    second => Assert.EndsWith("A max count of 1000 will be returned.", second));
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchNodeFileOfAPipedTaskListsItsFiles()
        {
            // The first route that matches wins, so the files go before the task.
            service.Handler.OnPages("GET " + TaskFiles, FilesPage(TaskFiles, null, "stdout.txt", "stderr.txt"));

            List<object> output = track2.Run(new GetBatchNodeFileCommand { Task = ReadTask(service), Filter = "startswith(name,'std')" });

            Assert.Empty(track2.Requests);
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1"),
                r => AssertListing(r, TaskFiles, "false", false, "startswith(name,'std')"));
            Assert.Equal(new[] { "stdout.txt", "stderr.txt" }, output.Cast<PSNodeFile>().Select(f => f.Path));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchNodeFileOfAPipedComputeNodeListsItsFiles()
        {
            // The first route that matches wins, so the files go before the node.
            service.Handler.OnPages("GET " + NodeFiles, FilesPage(NodeFiles, null, "startup/stdout.txt", "startup/stderr.txt"));

            List<object> output = track2.Run(new GetBatchNodeFileCommand { ComputeNode = ReadNode(service), Recursive = true });

            Assert.Empty(track2.Requests);
            Assert.Collection(service.Requests,
                r => FakeBatchService.AssertSent(r, "GET", "/pools/pool1/nodes/node1"),
                r => AssertListing(r, NodeFiles, "true", false));
            Assert.Equal(new[] { "startup/stdout.txt", "startup/stderr.txt" }, output.Cast<PSNodeFile>().Select(f => f.Path));
        }

        // Exercise file operations with a Track 2 owner even when the task was read on Track 1.
        private static PSCloudTask ReadTask(FakeBatchService account)
        {
            account.Handler.On("GET /jobs/job1/tasks/task1", HttpStatusCode.OK, TaskFromTheService());
            PSCloudTask task = Assert.IsType<PSCloudTask>(Assert.Single(account.Run(new GetBatchTaskCommand { JobId = "job1", Id = "task1" })));
            return account.Context.OnTrack2 && !FakeBatchService.IsFromTrack2(account.Requests.Last())
                ? new PSCloudTask(task.omObject, new Track2Owner(account.Context), "job1") : task;
        }

        private static PSComputeNode ReadNode(FakeBatchService account)
        {
            account.Handler.On("GET /pools/pool1/nodes/node1", HttpStatusCode.OK, ComputeNodeFromTheService());
            return Assert.IsType<PSComputeNode>(Assert.Single(account.Run(new GetBatchComputeNodeCommand { PoolId = "pool1", Id = "node1" })));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(NodeFiles, NodeFile, "startup/stdout.txt")]
        [InlineData(TaskFiles, TaskFile, "wd/stdout.txt")]
        public void EachPipedParentOwnsEveryPageAndTheDownload(string files, string path, string name)
        {
            const string filter = "endswith(name,'.txt')";
            const string next = "&recursive=true&$skiptoken=page%2B2";
            var cmdlet = new GetBatchNodeFileCommand { Filter = filter, Recursive = true, MaxCount = 2 };
            using (var other = new FakeBatchService(testOutput, onTrack2: true))
            {
                List<object> ListAndDownload(FakeBatchService account)
                {
                    account.Handler.On("GET " + path, HttpStatusCode.OK, Content)
                        .OnPages("GET " + files,
                            FilesPage(files, FakeBatchService.AccountUrl + files + "?" + OldApi + next, "z.txt"),
                            FilesPage(files, null, name, "a.txt"));
                    cmdlet.Task = files == TaskFiles ? ReadTask(account) : null;
                    cmdlet.ComputeNode = files == NodeFiles ? ReadNode(account) : null;

                    List<object> output = other.Run(cmdlet);

                    Assert.Equal(new[] { "z.txt", name }, output.Cast<PSNodeFile>().Select(f => f.Path));
                    Assert.EndsWith("A max count of 2 will be returned.", Verbose(cmdlet).Last());
                    using (var stream = new MemoryStream())
                    {
                        other.Run(new GetBatchNodeFileContentCommand { InputObject = (PSNodeFile)output[1], DestinationStream = stream });
                        Assert.Equal(Content, Encoding.UTF8.GetString(stream.ToArray()));
                    }
                    string api = account.Context.OnTrack2 ? NewApi : OldApi;
                    Assert.Collection(account.Requests,
                        r =>
                        {
                            if (files == TaskFiles)
                            {
                                FakeBatchService.AssertSent(r, "GET", "/jobs/job1/tasks/task1", apiVersion: FakeBatchService.Track1ApiVersion);
                            }
                            else
                            {
                                account.AssertApiVersion(r);
                            }
                        },
                        r => AssertListing(r, files, "true", account.Context.OnTrack2, filter),
                        r => AssertFileRequest(r, "GET", files, api + next),
                        r => AssertFileRead(r, "GET", path, api));
                    return output;
                }

                List<object> old = ListAndDownload(service);
                List<object> moved = ListAndDownload(track2);
                Assert.Empty(OutputComparer.Compare(old, moved, "files"));
                Assert.Empty(other.Requests);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AKeySwitchClosesThePipedTaskBeforeOrDuringTheFileList()
        {
            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, ReadTask,
                task => new GetBatchNodeFileCommand { Task = (PSCloudTask)task });
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, TaskFiles,
                (account, maxCount) => new GetBatchNodeFileCommand { Task = ReadTask(account), MaxCount = maxCount },
                "{ 'name': 'stdout.txt' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AKeySwitchClosesThePipedNodeBeforeOrDuringTheFileList()
        {
            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, ReadNode,
                node => new GetBatchNodeFileCommand { ComputeNode = (PSComputeNode)node });
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, NodeFiles,
                (account, maxCount) => new GetBatchNodeFileCommand { ComputeNode = ReadNode(account), MaxCount = maxCount },
                "{ 'name': 'stdout.txt' }");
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
            string[] pages =
            {
                FilesPage(files, FakeBatchService.AccountUrl + files + "?" + OldApi + "&recursive=false&$skiptoken=page%2B2",
                    Enumerable.Range(1, 1000).Select(i => "file" + i + ".txt").ToArray()),
                FilesPage(files, FakeBatchService.AccountUrl + files + "?" + OldApi + "&recursive=false&$skiptoken=page%2B3",
                    "file1001.txt", "file1002.txt"),
                FilesPage(files, null, "file1003.txt")
            };
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.OnPages("GET " + files, pages);
                GetBatchNodeFileCommand cmdlet = NewListingCommand(parent);
                cmdlet.Recursive = false;
                if (maxCount.HasValue)
                {
                    cmdlet.MaxCount = maxCount.Value;
                }

                List<object> output = account.Run(cmdlet);

                Assert.Equal(pagesRead, account.Requests.Count);
                AssertListing(account.Requests[0], files, "false", account.Context.OnTrack2);
                for (int page = 2; page <= pagesRead; page++)
                {
                    // Track 2 replaces the API version, not the token or the other parameters.
                    string api = account.Context.OnTrack2 ? NewApi : OldApi;
                    AssertFileRequest(account.Requests[page - 1], "GET", files, api + "&recursive=false&$skiptoken=page%2B" + page);
                }

                Assert.Equal(Enumerable.Range(1, filesWritten).Select(i => "file" + i + ".txt"), output.Cast<PSNodeFile>().Select(f => f.Path));
                if (maxCount <= 0)
                {
                    Assert.Single(Verbose(cmdlet));
                }
                else
                {
                    string limit = "A max count of " + (maxCount ?? 1000) + " will be returned.";
                    Assert.EndsWith(limit, Assert.Single(Verbose(cmdlet).Skip(1)));
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListKeepsThePropertiesOfFilesAndPartiallyPopulatedDirectories()
        {
            string page = FakeBatchService.Json(@"{ 'value': [
                { 'name': 'wd/output', 'url': 'https://ACCOUNT.westus.batch.azure.com/files/wd%2Foutput', 'isDirectory': false,
                  'properties': { 'lastModified': '2026-12-01T18:36:44.998554Z', 'contentLength': '4294967297',
                    'contentType': 'text/plain', 'fileMode': '0o100644' } },
                { 'name': 'wd', 'isDirectory': true, 'properties': { 'lastModified': '2026-12-01T18:30:00Z', 'contentLength': 0,
                    'creationTime': null, 'contentType': null, 'fileMode': null } },
                { 'name': 'none', 'isDirectory': true },
                { 'name': 'zero', 'url': null, 'properties': { 'creationTime': '2026-12-02T01:00:00.1234567+02:00',
                    'lastModified': '2026-12-02T00:00:00Z', 'contentLength': 0, 'contentType': '', 'fileMode': '' } }
            ] }");
            service.Handler.OnPages("GET " + TaskFiles, page);
            track2.Handler.OnPages("GET " + TaskFiles, page);

            List<object> old = service.Run(NewListingCommand("task"));
            List<object> moved = track2.Run(NewListingCommand("task"));

            AssertListing(Assert.Single(service.Requests), TaskFiles, "true", false);
            AssertListing(Assert.Single(track2.Requests), TaskFiles, "true", true);
            Assert.Empty(OutputComparer.Compare(old, moved, "files"));
            PSNodeFile[] files = moved.Cast<PSNodeFile>().ToArray();
            Assert.Equal(new[] { "wd/output", "wd", "none", "zero" }, files.Select(f => f.Path));
            Assert.Null(files[0].Properties.CreationTime);
            Assert.Equal(4294967297L, files[0].Properties.ContentLength);
            Assert.Equal("0o100644", files[0].Properties.FileMode);
            Assert.True(files[1].IsDirectory);
            Assert.Null(files[1].Properties.ContentType);
            Assert.Null(files[2].Properties);
            Assert.Null(files[3].IsDirectory);
            Assert.Equal(DateTimeKind.Utc, files[3].Properties.LastModified.Kind);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("ids")]
        [InlineData("node")]
        [InlineData("task")]
        public void AnErrorOnTheSecondPageLeavesTheFirstPageInThePipeline(string parent)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            string page2 = files + "/page2";
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                string api = account.Context.OnTrack2 ? NewApi : OldApi;
                account.Handler.On("GET " + page2, HttpStatusCode.Forbidden, FakeBatchService.Json("{ 'code': 'AccessDenied' }"))
                    .OnPages("GET " + files, FilesPage(files, FakeBatchService.AccountUrl + page2 + "?" + api, "z", "a"));
                GetBatchNodeFileCommand cmdlet = parent == "ids" ? NewListingCommand("node")
                    : parent == "task" ? new GetBatchNodeFileCommand { Task = ReadTask(account), Recursive = true }
                    : new GetBatchNodeFileCommand { ComputeNode = ReadNode(account), Recursive = true };
                int before = account.Requests.Count;
                var output = new List<object>();

                BatchException error = Assert.Throws<BatchException>(() => account.Run(cmdlet, output));

                Assert.Equal(HttpStatusCode.Forbidden, error.RequestInformation.HttpStatusCode);
                Assert.Equal("AccessDenied", error.RequestInformation.BatchError.Code);
                Assert.Equal(new[] { "z", "a" }, output.Cast<PSNodeFile>().Select(f => f.Path));
                Assert.Collection(account.Requests.Skip(before),
                    r => AssertListing(r, files, "true", account.Context.OnTrack2),
                    r => AssertFileRequest(r, "GET", page2, api));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", false)]
        [InlineData("node", false)]
        [InlineData("task", true)]
        [InlineData("node", true)]
        public void ATrack2FileRemembersItsParentAndAccountForBothConsumers(string parent, bool fromList)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            string name = parent == "task" ? "wd/stdout.txt" : "startup/stdout.txt";
            string path = parent == "task" ? TaskFile : NodeFile;
            // No URL for the listed file, an unrelated one on HEAD. Neither can supply the IDs or the account.
            track2.Handler.On("GET " + path, HttpStatusCode.OK, Content)
                .On("DELETE " + path, HttpStatusCode.OK)
                .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders("https%3A%2F%2Fother.invalid%2Ffile"))
                .OnPages("GET " + files, FakeBatchService.Json("{ 'value': [ { 'name': '" + name + "' } ] }"));
            GetBatchNodeFileCommand lookup = NewListingCommand(parent);
            lookup.Recursive = fromList;
            lookup.Path = fromList ? null : name;
            PSNodeFile file = Assert.IsType<PSNodeFile>(Assert.Single(track2.Run(lookup)));
            var other = new Track2TestContext(null, "other", "https://other.eastus.batch.azure.com", service.Handler, FakeBatchService.AccountKey)
            {
                OnTrack2 = true
            };

            using (var stream = new MemoryStream())
            {
                Assert.Empty(FakeBatchService.RunWithoutRequests(new GetBatchNodeFileContentCommand
                {
                    InputObject = file, DestinationStream = stream, ByteRangeStart = 2, ByteRangeEnd = 7,
                    BatchContext = other, BatchClient = new BatchClient()
                }));
                Assert.Equal(Content, Encoding.UTF8.GetString(stream.ToArray()));
            }
            Assert.Empty(FakeBatchService.RunWithoutRequests(new RemoveBatchNodeFileCommand
            {
                InputObject = file, Force = true, BatchContext = other, BatchClient = new BatchClient()
            }));

            Assert.Empty(service.Requests);
            Assert.Collection(track2.Requests,
                r =>
                {
                    if (fromList)
                    {
                        AssertListing(r, files, "true", true);
                    }
                    else
                    {
                        AssertFileRead(r, "HEAD", path, NewApi);
                    }
                },
                r => AssertFileRead(r, "GET", path, NewApi, "bytes=2-7"),
                r => AssertFileRequest(r, "DELETE", path, "recursive=false&" + OldApi));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void PublicDotNetCallsOnATrack2FileUseTrack1InTheOriginatingAccount(string parent)
        {
            string files = parent == "task" ? TaskFiles : NodeFiles;
            string path = parent == "task" ? TaskFile : NodeFile;
            track2.Handler.On("GET " + path, HttpStatusCode.OK, Content)
                .On("DELETE " + path, HttpStatusCode.OK)
                .OnPages("GET " + files, FilesPage(files, null, parent == "task" ? "wd/stdout.txt" : "startup/stdout.txt"));
            PSNodeFile file = Assert.IsType<PSNodeFile>(Assert.Single(track2.Run(NewListingCommand(parent))));
            var client = new BatchClient();

            using (var stream = new MemoryStream())
            {
                client.DownloadNodeFile(new DownloadNodeFileOptions(service.Context, null, null, null, null, null,
                    file, null, stream, new DownloadNodeFileOptions.ByteRange(2, 7)));
                Assert.Equal(Content, Encoding.UTF8.GetString(stream.ToArray()));
            }
            client.DeleteNodeFile(true, new NodeFileOperationParameters(service.Context, null, null, null, null, null, file));

            Assert.Empty(service.Requests);
            Assert.Collection(track2.Requests,
                r => AssertListing(r, files, "true", true),
                r => AssertFileRead(r, "GET", path, OldApi, "bytes=2-7"),
                r => AssertFileRequest(r, "DELETE", path, "recursive=true&" + OldApi));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void NothingIsSentForAFileReadBeforeAKeySwitch(string parent)
        {
            PSNodeFile Read(FakeBatchService account)
            {
                string files = parent == "task" ? TaskFiles : NodeFiles;
                account.Handler.OnPages("GET " + files, FilesPage(files, null, "stdout.txt"));
                return Assert.IsType<PSNodeFile>(Assert.Single(account.Run(NewListingCommand(parent))));
            }

            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, Read,
                file => new RemoveBatchNodeFileCommand { InputObject = (PSNodeFile)file, Force = true });
            FakeBatchService.AssertClosedAfterAKeySwitch(testOutput, Read,
                file => new GetBatchNodeFileContentCommand { InputObject = (PSNodeFile)file, DestinationStream = Stream.Null, ByteRangeEnd = 7 });

            // A customer's own .NET code, with a context for another account.
            PSNodeFile fileOfTrack2 = Read(track2);
            track2.SwitchKey();
            var client = new BatchClient();
            track2.AssertClosed(() => client.DeleteNodeFile(null, new NodeFileOperationParameters(service.Context, null, null, null, null, null, fileOfTrack2)));
            track2.AssertClosed(() => client.DownloadNodeFile(new DownloadNodeFileOptions(
                service.Context, null, null, null, null, null, fileOfTrack2, null, Stream.Null, null)));
            Assert.Empty(service.Requests);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void AListOfFilesStopsAfterAKeySwitch(string parent)
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, parent == "task" ? TaskFiles : NodeFiles, (account, maxCount) =>
            {
                GetBatchNodeFileCommand cmdlet = NewListingCommand(parent);
                cmdlet.MaxCount = maxCount;
                return cmdlet;
            }, "{ 'name': 'stdout.txt' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ADownloadStopsBeforeTheGetAfterAKeySwitch()
        {
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.On("HEAD " + TaskFile, () =>
                {
                    account.SwitchKey();
                    return new HttpResponseMessage { Content = new ByteArrayContent(Array.Empty<byte>()) };
                });
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
                cmdlet.DestinationStream = Stream.Null;

                account.AssertClosed(() => account.Run(cmdlet), requests: 1);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListEntryWithoutANameCannotBeUsedAsTheFilesCollection()
        {
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                account.Handler.OnPages("GET " + TaskFiles, FakeBatchService.Json("{ 'value': [ { 'isDirectory': true } ] }"));
                PSNodeFile file = Assert.IsType<PSNodeFile>(Assert.Single(account.Run(NewListingCommand("task"))));

                var error = Assert.Throws<Microsoft.Rest.ValidationException>(() => account.Run(
                    new GetBatchNodeFileContentCommand { InputObject = file, DestinationStream = Stream.Null }));

                Assert.Equal("filePath", error.Target);
                AssertListing(Assert.Single(account.Requests), TaskFiles, "true", account.Context.OnTrack2);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void GetBatchNodeFileContentToAStreamSendsAHeadThenAGet(string parent)
        {
            string path = parent == "task" ? TaskFile : NodeFile;
            // The stream already holds an earlier download and is at its end, as when a caller writes several files to one
            // stream. The earlier text is longer than the file, so writing from the start would leave some of it behind.
            string earlier = "Output of an earlier download\n";
            foreach (FakeBatchService account in new[] { service, track2 })
            using (MemoryStream stream = new MemoryStream())
            {
                string api = account.Context.OnTrack2 ? NewApi : OldApi;
                account.Handler
                    .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(parent == "task" ? TaskFileUrl : NodeFileUrl))
                    .On("GET " + path, HttpStatusCode.OK, Content);
                byte[] earlierBytes = Encoding.UTF8.GetBytes(earlier);
                stream.Write(earlierBytes, 0, earlierBytes.Length);
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                cmdlet.DestinationStream = stream;

                List<object> output = account.Run(cmdlet);

                Assert.Collection(account.Requests,
                    r => AssertFileRead(r, "HEAD", path, api),
                    r => AssertFileRead(r, "GET", path, api));
                Assert.Empty(output);
                Mock.Get(cmdlet.CommandRuntime).Verify(r => r.WriteVerbose(It.IsAny<string>()), Times.Never);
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
        [InlineData("task", 0L, 0L, "bytes=0-0")]
        [InlineData("node", 10L, null, "bytes=10-9223372036854775807")]
        [InlineData("node", null, 99L, "bytes=0-99")]
        [InlineData("node", 10L, 99L, "bytes=10-99")]
        [InlineData("node", 15L, 9L, "bytes=15-9")]
        public void GetBatchNodeFileContentSendsTheByteRangeWithTheGet(string parent, long? start, long? end, string sentRange)
        {
            // Without -ByteRangeEnd the end sent is the largest long; without -ByteRangeStart the start sent is 0.
            string path = parent == "task" ? TaskFile : NodeFile;
            foreach (FakeBatchService account in new[] { service, track2 })
            using (MemoryStream stream = new MemoryStream())
            {
                string api = account.Context.OnTrack2 ? NewApi : OldApi;
                account.Handler
                    .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(parent == "task" ? TaskFileUrl : NodeFileUrl))
                    .On("GET " + path, HttpStatusCode.OK, Content);
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                cmdlet.DestinationStream = stream;
                cmdlet.ByteRangeStart = start;
                cmdlet.ByteRangeEnd = end;

                Assert.Empty(account.Run(cmdlet));

                Assert.Collection(account.Requests,
                    r => AssertFileRead(r, "HEAD", path, api),
                    r => AssertFileRead(r, "GET", path, api, sentRange));
                string verbose = $"Downloading byte range {start ?? 0} to {end ?? long.MaxValue}";
                Mock.Get(cmdlet.CommandRuntime).Verify(r => r.WriteVerbose(It.Is<string>(line => line.EndsWith(verbose))), Times.Once);
                Assert.Equal(Content, Encoding.UTF8.GetString(stream.ToArray()));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void SevenBrokenGetsLeaveTheLocalCopyAlone(bool earlyEof)
        {
            EnableDownloadRetries();
            string destination = Path.GetFullPath("NodeFileRequestTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(destination, "keep this copy");
                track2.Handler.On("HEAD " + TaskFile, HttpStatusCode.OK, headers: FileHeaders(TaskFileUrl, 0))
                    .On("GET " + TaskFile, () =>
                    {
                        // Windows PowerShell can report the end of a short body instead of throwing.
                        Action fail = () => throw new IOException("Broken read.");
                        var body = new StreamContent(new DownloadBody("partial", earlyEof ? null : fail));
                        body.Headers.ContentLength = Content.Length;
                        return new HttpResponseMessage { Content = body };
                    });
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
                cmdlet.DestinationPath = destination;

                Assert.Throws<IOException>(() => track2.Run(cmdlet));

                Assert.Equal(8, track2.Requests.Count);
                AssertFileRead(track2.Requests[0], "HEAD", TaskFile, NewApi);
                Assert.All(track2.Requests.Skip(1), r => AssertFileRead(r, "GET", TaskFile, NewApi));
                Assert.Equal("keep this copy", File.ReadAllText(destination));
            }
            finally
            {
                File.Delete(destination);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ABodyThatBreaksOnceIsRetriedBeforeWritingWithAzTracing()
        {
            service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.LinearRetryProvider(TimeSpan.FromMilliseconds(1), 6));
            EnableDownloadRetries();
            string before = "X" + new string('-', Content.Length) + "Y";
            foreach (FakeBatchService account in new[] { service, track2 })
            using (var destination = new MemoryStream(Encoding.UTF8.GetBytes(before)))
            {
                destination.Position = 1;
                string atBreak = null;
                var broken = new DownloadBody("Hello", () =>
                {
                    atBreak = Encoding.UTF8.GetString(destination.ToArray());
                    throw new IOException("The connection closed.");
                });
                int gets = 0;
                account.Handler.On("HEAD " + TaskFile, HttpStatusCode.OK, headers: FileHeaders(TaskFileUrl, 70 * 1024 * 1024))
                    .On("GET " + TaskFile, () => new HttpResponseMessage
                    {
                        Content = new StreamContent(++gets == 1 ? broken : new DownloadBody(Content))
                    });
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
                cmdlet.ByteRangeEnd = Content.Length - 1;
                cmdlet.DestinationStream = destination;

                // Az installs this interceptor even without -Debug. On Track 1 it reads the body inside the retry loop.
                var text = new ConcurrentQueue<string>();
                var tracer = new ServiceClientTracingInterceptor(text, clientRequestId: Guid.NewGuid().ToString());
                bool enabled = ServiceClientTracing.IsEnabled;
                ServiceClientTracing.IsEnabled = true;
                ServiceClientTracing.AddTracingInterceptor(tracer);
                try
                {
                    Assert.Empty(account.Run(cmdlet));
                }
                finally
                {
                    ServiceClientTracing.RemoveTracingInterceptor(tracer);
                    ServiceClientTracing.IsEnabled = enabled;
                }

                string api = account.Context.OnTrack2 ? NewApi : OldApi;
                Assert.Collection(account.Requests,
                    r => AssertFileRead(r, "HEAD", TaskFile, api),
                    r => AssertFileRead(r, "GET", TaskFile, api, "bytes=0-19"),
                    r => AssertFileRead(r, "GET", TaskFile, api, "bytes=0-19"));
                Assert.Equal(before, atBreak);
                Assert.Contains(Content.Trim(), string.Concat(text));
                Assert.Equal("X" + Content + "Y", Encoding.UTF8.GetString(destination.ToArray()));
                Assert.Equal(Content.Length + 1, destination.Position);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFullDiskDoesNotRepeatTheGet()
        {
            EnableDownloadRetries();
            var error = new IOException("Disk full.");
            var destination = new Mock<Stream>();
            destination.SetupGet(s => s.CanWrite).Returns(true);
            destination.Setup(s => s.WriteAsync(It.IsAny<byte[]>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Throws(error);
            track2.Handler.On("HEAD " + TaskFile, HttpStatusCode.OK, headers: FileHeaders(TaskFileUrl))
                .On("GET " + TaskFile, () => new HttpResponseMessage { Content = new StreamContent(new DownloadBody(Content)) });
            GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
            cmdlet.DestinationStream = destination.Object;

            Assert.Same(error, Assert.Throws<IOException>(() => track2.Run(cmdlet)));

            Assert.Collection(track2.Requests,
                r => AssertFileRead(r, "HEAD", TaskFile, NewApi),
                r => AssertFileRead(r, "GET", TaskFile, NewApi));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AStalledDownloadRetriesOnTimeoutButNotOnStop(bool stop)
        {
            EnableDownloadRetries(retries: 1, shortTimeout: !stop);
            using (var stream = new MemoryStream())
            using (var closed = new ManualResetEventSlim())
            {
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("node");
                cmdlet.DestinationStream = stream;
                Task stopping = Task.CompletedTask;
                track2.Handler.On("HEAD " + NodeFile, HttpStatusCode.OK, headers: FileHeaders(NodeFileUrl))
                    .On("GET " + NodeFile, () =>
                    {
                        closed.Reset();
                        var body = new DownloadBody("partial", () =>
                        {
                            if (stop)
                            {
                                stopping = Task.Run(() => CtrlC.Press(cmdlet));
                            }
                            Assert.True(closed.Wait(TimeSpan.FromSeconds(10)), "The blocked read was not interrupted.");
                        }, closed.Set);
                        return new HttpResponseMessage { Content = new StreamContent(body) };
                    });

                Assert.ThrowsAny<OperationCanceledException>(() => track2.Run(cmdlet));
                await stopping;

                Assert.True(closed.IsSet);
                Assert.Equal(0, stream.Length);
                Assert.Equal(stop ? 2 : 3, track2.Requests.Count);
                AssertFileRead(track2.Requests[0], "HEAD", NodeFile, NewApi);
                Assert.All(track2.Requests.Skip(1), r => AssertFileRead(r, "GET", NodeFile, NewApi));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task", Content)]
        [InlineData("node", Content)]
        [InlineData("task", "")]
        public void GetBatchNodeFileContentToADestinationPathWritesTheFile(string parent, string content)
        {
            string path = parent == "task" ? TaskFile : NodeFile;
            string destination = Path.GetFullPath("NodeFileRequestTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                foreach (FakeBatchService account in new[] { service, track2 })
                {
                    string api = account.Context.OnTrack2 ? NewApi : OldApi;
                    account.Handler
                        .On("HEAD " + path, HttpStatusCode.OK, headers: FileHeaders(parent == "task" ? TaskFileUrl : NodeFileUrl, content.Length))
                        .On("GET " + path, HttpStatusCode.OK, content);
                    File.WriteAllText(destination, "This older copy is longer than the new one.");
                    GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                    cmdlet.DestinationPath = destination;

                    Assert.Empty(account.Run(cmdlet));

                    Assert.Collection(account.Requests,
                        r => AssertFileRead(r, "HEAD", path, api),
                        r => AssertFileRead(r, "GET", path, api));
                    string verbose = $"Downloading node file {cmdlet.Path} to: {destination}";
                    Mock.Get(cmdlet.CommandRuntime).Verify(r => r.WriteVerbose(It.Is<string>(line => line.EndsWith(verbose))), Times.Once);
                    Assert.Equal(content, File.ReadAllText(destination));
                }
            }
            finally
            {
                File.Delete(destination);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ALocalPathThatCannotBeOpenedClosesTheStreamWithoutRetrying()
        {
            EnableDownloadRetries();
            string destination = Path.GetFullPath(Path.Combine("NodeFileRequestTests-" + Guid.NewGuid().ToString("N"), "file.txt"));
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                var body = new DownloadBody(Content);
                account.Handler.On("HEAD " + TaskFile, HttpStatusCode.OK, headers: FileHeaders(TaskFileUrl))
                    .On("GET " + TaskFile, () => new HttpResponseMessage { Content = new StreamContent(body) });
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
                cmdlet.DestinationPath = destination;

                Assert.Throws<DirectoryNotFoundException>(() => account.Run(cmdlet));

                Assert.Equal(account.Context.OnTrack2, !body.CanRead);
                Assert.Equal(account.Context.OnTrack2 ? 2 : 1, account.Requests.Count);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ADownloadKeepsTheConnectionErrorOfTheGet()
        {
            foreach (FakeBatchService account in new[] { service, track2 })
            {
                string api = account.Context.OnTrack2 ? NewApi : OldApi;
                var error = new HttpRequestException("No such host is known.");
                account.Handler.On("HEAD " + TaskFile, HttpStatusCode.OK, headers: FileHeaders(TaskFileUrl))
                    .OnNoAnswer("GET " + TaskFile, () => error);
                // Track 2 doesn't try again here either.
                account.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.NoRetryProvider());
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
                cmdlet.DestinationStream = Stream.Null;

                Assert.Same(error, Assert.Throws<HttpRequestException>(() => account.Run(cmdlet)));

                Assert.Collection(account.Requests,
                    r => AssertFileRead(r, "HEAD", TaskFile, api),
                    r => AssertFileRead(r, "GET", TaskFile, api));
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFailedHeadKeepsTheLocalCopyAndSendsNoGet()
        {
            string destination = Path.GetFullPath("NodeFileRequestTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(destination, "keep this copy");
                foreach (FakeBatchService account in new[] { service, track2 })
                {
                    MissingFile(account, "HEAD " + TaskFile);
                    GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand("task");
                    cmdlet.DestinationPath = destination;

                    BatchException error = Assert.Throws<BatchException>(() => account.Run(cmdlet));

                    AssertFileRead(Assert.Single(account.Requests), "HEAD", TaskFile, account.Context.OnTrack2 ? NewApi : OldApi);
                    AssertMissingFileHead(error, account.Context.OnTrack2);
                    Assert.Equal("keep this copy", File.ReadAllText(destination));
                }
            }
            finally
            {
                File.Delete(destination);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void AFileThatDisappearsBetweenHeadAndGetDoesNotTruncateTheDestination(bool piped)
        {
            string destination = Path.GetFullPath("NodeFileRequestTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(destination, "keep this copy");
                track2.Handler.On("HEAD " + NodeFile, HttpStatusCode.OK, headers: FileHeaders(NodeFileUrl));
                MissingFile(track2, "GET " + NodeFile);
                GetBatchNodeFileContentCommand cmdlet = piped
                    ? new GetBatchNodeFileContentCommand
                    {
                        InputObject = Assert.IsType<PSNodeFile>(Assert.Single(track2.Run(new GetBatchNodeFileCommand
                        {
                            PoolId = "pool1", ComputeNodeId = "node1", Path = "startup/stdout.txt"
                        })))
                    }
                    : NewGetBatchNodeFileContentCommand("node");
                cmdlet.DestinationPath = destination;
                cmdlet.ByteRangeEnd = 1;

                BatchException error = Assert.Throws<BatchException>(() => track2.Run(cmdlet));

                Assert.Collection(track2.Requests,
                    r => AssertFileRead(r, "HEAD", NodeFile, NewApi),
                    r => AssertFileRead(r, "GET", NodeFile, NewApi, "bytes=0-1"));
                Assert.Equal(HttpStatusCode.NotFound, error.RequestInformation.HttpStatusCode);
                Assert.Equal("FileNotFound", error.RequestInformation.BatchError.Code);
                Assert.Equal(RequestId, error.RequestInformation.ServiceRequestId);
                Assert.Null(error.RequestInformation.ClientRequestId);
                Assert.Equal(HttpMethod.Get, Assert.IsType<BatchErrorException>(error.InnerException).Request.Method);
                Assert.Equal("keep this copy", File.ReadAllText(destination));
            }
            finally
            {
                File.Delete(destination);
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
                var cmdlet = new GetBatchNodeFileContentCommand { InputObject = file, DestinationStream = stream };
                Assert.Empty(track2.Run(cmdlet));

                Assert.Empty(track2.Requests);
                Assert.Collection(service.Requests,
                    r => AssertListing(r, files, "true", false),
                    r => AssertFileRead(r, "GET", path, OldApi));
                Assert.Equal(Content, Encoding.UTF8.GetString(stream.ToArray()));

                // The next piped file has the same name but came from a different account on the new SDK.
                track2.Handler.On("GET " + path, HttpStatusCode.OK, "next")
                    .OnPages("GET " + files, FilesPage(files, null, file.Path));
                cmdlet.InputObject = Assert.IsType<PSNodeFile>(Assert.Single(track2.Run(NewListingCommand(parent))));
                Assert.Empty(track2.Run(cmdlet));
                Assert.Collection(track2.Requests,
                    r => AssertListing(r, files, "true", true),
                    r => AssertFileRead(r, "GET", path, NewApi));
                Assert.Equal(Content + "next", Encoding.UTF8.GetString(stream.ToArray()));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("task")]
        [InlineData("node")]
        public void AnErrorIsTheSameOnBothSdks(string parent)
        {
            FakeBatchService.AssertSameError(testOutput, () => NewListingCommand(parent));
            FakeBatchService.AssertSameError(testOutput, () =>
            {
                GetBatchNodeFileCommand cmdlet = NewListingCommand(parent);
                cmdlet.Path = "wd/stdout.txt";
                return cmdlet;
            });
            // The HEAD of a download. Its GET has tests of its own.
            FakeBatchService.AssertSameError(testOutput, () =>
            {
                GetBatchNodeFileContentCommand cmdlet = NewGetBatchNodeFileContentCommand(parent);
                cmdlet.DestinationStream = Stream.Null;
                return cmdlet;
            });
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

        private static void MissingFile(FakeBatchService account, string request)
        {
            string body = request.StartsWith("HEAD ") ? string.Empty :
                FakeBatchService.Json("{ 'code': 'FileNotFound', 'message': { 'value': 'The specified file does not exist.' } }");
            account.Handler.On(request, HttpStatusCode.NotFound, body,
                new Dictionary<string, string> { { "Request-Id", RequestId } }, "The specified file does not exist.");
        }

        private static void AssertMissingFileHead(BatchException error, bool onTrack2)
        {
            Assert.Equal(string.Join(Environment.NewLine, "HttpStatusCode: NotFound", "StatusMessage: The specified file does not exist.",
                "ClientRequestId: ", "RequestId: " + (onTrack2 ? RequestId : string.Empty), string.Empty), error.Message);
            Assert.Null(error.RequestInformation.BatchError);
            Assert.Null(error.RequestInformation.ClientRequestId);
            Assert.Equal(HttpMethod.Head, Assert.IsType<BatchErrorException>(error.InnerException).Request.Method);
        }

        private static void AssertFileRead(RecordedRequest request, string method, string path, string api, string range = null)
        {
            AssertFileRequest(request, method, path, api, range);
            if (method == "GET" && api == NewApi)
            {
                Assert.Equal("application/octet-stream", Assert.Contains("Accept", request.Headers));
                Assert.Equal("true", Assert.Contains("return-client-request-id", request.Headers));
                Assert.DoesNotContain("Accept-Language", request.Headers);
            }
            else
            {
                Assert.Equal("en-US", Assert.Contains("Accept-Language", request.Headers));
                Assert.DoesNotContain("return-client-request-id", request.Headers);
            }
            Assert.False(string.IsNullOrEmpty(request.Authorization));
            Assert.Contains("ocp-date", request.Headers);
        }

        private static void AssertFileRequest(RecordedRequest request, string method, string path, string query, string range = null)
        {
            Assert.Equal(method + " " + FakeBatchService.AccountUrl + path + "?" + query, request.Method + " " + request.Uri.AbsoluteUri);
            Assert.True(string.IsNullOrEmpty(request.Body));
            Assert.False(string.IsNullOrEmpty(Assert.Contains("client-request-id", request.Headers)));
            Assert.DoesNotContain("Range", request.Headers);
            if (range == null)
            {
                Assert.DoesNotContain("ocp-range", request.Headers);
            }
            else
            {
                Assert.Equal(range, Assert.Contains("ocp-range", request.Headers));
            }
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

        private static IEnumerable<string> Verbose(BatchObjectModelCmdletBase cmdlet)
        {
            return Mock.Get(cmdlet.CommandRuntime).Invocations.Where(call => call.Method.Name == nameof(ICommandRuntime.WriteVerbose))
                .Select(call => (string)call.Arguments[0]);
        }

        private static void AssertListing(RecordedRequest request, string files, string recursive, bool onTrack2, string filter = null)
        {
            string clause = string.IsNullOrEmpty(filter) ? string.Empty : "&$filter=" + Uri.EscapeDataString(filter);
            string query = onTrack2 ? NewApi + clause + "&recursive=" + recursive : "recursive=" + recursive + "&" + OldApi + clause;
            AssertFileRequest(request, "GET", files, query);
            if (onTrack2)
            {
                Assert.Equal("true", Assert.Contains("return-client-request-id", request.Headers));
                Assert.Equal("application/json", Assert.Contains("Accept", request.Headers));
            }
            else
            {
                Assert.Equal("en-US", Assert.Contains("Accept-Language", request.Headers));
            }
        }

        /// <summary>
        /// The headers the service answers a file's HEAD with: the properties of a file that holds <see cref="Content"/>.
        /// </summary>
        private static Dictionary<string, string> FileHeaders(string url, long length = 20)
        {
            return new Dictionary<string, string>
            {
                { "ocp-creation-time", "Mon, 30 Nov 2026 07:00:00 GMT" },
                { "Last-Modified", "Mon, 30 Nov 2026 08:00:00 GMT" },
                { "ocp-batch-file-isdirectory", "False" },
                { "ocp-batch-file-url", url },
                { "ocp-batch-file-mode", "0100644" },
                { "Content-Type", "text/plain" },
                { "Content-Length", length.ToString(CultureInfo.InvariantCulture) },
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

        private void EnableDownloadRetries(int retries = 6, bool shortTimeout = false)
        {
            track2.Context.ConfigureTrack2 = options =>
            {
                options.Retry.MaxRetries = retries;
                options.Retry.Delay = TimeSpan.FromMilliseconds(1);
                if (shortTimeout)
                {
                    options.AddPolicy(new ShortDownloadTimeout(), HttpPipelinePosition.PerCall);
                }
            };
        }

        private sealed class ShortDownloadTimeout : HttpPipelineSynchronousPolicy
        {
            public override void OnSendingRequest(HttpMessage message)
            {
                if (message.Request.Method == RequestMethod.Get)
                {
                    Assert.Equal(TimeSpan.FromMinutes(3), message.NetworkTimeout);
                    message.NetworkTimeout = TimeSpan.FromMilliseconds(500);
                }
            }
        }

        private sealed class DownloadBody : MemoryStream
        {
            private readonly Action atEnd;
            private readonly Action onClose;

            public DownloadBody(string text, Action atEnd = null, Action onClose = null)
                : base(Encoding.UTF8.GetBytes(text), writable: false)
            {
                this.atEnd = atEnd;
                this.onClose = onClose;
            }

            public override bool CanSeek => false;

            public override int Read(byte[] buffer, int offset, int count)
            {
                int read = base.Read(buffer, offset, count);
                if (read == 0)
                {
                    atEnd?.Invoke();
                }
                return read;
            }

            protected override void Dispose(bool disposing)
            {
                onClose?.Invoke();
                base.Dispose(disposing);
            }
        }
    }
}
