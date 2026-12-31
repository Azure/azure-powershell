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
using Moq;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Accounts
{
    /// <summary>
    /// Get-AzBatchSupportedImage on Track 2, as in normal use, against a fake Batch service.
    /// GetBatchSupportedImagesCommandTests has the tests on Track 1, and Track2CallTests what all cmdlets on Track 2 share.
    /// </summary>
    public class GetBatchSupportedImagesOnTrack2Tests : RMTestBase
    {
        private const string Filter = "osType eq 'linux'";

        private readonly ITestOutputHelper testOutput;

        public GetBatchSupportedImagesOnTrack2Tests(ITestOutputHelper output)
        {
            this.testOutput = output;
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheContextOurCmdletsCreateUsesTrack2()
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput))
            {
                service.Handler.OnPages("GET /supportedimages", Page(null, "a"));
                // The built-in class itself, with a Track 1 client too, as after a public .NET call. Both of its clients
                // send to the fake service, so a wrong choice shows in the API version and nothing goes out.
                BatchAccountContext context = BatchTestHelpers.CreateBatchContextWithKeys();
                CreatedClients.Copy(service.Context, context);

                List<object> output = FakeBatchService.RunWithoutRequests(
                    new GetBatchAccountSupportedImagesCommand { BatchContext = context, BatchClient = new BatchClient() });

                Assert.Equal(new[] { "a" }, Skus(output));
                AssertTrack2(Assert.Single(service.Requests));
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(null, 3, new[] { "z", "b", "y", "c", "a" })]
        [InlineData(2, 1, new[] { "z", "b" })]
        [InlineData(3, 2, new[] { "z", "b", "y" })]
        public void PagesAreReadOnlyUntilThereAreMaxCountImages(int? maxCount, int pagesRead, string[] skusWritten)
        {
            using (FakeBatchService service = new FakeBatchService(this.testOutput, onTrack2: true))
            {
                service.Handler.OnPages("GET /supportedimages", Page("?$skiptoken=page2", "z", "b"), Page("?$skiptoken=page3", "y", "c"), Page(null, "a"));
                GetBatchAccountSupportedImagesCommand cmdlet = new GetBatchAccountSupportedImagesCommand { Filter = Filter };
                if (maxCount.HasValue)
                {
                    cmdlet.MaxCount = maxCount.Value;
                }

                List<object> output = service.Run(cmdlet);

                Assert.Equal(skusWritten, Skus(output));
                Assert.Equal(pagesRead, service.Requests.Count);
                for (int page = 1; page <= pagesRead; page++)
                {
                    RecordedRequest request = service.Requests[page - 1];
                    FakeBatchService.AssertSent(request, "GET", "/supportedimages", query: page == 1
                        ? new Dictionary<string, string> { { "$filter", Filter } }
                        : new Dictionary<string, string> { { "$skiptoken", "page" + page } });
                    AssertTrack2(request);
                }

                string limit = "A max count of " + (maxCount ?? 1000) + " will be returned.";
                Mock.Get(cmdlet.CommandRuntime).Verify(r => r.WriteVerbose(It.Is<string>(line => line.EndsWith(limit))), Times.Once);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorIsTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(this.testOutput, () => new GetBatchAccountSupportedImagesCommand { Filter = Filter });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheListStopsAfterAKeySwitch()
        {
            FakeBatchService.AssertAListStopsAfterAKeySwitch(this.testOutput, "/supportedimages",
                (service, maxCount) => new GetBatchAccountSupportedImagesCommand { MaxCount = maxCount },
                @"{ 'nodeAgentSKUId': 'batch.node.a', 'osType': 'linux', 'verificationType': 'verified',
                    'imageReference': { 'publisher': 'publisher1', 'offer': 'offer1', 'sku': 'a', 'version': 'latest' } }");
        }

        private static void AssertTrack2(RecordedRequest request)
        {
            Assert.Contains("api-version=2025-06-01", request.Uri.Query);
        }

        private static IEnumerable<string> Skus(List<object> output)
        {
            return output.Select(o => Assert.IsType<PSImageInformation>(o).ImageReference.Sku);
        }

        private static string Page(string nextLinkEnd, params string[] skus)
        {
            IEnumerable<string> images = skus.Select(sku => @"{
                'nodeAgentSKUId': 'batch.node." + sku + @"', 'osType': 'linux', 'verificationType': 'verified',
                'imageReference': { 'publisher': 'publisher1', 'offer': 'offer1', 'sku': '" + sku + @"', 'version': 'latest' }
            }");
            return FakeBatchService.Json("{ 'value': [ " + string.Join(", ", images) + " ]"
                + (nextLinkEnd == null ? string.Empty : ", 'odata.nextLink': '" + FakeBatchService.AccountUrl + "/supportedimages" + nextLinkEnd + "'") + " }");
        }
    }
}
