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

using Microsoft.Azure.Test.HttpRecorder;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Azure.Commands.Batch.Test.ScenarioTests
{
    /// <summary>
    /// The SAS signatures that a test received, in memory only, and whether a response had a signature or a storage URL
    /// whose signature couldn't be read.
    /// </summary>
    internal class SasSignatureCollector
    {
        private readonly HashSet<string> signatures = new HashSet<string>(StringComparer.Ordinal);
        private bool couldNotParse;

        public ICollection<string> Signatures
        {
            get
            {
                lock (signatures)
                {
                    return signatures.ToList();
                }
            }
        }

        public bool CouldNotParse
        {
            get
            {
                lock (signatures)
                {
                    return couldNotParse;
                }
            }
        }

        public void AddFrom(string text)
        {
            ISet<string> found = SasSignatures.Find(text, out bool notParsed);
            lock (signatures)
            {
                signatures.UnionWith(found);
                couldNotParse |= notParsed;
            }
        }
    }

    /// <summary>
    /// Gives the body of each response it passes on to a SasSignatureCollector.
    /// </summary>
    internal class SasSignatureHandler : DelegatingHandler
    {
        private readonly SasSignatureCollector collector;

        public SasSignatureHandler(SasSignatureCollector collector)
        {
            this.collector = collector;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.Content != null)
            {
                collector.AddFrom(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            }

            return response;
        }
    }

    /// <summary>
    /// A test's recording files, and what was at their paths when the test started recording (Start), so that
    /// SasSignatures.CheckRecording can tell the files the test wrote from the ones that were already there by their
    /// contents, not by their write times. The test framework writes the recording to
    /// RecordsDirectory\test class\test name.json (HttpMockServer.Flush): the full name of the class whose method
    /// called RunTestScript, and that method's name. Start notes all the files or none.
    /// </summary>
    internal sealed class TestRecording
    {
        private readonly string testClass;
        private readonly string testName;
        private Dictionary<string, string> hashesAtStart = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal TestRecording(string testClass, string testName)
        {
            this.testClass = testClass;
            this.testName = testName;
        }

        /// <summary>
        /// Whether Start has noted the files: set last, once each of the test's paths has been read, or found empty.
        /// Outside Record mode, Start() leaves it false.
        /// </summary>
        internal bool Started { get; private set; }

        /// <summary>
        /// The folder Start noted the files in, the one the test framework writes the recording to. Only a Start that
        /// noted every file sets it.
        /// </summary>
        internal string RecordsDirectory { get; private set; }

        /// <summary>
        /// In Record mode, notes the test's recording files as they are now, in the folder the test framework records
        /// to. Call it first in RunTestScript's context action: by then that folder is the one the recording goes to
        /// (a mock context action can change it), and the test hasn't made a request. If a file there can't be read,
        /// for any reason but that there's none, Start throws and notes nothing: the test isn't started, and
        /// SasSignatures.CheckRecording leaves the folder alone. In any other mode it returns at once: the test reads
        /// no recording file at its start and isn't started, and CheckRecording, which only runs in Record mode,
        /// checks nothing, as before.
        /// </summary>
        internal void Start()
        {
            if (HttpMockServer.Mode != HttpRecorderMode.Record)
            {
                return;
            }

            Start(HttpMockServer.RecordsDirectory);
        }

        internal void Start(string recordsDirectory)
        {
            Start(recordsDirectory, File.OpenRead);
        }

        /// <summary>
        /// First opens each of the test's paths in the folder and reads the hash of the file there; a path where the
        /// open finds no file, or no folder for it, is noted as empty. Only when every path is noted does it set
        /// RecordsDirectory, the hashes and Started, in that order. Any other error makes Start throw with the object
        /// as it was. A file noted as missing (File.Exists answers false for a file it can't inspect) or without its
        /// hash would be taken by the check for one the test wrote, and deleted once the test failed.
        /// </summary>
        /// <param name="openRead">File.OpenRead, or in the unit tests a read that fails.</param>
        internal void Start(string recordsDirectory, Func<string, Stream> openRead)
        {
            var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in Files(recordsDirectory))
            {
                using (Stream stream = OpenUnlessMissing(file, openRead))
                {
                    hashes[Path.GetFullPath(file)] = stream == null ? null : Hash(stream);
                }
            }

            RecordsDirectory = recordsDirectory;
            hashesAtStart = hashes;
            Started = true;
        }

        /// <summary>
        /// The recording, and the original capture that the optional compaction keeps next to it (.pijson), in the
        /// folder Start noted.
        /// </summary>
        internal string[] Files()
        {
            return Files(RecordsDirectory);
        }

        private string[] Files(string recordsDirectory)
        {
            if (string.IsNullOrEmpty(recordsDirectory))
            {
                return new string[0];
            }

            string recording = Path.Combine(recordsDirectory, testClass, testName + ".json");
            return new[] { recording, Path.ChangeExtension(recording, ".pijson") };
        }

        /// <summary>
        /// Whether the file wasn't at its path when the test started, or its content has changed since.
        /// </summary>
        internal bool Wrote(string file)
        {
            return !hashesAtStart.TryGetValue(Path.GetFullPath(file), out string hash) || hash == null || hash != Hash(file, File.OpenRead);
        }

        private static string Hash(string file, Func<string, Stream> openRead)
        {
            using (Stream stream = openRead(file))
            {
                return Hash(stream);
            }
        }

        private static string Hash(Stream stream)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                return Convert.ToBase64String(sha256.ComputeHash(stream));
            }
        }

        // The file opened for reading, or null if the open finds no file at the path, or no folder for it. Any other
        // error is thrown: the file may be there all the same.
        private static Stream OpenUnlessMissing(string file, Func<string, Stream> openRead)
        {
            try
            {
                return openRead(file);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Finds SAS signatures in text, and deletes the recording of a test that holds one it received.
    /// </summary>
    internal static class SasSignatures
    {
        internal const string RecordingDeleted =
            "The recording held a SAS signature that the test received, so it was deleted. Find what repeated the signature (a service error, for example) before recording the test again.";

        internal const string RecordingDeletedAfterFailure =
            "The test failed while recording, and it received no SAS signature, or one that couldn't be read, so its recording was deleted. The test's own error is the inner exception.";

        internal const string RecordingNotChecked =
            "The test framework recorded to another folder than the one the test's recording files were noted in, so the recording couldn't be checked for the SAS signatures the test received, and nothing was deleted. Don't keep the recording. The test's own error, if any, is the inner exception.";

        // How many JSON layers are read at most, and how many times the URL encoding of a text, or the JSON escapes in
        // plain text (Holds), are undone at most
        private const int DecodingRounds = 4;

        // A SAS signature is 44 characters long (base64 of 32 bytes).
        private const int ShortestSignature = 16;

        // The characters that end a sig= value: &, quotes, white space, control characters, a backslash, and the brackets
        // and other characters that end a URL in text
        private const string ValueEnd = @"&'""\s\p{Cc}<>\\,;()\[\]{}";

        // The value of sig= as a query value: it ends at one of those characters or at an encoded & (%26).
        private static readonly Regex SignatureValue = new Regex(@"sig=(?<value>(?:(?!%26)[^" + ValueEnd + "])*)", RegexOptions.IgnoreCase);

        // A decoded sig= value up to a character that ends it
        private static readonly Regex DecodedValue = new Regex("^[^" + ValueEnd + "]*");

        // A URL in text, up to a character that ends it there
        private static readonly Regex Url = new Regex(@"https?://[^\s\p{Cc}""'<>\\]+", RegexOptions.IgnoreCase);

        // A query with a SAS: every SAS has sv (its version) and sig.
        private static readonly Regex SasQuery = new Regex("[?&](sv|sig)=", RegexOptions.IgnoreCase);

        // A storageUrl field in text that isn't read as JSON (a part of a JSON document in an error message, for example)
        private static readonly Regex StorageUrlValue = new Regex(@"""storageUrl""\s*:\s*""(?<value>[^""]*)""", RegexOptions.IgnoreCase);

        // A JSON escape that the recording check undoes in text that isn't read as JSON: \\, \/ or \uXXXX. With \\ matched
        // as a whole, the character after it isn't read as the start of an escape at the same level.
        private static readonly Regex BackslashSlashOrUnicodeEscape = new Regex(@"\\(?:\\|/|u(?<code>[0-9a-fA-F]{4}))");

        /// <summary>
        /// The sig= values in the plain text of the text (PlainText), decoded. notParsed is true if a URL with a SAS, a sig=
        /// value or a storageUrl field in the text has no signature that can be read, even if others have one.
        /// </summary>
        internal static ISet<string> Find(string text, out bool notParsed)
        {
            var found = new HashSet<string>(StringComparer.Ordinal);
            notParsed = false;
            foreach (KeyValuePair<string, string> plain in PlainText(text))
            {
                foreach (Match match in SignatureValue.Matches(plain.Value))
                {
                    string signature = Readable(match.Groups["value"].Value);
                    if (signature == null)
                    {
                        notParsed = true;
                    }
                    else
                    {
                        found.Add(signature);
                    }
                }

                foreach (Match match in Url.Matches(plain.Value))
                {
                    if (PlainText(match.Value).Any(u => SasQuery.IsMatch(u.Value)) && !HasReadableSignature(match.Value))
                    {
                        notParsed = true;
                    }
                }

                if (string.Equals(plain.Key, "storageUrl", StringComparison.OrdinalIgnoreCase) && !HasReadableSignature(plain.Value))
                {
                    notParsed = true;
                }

                foreach (Match match in StorageUrlValue.Matches(plain.Value))
                {
                    if (!HasReadableSignature(match.Groups["value"].Value))
                    {
                        notParsed = true;
                    }
                }
            }

            return found;
        }

        // Whether the text has a sig= value that can be read, in its plain text
        private static bool HasReadableSignature(string text)
        {
            return PlainText(text).Any(plain => SignatureValue.Matches(plain.Value).Cast<Match>()
                .Any(match => Readable(match.Groups["value"].Value) != null));
        }

        // The signature in a sig= value: decoded, up to a character that ends a value; or null if it's too short to be one
        private static string Readable(string value)
        {
            value = DecodedValue.Match(UrlDecode(value)).Value;
            return value.Length >= ShortestSignature ? value : null;
        }

        /// <summary>
        /// In Record mode, once the test framework has written the recording (HttpMockServer.Flush, when the test's
        /// MockContext is disposed), checks the files the recorder writes for the test: the recording,
        /// &lt;RecordsDirectory&gt;\&lt;test class&gt;\&lt;test name&gt;.json, and the original capture that the
        /// optional compaction keeps next to it (.pijson), in the folder TestRecording.Start noted: the SessionRecords
        /// folder, or the folder a recording run gives the test instead. Deletes the files the test wrote and throws if
        /// one holds a signature that the test received, or if the test failed (failure isn't null) and it received no
        /// signature, or one that couldn't be read. The error shows no signature. Outside Record mode it checks
        /// nothing, as before. A test that isn't started (Start didn't run, or threw because it couldn't read a file)
        /// sent no request: nothing is checked or deleted.
        /// </summary>
        internal static void CheckRecording(SasSignatureCollector collector, Exception failure, TestRecording test)
        {
            if (HttpMockServer.Mode != HttpRecorderMode.Record)
            {
                return;
            }

            CheckRecording(collector, failure, test, HttpMockServer.RecordsDirectory);
        }

        /// <param name="recordsDirectory">The folder the test framework recorded to at the end of the test.</param>
        internal static void CheckRecording(SasSignatureCollector collector, Exception failure, TestRecording test, string recordsDirectory)
        {
            // Start runs before the test's first request, and starts the test only once it has read every file: a test
            // that isn't started made no request and recorded nothing.
            if (!test.Started)
            {
                return;
            }

            // If the test framework recorded somewhere else after all, the recording there can't be told from files the
            // test didn't write: nothing is deleted, and the test fails.
            if (!SameFolder(test.RecordsDirectory, recordsDirectory))
            {
                throw new InvalidOperationException(RecordingNotChecked, failure);
            }

            // The files the test wrote, whatever their write times (a clock correction during the test can date a fresh
            // recording before the test's start): each one that wasn't at its path when Start noted the files, or whose
            // content changed. A file the test didn't write is left alone.
            List<string> files = test.Files().Where(f => File.Exists(f) && test.Wrote(f)).ToList();
            if (files.Count == 0)
            {
                return;
            }

            ICollection<string> signatures = collector.Signatures;
            string reason = null;
            if (failure != null && (signatures.Count == 0 || collector.CouldNotParse))
            {
                reason = RecordingDeletedAfterFailure;
            }
            else if (files.Any(f => Holds(File.ReadAllText(f), signatures)))
            {
                reason = RecordingDeleted;
            }

            if (reason != null)
            {
                foreach (string file in files)
                {
                    File.Delete(file);
                }

                throw new InvalidOperationException(reason, failure);
            }
        }

        // The same full path, letter case included: both come from HttpMockServer.RecordsDirectory, so two spellings of
        // one folder mean it was set again, and the check refuses rather than guess.
        private static bool SameFolder(string noted, string recordedTo)
        {
            return !string.IsNullOrEmpty(noted) && !string.IsNullOrEmpty(recordedTo) && string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(noted)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(recordedTo)),
                StringComparison.Ordinal);
        }

        /// <summary>
        /// Whether the plain text of the text (PlainText) holds one of the signatures, as it is or with its \\, \/ and
        /// \uXXXX escapes undone (and no others) up to DecodingRounds times: a JSON document quoted inside other text, an
        /// error message for example, isn't read as JSON, and a signature in it can be written with \u002B or \/, or with
        /// \\u002B or \\/ if that text is quoted in another one. Each time undoes one level, so a \\ becomes a \ that can
        /// start an escape at the next. A signature has no backslash, so one left between its characters is no match.
        /// After each level, the text is also tried with its URL encoding undone: an escape can hide a % (\u00252B is %2B).
        /// </summary>
        internal static bool Holds(string text, ICollection<string> signatures)
        {
            if (signatures.Count == 0)
            {
                return false;
            }

            foreach (KeyValuePair<string, string> plain in PlainText(text))
            {
                string candidate = plain.Value;
                for (int round = 0; ; round++)
                {
                    foreach (string signature in signatures)
                    {
                        if (candidate.IndexOf(signature, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }

                    string undone = OneLevelOfEscapesUndone(candidate);
                    if (round == DecodingRounds || undone == candidate)
                    {
                        break;
                    }

                    // Both go on, on separate lines: a signature has no line break, so it can't match across them.
                    candidate = undone + "\n" + UrlDecode(undone);
                }
            }

            return false;
        }

        // The text with its \\, \/ and \uXXXX escapes undone once, and no others (so \b stays a backslash and a b)
        private static string OneLevelOfEscapesUndone(string text)
        {
            return BackslashSlashOrUnicodeEscape.Replace(text, escape =>
                escape.Groups["code"].Success ? ((char)Convert.ToInt32(escape.Groups["code"].Value, 16)).ToString()
                : escape.Value.Substring(1));
        }

        /// <summary>
        /// The plain text in the text, each with the name of the property that holds it (or null). The escapes of a JSON
        /// layer are undone once, where the layer starts: if the text is a JSON object or array, a JSON reader reads its
        /// property names and string values, and each is taken the same way. Other text is taken as it is, and with its
        /// URL encoding undone, again and again, which can show another JSON layer. DecodingRounds JSON layers at most,
        /// and the URL encoding of a text undone DecodingRounds times at most. A backslash left in plain text is a
        /// character of the text, not the start of an escape; only Holds tries it as one too.
        /// </summary>
        private static IEnumerable<KeyValuePair<string, string>> PlainText(string text, string property = null, int jsonLayers = 0, int urlRounds = 0)
        {
            List<KeyValuePair<string, string>> json = jsonLayers < DecodingRounds ? JsonStrings(text) : null;
            if (json != null)
            {
                foreach (KeyValuePair<string, string> value in json)
                {
                    foreach (KeyValuePair<string, string> plain in PlainText(value.Value, value.Key, jsonLayers + 1))
                    {
                        yield return plain;
                    }
                }

                yield break;
            }

            yield return new KeyValuePair<string, string>(property, text);
            string decoded = Uri.UnescapeDataString(text);
            if (urlRounds < DecodingRounds && decoded != text)
            {
                foreach (KeyValuePair<string, string> plain in PlainText(decoded, property, jsonLayers, urlRounds + 1))
                {
                    yield return plain;
                }
            }
        }

        // If the text is a JSON object or array: its property names and string values as a JSON reader reads them, each
        // value with the name of the property that holds it (or null). Otherwise null.
        private static List<KeyValuePair<string, string>> JsonStrings(string text)
        {
            int start = 0;
            while (start < text.Length && char.IsWhiteSpace(text[start]))
            {
                start++;
            }

            if (start == text.Length || (text[start] != '{' && text[start] != '['))
            {
                return null;
            }

            var strings = new List<KeyValuePair<string, string>>();
            try
            {
                using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
                {
                    string property = null;
                    while (reader.Read())
                    {
                        if (reader.TokenType == JsonToken.PropertyName)
                        {
                            property = (string)reader.Value;
                            strings.Add(new KeyValuePair<string, string>(null, property));
                            continue;
                        }

                        if (reader.TokenType == JsonToken.String)
                        {
                            strings.Add(new KeyValuePair<string, string>(property, (string)reader.Value));
                        }

                        property = null;
                    }
                }
            }
            catch (JsonException)
            {
                // Not JSON after all (or more than one JSON value): taken as plain text
                return null;
            }

            return strings;
        }

        // Undoes the URL encoding until nothing changes, DecodingRounds times at most. Like Uri.UnescapeDataString, it
        // keeps a + as it is.
        private static string UrlDecode(string value)
        {
            for (int round = 0; round < DecodingRounds; round++)
            {
                string decoded = Uri.UnescapeDataString(value);
                if (decoded == value)
                {
                    break;
                }

                value = decoded;
            }

            return value;
        }
    }
}
