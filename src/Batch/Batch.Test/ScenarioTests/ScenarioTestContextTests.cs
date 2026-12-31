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

using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Rest.ClientRuntime.Azure.TestFramework;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using BatchSupportedImage = Azure.Compute.Batch.BatchSupportedImage;
using Track2BatchClient = Azure.Compute.Batch.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    /// <summary>
    /// In playback, a Track 2 request must end at the recorder, recorded or not: one that gets past it goes to the real
    /// service. Track 2 sends its synchronous and its asynchronous calls differently, so both are checked.
    /// </summary>
    public class ScenarioTestContextTests : BatchTestRunner
    {
        public ScenarioTestContextTests(ITestOutputHelper output) : base(output)
        {
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ATrack2RequestThatIsNotRecordedFailsInPlayback(bool useAsync)
        {
            using (MockContext playback = StartPlayback())
            {
                Track2BatchClient client = new NoRealAccount().Track2Client;

                KeyNotFoundException error = await Assert.ThrowsAsync<KeyNotFoundException>(
                    async () => _ = useAsync ? await client.GetPoolAsync("notRecorded") : client.GetPool("notRecorded"));

                // The recorder's own error, for the request as Track 2 sent it. So nothing was sent on.
                Assert.StartsWith("Unable to find a matching HTTP request for URL 'GET /pools/notRecorded?api-version=2025-06-01'", error.Message);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ARecordedTrack2RequestIsAnsweredFromTheRecording(bool useAsync)
        {
            using (MockContext playback = StartPlayback())
            {
                Track2BatchClient client = new NoRealAccount().Track2Client;

                List<BatchSupportedImage> images = new List<BatchSupportedImage>();
                if (useAsync)
                {
                    await foreach (BatchSupportedImage image in client.GetSupportedImagesAsync())
                    {
                        images.Add(image);
                    }
                }
                else
                {
                    images.AddRange(client.GetSupportedImages());
                }

                Assert.NotEmpty(images);
                Assert.All(images, image => Assert.StartsWith("batch.node.", image.NodeAgentSkuId));

                // It was recorded once, so a second request isn't answered, or sent.
                InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => client.GetSupportedImages().ToList());
                Assert.StartsWith("Queue empty for request", error.Message);
            }
        }

        // A customer's own context class keeps this cmdlet on Track 1, so both ways stay tested.
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheCmdletWritesTheRecordedImagesOnBothSdks()
        {
            List<object> track1 = PlayBackImageList(onlyTrack1: true);
            List<object> track2 = PlayBackImageList(onlyTrack1: false);

            Assert.NotEmpty(track2);
            Assert.Empty(OutputComparer.Compare(track1, track2, "images"));
        }

        private static List<object> PlayBackImageList(bool onlyTrack1)
        {
            using (MockContext playback = StartPlayback())
            {
                ScenarioTestContext context = new NoRealAccount { OnlyTrack1 = onlyTrack1 };
                // The recorder answers, so no request goes out.
                List<object> images = FakeBatchService.RunWithoutRequests(
                    new GetBatchAccountSupportedImagesCommand { BatchContext = context, BatchClient = new BatchClient() });

                Assert.Equal(onlyTrack1, context.UsedTrack1);
                Assert.Equal(!onlyTrack1, context.UsedTrack2);
                return images;
            }
        }

        // The recording of TestGetBatchSupportedImages has one request: the image list. The recorder reads its mode from the
        // environment when it starts, so these tests play back even in a run that records.
        private static MockContext StartPlayback()
        {
            const string variable = "AZURE_TEST_MODE";
            string previous = Environment.GetEnvironmentVariable(variable);
            Environment.SetEnvironmentVariable(variable, "Playback");
            try
            {
                return MockContext.Start(typeof(BatchAccountTests).FullName, nameof(BatchAccountTests.TestGetBatchSupportedImages));
            }
            finally
            {
                Environment.SetEnvironmentVariable(variable, previous);
            }
        }

        // A made-up account on a host name that never resolves, in case a request does get past the recorder.
        private sealed class NoRealAccount : ScenarioTestContext
        {
            public NoRealAccount()
            {
                AccountName = FakeBatchService.AccountName;
                PrimaryAccountKey = FakeBatchService.AccountKey;
                TaskTenantUrl = "https://account.invalid";
            }
        }
    }
}
