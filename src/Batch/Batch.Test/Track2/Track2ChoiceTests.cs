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
using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using Track2BatchClientOptions = Azure.Compute.Batch.BatchClientOptions;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// What stays on Track 1 when a cmdlet moves. No request leaves these tests. GetBatchSupportedImagesOnTrack2Tests shows
    /// that normal use gets Track 2.
    /// </summary>
    public class Track2ChoiceTests : RMTestBase
    {
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OurOwnCmdletWithOurOwnContextAndClientMayUseTrack2()
        {
            Assert.True(new GetBatchAccountSupportedImagesCommand
            {
                BatchContext = BatchTestHelpers.CreateBatchContextWithKeys(),
                BatchClient = new BatchClient(),
            }.UseTrack2());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AContextOfAnotherClassStaysOnTrack1()
        {
            // This class overrides everything a class outside our module can, so no such class can change the choice.
            Assert.DoesNotContain(typeof(CustomersContext).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), m =>
                m.DeclaringType == typeof(BatchAccountContext) && m.IsVirtual && (m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly));

            Assert.False(new GetBatchAccountSupportedImagesCommand { BatchContext = new CustomersContext() }.UseTrack2());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CustomersClientFactoryRunsOutsideTheKeyChangeLock()
        {
            var context = new CustomersContext();

            _ = new BatchClient().ListSupportedImages(context);

            Assert.True(context.FactoryRanOutsideLock);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void BareContextKeepsTrack1Validation()
        {
            // No account was read into this context, so it has no endpoint.
            ValidationException error = Assert.Throws<ValidationException>(() => FakeBatchService.RunWithoutRequests(
                new GetBatchAccountSupportedImagesCommand { BatchContext = new BatchAccountContext(null), BatchClient = new BatchClient() }));

            Assert.Equal("this.Client.BatchUrl", error.Target);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DerivedImageCmdletCallingBaseUsesTrack1()
        {
            AssertUsesTrack1(new CustomersCmdlet { BatchClient = new BatchClient() });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InjectedClientSubclassUsesTrack1()
        {
            AssertUsesTrack1(new GetBatchAccountSupportedImagesCommand { BatchClient = new CustomersClient() });
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AttachedBehaviorsStayOnTrack1()
        {
            BatchAccountContext context = BatchTestHelpers.CreateBatchContextWithKeys();

            Assert.False(NewCmdlet(context, RetryPolicyProvider.NoRetryProvider()).UseTrack2());
            Assert.False(NewCmdlet(context, new BatchClientBehavior[0]).UseTrack2());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DotNetCallsStayOnTrack1()
        {
            BatchAccountContext context = BatchTestHelpers.CreateBatchContextWithKeys();

            // Nobody reads the lists, so nothing is sent.
            IEnumerable<PSImageInformation> images = new BatchClient().ListSupportedImages(context);
            IEnumerable<PSPoolNodeCounts> nodeCounts = new BatchClient().ListPoolNodeCounts(new ListPoolNodeCountsOptions(context, null, null, maxCount: 0));

            Assert.IsAssignableFrom<IPagedEnumerable<PSImageInformation>>(images);
            Assert.IsAssignableFrom<IPagedEnumerable<PSPoolNodeCounts>>(nodeCounts);
            Assert.NotNull(CreatedClients.Track1(context));
            Assert.Null(CreatedClients.Track2(context));
        }

        private static GetBatchAccountSupportedImagesCommand NewCmdlet(BatchAccountContext context, params BatchClientBehavior[] behaviors)
        {
            return new GetBatchAccountSupportedImagesCommand { BatchContext = context, AdditionalBehaviors = behaviors };
        }

        // Check the SDK choice directly as well as the request made by the cmdlet.
        private static void AssertUsesTrack1(GetBatchAccountSupportedImagesCommand cmdlet)
        {
            RecordingHandler service = new RecordingHandler().On("GET /supportedimages", HttpStatusCode.OK, "{\"value\":[]}");
            cmdlet.BatchContext = new Track2TestContext(
                null, FakeBatchService.AccountName, FakeBatchService.AccountUrl, service, FakeBatchService.AccountKey) { OnTrack2 = true };

            Assert.False(cmdlet.UseTrack2());
            FakeBatchService.RunWithoutRequests(cmdlet);

            // Track 1's version. Track 2 sends 2025-06-01.
            RecordedRequest request = Assert.Single(service.Requests);
            Assert.Equal("GET /supportedimages?api-version=2024-07-01.20.0", request.Method + " " + request.Uri.PathAndQuery);
        }

        // As in a customer's module.
        private sealed class CustomersCmdlet : GetBatchAccountSupportedImagesCommand
        {
            protected override void ExecuteCmdletImpl()
            {
                base.ExecuteCmdletImpl();
            }
        }

        private sealed class CustomersClient : BatchClient
        {
        }

        // As in a customer's .NET code, with clients of its own.
        private sealed class CustomersContext : BatchAccountContext
        {
            internal bool FactoryRanOutsideLock { get; private set; }

            public CustomersContext() : base(null)
            {
                this.TaskTenantUrl = FakeBatchService.AccountUrl;
            }

            protected override BatchServiceClient CreateBatchRestClient(string url, ServiceClientCredentials creds, DelegatingHandler handler = null)
            {
                FactoryRanOutsideLock = !System.Threading.Monitor.IsEntered(this.ClientLock);
                return base.CreateBatchRestClient(url, creds, handler);
            }

            protected override Track2BatchClientOptions CreateTrack2ClientOptions()
            {
                return base.CreateTrack2ClientOptions();
            }
        }
    }
}
