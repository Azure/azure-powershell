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

using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Utilities.Common;
using Xunit;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public class BatchApplicationPackageTests : BatchTestRunner
    {
        private readonly string filePath = "Resources\\TestApplicationPackage.zip".AsAbsoluteLocation();
        private const string version = "foo";

        public BatchApplicationPackageTests(Xunit.Abstractions.ITestOutputHelper output) : base(output)
        {

        }

        [Fact(Skip = "Successful re-recording, but fails in playback. See issue https://github.com/Azure/azure-powershell/issues/7512")]
        [Trait(Category.AcceptanceType, Category.LiveOnly)]
        public void TestUploadApplicationPackage()
        {
            string id = "newApplicationPackage";

            BatchAccountContext context = null;
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateApplicationPackage(this, context, id, version, filePath);
                },
                () => ScenarioTestHelpers.CleanUp(
                    () => ScenarioTestHelpers.DeleteApplicationPackage(this, context, id, version),
                    () => ScenarioTestHelpers.DeleteApplication(this, context, id)),
                $"Test-UploadApplicationPackage '{id}' '{version}' '{filePath}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestUploadApplicationPackageActivateOnly()
        {
            string id = "newApplicationPackage";

            BatchAccountContext context = null;
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateApplicationPackage(this, context, id, version, filePath);
                },
                () => ScenarioTestHelpers.CleanUp(
                    () => ScenarioTestHelpers.DeleteApplicationPackage(this, context, id, version),
                    () => ScenarioTestHelpers.DeleteApplication(this, context, id)),
                $"Test-UploadApplicationPackageActivateOnly '{id}' '{version}' '{filePath}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestUpdateApplicationPackage()
        {
            string id = "updateApplicationPackage";

            BatchAccountContext context = null;
            TestRunner.RunTestScript(
                null,
                mockContext =>
                {
                    context = new ScenarioTestContext();
                    ScenarioTestHelpers.CreateApplicationPackage(this, context, id, version, filePath);
                },
                () => ScenarioTestHelpers.CleanUp(
                    () => ScenarioTestHelpers.DeleteApplicationPackage(this, context, id, version),
                    () => ScenarioTestHelpers.DeleteApplication(this, context, id)),
                $"Test-UpdateApplicationPackage '{id}' '{version}' '{filePath}'"
            );
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestCreatePoolWithApplicationPackage()
        {
            string id = "createPoolWithApplicationPackage";
            string poolId = "testCreatePoolWithAppPackages";

            BatchAccountContext context = null;
            SasSignatureCollector signatures = KeepSasSignatures();
            var recording = new TestRecording(typeof(BatchApplicationPackageTests).ToString(), nameof(TestCreatePoolWithApplicationPackage));
            System.Exception failure = null;
            try
            {
                TestRunner.RunTestScript(
                    mockContext =>
                    {
                        // The folder the recording goes to is set by now, and the test hasn't sent a request.
                        recording.Start();
                        context = new ScenarioTestContext();
                        ScenarioTestHelpers.CreateApplicationPackage(this, context, id, version, filePath);
                    },
                    $"Test-CreatePoolWithApplicationPackage '{id}' '{version}' '{poolId}'"
                );
            }
            catch (System.Exception e)
            {
                failure = e;
            }

            CheckRecordingThenRethrow(signatures, failure, recording);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestUpdatePoolWithApplicationPackage()
        {
            string id = "updatePoolWithApplicationPackage";
            string poolId = "testUpdatePoolWithAppPackages";

            BatchAccountContext context = null;
            SasSignatureCollector signatures = KeepSasSignatures();
            var recording = new TestRecording(typeof(BatchApplicationPackageTests).ToString(), nameof(TestUpdatePoolWithApplicationPackage));
            System.Exception failure = null;
            try
            {
                TestRunner.RunTestScript(
                    null,
                    mockContext =>
                    {
                        // The folder the recording goes to is set by now, and the test hasn't sent a request.
                        recording.Start();
                        context = new ScenarioTestContext();
                        ScenarioTestHelpers.CreateApplicationPackage(this, context, id, version, filePath);
                        ScenarioTestHelpers.CreateTestPoolVirtualMachine(this, context, poolId, targetDedicated: 0, targetLowPriority: 0);
                    },
                    () => DeletePackageApplicationAndPool(new BatchClient(BatchManagementClient, ResourceManagementClient), context, id, version, poolId),
                    $"Test-UpdatePoolWithApplicationPackage '{id}' '{version}' '{poolId}'"
                );
            }
            catch (System.Exception e)
            {
                failure = e;
            }

            CheckRecordingThenRethrow(signatures, failure, recording);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestGetApplicationPackage()
        {
            string id = "getApplicationPackage";
            SasSignatureCollector signatures = KeepSasSignatures();
            var recording = new TestRecording(typeof(BatchApplicationPackageTests).ToString(), nameof(TestGetApplicationPackage));

            BatchAccountContext context = null;
            System.Exception failure = null;
            try
            {
                TestRunner.RunTestScript(
                    mockContext =>
                    {
                        // The folder the recording goes to is set by now, and the test hasn't sent a request.
                        recording.Start();
                        context = new ScenarioTestContext();
                        ScenarioTestHelpers.CreateNewApplicationPackage(this, context, id, version, filePath);
                    },
                    $"Test-GetApplicationPackage '{id}' '{version}'"
                );
            }
            catch (System.Exception e)
            {
                failure = e;
            }

            // The test framework has written the recording by now. In Record mode it's deleted if it holds a SAS
            // signature the test received (in a storage URL that no sanitizer replaced, or in a service error, for
            // example), or if the test failed and it received no signature, or one that couldn't be read.
            SasSignatures.CheckRecording(signatures, failure, recording);
            if (failure != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }
        }

        /// <summary>
        /// The tear-down of TestUpdatePoolWithApplicationPackage: each delete runs, also after one fails, and a package,
        /// application or pool that isn't there, or a pool being deleted already, counts as deleted.
        /// ApplicationPackageUploadUrlTests runs it against fake services.
        /// </summary>
        internal static void DeletePackageApplicationAndPool(BatchClient client, BatchAccountContext context, string applicationName, string version, string poolId)
        {
            ScenarioTestHelpers.CleanUp(
                () => ScenarioTestHelpers.DeleteApplicationPackage(client, context.ResourceGroupName, context.AccountName, applicationName, version),
                () => ScenarioTestHelpers.DeleteApplication(client, context.ResourceGroupName, context.AccountName, applicationName),
                () => ScenarioTestHelpers.DeletePoolIfExists(client, context, poolId));
        }

        /// <summary>
        /// The end of a pool test, as of TestGetApplicationPackage: the setup receives the package's storage URL, and a
        /// test can pass with an answer it tolerates (a delete's 404, for example) that quotes the SAS signature on its
        /// own, which the storageUrl sanitizer doesn't replace. In Record mode, once the test framework has written the
        /// recording, one that holds a signature the test received is deleted and the test fails, even if it passed;
        /// otherwise the test's own error, if any, is thrown. The tests call RunTestScript themselves, because the test
        /// framework names the recording after the method that calls it. SasSignaturesTests passes the folder of the
        /// recordings.
        /// </summary>
        internal static void CheckRecordingThenRethrow(SasSignatureCollector signatures, System.Exception failure, TestRecording recording, string recordsDirectory = null)
        {
            if (recordsDirectory == null)
            {
                SasSignatures.CheckRecording(signatures, failure, recording);
            }
            else
            {
                SasSignatures.CheckRecording(signatures, failure, recording, recordsDirectory);
            }

            if (failure != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }
        }
    }
}