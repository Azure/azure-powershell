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
using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// The API version of the calls that use Track 1's JSON, and a save that keeps what 2025-06-01 leaves out. The tests of jobs,
    /// job schedules, pools and tasks check the rest of the JSON.
    /// </summary>
    public class Track2WithTrack1JsonTests : RMTestBase
    {
        private readonly ITestOutputHelper testOutput;

        public Track2WithTrack1JsonTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OnlyTheApiVersionOfTheUrlChanges()
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                service.Handler.On("GET /jobs", HttpStatusCode.OK, "{\"value\":[]}");
                // The filter has the same text, but escaped.
                const string filter = "startswith(id, 'api-version=1&api-version=2')";
                string[] select = { "id", "state" };

                Assert.Empty(service.Context.Track2Client.GetJobs(filter: filter, select: select));
                Assert.Empty(Track2WithTrack1Json.List<T1P.CloudJob>(
                    call => service.Context.Track2Client.GetJobs(null, null, null, filter, select, null, call), CancellationToken.None));

                Assert.Equal(2, service.Requests.Count);
                string withTrack2Version = service.Requests[0].Uri.AbsoluteUri;
                Assert.Contains("?api-version=" + FakeBatchService.Track2ApiVersion + "&", withTrack2Version);
                Assert.Equal(
                    withTrack2Version.Replace(FakeBatchService.Track2ApiVersion, FakeBatchService.Track1ApiVersion),
                    service.Requests[1].Uri.AbsoluteUri);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AListGoesOnWithTheServicesLinkAndTheSameApiVersion()
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                string firstLink = FakeBatchService.AccountUrl + "/jobs?api-version=" + FakeBatchService.Track1ApiVersion;
                string nextLink = firstLink + "&$skiptoken=a%2Bb%3D";
                service.Handler.OnPages("GET /jobs",
                    FakeBatchService.Json("{ 'value': [ { 'id': 'job2' }, { 'id': 'job1' } ], 'odata.nextLink': '" + nextLink + "' }"),
                    FakeBatchService.Json("{ 'value': [ { 'id': 'job3' } ] }"));

                List<string> ids = Track2WithTrack1Json.List<T1P.CloudJob>(
                    call => service.Context.Track2Client.GetJobs(null, null, null, null, null, null, call), CancellationToken.None).Select(job => job.Id).ToList();

                Assert.Equal(new[] { "job2", "job1", "job3" }, ids);
                Assert.Equal(new[] { firstLink, nextLink }, service.Requests.Select(request => request.Uri.AbsoluteUri));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("")]
        [InlineData("?api-version=2025-06-01&api-version=2025-06-01")]
        [InlineData("?name=value?api-version=2025-06-01")]
        public void ARequestWithoutExactlyOneApiVersionIsNotSent(string query)
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                HttpPipeline pipeline = service.Context.Track2Client.Pipeline;

                Assert.Throws<InvalidOperationException>(() => Track2WithTrack1Json.Read<T1P.CloudJob>(call =>
                {
                    HttpMessage message = pipeline.CreateMessage(call);
                    message.Request.Uri.Reset(new Uri(FakeBatchService.AccountUrl + "/jobs/job1" + query));
                    pipeline.Send(message, CancellationToken.None);
                    return message.Response;
                }, CancellationToken.None));

                Assert.Empty(service.Requests);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("api-version")]
        [InlineData("API-Version")]
        public void ALinkWithTwoApiVersionsIsNotFollowed(string secondName)
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                string nextLink = FakeBatchService.AccountUrl + "/jobs?api-version=" + FakeBatchService.Track1ApiVersion + "&$skiptoken=2&" + secondName + "=2025-06-01";
                service.Handler.On("GET /jobs", HttpStatusCode.OK, FakeBatchService.Json("{ 'value': [ { 'id': 'job1' } ], 'odata.nextLink': '" + nextLink + "' }"));

                IEnumerator<T1P.CloudJob> jobs = Track2WithTrack1Json.List<T1P.CloudJob>(
                    call => service.Context.Track2Client.GetJobs(null, null, null, null, null, null, call), CancellationToken.None).GetEnumerator();

                Assert.True(jobs.MoveNext());
                Assert.Throws<InvalidOperationException>(() => jobs.MoveNext());
                Assert.Single(service.Requests);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ASaveSendsBackTheSettingsThatTheNewerVersionLeavesOut()
        {
            // 2025-06-01 has neither the token settings of a job manager task nor the resource tags of an auto pool.
            const string jobs = @"{
                'jobManagerTask': { 'id': 'manager', 'commandLine': 'run.sh', 'authenticationTokenSettings': { 'access': [ 'job' ] } },
                'poolInfo': { 'autoPoolSpecification': { 'poolLifetimeOption': 'jobschedule',
                    'pool': { 'vmSize': 'standard_d2s_v3', 'resourceTags': { 'costCenter': 'batch' } } } }
            }";
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                service.Handler
                    .On("GET /jobschedules/schedule1", HttpStatusCode.OK, FakeBatchService.Json(
                        "{ 'id': 'schedule1', 'schedule': { 'recurrenceInterval': 'P1D' }, 'jobSpecification': " + jobs + " }"))
                    .On("PUT /jobschedules/schedule1", HttpStatusCode.OK);
                Track2Owner owner = new Track2Owner(service.Context);

                T1.CloudJobSchedule schedule = owner.ToTrack1<T1P.CloudJobSchedule, T1.CloudJobSchedule>(
                    Track2WithTrack1Json.Read<T1P.CloudJobSchedule>(
                        call => owner.Client.GetJobSchedule("schedule1", null, null, null, null, null, call), CancellationToken.None));
                schedule.Schedule.RecurrenceInterval = TimeSpan.FromHours(12);
                Track2WithTrack1Json.Save<T1P.JobScheduleUpdateParameter, T1P.JobScheduleUpdateOptions, T1P.JobScheduleUpdateHeaders>(
                    schedule.Commit, (body, call) => owner.Client.ReplaceJobSchedule("schedule1", body, context: call), CancellationToken.None);

                Assert.Equal(2, service.Requests.Count);
                Assert.All(service.Requests, service.AssertApiVersion);
                FakeBatchService.AssertSent(service.Requests[1], "PUT", "/jobschedules/schedule1",
                    body: "{ 'schedule': { 'recurrenceInterval': 'PT12H' }, 'jobSpecification': " + jobs + " }");
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public async Task TheAccountKeySignsTheVersionThatIsSent()
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                service.Handler.On("GET /jobs/job1", HttpStatusCode.OK, "{\"id\":\"job1\"}");

                Track2WithTrack1Json.Read<T1P.CloudJob>(
                    call => service.Context.Track2Client.GetJob("job1", null, null, null, null, null, call), CancellationToken.None);

                RecordedRequest sent = Assert.Single(service.Requests);
                Assert.Equal("?api-version=" + FakeBatchService.Track1ApiVersion, sent.Uri.Query);
                // Batch refuses any other signature. Track 1 makes it from the same date and URL.
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, sent.Uri))
                {
                    request.Headers.TryAddWithoutValidation("ocp-date", sent.Headers["ocp-date"]);
                    await new BatchSharedKeyCredential(FakeBatchService.AccountName, FakeBatchService.AccountKey)
                        .ProcessHttpRequestAsync(request, CancellationToken.None);
                    Assert.Equal(request.Headers.Authorization.ToString(), sent.Authorization);
                }
            }
        }
    }
}
