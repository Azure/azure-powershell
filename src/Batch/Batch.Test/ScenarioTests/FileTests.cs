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

using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public class FileTests : BatchTestRunner
    {
        // The test pools run Linux. The tasks write this file to their working directory.
        private const string fileName = "testFile.txt";
        private const string taskFilePath = "wd/" + fileName;

        public FileTests(Xunit.Abstractions.ITestOutputHelper output) : base(output)
        {

        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestGetNodeFileContentByTask()
        {
            string poolId = "filecontentbytaskpool";
            string jobId = "nodeFileContentByTask";
            string taskId = "testTask";
            string fileContents = "test file contents";
            BatchAccountContext context = null;
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    RunTaskThatWritesFile(context, poolId, jobId, taskId, fileContents);
                },
                () =>
                {
                    ScenarioTestHelpers.DeleteJob(this, context, jobId);
                },
                $"Test-GetNodeFileContentByTask '{jobId}' '{taskId}' '{taskFilePath}' '{fileContents}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestGetNodeFileContentByComputeNode()
        {
            string poolId = "filecontentbynodepool";
            string jobId = "nodeFileContentByComputeNode";
            string taskId = "testTask";
            string fileContents = "test file contents";
            BatchAccountContext context = null;
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    RunTaskThatWritesFile(context, poolId, jobId, taskId, fileContents);
                },
                () =>
                {
                    ScenarioTestHelpers.DeleteJob(this, context, jobId);
                },
                $"Test-GetNodeFileContentByComputeNode '{poolId}' '{jobId}' '{taskId}' '{taskFilePath}' '{fileContents}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestDeleteNodeFileByTask()
        {
            BatchAccountContext context = null;
            string poolId = "deletefilebytaskpool";
            string jobId = "deletetaskFile";
            string taskId = "task1";
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    RunTaskThatWritesFile(context, poolId, jobId, taskId, "test");
                },
                () =>
                {
                    ScenarioTestHelpers.DeleteJob(this, context, jobId);
                },
                $"Test-DeleteNodeFileByTask '{jobId}' '{taskId}' '{taskFilePath}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestDeleteNodeFileByComputeNode()
        {
            BatchAccountContext context = null;
            string poolId = "deletefilebynodepool";
            string jobId = "deleteNodeFile";
            string taskId = "task1";
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    RunTaskThatWritesFile(context, poolId, jobId, taskId, "test");
                },
                () =>
                {
                    ScenarioTestHelpers.DeleteJob(this, context, jobId);
                },
                $"Test-DeleteNodeFileByComputeNode '{poolId}' '{jobId}' '{taskId}' '{taskFilePath}'"
            );
        }

        /// <summary>
        /// Creates a pool with 1 node, and a job on it with a task that writes the test file, then waits for the task.
        /// When recording, the pool is deleted after the test.
        /// </summary>
        private void RunTaskThatWritesFile(BatchAccountContext context, string poolId, string jobId, string taskId, string fileContents)
        {
            ScenarioTestHelpers.CreateTestPoolVirtualMachine(this, context, poolId, targetDedicated: 1, targetLowPriority: 0);
            ScenarioTestHelpers.CreateTestJob(this, context, jobId, poolId);
            ScenarioTestHelpers.CreateTestTask(this, context, jobId, taskId, $"/bin/bash -c 'echo {fileContents} > {fileName}'");
            ScenarioTestHelpers.WaitForTaskCompletion(this, context, jobId, taskId);
        }
    }
}
