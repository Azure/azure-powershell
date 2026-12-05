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
using Microsoft.Azure.Management.Batch.Models;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.Management.Automation;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.ApplicationPackages
{
    /// <summary>
    /// What the application package cmdlets send to Azure Resource Manager, and what they write from its answers.
    /// </summary>
    public class BatchApplicationPackageRequestTests : RMTestBase, IDisposable
    {
        private const string ResourceGroup = "resourceGroup";
        private const string ApplicationPath = "/subscriptions/" + FakeResourceManager.SubscriptionId +
            "/resourceGroups/resourceGroup/providers/Microsoft.Batch/batchAccounts/account01/applications/application01";
        private const string VersionsPath = ApplicationPath + "/versions";
        private const string VersionPath = VersionsPath + "/1.0";

        private readonly FakeResourceManager resourceManager;
        private readonly Mock<ICommandRuntime> commandRuntimeMock = new Mock<ICommandRuntime>();
        private readonly List<object> output;

        public BatchApplicationPackageRequestTests(ITestOutputHelper testOutput)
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
        public void GetBatchApplicationPackageWithItsVersionGetsThePackage()
        {
            resourceManager.Handler.On("GET " + VersionPath, HttpStatusCode.OK, PackageJson());

            new GetBatchApplicationPackageCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
                ApplicationVersion = "1.0",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "GET", VersionPath);
            AssertPackage10(Assert.IsType<PSApplicationPackage>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetBatchApplicationPackageListsThePackagesPageByPage()
        {
            const string nextPage = FakeResourceManager.Url + VersionsPath + "?$skiptoken=page2";
            resourceManager.Handler.OnPages("GET " + VersionsPath,
                FakeResourceManager.Json("{ 'value': [ " + PackageJson() + " ], 'nextLink': '" + nextPage + "' }"),
                FakeResourceManager.Json("{ 'value': [ " + PackageJson("2.0") + " ] }"));

            new GetBatchApplicationPackageCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", VersionsPath),
                r => FakeResourceManager.AssertSentTo(r, "GET", nextPage));
            Assert.Collection(output,
                o => AssertPackage10(Assert.IsType<PSApplicationPackage>(o)),
                o => Assert.Equal("2.0", Assert.IsType<PSApplicationPackage>(o).Name));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchApplicationPackageActivateOnlySendsTheFormatThenGetsThePackage()
        {
            // The activate answers with an older activation time than the read, so the output shows which answer the
            // cmdlet writes (AssertPackage10 expects the read's 09:00).
            resourceManager.Handler
                .On("POST " + VersionPath + "/activate", HttpStatusCode.OK, PackageJson(lastActivationTime: "2026-11-28T08:00:00Z"))
                .On("GET " + VersionPath, HttpStatusCode.OK, PackageJson());

            new NewBatchApplicationPackageCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
                ApplicationVersion = "1.0",
                Format = "zip",
                ActivateOnly = true,
            }.ExecuteCmdlet();

            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "POST", VersionPath + "/activate", body: "{ 'format': 'zip' }"),
                r => FakeResourceManager.AssertSent(r, "GET", VersionPath));
            AssertPackage10(Assert.IsType<PSApplicationPackage>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchApplicationPackageCreatesAVersionThatIsNotThereYet()
        {
            // The version isn't there (404), so the cmdlet creates it without checking the application. The create
            // answers with a storage URL that isn't a URL, so the upload fails before anything is sent to storage. The
            // read after the failure doesn't find the version either, so nothing is deleted.
            resourceManager.Handler
                .On("GET " + VersionPath, HttpStatusCode.NotFound, FakeResourceManager.Json(
                    "{ 'error': { 'code': 'ApplicationPackageNotFound', 'message': 'The specified application package does not exist.' } }"))
                .On("PUT " + VersionPath, HttpStatusCode.OK, CreatedPackage);

            NewApplicationPackageException error = Assert.Throws<NewApplicationPackageException>(() => UploadCmdlet().ExecuteCmdlet());

            Assert.IsType<UriFormatException>(error.InnerException);
            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", VersionPath),
                r => FakeResourceManager.AssertSent(r, "PUT", VersionPath, body: "{ }"),
                r => FakeResourceManager.AssertSent(r, "GET", VersionPath));
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewBatchApplicationPackageChecksTheApplicationBeforeReplacingAVersion()
        {
            // The version is there, and the application allows updates. The upload fails as above, and nothing is
            // deleted (the version was there before).
            resourceManager.Handler
                .On("GET " + VersionPath, HttpStatusCode.OK, PackageJson())
                .On("GET " + ApplicationPath, HttpStatusCode.OK, FakeResourceManager.Json(
                    "{ 'id': '" + ApplicationPath + "', 'name': 'application01', 'properties': { 'allowUpdates': true } }"))
                .On("PUT " + VersionPath, HttpStatusCode.OK, CreatedPackage);

            NewApplicationPackageException error = Assert.Throws<NewApplicationPackageException>(() => UploadCmdlet().ExecuteCmdlet());

            Assert.IsType<UriFormatException>(error.InnerException);
            Assert.Collection(resourceManager.Requests,
                r => FakeResourceManager.AssertSent(r, "GET", VersionPath),
                r => FakeResourceManager.AssertSent(r, "GET", ApplicationPath),
                r => FakeResourceManager.AssertSent(r, "PUT", VersionPath, body: "{ }"));
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveBatchApplicationPackageSendsTheDelete()
        {
            resourceManager.Handler.On("DELETE " + VersionPath, HttpStatusCode.OK);

            new RemoveBatchApplicationPackageCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
                ApplicationVersion = "1.0",
            }.ExecuteCmdlet();

            FakeResourceManager.AssertSent(Assert.Single(resourceManager.Requests), "DELETE", VersionPath);
            Assert.Empty(output);
        }

        /// <summary>
        /// The answer to a create: a pending version, with a storage URL that isn't a URL.
        /// </summary>
        private static readonly string CreatedPackage = FakeResourceManager.Json(
            "{ 'id': '" + VersionPath + "', 'name': '1.0', 'etag': 'W/\"0x8DE34242DFA9481\"', 'properties': { 'state': 'Pending', 'storageUrl': 'not a URL' } }");

        /// <summary>
        /// New-AzBatchApplicationPackage with a file to upload (any file that exists; the upload fails before reading it).
        /// </summary>
        private NewBatchApplicationPackageCommand UploadCmdlet()
        {
            return new NewBatchApplicationPackageCommand
            {
                CommandRuntime = commandRuntimeMock.Object,
                BatchClient = resourceManager.BatchClient,
                AccountName = "account01",
                ResourceGroupName = ResourceGroup,
                ApplicationName = "application01",
                ApplicationVersion = "1.0",
                Format = "zip",
                FilePath = typeof(BatchApplicationPackageRequestTests).Assembly.Location,
            };
        }

        /// <summary>
        /// An active application package as the service returns it.
        /// </summary>
        private static string PackageJson(string version = "1.0", string lastActivationTime = "2026-11-28T09:00:00Z")
        {
            return FakeResourceManager.Json(@"{
                'id': '" + VersionsPath + "/" + version + @"',
                'name': '" + version + @"',
                'type': 'Microsoft.Batch/batchAccounts/applications/versions',
                'properties': {
                    'state': 'Active',
                    'format': 'zip',
                    'storageUrl': 'https://storage01.blob.core.windows.net/app-application01/application01-" + version + @".zip',
                    'storageUrlExpiry': '2026-11-29T09:00:00Z',
                    'lastActivationTime': '" + lastActivationTime + @"'
                }
            }");
        }

        private static void AssertPackage10(PSApplicationPackage package)
        {
            Assert.Equal(VersionPath, package.Id);
            Assert.Equal("1.0", package.Name);
            Assert.Equal(PackageState.Active, package.State);
            Assert.Equal("zip", package.Format);
            Assert.Equal("https://storage01.blob.core.windows.net/app-application01/application01-1.0.zip", package.StorageUrl);
            Assert.Equal(new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc), package.StorageUrlExpiry);
            Assert.Equal(new DateTime(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc), package.LastActivationTime);
        }
    }
}
