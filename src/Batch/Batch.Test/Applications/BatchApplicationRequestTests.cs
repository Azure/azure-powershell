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
using System.Management.Automation;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Applications
{
    /// <summary>
    /// What the application cmdlets send to Azure Resource Manager, and what they write from its answers.
    /// </summary>
    public class BatchApplicationRequestTests : RMTestBase, IDisposable
    {
        private const string ResourceGroup = "resourceGroup";
        private const string ApplicationsPath = "/subscriptions/" + FakeResourceManager.SubscriptionId +
            "/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account01/applications";
        private const string ApplicationPath = ApplicationsPath + "/application01";

        private readonly FakeResourceManager resourceManager;
        private readonly Mock<ICommandRuntime> commandRuntimeMock = new Mock<ICommandRuntime>();
        private readonly List<object> output;

        public BatchApplicationRequestTests(ITestOutputHelper testOutput)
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
        public void NewBatchApplicationSendsTheDisplayNameAndAllowUpdates()
        {
            resourceManager.Handler.On("PUT " + ApplicationPath, HttpStatusCode.OK, ApplicationJson());

            new NewBatchApplicationCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
                DisplayName = "Application 01",
                AllowUpdates = false,
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "PUT", ApplicationPath,
                body: "{ 'properties': { 'displayName': 'Application 01', 'allowUpdates': false } }");
            AssertApplication01(Assert.IsType<PSApplication>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchApplicationWithOnlyItsNameSendsAnEmptyApplication()
        {
            resourceManager.Handler.On("PUT " + ApplicationPath, HttpStatusCode.OK, ApplicationJson());

            new NewBatchApplicationCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "PUT", ApplicationPath, body: "{ }");
            AssertApplication01(Assert.IsType<PSApplication>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchApplicationWithItsNameGetsTheApplication()
        {
            resourceManager.Handler.On("GET " + ApplicationPath, HttpStatusCode.OK, ApplicationJson());

            new GetBatchApplicationCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "GET", ApplicationPath);
            AssertApplication01(Assert.IsType<PSApplication>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchApplicationListsTheApplicationsPageByPage()
        {
            const string nextPage = FakeResourceManager.Url + ApplicationsPath + "?$skiptoken=page2";
            resourceManager.Handler.OnPages("GET " + ApplicationsPath,
                FakeResourceManager.Json("{ 'value': [ " + ApplicationJson() + " ], 'nextLink': '" + nextPage + "' }"),
                FakeResourceManager.Json("{ 'value': [ " + ApplicationJson("application02") + " ] }"));

            new GetBatchApplicationCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", ApplicationsPath),
                r => FakeResourceManager.AssertSentTo(r, "GET", nextPage));
            Assert.Collection(output,
                o => AssertApplication01(Assert.IsType<PSApplication>(o)),
                o => Assert.Equal("application02", Assert.IsType<PSApplication>(o).Name));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("New name", "2.0", true, "{ 'properties': { 'displayName': 'New name', 'defaultVersion': '2.0', 'allowUpdates': true } }")]
        [InlineData(null, null, false, "{ 'properties': { 'allowUpdates': false } }")]
        [InlineData(null, null, null, "{ }")]
        public void SetBatchApplicationSendsOnlyWhatIsGiven(string displayName, string defaultVersion, bool? allowUpdates, string body)
        {
            resourceManager.Handler.On("PATCH " + ApplicationPath, HttpStatusCode.OK, ApplicationJson());

            new SetBatchApplicationCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
                DisplayName = displayName,
                DefaultVersion = defaultVersion,
                AllowUpdates = allowUpdates,
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "PATCH", ApplicationPath, body: body);
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchApplicationSendsTheDelete()
        {
            resourceManager.Handler.On("DELETE " + ApplicationPath, HttpStatusCode.OK);

            new RemoveBatchApplicationCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "DELETE", ApplicationPath);
            Assert.Empty(output);
        }

        /// <summary>
        /// An application as the service returns it.
        /// </summary>
        private static string ApplicationJson(string name = "application01")
        {
            return FakeResourceManager.Json(@"{
                'id': '" + ApplicationsPath + "/" + name + @"',
                'name': '" + name + @"',
                'type': 'Microsoft.Batch/batchAccounts/applications',
                'properties': { 'displayName': 'Application 01', 'allowUpdates': false, 'defaultVersion': '1.0' }
            }");
        }

        private static void AssertApplication01(PSApplication application)
        {
            Assert.Equal(ApplicationPath, application.Id);
            Assert.Equal("application01", application.Name);
            Assert.Equal("Application 01", application.DisplayName);
            Assert.False(application.AllowUpdates);
            Assert.Equal("1.0", application.DefaultVersion);
        }
    }
}
