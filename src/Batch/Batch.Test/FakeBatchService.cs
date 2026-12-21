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
using Microsoft.Azure.Commands.ResourceManager.Common;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Test
{
    /// <summary>
    /// A fake Batch service for testing what the data-plane cmdlets send. <see cref="Context"/> is a
    /// <see cref="Track2TestContext"/> for a fake account (name, URL and shared key): its Track 1 and Track 2 clients send
    /// their requests to <see cref="Handler"/>, which records them and answers with the canned responses the test gives
    /// it. Disposing it writes the requests and their bodies to the test output.
    /// </summary>
    internal sealed class FakeBatchService : IDisposable
    {
        public const string AccountName = "account";

        public const string AccountUrl = "https://account.westus.batch.azure.com";

        public static readonly string AccountKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("account-key-not-a-real-key-00000"));

        // JSON's number grammar: an optional minus, no leading zero before other digits, digits after a dot, an
        // optional exponent.
        private static readonly Regex JsonNumber = new Regex(@"^(-?)(0|[1-9]\d*)(?:\.(\d+))?(?:[eE]([+-]?\d+))?$");

        private readonly ITestOutputHelper testOutput;

        public FakeBatchService(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
            Context = new Track2TestContext(null, AccountName, AccountUrl, Handler, AccountKey);
        }

        public RecordingHandler Handler { get; } = new RecordingHandler();

        public BatchAccountContext Context { get; }

        public List<RecordedRequest> Requests => Handler.Requests;

        /// <summary>
        /// Runs the cmdlet against this service and returns what it writes to the pipeline, as
        /// <see cref="RunWithoutRequests"/> does.
        /// </summary>
        public List<object> Run(BatchObjectModelCmdletBase cmdlet)
        {
            cmdlet.BatchContext = Context;
            // The data-plane cmdlets use only the account context's clients, not the management ones.
            cmdlet.BatchClient = new BatchClient();
            return RunWithoutRequests(cmdlet);
        }

        /// <summary>
        /// Runs a cmdlet that sends no request, such as New-AzBatchResourceFile. Every confirmation is answered yes. Returns
        /// what the cmdlet writes to the pipeline; a collection written with enumeration is returned item by item, as
        /// PowerShell would write it.
        /// </summary>
        public static List<object> RunWithoutRequests(AzureRMCmdlet cmdlet)
        {
            Mock<ICommandRuntime> commandRuntime = new Mock<ICommandRuntime>();
            RMTestBase.SetupConfirmation(commandRuntime);
            List<object> output = new List<object>();
            commandRuntime.Setup(r => r.WriteObject(It.IsAny<object>())).Callback<object>(output.Add);
            commandRuntime.Setup(r => r.WriteObject(It.IsAny<object>(), It.IsAny<bool>()))
                .Callback<object, bool>((o, enumerate) => output.AddRange(enumerate && o is IEnumerable items ? items.Cast<object>() : new[] { o }));

            cmdlet.CommandRuntime = commandRuntime.Object;
            cmdlet.ExecuteCmdlet();
            return output;
        }

        /// <summary>
        /// The path of a request, as sent (escaped).
        /// </summary>
        public static string Path(RecordedRequest request)
        {
            return request.Uri.AbsolutePath;
        }

        /// <summary>
        /// The query parameters of a request, decoded, in the order sent.
        /// </summary>
        public static List<KeyValuePair<string, string>> Query(RecordedRequest request)
        {
            // Uri.Query keeps the one "?" that ends the path; anything after it is part of the query.
            string query = request.Uri.Query.StartsWith("?", StringComparison.Ordinal) ? request.Uri.Query.Substring(1) : request.Uri.Query;
            return QueryParameters(query);
        }

        /// <summary>
        /// The JSON body of a request, or null when it has none. Dates stay strings, as sent.
        /// </summary>
        public static JToken Body(RecordedRequest request)
        {
            if (string.IsNullOrEmpty(request.Body))
            {
                return null;
            }

            // Json.NET also reads single quotes (the expected bodies use them), so check the sent body strictly first.
            System.Text.Json.JsonDocument.Parse(request.Body).Dispose();
            return Parse(request.Body);
        }

        /// <summary>
        /// Checks a request a cmdlet sent: method, path, query and body. The query must have exactly one api-version,
        /// whatever its value (it changes with the SDK), and otherwise exactly the parameters in <paramref name="query"/>,
        /// in any order. Those are names and values as meant, not escaped: the request's query is decoded before the
        /// comparison, <paramref name="query"/> isn't. The body is compared as JSON with <see cref="AssertJson"/>; null
        /// means no body.
        /// </summary>
        public static void AssertSent(RecordedRequest request, string method, string path, string body = null, IEnumerable<KeyValuePair<string, string>> query = null)
        {
            Assert.Equal(method + " " + path, request.Method + " " + Path(request));
            List<KeyValuePair<string, string>> sent = Query(request);
            KeyValuePair<string, string> apiVersion = Assert.Single(sent, p => p.Key == "api-version");
            Assert.False(string.IsNullOrEmpty(apiVersion.Value), "No api-version value in " + request.Uri);
            Assert.Equal(Sorted(query ?? Enumerable.Empty<KeyValuePair<string, string>>()), Sorted(sent.Where(p => p.Key != "api-version")));

            if (body == null)
            {
                Assert.True(string.IsNullOrEmpty(request.Body), "Expected no body, sent " + request.Body);
                return;
            }

            Assert.False(string.IsNullOrEmpty(request.Body), "Expected a body, sent none");
            AssertJson(body, Body(request));
        }

        /// <summary>
        /// Compares JSON: object properties in any order, list items in order; null, an empty list and a missing
        /// property are all different. Fractional numbers are compared by their exact value, so 0.25 and 0.250 are the
        /// same and 0.2500000000000001 isn't; an integer and a fraction are never the same (1 and 1.0). A number JSON
        /// doesn't allow in <paramref name="expected"/>, such as .5, is a mistake in the test: it throws an
        /// <see cref="ArgumentException"/>. <paramref name="expected"/> may use single quotes. On a difference, the
        /// message gives the path to the first one and both documents.
        /// </summary>
        public static void AssertJson(string expected, JToken sent)
        {
            JToken expectedJson = Parse(expected);
            string difference = FirstDifference(expectedJson, sent, "$");
            Assert.True(difference == null, "JSON differs at " + difference + Environment.NewLine
                + "Expected: " + expectedJson.ToString(Formatting.None) + Environment.NewLine
                + "Sent:     " + sent?.ToString(Formatting.None));
        }

        /// <summary>
        /// Real JSON from JSON written with single quotes, so canned responses are easy to read in the tests. Fractional
        /// numbers are written as given, not from the doubles they're read into, unless JSON doesn't allow the spelling
        /// (.5 becomes 0.5).
        /// </summary>
        public static string Json(string json)
        {
            JToken token = Parse(json, cannedResponse: true);
            if (!(token is JContainer))
            {
                return Text(token);
            }

            foreach (JValue fraction in Fractions(token))
            {
                fraction.Replace(new JRaw(Text(fraction)));
            }

            return token.ToString(Formatting.None);
        }

        public void Dispose()
        {
            foreach (RecordedRequest request in Requests)
            {
                testOutput.WriteLine(request.Method + " " + request.Uri.PathAndQuery + (string.IsNullOrEmpty(request.Body) ? string.Empty : " " + request.Body));
            }
        }

        private static JToken Parse(string json, bool cannedResponse = false)
        {
            JToken token;
            using (JsonTextReader reader = Reader(json))
            {
                // A repeated property would otherwise hide behind its last value.
                token = JToken.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                while (reader.Read())
                {
                    // The reader throws on anything but comments after the JSON.
                }
            }

            // Json.NET reads a fractional number as a double, which can lose digits, and compares doubles only
            // approximately, so each one keeps its text from the JSON for an exact comparison. Json.NET also reads
            // spellings JSON doesn't have, such as .5: a canned response is written from the double instead, so the SDK
            // gets JSON; anywhere else it's a mistake in the test.
            List<JValue> fractions = Fractions(token);
            List<string> texts = FractionTexts(json);
            if (fractions.Count != texts.Count)
            {
                throw new InvalidOperationException("Can't find the text of each fractional number in " + json);
            }

            for (int i = 0; i < fractions.Count; i++)
            {
                if (JsonNumber.IsMatch(texts[i]))
                {
                    fractions[i].AddAnnotation(new NumberText(texts[i]));
                }
                else if (!cannedResponse)
                {
                    throw new ArgumentException("'" + texts[i] + "' isn't a JSON number: " + json);
                }
            }

            return token;
        }

        private static JsonTextReader Reader(string json)
        {
            return new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        }

        /// <summary>
        /// The fractional numbers in a token, in order.
        /// </summary>
        private static List<JValue> Fractions(JToken token)
        {
            return (token is JContainer container ? container.DescendantsAndSelf() : new[] { token })
                .OfType<JValue>().Where(v => v.Type == JTokenType.Float).ToList();
        }

        /// <summary>
        /// The text of each fractional number in the JSON, in order. The reader tells where each token ends; a number's
        /// text is the run of number characters that ends there.
        /// </summary>
        private static List<string> FractionTexts(string json)
        {
            string[] lines = Regex.Split(json, "\r\n|\r|\n");
            List<string> texts = new List<string>();
            using (JsonTextReader reader = Reader(json))
            {
                while (reader.Read())
                {
                    if (reader.TokenType == JsonToken.Float)
                    {
                        string line = lines[reader.LineNumber - 1];
                        int start = reader.LinePosition;
                        while (start > 0 && "+-.0123456789eE".IndexOf(line[start - 1]) >= 0)
                        {
                            start--;
                        }

                        texts.Add(line.Substring(start, reader.LinePosition - start));
                    }
                }
            }

            return texts;
        }

        /// <summary>
        /// A JSON number as its digits, without leading or trailing zeros, and a power of ten. Nothing is rounded, so
        /// 0.25, 0.250 and 2.5e-1 give the same and 0.2500000000000001 doesn't.
        /// </summary>
        private static string ExactNumber(string text)
        {
            System.Text.RegularExpressions.Match number = JsonNumber.Match(text);
            if (!number.Success)
            {
                throw new FormatException("Not a JSON number: " + text);
            }

            string digits = (number.Groups[2].Value + number.Groups[3].Value).TrimStart('0');
            if (digits.Length == 0)
            {
                return "0";
            }

            string significant = digits.TrimEnd('0');
            BigInteger exponent = (number.Groups[4].Success ? BigInteger.Parse(number.Groups[4].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : BigInteger.Zero)
                - number.Groups[3].Value.Length + (digits.Length - significant.Length);
            return number.Groups[1].Value + significant + "e" + exponent.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// A token as JSON, with a fractional number's text from the JSON it was read from when that text is valid JSON.
        /// </summary>
        private static string Text(JToken token)
        {
            return token.Annotation<NumberText>()?.Text ?? token.ToString(Formatting.None);
        }

        private static string FirstDifference(JToken expected, JToken sent, string path)
        {
            if (sent == null || expected.Type != sent.Type)
            {
                return path + ": expected " + Text(expected) + ", sent " + (sent == null ? "nothing" : Text(sent));
            }

            if (expected is JObject expectedObject)
            {
                JObject sentObject = (JObject)sent;
                foreach (JProperty property in expectedObject.Properties())
                {
                    string difference = FirstDifference(property.Value, sentObject.Property(property.Name, StringComparison.Ordinal)?.Value, path + "." + property.Name);
                    if (difference != null)
                    {
                        return difference;
                    }
                }

                JProperty extra = sentObject.Properties().FirstOrDefault(p => expectedObject.Property(p.Name, StringComparison.Ordinal) == null);
                return extra == null ? null : path + "." + extra.Name + ": expected nothing, sent " + extra.Value.ToString(Formatting.None);
            }

            if (expected is JArray expectedArray)
            {
                JArray sentArray = (JArray)sent;
                for (int i = 0; i < Math.Min(expectedArray.Count, sentArray.Count); i++)
                {
                    string difference = FirstDifference(expectedArray[i], sentArray[i], path + "[" + i + "]");
                    if (difference != null)
                    {
                        return difference;
                    }
                }

                return expectedArray.Count == sentArray.Count ? null : path + ": expected " + expectedArray.Count + " items, sent " + sentArray.Count;
            }

            bool same = expected.Type == JTokenType.Float ? ExactNumber(Text(expected)) == ExactNumber(Text(sent)) : JToken.DeepEquals(expected, sent);
            return same ? null : path + ": expected " + Text(expected) + ", sent " + Text(sent);
        }

        private static List<KeyValuePair<string, string>> QueryParameters(string query)
        {
            List<KeyValuePair<string, string>> parameters = new List<KeyValuePair<string, string>>();
            foreach (string part in query.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int equals = part.IndexOf('=');
                string name = Uri.UnescapeDataString(equals < 0 ? part : part.Substring(0, equals));
                string value = equals < 0 ? string.Empty : Uri.UnescapeDataString(part.Substring(equals + 1));
                parameters.Add(new KeyValuePair<string, string>(name, value));
            }

            return parameters;
        }

        /// <summary>
        /// The decoded parameters in a fixed order, kept as separate pairs so an escaped "&amp;" or "=" inside a value
        /// can't pass for another parameter.
        /// </summary>
        private static List<Tuple<string, string>> Sorted(IEnumerable<KeyValuePair<string, string>> parameters)
        {
            return parameters
                .OrderBy(p => p.Key, StringComparer.Ordinal)
                .ThenBy(p => p.Value, StringComparer.Ordinal)
                .Select(p => Tuple.Create(p.Key, p.Value))
                .ToList();
        }

        /// <summary>
        /// The text of a fractional number in the JSON it was read from, kept with its token.
        /// </summary>
        private sealed class NumberText
        {
            public NumberText(string text)
            {
                Text = text;
            }

            public string Text { get; }
        }
    }
}
