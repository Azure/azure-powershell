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
using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Rest.Azure;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Threading.Tasks;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using ProxyModels = Microsoft.Azure.Batch.Protocol.Models;

namespace Microsoft.Azure.Commands.Batch.Test.Accounts
{
    public class GetBatchSupportedImagesCommandTests : WindowsAzure.Commands.Test.Utilities.Common.RMTestBase
    {
        private GetBatchAccountSupportedImagesCommand cmdlet;
        private Mock<BatchClient> batchClientMock;
        private Mock<ICommandRuntime> commandRuntimeMock;
        private readonly Xunit.Abstractions.ITestOutputHelper testOutput;

        public GetBatchSupportedImagesCommandTests(Xunit.Abstractions.ITestOutputHelper output)
        {
            ServiceManagement.Common.Models.XunitTracingInterceptor.AddToContext(new ServiceManagement.Common.Models.XunitTracingInterceptor(output));
            testOutput = output;
            batchClientMock = new Mock<BatchClient>();
            commandRuntimeMock = new Mock<ICommandRuntime>();
            cmdlet = new GetBatchAccountSupportedImagesCommand()
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = batchClientMock.Object,
            };
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ListBatchSupportedImagesParametersTest()
        {
            BatchAccountContext context = BatchTestHelpers.CreateBatchContextWithKeys();
            cmdlet.BatchContext = context;

            string[] idsOfNodeAgentSkus = new[] { "batch.node.centos 7", "batch.node.debian 8", "batch.node.opensuse 13.2" };

            // Don't go to the service on an Get NodeAgentSkus call
            AzureOperationResponse<IPage<ProxyModels.ImageInformation>, ProxyModels.AccountListSupportedImagesHeaders> response =
                BatchTestHelpers.CreateSupportedImagesResponse(idsOfNodeAgentSkus);

            RequestInterceptor interceptor = BatchTestHelpers.CreateFakeServiceResponseInterceptor<
                ProxyModels.AccountListSupportedImagesOptions,
                AzureOperationResponse<IPage<ProxyModels.ImageInformation>, ProxyModels.AccountListSupportedImagesHeaders>>(responseToUse: response);

            cmdlet.AdditionalBehaviors = new List<BatchClientBehavior>() { interceptor };

            // Setup the cmdlet to write pipeline output to a list that can be examined later
            var pipeline = new List<PSImageInformation>();
            commandRuntimeMock.Setup(r =>
                r.WriteObject(It.IsAny<PSImageInformation>()))
                .Callback<object>(p => pipeline.Add((PSImageInformation)p));

            // Verify no exceptions when required parameter is set
            cmdlet.ExecuteCmdlet();

            Assert.Equal(3, pipeline.Count);
            int nodeAgentCount = 0;
            foreach (PSImageInformation imageInfo in pipeline)
            {
                Assert.Contains(imageInfo.NodeAgentSkuId, idsOfNodeAgentSkus);
                nodeAgentCount++;
            }
            Assert.Equal(idsOfNodeAgentSkus.Length, nodeAgentCount);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ListBatchSupportedImagesWithFilterTest()
        {
            BatchAccountContext context = BatchTestHelpers.CreateBatchContextWithKeys();
            cmdlet.BatchContext = context;
            cmdlet.Filter = "osType eq 'linux'";

            string requestFilter = null;

            // Don't go to the service on an Get NodeAgentSkus call
            var getResponse = BatchTestHelpers.CreateGenericAzureOperationListResponse<ProxyModels.ImageInformation, ProxyModels.AccountListSupportedImagesHeaders>();
            RequestInterceptor requestInterceptor = BatchTestHelpers.CreateFakeServiceResponseInterceptor<
                ProxyModels.AccountListSupportedImagesOptions,
                AzureOperationResponse<IPage<ProxyModels.ImageInformation>,
                ProxyModels.AccountListSupportedImagesHeaders>>(responseToUse: getResponse);
            ResponseInterceptor responseInterceptor = new ResponseInterceptor((response, request) =>
            {
                var listNodeAgentSkusOptions = (ProxyModels.AccountListSupportedImagesOptions)request.Options;
                requestFilter = listNodeAgentSkusOptions.Filter;

                return Task.FromResult(response);
            });
            cmdlet.AdditionalBehaviors = new List<BatchClientBehavior>() { requestInterceptor, responseInterceptor };

            // Verify no exceptions when required parameter is set
            cmdlet.ExecuteCmdlet();

            Assert.Equal(cmdlet.Filter, requestFilter);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ListBatchSupportedImagesWithNoImagesWritesNothing()
        {
            using (FakeBatchService service = new FakeBatchService(testOutput))
            {
                service.Handler.OnPages("GET /supportedimages", ImagesPage(null));

                List<object> output = service.Run(cmdlet);

                FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/supportedimages");
                Assert.Empty(output);
                Mock.Get(cmdlet.CommandRuntime).Verify(r => r.WriteError(It.IsAny<ErrorRecord>()), Times.Never);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(null, 3, new[] { "z", "b", "y", "c", "a" })]
        [InlineData(2, 1, new[] { "z", "b" })]
        [InlineData(3, 2, new[] { "z", "b", "y" })]
        public void ListBatchSupportedImagesReadsPagesOnlyUntilItHasMaxCountImages(int? maxCount, int pagesRead, string[] skusWritten)
        {
            // -MaxCount isn't sent. The cmdlet stops reading pages once it has written -MaxCount images, even when that is
            // the last image on a page that links to another one.
            string[] nextLinks =
            {
                FakeBatchService.AccountUrl + "/supportedimages?$skiptoken=page2",
                FakeBatchService.AccountUrl + "/supportedimages?$skiptoken=page3",
            };
            using (FakeBatchService service = new FakeBatchService(testOutput))
            {
                service.Handler.OnPages("GET /supportedimages",
                    ImagesPage(nextLinks[0], "z", "b"),
                    ImagesPage(nextLinks[1], "y", "c"),
                    ImagesPage(null, "a"));
                cmdlet.Filter = "osType eq 'linux'";
                if (maxCount.HasValue)
                {
                    cmdlet.MaxCount = maxCount.Value;
                }

                List<object> output = service.Run(cmdlet);

                Assert.Equal(pagesRead, service.Requests.Count);
                Assert.Equal(FakeBatchService.AccountUrl, service.Requests[0].Uri.GetLeftPart(UriPartial.Authority));
                FakeBatchService.AssertSent(service.Requests[0], "GET", "/supportedimages",
                    query: new Dictionary<string, string> { { "$filter", "osType eq 'linux'" } });
                for (int page = 2; page <= pagesRead; page++)
                {
                    // The next page is read from the service's link, exactly, with no body.
                    RecordedRequest request = service.Requests[page - 1];
                    Assert.Equal("GET " + nextLinks[page - 2], request.Method + " " + request.Uri.AbsoluteUri);
                    Assert.True(string.IsNullOrEmpty(request.Body), "Expected no body, sent " + request.Body);
                }

                List<PSImageInformation> images = output.Select(o => Assert.IsType<PSImageInformation>(o)).ToList();
                Assert.Equal(skusWritten, images.Select(i => i.ImageReference.Sku));
                Assert.All(images, i => Assert.Equal(
                    ("batch.node." + i.ImageReference.Sku, OSType.Linux, VerificationType.Verified),
                    (i.NodeAgentSkuId, i.OSType, i.VerificationType)));
            }
        }

        private static string ImagesPage(string nextLink, params string[] skus)
        {
            IEnumerable<string> images = skus.Select(sku => @"{
                'nodeAgentSKUId': 'batch.node." + sku + @"', 'osType': 'linux', 'verificationType': 'verified',
                'imageReference': { 'publisher': 'publisher1', 'offer': 'offer1', 'sku': '" + sku + @"', 'version': 'latest' }
            }");
            return FakeBatchService.Json("{ 'value': [ " + string.Join(", ", images) + " ]"
                + (nextLink == null ? string.Empty : ", 'odata.nextLink': '" + nextLink + "'") + " }");
        }
    }
}
