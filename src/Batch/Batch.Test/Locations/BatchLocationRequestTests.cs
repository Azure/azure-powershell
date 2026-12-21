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
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Subscriptions
{
    /// <summary>
    /// What the region cmdlets (quotas and VM sizes) send to Azure Resource Manager, and what they write from its
    /// answers.
    /// </summary>
    public class BatchLocationRequestTests : RMTestBase, IDisposable
    {
        private const string LocationPath = "/subscriptions/" + FakeResourceManager.SubscriptionId + "/providers/Microsoft.Batch/locations/westus2";
        private const string SkusPath = LocationPath + "/virtualMachineSkus";

        private readonly FakeResourceManager resourceManager;
        private readonly Mock<ICommandRuntime> commandRuntimeMock = new Mock<ICommandRuntime>();
        private readonly List<object> output;

        public BatchLocationRequestTests(ITestOutputHelper testOutput)
        {
            resourceManager = new FakeResourceManager(testOutput);
            output = FakeResourceManager.CaptureOutput(commandRuntimeMock);
        }

        public void Dispose()
        {
            resourceManager.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchLocationQuotaGetsTheRegionsQuotas()
        {
            resourceManager.Handler.On("GET " + LocationPath + "/quotas", HttpStatusCode.OK, FakeResourceManager.Json("{ 'accountQuota': 3 }"));

            new GetBatchLocationQuotaCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                Location = "westus2",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "GET", LocationPath + "/quotas");
            PSBatchLocationQuotas quotas = Assert.IsType<PSBatchLocationQuotas>(Assert.Single(output));
            Assert.Equal("westus2", quotas.Location);
            Assert.Equal(3, quotas.AccountQuota);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchSupportedVirtualMachineSkuListsTheSizesPageByPage()
        {
            const string nextPage = FakeResourceManager.Url + SkusPath + "?$skiptoken=page2";
            resourceManager.Handler.OnPages("GET " + SkusPath,
                FakeResourceManager.Json("{ 'value': [ " + SkuJson("Standard_D1_v2") + " ], 'nextLink': '" + nextPage + "' }"),
                FakeResourceManager.Json("{ 'value': [ " + SkuJson("Standard_D2_v2") + " ] }"));

            new GetSupportedVirtualMachineSkuCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                Location = "westus2",
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", SkusPath),
                r => FakeResourceManager.AssertSentTo(r, "GET", nextPage));
            Assert.Collection(output,
                o => AssertSku(Assert.IsType<PSSupportedSku>(o), "Standard_D1_v2"),
                o => AssertSku(Assert.IsType<PSSupportedSku>(o), "Standard_D2_v2"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchSupportedVirtualMachineSkuSendsMaxResultCountAndFilter()
        {
            resourceManager.Handler.On("GET " + SkusPath, HttpStatusCode.OK,
                FakeResourceManager.Json("{ 'value': [ " + SkuJson("Standard_D1_v2") + ", " + SkuJson("Standard_D2_v2") + " ] }"));

            new GetSupportedVirtualMachineSkuCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                Location = "westus2",
                MaxResultCount = 2,
                Filter = "familyName eq 'standardDv2Family'",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "GET", SkusPath,
                query: "maxresults=2&$filter=familyName eq 'standardDv2Family'");
            Assert.Equal(new[] { "Standard_D1_v2", "Standard_D2_v2" }, output.Cast<PSSupportedSku>().Select(s => s.Name));
        }

        /// <summary>
        /// A VM size as the service returns it, trimmed to two capabilities.
        /// </summary>
        private static string SkuJson(string name)
        {
            return "{ 'name': '" + name + "', 'familyName': 'standardDv2Family', " +
                "'capabilities': [ { 'name': 'vCPUs', 'value': '1' }, { 'name': 'MemoryGB', 'value': '3.5' } ] }";
        }

        private static void AssertSku(PSSupportedSku sku, string name)
        {
            Assert.Equal(name, sku.Name);
            Assert.Equal("standardDv2Family", sku.FamilyName);
            Assert.Equal(new[] { "vCPUs=1", "MemoryGB=3.5" }, sku.Capabilities.Select(c => c.Name + "=" + c.Value));
        }
    }
}
