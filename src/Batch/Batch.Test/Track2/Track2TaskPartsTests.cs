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

using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Xunit;
using Xunit.Abstractions;
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// The constraints and output files that tasks share with the job manager task: Track 2 has to send what Track 1 sends.
    /// </summary>
    public class Track2TaskPartsTests
    {
        private const string IdentityId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity1";

        // A signature has characters that Uri would change.
        private const string SignedUrl = "https://account.blob.core.windows.net/logs?sv=2024-11-04&sig=a%2Bb%2fc%3D&comment=x y";

        private readonly ITestOutputHelper testOutput;

        public Track2TaskPartsTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("all settings", @"{
            'id': 'task1', 'commandLine': 'cmd',
            'constraints': { 'maxWallClockTime': 'PT1H30M', 'retentionTime': 'P7D', 'maxTaskRetryCount': -1 },
            'outputFiles': [ { 'filePattern': 'logs/*.txt', 'uploadOptions': { 'uploadCondition': 'taskcompletion' },
                'destination': { 'container': { 'path': 'task1/logs', 'containerUrl': '" + SignedUrl + "', 'identityReference': { 'resourceId': '" + IdentityId + @"' } } } } ]
        }")]
        [InlineData("nothing optional", @"{
            'id': 'task1', 'commandLine': 'cmd', 'constraints': {},
            'outputFiles': [ { 'filePattern': '', 'uploadOptions': { 'uploadCondition': 'tasksuccess' }, 'destination': { 'container': { 'containerUrl': 'logs' } } } ]
        }")]
        [InlineData("headers from PowerShell", @"{
            'id': 'task1', 'commandLine': 'cmd', 'constraints': { 'maxTaskRetryCount': 0 },
            'outputFiles': [ { 'filePattern': 'a', 'uploadOptions': { 'uploadCondition': 'taskfailure' }, 'destination': { 'container': { 'containerUrl': 'logs', 'uploadHeaders': [] } } } ]
        }")]
        [InlineData("headers from the service", @"{
            'id': 'task1', 'commandLine': 'cmd', 'constraints': { 'retentionTime': 'PT0S' },
            'outputFiles': [ { 'filePattern': 'a', 'uploadOptions': { 'uploadCondition': 'taskfailure' },
                'destination': { 'container': { 'containerUrl': 'logs', 'uploadHeaders': [ { 'name': 'x-ms-blob-content-type', 'value': 'text/plain' }, { 'name': 'x-ms-blob-content-language' } ] } } } ]
        }")]
        public void ConstraintsAndOutputFilesAreSentAsThroughTrack1(string name, string body)
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput))
            {
                service.Handler.On("POST /jobs/job1/tasks", HttpStatusCode.Created);
                (PSTaskConstraints constraints, PSOutputFile file) = Parts(name);
                Assert.True(Track2ModelMapper.CanMap(file));
                T2.BatchTaskCreateOptions track2 = new T2.BatchTaskCreateOptions("task1", "cmd") { Constraints = Track2ModelMapper.ToTrack2(constraints) };
                track2.OutputFiles.Add(Track2ModelMapper.ToTrack2(file));

                service.Context.BatchOMClient.JobOperations.AddTask("job1", new T1.CloudTask("task1", "cmd")
                {
                    Constraints = constraints.omObject,
                    OutputFiles = new List<T1.OutputFile> { file.omObject },
                });
                service.Context.Track2Client.CreateTask("job1", track2);

                Assert.Equal(new[] { "/jobs/job1/tasks?api-version=2024-07-01.20.0", "/jobs/job1/tasks?api-version=2025-06-01" },
                    service.Requests.Select(request => request.Uri.PathAndQuery));
                Assert.All(service.Requests, request => FakeBatchService.AssertSent(request, "POST", "/jobs/job1/tasks", body: body));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("pattern")]
        [InlineData("url")]
        [InlineData("identity")]
        [InlineData("header")]
        public void AnOutputFileWithoutARequiredValueHasToStayOnTrack1(string missing)
        {
            // Track 1 leaves the property out, or sends the empty ID, and the service answers. Track 2's classes would throw.
            T1.OutputFileBlobContainerDestination container = new T1.OutputFileBlobContainerDestination(missing == "url" ? null : "logs")
            {
                IdentityReference = new T1.ComputeNodeIdentityReference { ResourceId = missing == "identity" ? string.Empty : IdentityId },
                UploadHeaders = new List<T1.HttpHeader> { new T1.HttpHeader(missing == "header" ? null : "x-ms-blob-content-type", "text/plain") },
            };
            PSOutputFile file = new PSOutputFile(new T1.OutputFile(
                missing == "pattern" ? null : "a", new T1.OutputFileDestination(container), new T1.OutputFileUploadOptions(OutputFileUploadCondition.TaskSuccess)));

            Assert.False(Track2ModelMapper.CanMap(file));
        }

        private static (PSTaskConstraints, PSOutputFile) Parts(string name)
        {
            switch (name)
            {
                case "all settings":
                    return (new PSTaskConstraints(TimeSpan.FromMinutes(90), TimeSpan.FromDays(7), -1), new PSOutputFile("logs/*.txt",
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination(SignedUrl, new PSComputeNodeIdentityReference { ResourceId = IdentityId }, "task1/logs")),
                        new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskCompletion)));
                case "nothing optional":
                    return (new PSTaskConstraints(), new PSOutputFile(string.Empty,
                        new PSOutputFileDestination(new PSOutputFileBlobContainerDestination("logs")), new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskSuccess)));
                case "headers from PowerShell":
                    // They get lost today: an empty list goes out instead.
                    PSOutputFileBlobContainerDestination withHeaders = new PSOutputFileBlobContainerDestination("logs")
                    {
                        UploadHeaders = new List<PSHttpHeader> { new PSHttpHeader("x-ms-blob-content-type", "text/plain") },
                    };
                    return (new PSTaskConstraints(null, null, 0), new PSOutputFile("a",
                        new PSOutputFileDestination(withHeaders), new PSOutputFileUploadOptions(OutputFileUploadCondition.TaskFailure)));
                case "headers from the service":
                    T1.OutputFileBlobContainerDestination fromTheService = new T1.OutputFileBlobContainerDestination("logs")
                    {
                        UploadHeaders = new List<T1.HttpHeader> { new T1.HttpHeader("x-ms-blob-content-type", "text/plain"), new T1.HttpHeader("x-ms-blob-content-language", null) },
                    };
                    return (new PSTaskConstraints(null, TimeSpan.Zero, null), new PSOutputFile(new T1.OutputFile("a",
                        new T1.OutputFileDestination(fromTheService), new T1.OutputFileUploadOptions(OutputFileUploadCondition.TaskFailure))));
                default:
                    throw new ArgumentException(name);
            }
        }
    }
}