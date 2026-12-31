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
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    public class SasSignaturesTests
    {
        // Made up, in the shape of a SAS signature (base64 of 32 bytes)
        private const string Signature = "MadeUpSasSignature0123456789abcdef+ABCDEF/x=";

        // Made up, in the shape of the storage URL that the service gives a package
        private const string StorageUrlWithoutSignature = "https://madeupstorage.blob.core.windows.net/app-getapplicationpackage/foo.zip?sv=2025-05-05&sr=b";

        private readonly ITestOutputHelper output;

        public SasSignaturesTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("as is")]
        [InlineData("URL-encoded once")]
        [InlineData("URL-encoded twice")]
        [InlineData("partly URL-encoded")]
        [InlineData("JSON-escaped")]
        [InlineData("JSON-escaped in JSON after other text")]
        [InlineData("JSON-escaped in JSON after other text, twice")]
        [InlineData("JSON-escaped in JSON after other text, three times")]
        [InlineData("URL-encoded, then escaped in JSON after other text")]
        public void RecordingWithAnErrorThatRepeatsTheSignatureIsDeleted(string form)
        {
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error that repeats the signature alone: " + Repeated(form));

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));

                // What the test fails with, as xUnit prints it
                output.WriteLine(e.ToString());
                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.Null(e.InnerException);
                Assert.False(SasSignatures.Holds(e.ToString(), signatures.Signatures));
                Assert.False(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RecordingWithoutTheSignatureIsKept()
        {
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error without the signature");

                SasSignatures.CheckRecording(signatures, null, test, folder);

                Assert.True(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("paths and a regular expression")]
        [InlineData("the signature's characters, with backslashes between them")]
        public void RecordingWithLiteralBackslashesAndNoSignatureIsKept(string text)
        {
            string message = text == "paths and a regular expression"
                ? @"C:\users\u002Bfoo, C:\\users\\u002Bfoo, \\server\share and ^\\\\\w+\\/\d$"
                : Signature.Insert(6, @"\") + " and " + Signature.Insert(6, @"\\\\");
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", InJson(message));

                SasSignatures.CheckRecording(signatures, null, test, folder);

                Assert.True(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RecordingDatedBeforeTheTestStartedIsCheckedAllTheSame()
        {
            // As after a clock correction during a recording run: the run started at T - 60 s and the test at T, and
            // the fresh recording is dated T - 22 s, between the two.
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                DateTime testStarted = DateTime.UtcNow;
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error that repeats the signature alone: " + Signature);
                File.SetLastWriteTimeUtc(recording, testStarted.AddSeconds(-22));
                Assert.True(File.GetLastWriteTimeUtc(recording) < testStarted);
                Assert.True(File.GetLastWriteTimeUtc(recording) > testStarted.AddSeconds(-60));

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));

                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.False(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RecordingThatTheTestWroteOverAnEarlierOneIsChecked()
        {
            // As in SessionRecords, where the test's earlier recording is when it starts
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                WriteRecording(folder, ".json", "Made-up error without the signature");
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error that repeats the signature alone: " + Signature);

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));

                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.False(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void UnchangedRecordingInAReusedFolderIsNotDeletedWhenTheFilesWereNotedElsewhere()
        {
            // The case the review found: the files were noted in SessionRecords, then a recording run had the test
            // framework record to a staging folder used again, where an earlier run's recording is at the test's path,
            // and the test failed before it recorded an answer. The check can't tell that file from the test's: it
            // deletes nothing, and refuses.
            string sessionRecords = NewFolder();
            string reused = NewFolder();
            try
            {
                string earlier = WriteRecording(reused, ".json", "Made-up error without the signature");
                byte[] before = File.ReadAllBytes(earlier);
                TestRecording test = Started(sessionRecords);
                Exception failure = new InvalidOperationException("Made-up failure of the test");

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(new SasSignatureCollector(), failure, test, reused));

                Assert.Equal(SasSignatures.RecordingNotChecked, e.Message);
                Assert.Same(failure, e.InnerException);
                Assert.Equal(before, File.ReadAllBytes(earlier));
            }
            finally
            {
                Directory.Delete(sessionRecords, recursive: true);
                Directory.Delete(reused, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PassingTestThatRecordedToAnotherFolderThanTheNotedOneFails()
        {
            // A recording the check didn't read doesn't count as checked, even if the test passed.
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            string other = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(other, ".json", "Made-up error that repeats the signature alone: " + Signature);

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, other));

                Assert.Equal(SasSignatures.RecordingNotChecked, e.Message);
                Assert.Null(e.InnerException);
                Assert.False(SasSignatures.Holds(e.ToString(), signatures.Signatures));
                Assert.True(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
                Directory.Delete(other, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TestThatFailedBeforeNotingItsFilesLeavesTheRecordingAlone()
        {
            // Start runs first in the context action. A test that failed before that (its recording folder couldn't be
            // set up, for example) sent no request: there's nothing of its own to check or delete.
            string folder = NewFolder();
            try
            {
                string earlier = WriteRecording(folder, ".json", "Made-up error without the signature");
                var test = new TestRecording(TestClass, GetTest);

                SasSignatures.CheckRecording(new SasSignatureCollector(), new InvalidOperationException("Made-up failure"), test, folder);

                Assert.True(File.Exists(earlier));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(".json")]
        [InlineData(".pijson")]
        [InlineData(".json, access denied")]
        public void StartThatCannotReadAFileThrowsAndTheEarlierRecordingIsLeftAlone(string unreadable)
        {
            // An earlier recording and its original capture are at the test's paths (in SessionRecords, or in a staging
            // folder used again), and Start can't read one of them: another process holds it open without sharing it,
            // for example, or the run may not look at it (access denied). Start throws, so the test fails before its
            // first request, and the check leaves both files as they were: the test didn't write them. Noted as
            // missing, or without its hash, the file would be taken for the test's own and deleted. The opens fail
            // through the seam, the same way on every platform. File.Exists answers false for a file it can't
            // inspect, so with access denied the recording shows only after Start, as when access comes back.
            bool accessDenied = unreadable == ".json, access denied";
            Exception error = accessDenied
                ? new UnauthorizedAccessException("Made-up error: access to the file is denied.")
                : (Exception)new IOException("Made-up error: the file can't be read.");
            string folder = NewFolder();
            try
            {
                string capture = WriteRecording(folder, ".pijson", "Made-up error without the signature");
                string recording = Path.ChangeExtension(capture, ".json");
                if (!accessDenied)
                {
                    WriteRecording(folder, ".json", "Made-up error without the signature");
                }

                var test = new TestRecording(TestClass, GetTest);
                string unreadablePath = accessDenied ? recording : Path.ChangeExtension(recording, unreadable);
                Exception thrown = Record.Exception(() => test.Start(folder, ReadThatFails(unreadablePath, error)));
                if (accessDenied)
                {
                    // Access comes back: the recording, there all along, shows.
                    WriteRecording(folder, ".json", "Made-up error without the signature");
                }

                byte[] recordingBefore = File.ReadAllBytes(recording);
                byte[] captureBefore = File.ReadAllBytes(capture);
                var failure = new InvalidOperationException("Made-up failure of the test");
                SasSignatures.CheckRecording(new SasSignatureCollector(), failure, test, folder);

                Assert.Equal(recordingBefore, File.ReadAllBytes(recording));
                Assert.Equal(captureBefore, File.ReadAllBytes(capture));
                Assert.Same(error, thrown);
                Assert.False(test.Started);
                Assert.Null(test.RecordsDirectory);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("no file")]
        [InlineData("no folder")]
        public void StartThatFindsNothingAtAPathStartsTheTestAndAFileWrittenThereIsChecked(string missing)
        {
            // Start opens each path, and an open that finds no file there (FileNotFoundException), or no folder for it
            // (DirectoryNotFoundException), notes the path as empty: Start starts the test, and a recording the test
            // then writes there is the test's, checked as before. The open fails through the seam, the same way on
            // every platform.
            Exception error = missing == "no file"
                ? new FileNotFoundException("Made-up error: no file at the path.")
                : (Exception)new DirectoryNotFoundException("Made-up error: no folder for the path.");
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                var test = new TestRecording(TestClass, GetTest);
                test.Start(folder, ReadThatFails(Path.Combine(folder, TestClass, GetTest + ".json"), error));
                string recording = WriteRecording(folder, ".json", "Made-up error that repeats the signature alone: " + Signature);

                Assert.True(test.Started);
                Assert.Equal(folder, test.RecordsDirectory);
                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));
                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.False(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void LaterStartNotesTheFilesAfterOneThatCouldNotReadAFile()
        {
            // A Start that couldn't read a file leaves nothing behind: a later Start of the same test notes the files
            // as a first one does, and the check tells the file the test wrote from the one it didn't.
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                WriteRecording(folder, ".json", "Made-up error without the signature");
                string capture = WriteRecording(folder, ".pijson", "Made-up error without the signature");
                byte[] captureBefore = File.ReadAllBytes(capture);
                var test = new TestRecording(TestClass, GetTest);
                Assert.Throws<IOException>(() => test.Start(folder, ReadThatFails(capture)));

                test.Start(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error that repeats the signature alone: " + Signature);

                Assert.True(test.Started);
                Assert.Equal(folder, test.RecordsDirectory);
                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));
                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.False(File.Exists(recording));
                Assert.Equal(captureBefore, File.ReadAllBytes(capture));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PoolTestThatPassesWhileATolerated404QuotesTheSignatureFails()
        {
            // As a pool test ends in Record mode: its setup received the storage URL, and its script passed. In the
            // recording that the test framework wrote, the sanitizer has replaced the storage URL, but a delete's 404,
            // which the clean-up tolerates, quotes the signature on its own.
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder, PoolTest);
                string recording = WritePoolTestRecording(folder, "Made-up 404 that quotes the signature alone: " + Signature);

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => BatchApplicationPackageTests.CheckRecordingThenRethrow(signatures, null, test, folder));

                output.WriteLine(e.ToString());
                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.Null(e.InnerException);
                Assert.False(SasSignatures.Holds(e.ToString(), signatures.Signatures));
                Assert.False(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void PoolTestWhoseRecordingDoesNotHoldTheSignatureEndsAsItsScriptDid()
        {
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder, PoolTest);
                string recording = WritePoolTestRecording(folder, "Made-up 404 without the signature");

                BatchApplicationPackageTests.CheckRecordingThenRethrow(signatures, null, test, folder);
                Assert.True(File.Exists(recording));

                Exception failure = new InvalidOperationException("Made-up failure of the test");
                Exception e = Assert.ThrowsAny<Exception>(
                    () => BatchApplicationPackageTests.CheckRecordingThenRethrow(signatures, failure, test, folder));
                Assert.Same(failure, e);
                Assert.True(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OriginalCaptureThatCompactionKeepsIsCheckedAndDeletedToo()
        {
            SasSignatureCollector signatures = SignaturesReceived();
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error without the signature");
                string capture = WriteRecording(folder, ".pijson", "Made-up error that repeats the signature alone: " + Signature);

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));

                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.False(File.Exists(recording));
                Assert.False(File.Exists(capture));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("no signature")]
        [InlineData("a storage URL whose signature couldn't be read")]
        [InlineData("one response, one readable URL, one unreadable")]
        public void RecordingOfAFailedTestIsDeletedWhenASignatureCouldNotBeCheckedFor(string received)
        {
            SasSignatureCollector signatures;
            switch (received)
            {
                case "no signature":
                    signatures = new SasSignatureCollector();
                    Assert.Empty(signatures.Signatures);
                    break;
                case "a storage URL whose signature couldn't be read":
                    signatures = SignaturesReceived();
                    signatures.AddFrom("{\"properties\":{\"storageUrl\":\"" + StorageUrlWithoutSignature + "\"}}");
                    Assert.True(signatures.CouldNotParse);
                    break;
                case "one response, one readable URL, one unreadable":
                    // Like the answer to a list of packages: the first storage URL has a signature, the second doesn't.
                    signatures = new SasSignatureCollector();
                    signatures.AddFrom("{\"value\":["
                        + "{\"properties\":{\"storageUrl\":\"" + StorageUrlWithoutSignature + "&sig=" + Uri.EscapeDataString(Signature) + "&sp=rw\"}},"
                        + "{\"properties\":{\"storageUrl\":\"" + StorageUrlWithoutSignature + "&sp=rw\"}}]}");
                    Assert.Single(signatures.Signatures);
                    Assert.True(signatures.CouldNotParse);
                    break;
                default:
                    throw new ArgumentException(received);
            }

            Exception failure = new InvalidOperationException("Made-up failure of the test");
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error without the signature");
                string capture = WriteRecording(folder, ".pijson", "Made-up error without the signature");

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, failure, test, folder));

                Assert.Equal(SasSignatures.RecordingDeletedAfterFailure, e.Message);
                Assert.Same(failure, e.InnerException);
                Assert.False(File.Exists(recording));
                Assert.False(File.Exists(capture));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RecordingFromBeforeTheTestStartedIsLeftAlone()
        {
            // The test failed before the test framework wrote anything: the file at the recording's path, in
            // SessionRecords or in a staging folder used again, is the one that was there when Start noted it,
            // unchanged, whatever its write time.
            string folder = NewFolder();
            try
            {
                string recording = WriteRecording(folder, ".json", "Made-up error without the signature");
                TestRecording test = Started(folder);
                File.SetLastWriteTimeUtc(recording, DateTime.UtcNow.AddMinutes(5));

                SasSignatures.CheckRecording(new SasSignatureCollector(), new InvalidOperationException("Made-up failure"), test, folder);

                Assert.True(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SignatureOfAUrlThatIsEncodedAsAWholeIsReadUpToTheNextParameter()
        {
            // As when an error repeats the storage URL URL-encoded: & is %26 and = is %3D.
            string encodedUrl = Uri.EscapeDataString(StorageUrlWithoutSignature + "&sig=" + Uri.EscapeDataString(Signature) + "&sp=rw");
            SasSignatureCollector signatures = new SasSignatureCollector();

            signatures.AddFrom("{\"error\":{\"code\":\"BadRequest\",\"message\":\"Made-up error for " + encodedUrl + "\"}}");

            Assert.Single(signatures.Signatures);
            Assert.Contains(Signature, signatures.Signatures);
            Assert.False(signatures.CouldNotParse);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("a path whose first letter starts no JSON escape")]
        [InlineData("a path whose first letter starts a JSON escape")]
        [InlineData("an encoded backslash")]
        [InlineData("a control character")]
        public void SignatureFollowedByABackslashOrAControlCharacterIsReadExactly(string after)
        {
            // As when an error repeats the storage URL with something right after it
            string storageUrl = StorageUrlWithoutSignature + "&sig=" + Uri.EscapeDataString(Signature);
            SasSignatureCollector signatures = new SasSignatureCollector();

            signatures.AddFrom("{\"error\":{\"code\":\"BadRequest\",\"message\":\"Made-up error for " + storageUrl + After(after) + "\"}}");

            Assert.Single(signatures.Signatures);
            Assert.Contains(Signature, signatures.Signatures);
            Assert.False(signatures.CouldNotParse);

            // A bare copy of the signature in the recording is found.
            string folder = NewFolder();
            try
            {
                TestRecording test = Started(folder);
                string recording = WriteRecording(folder, ".json", "Made-up error that repeats the signature alone: " + Signature);

                InvalidOperationException e = Assert.Throws<InvalidOperationException>(
                    () => SasSignatures.CheckRecording(signatures, null, test, folder));

                Assert.Equal(SasSignatures.RecordingDeleted, e.Message);
                Assert.False(File.Exists(recording));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        // The signature of a package answer, through the handler that the Batch management client of the test uses
        private static SasSignatureCollector SignaturesReceived()
        {
            SasSignatureCollector signatures = new SasSignatureCollector();
            string storageUrl = StorageUrlWithoutSignature + "&sig=" + Uri.EscapeDataString(Signature) + "&sp=rw";
            RecordingHandler service = new RecordingHandler()
                .On("POST /", HttpStatusCode.OK, "{\"properties\":{\"state\":\"Active\",\"storageUrl\":\"" + storageUrl + "\"}}");
            using (HttpMessageInvoker client = new HttpMessageInvoker(new SasSignatureHandler(signatures) { InnerHandler = service }))
            {
                client.SendAsync(new HttpRequestMessage(HttpMethod.Post, "https://management.azure.com/activate"), CancellationToken.None)
                    .GetAwaiter().GetResult();
            }

            Assert.Single(signatures.Signatures);
            Assert.Contains(Signature, signatures.Signatures);
            Assert.False(signatures.CouldNotParse);
            return signatures;
        }

        private static string Repeated(string form)
        {
            switch (form)
            {
                case "as is":
                    return Signature;
                case "URL-encoded once":
                    return Uri.EscapeDataString(Signature);
                case "URL-encoded twice":
                    return Uri.EscapeDataString(Uri.EscapeDataString(Signature));
                case "partly URL-encoded":
                    // + as %2B, / and = as they are
                    return Signature.Replace("+", "%2B");
                case "JSON-escaped":
                    // As System.Text.Json writes + by default, with / escaped too
                    return Signature.Replace("/", "\\/").Replace("+", "\\u002B");
                case "JSON-escaped in JSON after other text":
                    // Storage returned: {"error":"<the signature with \/ and \u002B>"} in the message, its \ and " escaped
                    // for the JSON of the answer
                    return "Storage returned: {\\\"error\\\":\\\"" + Signature.Replace("/", "\\\\/").Replace("+", "\\\\u002B") + "\\\"}";
                case "JSON-escaped in JSON after other text, twice":
                    // The message above, quoted in the JSON of another error: \\/ and \\u002B in the message
                    return InJson("Batch returned: {\"error\":\"" + Repeated("JSON-escaped in JSON after other text") + "\"}");
                case "JSON-escaped in JSON after other text, three times":
                    // And once more: \\\\/ and \\\\u002B in the message
                    return InJson("Resource Manager returned: {\"error\":\"" + Repeated("JSON-escaped in JSON after other text, twice") + "\"}");
                case "URL-encoded, then escaped in JSON after other text":
                    // Storage returned: {"error":"<the URL-encoded signature with each % as \u0025>"} in the message
                    return InJson("Storage returned: {\"error\":\"" + Uri.EscapeDataString(Signature).Replace("%", "\\u0025") + "\"}");
                default:
                    throw new ArgumentException(form);
            }
        }

        // The text as it's written between the quotes of a JSON string
        private static string InJson(string text)
        {
            return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        // What comes right after the storage URL, in the JSON of the error
        private static string After(string what)
        {
            switch (what)
            {
                case "a path whose first letter starts no JSON escape":
                    // \made-up\path in the message
                    return "\\\\made-up\\\\path";
                case "a path whose first letter starts a JSON escape":
                    // \build in the message: read as JSON once more, \b would be a backspace
                    return "\\\\build";
                case "an encoded backslash":
                    // %5Cbuild in the message: \build once the URL encoding is undone
                    return "%5Cbuild";
                case "a control character":
                    // A backspace (\b in the JSON) and "uild" in the message
                    return "\\build";
                default:
                    throw new ArgumentException(what);
            }
        }

        // In the shape of a recording that HttpMockServer.Flush writes: its storage URLs replaced by the $..storageUrl
        // sanitizer, and an error answer with the given message
        private static string WriteRecording(string folder, string extension, string errorMessage)
        {
            var recording = new
            {
                Entries = new object[]
                {
                    new
                    {
                        RequestUri = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/account/applications/getApplicationPackage/versions/foo/activate?api-version=2024-07-01",
                        RequestMethod = "POST",
                        ResponseBody = "{\"properties\":{\"state\":\"Active\",\"storageUrl\":\"Sanitized\"}}",
                        StatusCode = 200
                    },
                    new
                    {
                        RequestUri = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/account/applications/getApplicationPackage/versions?api-version=2024-07-01",
                        RequestMethod = "GET",
                        ResponseBody = "{\"error\":{\"code\":\"BadRequest\",\"message\":\"" + errorMessage + "\"}}",
                        StatusCode = 400
                    }
                },
                Names = new { },
                Variables = new { }
            };

            string path = Path.Combine(folder, TestClass, GetTest + extension);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonConvert.SerializeObject(recording, Formatting.Indented));
            return path;
        }

        // In the shape of a pool test's recording: the setup's create, its storage URL replaced by the $..storageUrl
        // sanitizer; the pool create; and a clean-up delete whose 404, with the given message, the test tolerates
        private static string WritePoolTestRecording(string folder, string notFoundMessage)
        {
            string package = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Batch/batchAccounts/account/applications/createPoolWithApplicationPackage/versions/foo?api-version=2025-06-01";
            var recording = new
            {
                Entries = new object[]
                {
                    new
                    {
                        RequestUri = package,
                        RequestMethod = "PUT",
                        ResponseBody = "{\"properties\":{\"state\":\"Pending\",\"storageUrl\":\"Sanitized\"}}",
                        StatusCode = 200
                    },
                    new
                    {
                        RequestUri = "/pools?api-version=2024-07-01.20.0",
                        RequestMethod = "POST",
                        ResponseBody = "",
                        StatusCode = 201
                    },
                    new
                    {
                        RequestUri = package,
                        RequestMethod = "DELETE",
                        ResponseBody = "{\"error\":{\"code\":\"ApplicationPackageNotFound\",\"message\":\"" + notFoundMessage + "\"}}",
                        StatusCode = 404
                    }
                },
                Names = new { },
                Variables = new { }
            };

            string path = Path.Combine(folder, TestClass, PoolTest + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonConvert.SerializeObject(recording, Formatting.Indented));
            return path;
        }

        // Where the test framework writes the recordings of BatchApplicationPackageTests' tests, under the folder of
        // the recordings: the test class's full name, then the test's name
        private const string TestClass = "Microsoft.Azure.Commands.Batch.Test.ScenarioTests.BatchApplicationPackageTests";
        private const string GetTest = "TestGetApplicationPackage";
        private const string PoolTest = "TestCreatePoolWithApplicationPackage";

        // The test's recording files as Start notes them, in the folder the recording goes to
        private static TestRecording Started(string folder, string testName = GetTest)
        {
            var test = new TestRecording(TestClass, testName);
            test.Start(folder);
            return test;
        }

        // Opens files for Start as File.OpenRead does, except the given one, whose open throws the given error, or an
        // IOException as when another process holds the file open without sharing it. No file is locked and no
        // permission is changed: it fails the same way on every platform.
        private static Func<string, Stream> ReadThatFails(string unreadable, Exception error = null)
        {
            return file => string.Equals(Path.GetFullPath(file), Path.GetFullPath(unreadable), StringComparison.Ordinal)
                ? throw (error ?? new IOException("Made-up error: the file can't be read."))
                : File.OpenRead(file);
        }

        private static string NewFolder()
        {
            string folder = Path.Combine(AppContext.BaseDirectory, nameof(SasSignaturesTests), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }
    }
}
