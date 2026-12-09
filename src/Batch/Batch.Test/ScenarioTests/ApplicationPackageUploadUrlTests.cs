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
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.TestFx;
using Microsoft.Azure.Commands.TestFx.Mocks;
using Microsoft.Azure.Management.Batch;
using Microsoft.Azure.ServiceManagement.Common.Models;
using Microsoft.Azure.Test.HttpRecorder;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Storage;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;
using System.Net;
using System.Threading.Tasks;
using System.Xml.Linq;
using Xunit;
using Xunit.Abstractions;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    /// <summary>
    /// Where the application package's upload URL (storageUrl) could show when an application package test fails. The
    /// service sends it, with a SAS, in its responses to New-AzBatchApplicationPackage, and to the create that the tests
    /// run before their script in Record mode. Also the clean-up of these tests: each step runs, also after one fails, and
    /// what isn't there counts as deleted.
    /// </summary>
    public class ApplicationPackageUploadUrlTests : WindowsAzure.Commands.Test.Utilities.Common.RMTestBase
    {
        private const string SubscriptionId = "00000000-0000-0000-0000-000000000000";
        private const string ApplicationPath = "/subscriptions/" + SubscriptionId + "/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/account/applications/app";
        private const string PackagePath = ApplicationPath + "/versions/1";

        // Made up, in the form of an upload URL with a SAS; and a secret of letters only, as part of a signature can be, which a
        // check that lets error codes through when they are words would let through.
        private const string Signature = "FAKESIGNATURE0000";
        private const string LettersOnlySecret = "FAKESECRETOFLETTERSONLY";
        private const string StorageUrl = "https://fakeaccount.blob.core.windows.net/app-app-0000/app-1-0000?sv=2025-01-05&sr=b&sig=" + Signature + "&se=2026-12-01T01%3A00%3A00Z&sp=rw";

        private const string PackageJson = "{\"id\":\"" + PackagePath + "\",\"name\":\"1\",\"type\":\"Microsoft.Batch/batchAccounts/applications/versions\","
            + "\"properties\":{\"state\":\"Active\",\"format\":\"zip\",\"storageUrl\":\"" + StorageUrl + "\",\"storageUrlExpiry\":\"2026-12-01T01:00:00Z\",\"lastActivationTime\":\"2026-12-01T00:00:00Z\"}}";

        // Azure PowerShell cmdlets send usage data and look for module updates unless these say no.
        private static readonly string[] OfflineSettings = { "Azure_PS_Data_Collection", "AZUREPS_CHECK_FOR_UPGRADE" };

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Test-UploadApplicationPackageActivateOnly")]
        [InlineData("Test-UpdateApplicationPackage")]
        [InlineData("Test-CreatePoolWithApplicationPackage")]
        [InlineData("Test-UpdatePoolWithApplicationPackage")]
        public void ActivateKeepsTheUrlOutOfWhatTheTestFrameworkPrintsWhenATestFails(string test)
        {
            RecordingHandler service = new RecordingHandler()
                .On("POST " + PackagePath + "/activate", HttpStatusCode.OK, PackageJson)
                .On("GET " + PackagePath, HttpStatusCode.OK, PackageJson);

            // The call works; a check after it fails the test.
            List<string> printed = RunPackageStatementAsTheTestFrameworkDoes(HttpRecorderMode.Record, test, service, out object package, out Exception error);

            Assert.Null(error);
            Assert.Equal(new[] { "POST " + PackagePath + "/activate", "GET " + PackagePath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.Equal(StorageUrl, PSObject.AsPSObject(package).Properties["StorageUrl"].Value);
            Assert.NotEmpty(printed);
            Assert.DoesNotContain(printed, line => line.Contains(Signature));
        }

        // Record and None both send the requests to the service; only playback answers from a recording.
        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpRecorderMode.Record, "Test-UploadApplicationPackageActivateOnly", "the whole URL", "in the message", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.Record, "Test-UploadApplicationPackageActivateOnly", "the URL encoded", "in the message", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.Record, "Test-UploadApplicationPackageActivateOnly", "the signature alone", "in the message", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.Record, "Test-UploadApplicationPackageActivateOnly", "a secret of letters only", "as the error code", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.Record, "Test-UploadApplicationPackage", "the whole URL", "in the message", "CloudException: HTTP status 400")]
        [InlineData(HttpRecorderMode.None, "Test-UploadApplicationPackageActivateOnly", "the whole URL", "in the message", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.None, "Test-UploadApplicationPackageActivateOnly", "the URL encoded", "in the message", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.None, "Test-UploadApplicationPackageActivateOnly", "the signature alone", "in the message", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.None, "Test-UploadApplicationPackageActivateOnly", "a secret of letters only", "as the error code", "NewApplicationPackageException: HTTP status 409")]
        [InlineData(HttpRecorderMode.None, "Test-UploadApplicationPackage", "the whole URL", "in the message", "CloudException: HTTP status 400")]
        public void ServiceErrorThatRepeatsTheUrlIsReportedWithOnlyTheStatus(HttpRecorderMode mode, string test, string repeats, string where, string reported)
        {
            string errorJson = where == "as the error code"
                ? ErrorJson(Repeated(repeats), "Nothing was uploaded.")
                : ErrorJson("ApplicationPackageBlobNotFound", "Nothing was uploaded to " + Repeated(repeats));

            // Activate is the first request of -ActivateOnly; the check whether the package exists, of -FilePath.
            RecordingHandler service = new RecordingHandler()
                .On("POST " + PackagePath + "/activate", HttpStatusCode.Conflict, errorJson)
                .On("GET " + PackagePath, HttpStatusCode.BadRequest, errorJson);

            List<string> printed = RunPackageStatementAsTheTestFrameworkDoes(mode, test, service, out _, out Exception error);

            // The error is the test's failure message.
            Assert.NotNull(error);
            AssertNoSecretIn(error.ToString());
            Assert.DoesNotContain(printed, HasSecret);
            Assert.Equal("New-AzBatchApplicationPackage failed with " + reported + ".", error.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ServiceErrorInPlaybackComesThroughUnchanged()
        {
            // In playback the recordings have "Sanitized" instead of the URL.
            RecordingHandler service = new RecordingHandler()
                .On("POST " + PackagePath + "/activate", HttpStatusCode.Conflict, ErrorJson("ApplicationPackageBlobNotFound", "Nothing was uploaded to Sanitized."));

            RunPackageStatementAsTheTestFrameworkDoes(HttpRecorderMode.Playback, "Test-UploadApplicationPackageActivateOnly", service, out _, out Exception error);
            // The same call without Invoke-WithoutSasInError.
            RunAsTheTestFrameworkDoes(HttpRecorderMode.Playback, "$addAppPack = " + PackageCall("Test-UploadApplicationPackageActivateOnly").Extent.Text,
                service, new Dictionary<string, object>(), out _, out Exception errorWithoutTheWrapper);

            Assert.NotNull(errorWithoutTheWrapper);
            Assert.Equal(errorWithoutTheWrapper.GetType(), error?.GetType());
            Assert.Equal(errorWithoutTheWrapper.Message, error.Message);
            Exception cmdletError = Assert.IsAssignableFrom<IContainsErrorRecord>(error).ErrorRecord.Exception;
            Assert.IsType<NewApplicationPackageException>(cmdletError);
            Assert.Contains("Nothing was uploaded to Sanitized.", cmdletError.Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpRecorderMode.Record)]
        [InlineData(HttpRecorderMode.None)]
        public void StorageErrorThatRepeatsTheUrlIsReportedWithOnlyTheStatus(HttpRecorderMode mode)
        {
            // What New-AzBatchApplicationPackage -FilePath throws when the storage service refuses its upload
            // (BatchClient.ApplicationPackages.cs:144-174): the storage error, in the AggregateException of Task.Wait, in the
            // cmdlet's error.
            AggregateException uploadError = new AggregateException(StorageError(new Uri(StorageUrl)));
            NewApplicationPackageException cmdletError = new NewApplicationPackageException(
                string.Format(Microsoft.Azure.Commands.Batch.Properties.Resources.FailedToUpload, PackageFile, uploadError.Message), uploadError);

            List<string> printed = RunAsTheTestFrameworkDoes(mode, "$addAppPack = Invoke-WithoutSasInError { throw $cmdletError }",
                new RecordingHandler(), new Dictionary<string, object> { ["cmdletError"] = cmdletError }, out _, out Exception error);

            Assert.NotNull(error);
            AssertNoSecretIn(error.ToString());
            Assert.DoesNotContain(printed, HasSecret);
            Assert.Equal("New-AzBatchApplicationPackage failed with NewApplicationPackageException: HTTP status 403.", error.Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpRecorderMode.Record, "the whole URL", "in the message")]
        [InlineData(HttpRecorderMode.Record, "the URL encoded", "in the message")]
        [InlineData(HttpRecorderMode.Record, "the signature alone", "in the message")]
        [InlineData(HttpRecorderMode.Record, "a secret of letters only", "as the error code")]
        [InlineData(HttpRecorderMode.None, "the whole URL", "in the message")]
        [InlineData(HttpRecorderMode.None, "the URL encoded", "in the message")]
        [InlineData(HttpRecorderMode.None, "the signature alone", "in the message")]
        [InlineData(HttpRecorderMode.None, "a secret of letters only", "as the error code")]
        public void SetupCreateErrorThatRepeatsTheUrlIsReportedWithOnlyTheStatus(HttpRecorderMode mode, string repeats, string where)
        {
            RecordingHandler service = new RecordingHandler().On("PUT " + PackagePath, HttpStatusCode.Conflict, where == "as the error code"
                ? ErrorJson(Repeated(repeats), "The package already exists.")
                : ErrorJson("ApplicationPackageAlreadyExists", "The package already exists at " + Repeated(repeats)));

            // What the scenario tests run in Record mode, before their script (ScenarioTestHelpers.CreateApplicationPackage).
            // In None, which also reaches the service, the guard does the same.
            Exception error = ErrorInMode(mode,
                () => ScenarioTestHelpers.CreateAndUploadApplicationPackage(ManagementClient(service), "rg", "account", "app", "1", PackageFile, UploadNotExpected));

            Assert.Equal(new[] { "PUT " + PackagePath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.NotNull(error);
            AssertNoSecretIn(error.ToString());
            Assert.IsType<InvalidOperationException>(error);
            Assert.Null(error.InnerException);
            Assert.Equal("ApplicationPackage.Create failed with CloudException: HTTP status 409.", error.Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpRecorderMode.Record)]
        [InlineData(HttpRecorderMode.None)]
        public void SetupUploadErrorThatRepeatsTheUrlIsReportedWithOnlyTheStatus(HttpRecorderMode mode)
        {
            RecordingHandler service = new RecordingHandler().On("PUT " + PackagePath, HttpStatusCode.OK, PackageJson);
            List<(Uri, string)> uploads = new List<(Uri, string)>();

            // The storage service refuses the upload. Nothing is sent.
            Func<Uri, string, Task> refusedUpload = (storageUrl, filePath) =>
            {
                uploads.Add((storageUrl, filePath));
                return Task.FromException(StorageError(storageUrl));
            };

            Exception error = ErrorInMode(mode,
                () => ScenarioTestHelpers.CreateAndUploadApplicationPackage(ManagementClient(service), "rg", "account", "app", "1", PackageFile, refusedUpload));

            Assert.Equal(new[] { (new Uri(StorageUrl), PackageFile) }, uploads);
            Assert.NotNull(error);
            AssertNoSecretIn(error.ToString());
            Assert.IsType<InvalidOperationException>(error);
            Assert.Null(error.InnerException);
            Assert.Equal("CloudBlockBlob.UploadFromFileAsync failed with StorageException: HTTP status 403.", error.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetupCreateErrorInPlaybackComesThroughUnchanged()
        {
            RecordingHandler service = new RecordingHandler().On("PUT " + PackagePath, HttpStatusCode.Conflict, ErrorJson("ApplicationPackageAlreadyExists", "The package already exists."));

            Exception error = ErrorInMode(HttpRecorderMode.Playback,
                () => ScenarioTestHelpers.CreateAndUploadApplicationPackage(ManagementClient(service), "rg", "account", "app", "1", PackageFile, UploadNotExpected));

            // The generated client's own error.
            Microsoft.Rest.Azure.CloudException cloudError = Assert.IsType<Microsoft.Rest.Azure.CloudException>(error);
            Assert.Equal("The package already exists.", cloudError.Message);
            Assert.Equal(HttpStatusCode.Conflict, cloudError.Response.StatusCode);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetupUploadErrorInPlaybackComesThroughUnchanged()
        {
            RecordingHandler service = new RecordingHandler().On("PUT " + PackagePath, HttpStatusCode.OK, PackageJson);
            StorageException uploadError = StorageError(new Uri(StorageUrl));

            Exception error = ErrorInMode(HttpRecorderMode.Playback,
                () => ScenarioTestHelpers.CreateAndUploadApplicationPackage(ManagementClient(service), "rg", "account", "app", "1", PackageFile, (storageUrl, filePath) => Task.FromException(uploadError)));

            Assert.Same(uploadError, error);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpRecorderMode.Record, "the package delete fails")]
        [InlineData(HttpRecorderMode.None, "the package delete fails")]
        [InlineData(HttpRecorderMode.Record, "the package delete fails after the test failed")]
        [InlineData(HttpRecorderMode.Record, "the package is gone already")]
        public void CleanUpRunsEveryStepAndKeepsTheFirstFailureWithoutTheUrl(HttpRecorderMode mode, string situation)
        {
            RecordingHandler service = new RecordingHandler()
                .On("DELETE " + PackagePath, situation == "the package is gone already" ? HttpStatusCode.NotFound : HttpStatusCode.Conflict,
                    ErrorJson(LettersOnlySecret, "The package can't be deleted during the upload to " + StorageUrl + " with signature " + Signature + "."))
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);
            List<string> poolDeletes = new List<string>();
            Dictionary<string, object> variables = new Dictionary<string, object> { ["poolId"] = "pool", ["poolDeletes"] = poolDeletes };
            if (situation == "the package delete fails after the test failed")
            {
                variables["failure"] = new ErrorRecord(new InvalidOperationException("The test failed."), "TestFailed", ErrorCategory.NotSpecified, null);
            }

            List<string> printed = RunCleanUpAsTheTestFrameworkDoes(mode, service, variables, out Exception error);

            // Every step ran.
            Assert.Equal(new[] { "DELETE " + PackagePath, "DELETE " + ApplicationPath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.Equal(new[] { "pool" }, poolDeletes);
            Assert.DoesNotContain(printed, HasSecret);
            switch (situation)
            {
                case "the package is gone already":
                    Assert.Null(error);
                    break;
                case "the package delete fails after the test failed":
                    Assert.NotNull(error);
                    AssertNoSecretIn(error.ToString());
                    Assert.Equal("The test failed.", error.Message);
                    break;
                default:
                    Assert.NotNull(error);
                    AssertNoSecretIn(error.ToString());
                    Assert.Equal("Remove-AzBatchApplicationPackage failed with CloudException: HTTP status 409.", error.Message);
                    break;
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CleanUpInPlaybackKeepsTheOriginalError()
        {
            RecordingHandler service = new RecordingHandler()
                .On("DELETE " + PackagePath, HttpStatusCode.Conflict, ErrorJson("Conflict", "The package can't be deleted while it is uploaded to Sanitized."))
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);
            List<string> poolDeletes = new List<string>();

            RunCleanUpAsTheTestFrameworkDoes(HttpRecorderMode.Playback, service,
                new Dictionary<string, object> { ["poolId"] = "pool", ["poolDeletes"] = poolDeletes }, out Exception error);

            Assert.Equal(new[] { "DELETE " + PackagePath, "DELETE " + ApplicationPath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.Equal(new[] { "pool" }, poolDeletes);
            Exception deleteError = Assert.IsAssignableFrom<IContainsErrorRecord>(error).ErrorRecord.Exception;
            Assert.IsType<Microsoft.Rest.Azure.CloudException>(deleteError);
            Assert.Equal("The package can't be deleted while it is uploaded to Sanitized.", deleteError.Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpRecorderMode.Record, "the package delete fails")]
        [InlineData(HttpRecorderMode.None, "the package delete fails")]
        [InlineData(HttpRecorderMode.Record, "the package is gone already")]
        public void SetupCleanUpRunsEveryStepAndKeepsTheFirstFailureWithoutTheUrl(HttpRecorderMode mode, string situation)
        {
            RecordingHandler service = new RecordingHandler()
                .On("DELETE " + PackagePath, situation == "the package is gone already" ? HttpStatusCode.NotFound : HttpStatusCode.Conflict,
                    ErrorJson(LettersOnlySecret, "The package can't be deleted during the upload to " + StorageUrl + " with signature " + Signature + "."))
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);
            RecordingHandler batchService = new RecordingHandler().On("DELETE /pools/pool", HttpStatusCode.Accepted);

            Exception error = ErrorInMode(mode, () => RunTearDown(service, batchService));

            // Every step ran.
            Assert.Equal(new[] { "DELETE " + PackagePath, "DELETE " + ApplicationPath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.Equal(new[] { "DELETE /pools/pool" }, batchService.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            if (situation == "the package is gone already")
            {
                Assert.Null(error);
                return;
            }

            Assert.NotNull(error);
            AssertNoSecretIn(error.ToString());
            Assert.IsType<InvalidOperationException>(error);
            Assert.Null(error.InnerException);
            Assert.Equal("ApplicationPackage.Delete failed with CloudException: HTTP status 409.", error.Message);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetupCleanUpInPlaybackKeepsTheOriginalError()
        {
            RecordingHandler service = new RecordingHandler()
                .On("DELETE " + PackagePath, HttpStatusCode.Conflict, ErrorJson("Conflict", "The package can't be deleted while it is uploaded to Sanitized."))
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);
            RecordingHandler batchService = new RecordingHandler().On("DELETE /pools/pool", HttpStatusCode.Accepted);

            Exception error = ErrorInMode(HttpRecorderMode.Playback, () => RunTearDown(service, batchService));

            Assert.Equal(new[] { "DELETE " + PackagePath, "DELETE " + ApplicationPath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.Equal(new[] { "DELETE /pools/pool" }, batchService.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Microsoft.Rest.Azure.CloudException cloudError = Assert.IsType<Microsoft.Rest.Azure.CloudException>(error);
            Assert.Equal("The package can't be deleted while it is uploaded to Sanitized.", cloudError.Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(HttpStatusCode.NotFound, "PoolNotFound", "The specified pool does not exist.")]
        [InlineData(HttpStatusCode.Conflict, "PoolBeingDeleted", "The specified pool has been marked for deletion and is being reclaimed.")]
        public void SetupCleanUpTakesAPoolThatIsGoneOrBeingDeletedAsDeleted(HttpStatusCode status, string code, string message)
        {
            RecordingHandler service = new RecordingHandler()
                .On("DELETE " + PackagePath, HttpStatusCode.OK)
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);
            RecordingHandler batchService = new RecordingHandler()
                .On("DELETE /pools/pool", status, BatchErrorJson(code, message));

            Exception error = ErrorInMode(HttpRecorderMode.Record, () => RunTearDown(service, batchService));

            Assert.Null(error);
            Assert.Equal(new[] { "DELETE " + PackagePath, "DELETE " + ApplicationPath }, service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Assert.Equal(new[] { "DELETE /pools/pool" }, batchService.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetupCleanUpReportsAnyOtherPoolDeleteError()
        {
            RecordingHandler service = new RecordingHandler()
                .On("DELETE " + PackagePath, HttpStatusCode.OK)
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);
            RecordingHandler batchService = new RecordingHandler()
                .On("DELETE /pools/pool", HttpStatusCode.Forbidden, BatchErrorJson("AuthorizationFailure", "This request is not authorized to perform this operation."));

            Exception error = ErrorInMode(HttpRecorderMode.Record, () => RunTearDown(service, batchService));

            Assert.Equal(new[] { "DELETE /pools/pool" }, batchService.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
            Microsoft.Azure.Batch.Common.BatchException batchError = Assert.IsType<Microsoft.Azure.Batch.Common.BatchException>(error);
            Assert.Equal("AuthorizationFailure", batchError.RequestInformation.BatchError.Code);
        }

        // The test names show only these words, not the made-up values.
        private static string Repeated(string repeats)
        {
            switch (repeats)
            {
                case "the whole URL":
                    return StorageUrl;
                case "the URL encoded":
                    return Uri.EscapeDataString(StorageUrl);
                case "the signature alone":
                    return Signature;
                case "a secret of letters only":
                    return LettersOnlySecret;
                default:
                    throw new ArgumentOutOfRangeException(nameof(repeats), repeats, null);
            }
        }

        private static bool HasSecret(string text)
        {
            return text.Contains(Signature) || text.Contains(LettersOnlySecret);
        }

        private static void AssertNoSecretIn(string text)
        {
            Assert.DoesNotContain(Signature, text);
            Assert.DoesNotContain(LettersOnlySecret, text);
        }

        private static string ErrorJson(string code, string message)
        {
            return new JObject { ["error"] = new JObject { ["code"] = code, ["message"] = message } }.ToString();
        }

        /// <summary>
        /// A storage error as the storage client makes one when the service refuses a request: HTTP status 403, with the
        /// service's status message and error text repeating the URL, and the letters-only secret as the error code. Made with
        /// the client's own RequestResult.TranslateFromExceptionMessage, without a request.
        /// </summary>
        private static StorageException StorageError(Uri storageUrl)
        {
            string text = "No access to " + storageUrl.AbsoluteUri;
            RequestResult result = RequestResult.TranslateFromExceptionMessage(new XElement("RequestResult",
                new XElement("HTTPStatusCode", 403),
                new XElement("HttpStatusMessage", text),
                new XElement("TargetLocation", "Primary"),
                new XElement("ServiceRequestID"),
                new XElement("ContentMd5"),
                new XElement("Etag"),
                new XElement("RequestDate"),
                new XElement("ErrorCode", LettersOnlySecret),
                new XElement("StartTime", "Mon, 01 Jan 0001 00:00:00 GMT"),
                new XElement("EndTime", "Mon, 01 Jan 0001 00:00:00 GMT"),
                new XElement("Error", new XElement("Code", LettersOnlySecret), new XElement("Message", text)),
                new XElement("ExceptionInfo")).ToString());
            Assert.Equal(403, result.HttpStatusCode);
            Assert.Equal(LettersOnlySecret, result.ExtendedErrorInformation?.ErrorCode);
            return new StorageException(result, text, null);
        }

        private static Task UploadNotExpected(Uri storageUrl, string filePath)
        {
            return Task.FromException(new InvalidOperationException("This test doesn't expect an upload."));
        }

        // HttpMockServer.Mode, which both guards read, for one call. The test framework sets it for each test.
        private static Exception ErrorInMode(HttpRecorderMode mode, Action call)
        {
            HttpRecorderMode modeBefore = HttpMockServer.Mode;
            SetMode(mode);
            try
            {
                return Record.Exception(call);
            }
            finally
            {
                SetMode(modeBefore);
            }
        }

        private static void SetMode(HttpRecorderMode mode)
        {
            typeof(HttpMockServer).GetProperty(nameof(HttpMockServer.Mode)).SetValue(null, mode);
        }

        private static string PackageFile => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "TestApplicationPackage.zip");

        private static BatchManagementClient ManagementClient(RecordingHandler service)
        {
            return new BatchManagementClient(new Uri("https://management.azure.com"), new TokenCredentials("fake-token"), new ForwardingHandler(service))
            {
                SubscriptionId = Guid.Parse(SubscriptionId)
            };
        }

        // The tear-down of TestUpdatePoolWithApplicationPackage, with its ARM requests sent to one fake service and its Batch
        // request (the pool delete, with a made-up shared key) to another, as in ScenarioTestHelpersTests.
        private static void RunTearDown(RecordingHandler service, RecordingHandler batchService)
        {
            string key = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("account-key-not-a-real-key-00000"));
            Track2TestContext context = new Track2TestContext(null, "account", "https://account.westus2.batch.azure.com", batchService, key)
            {
                ResourceGroupName = "rg"
            };
            BatchApplicationPackageTests.DeletePackageApplicationAndPool(new BatchClient(ManagementClient(service), null), context, "app", "1", "pool");
        }

        private static string BatchErrorJson(string code, string message)
        {
            return new JObject { ["code"] = code, ["message"] = new JObject { ["lang"] = "en-US", ["value"] = message } }.ToString();
        }

        /// <summary>
        /// Runs the New-AzBatchApplicationPackage statement of the given test function the way the test framework runs a
        /// test (see RunAsTheTestFrameworkDoes).
        /// </summary>
        private static List<string> RunPackageStatementAsTheTestFrameworkDoes(HttpRecorderMode mode, string test, RecordingHandler service, out object package, out Exception error)
        {
            return RunAsTheTestFrameworkDoes(mode, PackageStatement(test), service, new Dictionary<string, object>(), out package, out error);
        }

        /// <summary>
        /// Runs a statement, after the functions of BatchApplicationPackageTests.ps1 that aren't tests, the way the test
        /// framework runs a test in the given mode, with ARM requests sent to the fake service. Returns what the framework
        /// prints when a test fails (EnvironmentSetupHelper.RunPowerShellTest), the package the statement keeps in
        /// $addAppPack, and the error the statement ends with, if any.
        /// </summary>
        private static List<string> RunAsTheTestFrameworkDoes(HttpRecorderMode mode, string statement, RecordingHandler service, IDictionary<string, object> variables, out object package, out Exception error)
        {
            PSObject context = new PSObject();
            context.Properties.Add(new PSNoteProperty("ResourceGroupName", "rg"));
            context.Properties.Add(new PSNoteProperty("AccountName", "account"));

            // Az.Accounts registers this when it is imported; the cmdlet needs it when it ends.
            if (!AzureSession.Instance.TryGetComponent(AuthenticationTelemetry.Name, out AuthenticationTelemetry _))
            {
                AzureSession.Instance.RegisterComponent(AuthenticationTelemetry.Name, () => new AuthenticationTelemetry());
            }

            BatchManagementClient batchManagement = ManagementClient(service);

            IClientFactory clientFactory = AzureSession.Instance.ClientFactory;
            HttpRecorderMode modeBefore = HttpMockServer.Mode;
            Dictionary<string, string> savedSettings = OfflineSettings.ToDictionary(name => name, Environment.GetEnvironmentVariable);
            PrintedLines printed = new PrintedLines();
            XunitTracingInterceptor logger = new XunitTracingInterceptor(printed);
            InitialSessionState state = InitialSessionState.CreateDefault2();
            state.Commands.Add(new SessionStateCmdletEntry("New-AzBatchApplicationPackage", typeof(NewBatchApplicationPackageCommand), null));
            state.Commands.Add(new SessionStateCmdletEntry("Remove-AzBatchApplicationPackage", typeof(RemoveBatchApplicationPackageCommand), null));
            state.Commands.Add(new SessionStateCmdletEntry("Remove-AzBatchApplication", typeof(RemoveBatchApplicationCommand), null));
            try
            {
                foreach (string name in OfflineSettings)
                {
                    Environment.SetEnvironmentVariable(name, "false");
                }

                SetMode(mode);

                // As in a test: the cmdlet gets its ARM client from the test framework's client factory, and the framework's
                // logger listens to the traces for the whole test.
                AzureSession.Instance.ClientFactory = new MockClientFactory(null, new object[] { batchManagement });
                XunitTracingInterceptor.AddToContext(logger);

                using (Runspace runspace = RunspaceFactory.CreateRunspace(state))
                using (System.Management.Automation.PowerShell powershell = System.Management.Automation.PowerShell.Create())
                {
                    runspace.Open();
                    // The variables the statement uses.
                    runspace.SessionStateProxy.SetVariable("context", context);
                    runspace.SessionStateProxy.SetVariable("applicationName", "app");
                    runspace.SessionStateProxy.SetVariable("applicationVersion", "1");
                    runspace.SessionStateProxy.SetVariable("filePath", PackageFile);
                    foreach (KeyValuePair<string, object> variable in variables)
                    {
                        runspace.SessionStateProxy.SetVariable(variable.Key, variable.Value);
                    }

                    powershell.Runspace = runspace;

                    // The preferences the test framework sets for every test (EnvironmentSetupHelper.SetupPowerShellModules).
                    powershell.AddScript(string.Join(Environment.NewLine,
                        new[] { "$VerbosePreference='Continue'", "$DebugPreference='Continue'", "$ErrorActionPreference='Stop'" }.Concat(ScriptFunctions()).Concat(new[] { statement })));
                    Collection<PSObject> output = null;
                    error = null;
                    try
                    {
                        output = powershell.Invoke();
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }

                    package = runspace.SessionStateProxy.GetVariable("addAppPack");

                    if (error != null)
                    {
                        powershell.LogPowerShellException(error, logger);
                    }

                    powershell.LogPowerShellResults(output, logger);
                    logger.Flush();
                    return printed.Lines;
                }
            }
            finally
            {
                XunitTracingInterceptor.RemoveFromContext(logger);
                AzureSession.Instance.ClientFactory = clientFactory;
                SetMode(modeBefore);
                foreach (KeyValuePair<string, string> setting in savedSettings)
                {
                    Environment.SetEnvironmentVariable(setting.Key, setting.Value);
                }
            }
        }

        /// <summary>
        /// The statement of the given test function in BatchApplicationPackageTests.ps1 that runs New-AzBatchApplicationPackage.
        /// </summary>
        private static string PackageStatement(string test)
        {
            Ast statement = PackageCall(test);
            while (!(statement is AssignmentStatementAst))
            {
                statement = statement.Parent;
            }

            return statement.Extent.Text;
        }

        // The New-AzBatchApplicationPackage call of the given test function.
        private static CommandAst PackageCall(string test)
        {
            Ast function = ParseScript().Find(a => a is FunctionDefinitionAst f && f.Name == test, false);
            return (CommandAst)function.Find(a => a is CommandAst c && c.GetCommandName() == "New-AzBatchApplicationPackage", true);
        }

        /// <summary>
        /// Runs the clean-up of Test-CreatePoolWithApplicationPackage, its statements after the try statement, the way the
        /// test framework runs a test (see RunAsTheTestFrameworkDoes). Remove-AzBatchPool, which calls the Batch service, is a
        /// stand-in that adds the pool's ID to $poolDeletes.
        /// </summary>
        private static List<string> RunCleanUpAsTheTestFrameworkDoes(HttpRecorderMode mode, RecordingHandler service, IDictionary<string, object> variables, out Exception error)
        {
            FunctionDefinitionAst function = (FunctionDefinitionAst)ParseScript().Find(a => a is FunctionDefinitionAst f && f.Name == "Test-CreatePoolWithApplicationPackage", false);
            List<StatementAst> statements = function.Body.EndBlock.Statements.ToList();
            IEnumerable<string> cleanUp = statements.Skip(statements.FindIndex(s => s is TryStatementAst) + 1).Select(s => s.Extent.Text);
            string script = string.Join(Environment.NewLine, new[] { "function Remove-AzBatchPool { param($Id) $poolDeletes.Add($Id) }" }.Concat(cleanUp));
            return RunAsTheTestFrameworkDoes(mode, script, service, variables, out _, out error);
        }

        // The functions of the script that aren't tests, which the statements call.
        private static IEnumerable<string> ScriptFunctions()
        {
            return ParseScript()
                .FindAll(a => a is FunctionDefinitionAst f && !f.Name.StartsWith("Test-", StringComparison.OrdinalIgnoreCase), false)
                .Select(a => a.Extent.Text);
        }

        private static ScriptBlockAst ParseScript()
        {
            ScriptBlockAst script = Parser.ParseFile(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ScenarioTests", "BatchApplicationPackageTests.ps1"), out _, out ParseError[] errors);
            Assert.Empty(errors);
            return script;
        }

        private class PrintedLines : ITestOutputHelper
        {
            public List<string> Lines { get; } = new List<string>();

            public void WriteLine(string message)
            {
                Lines.Add(message);
            }

            public void WriteLine(string format, params object[] args)
            {
                Lines.Add(string.Format(format, args));
            }
        }
    }
}
