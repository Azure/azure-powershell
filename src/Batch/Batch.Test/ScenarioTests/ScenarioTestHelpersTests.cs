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
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Azure.Management.Batch;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public class ScenarioTestHelpersTests
    {
        private const string AccountUrl = "https://account.westus2.batch.azure.com";

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PoolTheTestCreatedIsDeletedAfterRecording()
        {
            RecordingHandler service = new RecordingHandler().On("POST /pools", HttpStatusCode.Created);
            List<string> deleted = new List<string>();

            ScenarioTestHelpers.CreatePoolIfNotExists(new BatchClient(), PoolOn(service), deleted.Add);

            Assert.Equal("POST /pools", Sent(service));
            Assert.Equal(new[] { "pool1" }, deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PoolThatWasAlreadyThereIsNotDeletedAfterRecording()
        {
            RecordingHandler service = new RecordingHandler().On("POST /pools", HttpStatusCode.Conflict,
                Error("PoolExists", "The specified pool already exists."));
            List<string> deleted = new List<string>();

            ScenarioTestHelpers.CreatePoolIfNotExists(new BatchClient(), PoolOn(service), deleted.Add);

            Assert.Equal("POST /pools", Sent(service));
            Assert.Empty(deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PoolThatCouldNotBeCreatedIsNotDeletedAfterRecording()
        {
            RecordingHandler service = new RecordingHandler().On("POST /pools", HttpStatusCode.BadRequest,
                Error("InvalidPropertyValue", "The value provided for one of the properties in the request body is invalid."));
            List<string> deleted = new List<string>();

            BatchException e = Assert.Throws<BatchException>(
                () => ScenarioTestHelpers.CreatePoolIfNotExists(new BatchClient(), PoolOn(service), deleted.Add));

            Assert.Equal("InvalidPropertyValue", e.RequestInformation.BatchError.Code);
            Assert.Empty(deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewPoolIsNotCreatedIfItsIdIsTaken()
        {
            RecordingHandler service = new RecordingHandler().On("GET /pools", HttpStatusCode.OK, "{\"value\":[{\"id\":\"pool1\"}]}");
            List<string> deleted = new List<string>();

            InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                () => ScenarioTestHelpers.CreateNewPool(new BatchClient(), PoolOn(service), deleted.Add));

            Assert.StartsWith("A pool with the ID 'pool1' is already there", e.Message);
            Assert.Equal("GET /pools", Sent(service));
            Assert.Empty(deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewPoolIsCreatedIfItsIdIsFreeAndDeletedAfterRecording()
        {
            RecordingHandler service = new RecordingHandler()
                .On("GET /pools", HttpStatusCode.OK, "{\"value\":[]}")
                .On("POST /pools", HttpStatusCode.Created);
            List<string> deleted = new List<string>();

            ScenarioTestHelpers.CreateNewPool(new BatchClient(), PoolOn(service), deleted.Add);

            Assert.Equal("GET /pools, POST /pools", Sent(service));
            Assert.Contains("$filter=id eq 'pool1'", Uri.UnescapeDataString(service.Requests[0].Uri.Query));
            Assert.Equal(new[] { "pool1" }, deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewPoolWhoseCreateGetsAConflictIsNotDeleted()
        {
            // The ID was free when the test checked, but a pool with it is someone else's now.
            RecordingHandler service = new RecordingHandler()
                .On("GET /pools", HttpStatusCode.OK, "{\"value\":[]}")
                .On("POST /pools", HttpStatusCode.Conflict, Error("PoolExists", "The specified pool already exists."));
            List<string> deleted = new List<string>();

            InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                () => ScenarioTestHelpers.CreateNewPool(new BatchClient(), PoolOn(service), deleted.Add));

            Assert.StartsWith("Creating the pool 'pool1' got a conflict", e.Message);
            Assert.Equal("GET /pools, POST /pools", Sent(service));
            Assert.Empty(deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewPoolWhoseCreateTimesOutIsDeletedAfterRecording()
        {
            // The service makes the pool, but its answer is lost: the create times out.
            RecordingHandler service = new RecordingHandler()
                .On("GET /pools", HttpStatusCode.OK, "{\"value\":[]}")
                .On("POST /pools", HttpStatusCode.Created);
            List<string> deleted = new List<string>();

            Exception e = Record.Exception(
                () => ScenarioTestHelpers.CreateNewPool(new BatchClient(), PoolOn(new AnswerLost(service, "POST /pools")), deleted.Add));

            Assert.NotNull(e);
            Assert.Equal("GET /pools, POST /pools", Sent(service));
            Assert.Equal(new[] { "pool1" }, deleted);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ApplicationThatIsAlreadyThereIsNotUsedOrDeleted()
        {
            RecordingHandler service = new RecordingHandler()
                .On("GET " + ApplicationPath, HttpStatusCode.OK, "{\"id\":\"" + ApplicationPath + "\",\"name\":\"app1\",\"properties\":{}}");

            InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => ScenarioTestHelpers.CreateNewApplicationPackage(
                ManagementClientOn(service), "rg", "account", "app1", "1.0", "package.zip", (storageUrl, filePath) => { }));

            Assert.StartsWith("An application with the name 'app1' is already there", e.Message);
            Assert.Equal("GET " + ApplicationPath, Sent(service));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ApplicationPackageWhoseUploadFailsIsDeleted()
        {
            RecordingHandler service = new RecordingHandler()
                .On("GET " + ApplicationPath, HttpStatusCode.NotFound, ArmError("ApplicationNotFound", "The application was not found."))
                .On("PUT " + ApplicationPath + "/versions/1.0", HttpStatusCode.OK, Package())
                .On("DELETE " + ApplicationPath + "/versions/1.0", HttpStatusCode.OK)
                .On("DELETE " + ApplicationPath, HttpStatusCode.OK);

            InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => ScenarioTestHelpers.CreateNewApplicationPackage(
                ManagementClientOn(service), "rg", "account", "app1", "1.0", "package.zip",
                (storageUrl, filePath) => throw new IOException("Made-up failure of the upload to " + storageUrl)));

            Assert.Equal("The upload of the package file failed with IOException: HTTP status (none).", e.Message);
            Assert.Null(e.InnerException);
            Assert.Equal(
                $"GET {ApplicationPath}, PUT {ApplicationPath}/versions/1.0, DELETE {ApplicationPath}/versions/1.0, DELETE {ApplicationPath}",
                Sent(service));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ApplicationPackageWhoseCreateGetsAConflictIsNotDeleted()
        {
            // The name was free when the test checked, but the package is someone else's now.
            RecordingHandler service = new RecordingHandler()
                .On("GET " + ApplicationPath, HttpStatusCode.NotFound, ArmError("ApplicationNotFound", "The application was not found."))
                .On("PUT " + ApplicationPath + "/versions/1.0", HttpStatusCode.Conflict, ArmError("Conflict", "Made-up error that repeats the URL " + MadeUpStorageUrl));

            InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => ScenarioTestHelpers.CreateNewApplicationPackage(
                ManagementClientOn(service), "rg", "account", "app1", "1.0", "package.zip", (storageUrl, filePath) => { }));

            Assert.Equal("Creating version '1.0' of the application 'app1' got a conflict, so it isn't this test's. The test stops without deleting anything.", e.Message);
            Assert.Null(e.InnerException);
            Assert.Equal($"GET {ApplicationPath}, PUT {ApplicationPath}/versions/1.0", Sent(service));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ApplicationPackageWhoseCreateGetsAServerErrorIsCleanedUpAndItsErrorHasNoServiceText()
        {
            // A server error leaves open whether the service made the package. The deletes find nothing, which counts as
            // done.
            RecordingHandler service = new RecordingHandler()
                .On("GET " + ApplicationPath, HttpStatusCode.NotFound, ArmError("ApplicationNotFound", "The application was not found."))
                .On("PUT " + ApplicationPath + "/versions/1.0", HttpStatusCode.InternalServerError, ArmError("InternalServerError", "Made-up error that repeats the URL " + MadeUpStorageUrl))
                .On("DELETE " + ApplicationPath + "/versions/1.0", HttpStatusCode.NotFound, ArmError("ApplicationPackageNotFound", "The package was not found."))
                .On("DELETE " + ApplicationPath, HttpStatusCode.NotFound, ArmError("ApplicationNotFound", "The application was not found."));

            InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => ScenarioTestHelpers.CreateNewApplicationPackage(
                ManagementClientOn(service), "rg", "account", "app1", "1.0", "package.zip", (storageUrl, filePath) => { }));

            Assert.Equal("ApplicationPackage.Create failed with CloudException: HTTP status 500.", e.Message);
            Assert.Null(e.InnerException);
            Assert.Equal(
                $"GET {ApplicationPath}, PUT {ApplicationPath}/versions/1.0, DELETE {ApplicationPath}/versions/1.0, DELETE {ApplicationPath}",
                Sent(service));
        }
        private const string ApplicationPath =
            "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/account/applications/app1";

        // Made up, in the shape of the storage URL that the service gives a package, with a SAS that allows writing. The
        // signature is joined in from its own constant, so that this file has no text that reads as a real SAS (CredScan
        // rule CSCAN-AZURE0060). The URL is the same.
        private const string MadeUpSignature = "MadeUpSignature0123456789abcdef%2BABCDEF%2Fxyz%3D";
        private const string MadeUpStorageUrl =
            "https://madeupstorage.blob.core.windows.net/app-app1/app1-1.0.zip?sv=2025-05-05&sr=b&sig=" + MadeUpSignature + "&sp=rw";

        // A Batch management client whose requests go to the fake service instead of the network
        private static IBatchManagementClient ManagementClientOn(RecordingHandler service)
        {
            return new BatchManagementClient(new TokenCredentials("made-up-token"), new ForwardingHandler(service))
            {
                SubscriptionId = Guid.Parse("00000000-0000-0000-0000-000000000000")
            };
        }

        private static string Package()
        {
            return "{\"id\":\"" + ApplicationPath + "/versions/1.0\",\"name\":\"1.0\",\"properties\":{\"state\":\"Pending\",\"storageUrl\":\"" + MadeUpStorageUrl + "\"}}";
        }

        private static string ArmError(string code, string message)
        {
            return "{\"error\":{\"code\":\"" + code + "\",\"message\":\"" + message + "\"}}";
        }

        // The pool the helper creates, in an account whose requests go to the fake service instead of the network. No
        // retries, so the service gets each request once.
        private static NewPoolParameters PoolOn(HttpMessageHandler service)
        {
            string key = Convert.ToBase64String(Encoding.UTF8.GetBytes("account-key-not-a-real-key-00000"));
            Track2TestContext context = new Track2TestContext(null, "account", AccountUrl, service, key);
            var noRetry = new Microsoft.Azure.Batch.BatchClientBehavior[] { Microsoft.Azure.Batch.RetryPolicyProvider.NoRetryProvider() };
            return new NewPoolParameters(context, "pool1", noRetry) { VirtualMachineSize = "standard_d2s_v3" };
        }

        // Passes each request on to the service, but loses the service's answer to one of them, as a network can: the
        // client times out.
        private class AnswerLost : HttpMessageHandler
        {
            private readonly HttpMessageInvoker service;
            private readonly string lostMethodAndPath;

            public AnswerLost(HttpMessageHandler service, string lostMethodAndPath)
            {
                this.service = new HttpMessageInvoker(service, disposeHandler: false);
                this.lostMethodAndPath = lostMethodAndPath;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                HttpResponseMessage response = await service.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (request.Method.Method + " " + request.RequestUri.AbsolutePath == lostMethodAndPath)
                {
                    response.Dispose();
                    throw new TaskCanceledException("Made-up timeout: the answer was lost.");
                }

                return response;
            }
        }

        private static string Sent(RecordingHandler service)
        {
            return string.Join(", ", service.Requests.Select(r => r.Method + " " + r.Uri.AbsolutePath));
        }

        private static string Error(string code, string message)
        {
            return "{\"code\":\"" + code + "\",\"message\":{\"lang\":\"en-US\",\"value\":\"" + message + "\"}}";
        }
    }
}
