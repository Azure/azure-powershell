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
using System.Net;
using System.Net.Http;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Xunit;
using Xunit.Abstractions;
using AccountKeyType = Microsoft.Azure.Management.Batch.Models.AccountKeyType;
using BatchClient = Microsoft.Azure.Commands.Batch.Models.BatchClient;
using BatchErrorException = Microsoft.Azure.Batch.Protocol.Models.BatchErrorException;
using BatchException = Microsoft.Azure.Batch.Common.BatchException;
using HttpMessage = Azure.Core.HttpMessage;
using HttpPipelinePosition = Azure.Core.HttpPipelinePosition;
using HttpPipelineSynchronousPolicy = Azure.Core.Pipeline.HttpPipelineSynchronousPolicy;
using RetryPolicyProvider = Microsoft.Azure.Batch.RetryPolicyProvider;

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

        /// <summary>
        /// The API version of Track 1's requests. The two versions differ, so they show which SDK sent a request, except for
        /// <see cref="WithTrack1Json"/>.
        /// </summary>
        public const string Track1ApiVersion = "2024-07-01.20.0";

        /// <summary>
        /// The API version of Track 2's requests.
        /// </summary>
        public const string Track2ApiVersion = "2025-06-01";

        // JSON's number grammar: an optional minus, no leading zero before other digits, digits after a dot, an
        // optional exponent.
        private static readonly Regex JsonNumber = new Regex(@"^(-?)(0|[1-9]\d*)(?:\.(\d+))?(?:[eE]([+-]?\d+))?$");

        // Reads and saves of jobs, job schedules and pools, and reads of tasks. Track 2 sends them with Track 1's JSON and API version.
        private static readonly Regex WithTrack1Json = new Regex(
            "^((GET|PUT) /(jobs|jobschedules|pools)(/[^/]+)?|GET /jobschedules/[^/]+/jobs|GET /jobs/[^/]+/tasks(/[^/]+)?|POST /pools/[^/]+/updateproperties)$");

        private readonly ITestOutputHelper testOutput;

        /// <param name="testOutput">Gets the requests at the end.</param>
        /// <param name="onTrack2">Whether moved cmdlets use Track 2 with <see cref="Context"/>, as in normal use.</param>
        public FakeBatchService(ITestOutputHelper testOutput, bool onTrack2 = false)
        {
            this.testOutput = testOutput;
            Context = new Track2TestContext(null, AccountName, AccountUrl, Handler, AccountKey) { OnTrack2 = onTrack2 };
        }

        public RecordingHandler Handler { get; } = new RecordingHandler();

        public Track2TestContext Context { get; }

        public List<RecordedRequest> Requests => Handler.Requests;

        /// <summary>
        /// Runs the cmdlet against this service and returns what it writes to the pipeline, as
        /// <see cref="RunWithoutRequests"/> does.
        /// </summary>
        public List<object> Run(BatchObjectModelCmdletBase cmdlet, List<object> output = null, Action onWrite = null)
        {
            cmdlet.BatchContext = Context;
            // The data-plane cmdlets use only the account context's clients, not the management ones.
            cmdlet.BatchClient = new BatchClient();
            return RunWithoutRequests(cmdlet, output, onWrite);
        }

        /// <summary>
        /// Runs a cmdlet that sends no request, such as New-AzBatchResourceFile. Every confirmation is answered yes. Returns
        /// what the cmdlet writes to the pipeline; a collection written with enumeration is returned item by item, as
        /// PowerShell would write it. A test can give its own list, to see what a cmdlet wrote before it failed, and something to
        /// do after each object, as the next cmdlet in a pipe does.
        /// </summary>
        public static List<object> RunWithoutRequests(AzureRMCmdlet cmdlet, List<object> output = null, Action onWrite = null)
        {
            Mock<ICommandRuntime> commandRuntime = new Mock<ICommandRuntime>();
            RMTestBase.SetupConfirmation(commandRuntime);
            output = output ?? new List<object>();
            commandRuntime.Setup(r => r.WriteObject(It.IsAny<object>())).Callback<object>(o =>
            {
                output.Add(o);
                onWrite?.Invoke();
            });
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
        /// whatever its value unless <paramref name="apiVersion"/> gives it (it changes with the SDK), and otherwise exactly
        /// the parameters in <paramref name="query"/>, in any order. Those are names and values as meant, not escaped: the
        /// request's query is decoded before the comparison, <paramref name="query"/> isn't. The body is compared as JSON with
        /// <see cref="AssertJson"/>; null means no body.
        /// </summary>
        public static void AssertSent(RecordedRequest request, string method, string path, string body = null, IEnumerable<KeyValuePair<string, string>> query = null, string apiVersion = null)
        {
            Assert.Equal(method + " " + path, request.Method + " " + Path(request));
            List<KeyValuePair<string, string>> sent = Query(request);
            KeyValuePair<string, string> sentVersion = Assert.Single(sent, p => p.Key == "api-version");
            Assert.False(string.IsNullOrEmpty(sentVersion.Value), "No api-version value in " + request.Uri);
            if (apiVersion != null)
            {
                Assert.Equal(apiVersion, sentVersion.Value);
            }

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
        /// Checks with <see cref="AssertSent"/> that this service got exactly this request, from the SDK the test chose. Any
        /// other request fails the test too, such as one that waits for the end of a long operation. It also checks the
        /// account, the type of the body, and that there's no condition such as If-Match: no cmdlet sends one.
        /// </summary>
        public void AssertOnlyRequest(string method, string path, string body = null, IEnumerable<KeyValuePair<string, string>> query = null)
        {
            RecordedRequest request = Assert.Single(Requests);
            AssertSent(request, method, path, body, query);
            AssertApiVersion(request);
            Assert.StartsWith(AccountUrl + "/", request.Uri.AbsoluteUri);
            Assert.DoesNotContain(request.Headers.Keys, name => name.StartsWith("If-", StringComparison.OrdinalIgnoreCase));
            if (body != null)
            {
                Assert.StartsWith("application/json; odata=minimalmetadata", request.ContentHeaders["Content-Type"]);
            }
        }

        /// <summary>
        /// Which SDK sent a request. Only Track 2 asks Batch to send the client's ID back.
        /// </summary>
        public static bool IsFromTrack2(RecordedRequest request)
        {
            return request.Headers.ContainsKey("return-client-request-id");
        }

        /// <summary>
        /// Checks that a request comes from the SDK the test chose, with the API version for it.
        /// </summary>
        public void AssertApiVersion(RecordedRequest request)
        {
            string apiVersion = Assert.Single(Query(request), p => p.Key == "api-version").Value;
            if (WithTrack1Json.IsMatch(request.Method + " " + Path(request)))
            {
                Assert.Equal(Track1ApiVersion, apiVersion);
                Assert.Equal(Context.OnTrack2, IsFromTrack2(request));
            }
            else
            {
                Assert.Equal(Context.OnTrack2 ? Track2ApiVersion : Track1ApiVersion, apiVersion);
            }
        }

        /// <summary>
        /// Runs a cmdlet into an error from the service, once on each SDK, and checks that the customer gets the same: the
        /// -Verbose lines, the type of the error and all the text that a script can log for it, and in the error below it the
        /// answer and the request with its body. Then the same without an answer, where the customer gets HttpClient's own
        /// error. There it also checks, as the last thing, that Ctrl+C can end the call to Track 2.
        /// </summary>
        /// <param name="testOutput">Gets the requests at the end.</param>
        /// <param name="newCmdlet">Makes a new cmdlet each time, because it keeps the context of its run.</param>
        public static void AssertSameError(ITestOutputHelper testOutput, Func<BatchObjectModelCmdletBase> newCmdlet)
        {
            using (FakeBatchService service1 = new FakeBatchService(testOutput))
            using (FakeBatchService service2 = new FakeBatchService(testOutput, onTrack2: true))
            {
                BatchObjectModelCmdletBase cmdlet1 = newCmdlet();
                BatchObjectModelCmdletBase cmdlet2 = newCmdlet();
                BatchException track1 = service1.RunIntoAnError(cmdlet1);
                BatchException track2 = service2.RunIntoAnError(cmdlet2);

                Assert.Equal(VerboseTexts(cmdlet1), VerboseTexts(cmdlet2));
                Assert.Equal(TextWithoutStack(track1), TextWithoutStack(track2));
                BatchErrorException below1 = Assert.IsType<BatchErrorException>(track1.InnerException);
                BatchErrorException below2 = Assert.IsType<BatchErrorException>(track2.InnerException);
                Assert.Equal(below1.Response.Content, below2.Response.Content);
                Assert.Equal(below1.Request.Method, below2.Request.Method);
                Assert.Equal(below1.Request.RequestUri.AbsolutePath, below2.Request.RequestUri.AbsolutePath);
                if (below1.Request.Content == null)
                {
                    Assert.Null(below2.Request.Content);
                }
                else
                {
                    Assert.NotNull(below2.Request.Content);
                    AssertJson(below1.Request.Content, Parse(below2.Request.Content));
                }
            }

            foreach (bool onTrack2 in new[] { false, true })
            {
                using (FakeBatchService service = new FakeBatchService(testOutput, onTrack2))
                {
                    HttpRequestException noAnswer = new HttpRequestException("No such host is known.");
                    service.Handler.OnNoAnswer(string.Empty, () => noAnswer);
                    // Track 2 doesn't try again here either.
                    service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.NoRetryProvider());
                    CallToken callToken = new CallToken();
                    service.Context.ConfigureTrack2 = options => options.AddPolicy(callToken, HttpPipelinePosition.PerCall);
                    BatchObjectModelCmdletBase cmdlet = newCmdlet();

                    Assert.Same(noAnswer, Assert.Throws<HttpRequestException>(() => service.Run(cmdlet)));

                    service.AssertApiVersion(Assert.Single(service.Requests));
                    // The cmdlets give Track 1 no token, so its calls go on after Ctrl+C. Keep this the last check: the test of a
                    // cmdlet whose SDK method ignores the token expects only this one to fail.
                    Assert.Equal(onTrack2 ? cmdlet.StopToken : CancellationToken.None, callToken.Value);
                }
            }
        }

        /// <summary>
        /// Runs a cmdlet whose first request gets no answer, once on each SDK. Checks that it sends the same request once more and
        /// nothing after that one's answer, and that the customer sees no difference between the SDKs. The service may have carried
        /// out the first request too, which neither SDK can know. Then the second answer can be an error, such as a conflict.
        /// </summary>
        /// <param name="testOutput">Gets the requests at the end.</param>
        /// <param name="newCmdlet">Makes a new cmdlet each time, because it keeps the context of its run.</param>
        /// <param name="status">The answer to the second request.</param>
        /// <param name="json">The body of that answer, if it has one.</param>
        public static void AssertSameRetry(ITestOutputHelper testOutput, Func<BatchObjectModelCmdletBase> newCmdlet, HttpStatusCode status, string json = null)
        {
            List<Exception> errors = new List<Exception>();
            List<List<object>> outputs = new List<List<object>>();
            foreach (bool onTrack2 in new[] { false, true })
            {
                using (FakeBatchService service = new FakeBatchService(testOutput, onTrack2))
                {
                    // Both SDKs try 7 times, as for customers, but hardly wait in between.
                    TimeSpan wait = TimeSpan.FromMilliseconds(1);
                    service.Context.BatchOMClient.CustomBehaviors.Add(RetryPolicyProvider.LinearRetryProvider(wait, 6));
                    service.Context.ConfigureTrack2 = options =>
                    {
                        options.Retry.MaxRetries = 6;
                        options.Retry.Delay = wait;
                    };
                    service.Handler.On(string.Empty, () => service.Requests.Count == 1
                        ? throw new HttpRequestException("The connection was closed.")
                        : new HttpResponseMessage(status) { Content = new StringContent(json ?? string.Empty, Encoding.UTF8, "application/json") });

                    List<object> output = new List<object>();
                    errors.Add(Record.Exception(() => service.Run(newCmdlet(), output)));
                    outputs.Add(output);

                    Assert.Equal(2, service.Requests.Count);
                    Assert.All(service.Requests, service.AssertApiVersion);
                    Assert.Equal(service.Requests[0].Method, service.Requests[1].Method);
                    Assert.Equal(service.Requests[0].Uri, service.Requests[1].Uri);
                    Assert.Equal(service.Requests[0].Body, service.Requests[1].Body);
                }
            }

            Assert.Empty(OutputComparer.Compare(outputs[0], outputs[1], "output"));
            if ((int)status < 400)
            {
                Assert.All(errors, error => Assert.Null(error));
            }
            else
            {
                Assert.All(errors, error => Assert.IsType<BatchException>(error));
                Assert.Equal(TextWithoutStack(errors[0]), TextWithoutStack(errors[1]));
            }
        }

        /// <summary>
        /// Runs a cmdlet that asks before it changes something, and says no: to its own question, and with -Force to
        /// PowerShell's, as -WhatIf does. Checks on each SDK that it sends nothing then, and doesn't even make a client.
        /// </summary>
        /// <param name="testOutput">Gets the requests at the end.</param>
        /// <param name="newCmdlet">Makes a new cmdlet, with or without -Force.</param>
        public static void AssertSendsNothingWithoutAYes(ITestOutputHelper testOutput, Func<bool, BatchObjectModelCmdletBase> newCmdlet)
        {
            foreach ((bool onTrack2, bool force) in new[] { (false, false), (false, true), (true, false), (true, true) })
            {
                using (FakeBatchService service = new FakeBatchService(testOutput, onTrack2))
                {
                    // PowerShell's question comes first. Without -Force it gets a yes, so that the cmdlet asks its own, which
                    // gets a no.
                    Mock<ICommandRuntime> commandRuntime = new Mock<ICommandRuntime>();
                    commandRuntime.Setup(r => r.ShouldProcess(It.IsAny<string>(), It.IsAny<string>())).Returns(!force);
                    BatchObjectModelCmdletBase cmdlet = newCmdlet(force);
                    cmdlet.BatchContext = service.Context;
                    cmdlet.BatchClient = new BatchClient();
                    cmdlet.CommandRuntime = commandRuntime.Object;

                    cmdlet.ExecuteCmdlet();

                    commandRuntime.Verify(r => r.ShouldProcess(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
                    commandRuntime.Verify(r => r.ShouldContinue(It.IsAny<string>(), It.IsAny<string>()), force ? Times.Never() : Times.Once());
                    Assert.Empty(service.Requests);
                    Assert.Null(CreatedClients.Track1(service.Context));
                    Assert.Null(CreatedClients.Track2(service.Context));
                }
            }
        }

        /// <summary>
        /// Changes KeyInUse to the account's other key, as a script can do at any time.
        /// </summary>
        public void SwitchKey()
        {
            Context.SecondaryAccountKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("second-key-not-a-real-key-000000"));
            Context.KeyInUse = Context.KeyInUse == AccountKeyType.Primary ? AccountKeyType.Secondary : AccountKeyType.Primary;
        }

        /// <summary>
        /// Checks that a call ends with Track 1's error for a client that a change of KeyInUse has closed.
        /// </summary>
        /// <param name="call">The call.</param>
        /// <param name="requests">What it sends before the error.</param>
        public void AssertClosed(Action call, int requests = 0)
        {
            int before = Requests.Count;

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(call);

            Assert.StartsWith("An attempt was made to use an instance of BatchClient that is in the closed state.", error.Message);
            Assert.Equal(requests, Requests.Count - before);
        }

        /// <summary>
        /// Changes KeyInUse between two cmdlets, once on each SDK: the first one reads an object, and the second one gets it. Checks
        /// that the customer gets the same: Track 1's error before anything is sent, and the -Verbose lines before that. It stays
        /// like this after a change back, because the first one has closed the client.
        /// </summary>
        /// <param name="testOutput">Gets the requests at the end.</param>
        /// <param name="read">Answers the request for the object and reads it.</param>
        /// <param name="newCmdlet">Makes the cmdlet that gets the object.</param>
        public static void AssertClosedAfterAKeySwitch(ITestOutputHelper testOutput, Func<FakeBatchService, object> read, Func<object, BatchObjectModelCmdletBase> newCmdlet)
        {
            List<List<string>> verboseTexts = new List<List<string>>();
            foreach ((bool onTrack2, bool back) in new[] { (false, false), (false, true), (true, false), (true, true) })
            {
                using (FakeBatchService service = new FakeBatchService(testOutput, onTrack2))
                {
                    BatchObjectModelCmdletBase cmdlet = newCmdlet(read(service));
                    Assert.Equal(onTrack2, CreatedClients.Track2(service.Context) != null);
                    service.SwitchKey();
                    if (back)
                    {
                        service.SwitchKey();
                    }

                    service.AssertClosed(() => service.Run(cmdlet));

                    verboseTexts.Add(VerboseTexts(cmdlet));
                    // Only what was read before is closed.
                    Assert.NotNull(read(service));
                }
            }

            Assert.All(verboseTexts, texts => Assert.Equal(verboseTexts[0], texts));
        }

        /// <summary>
        /// Changes KeyInUse after the first object of a list, once on each SDK, as the next cmdlet in a pipe can do. Checks that the
        /// rest of the page still comes, and that the list ends with Track 1's error instead of a request for the next page. With
        /// -MaxCount 2, it has all objects before that.
        /// </summary>
        /// <param name="testOutput">Gets the requests at the end.</param>
        /// <param name="path">The path of the list.</param>
        /// <param name="newCmdlet">Makes the cmdlet that lists, with this -MaxCount. It can read an object for the cmdlet before.</param>
        /// <param name="item">The JSON of an object in the list.</param>
        public static void AssertAListStopsAfterAKeySwitch(ITestOutputHelper testOutput, string path, Func<FakeBatchService, int, BatchObjectModelCmdletBase> newCmdlet, string item = "{ 'id': 'item1' }")
        {
            foreach ((bool onTrack2, int maxCount) in new[] { (false, 0), (false, 2), (true, 0), (true, 2) })
            {
                using (FakeBatchService service = new FakeBatchService(testOutput, onTrack2))
                {
                    string nextLink = AccountUrl + path + "?api-version=" + Track1ApiVersion + "&$skiptoken=page2";
                    service.Handler.OnPages("GET " + path,
                        Json("{ 'value': [ " + item + ", " + item + " ], 'odata.nextLink': '" + nextLink + "' }"),
                        Json("{ 'value': [ " + item + " ] }"));
                    BatchObjectModelCmdletBase cmdlet = newCmdlet(service, maxCount);
                    List<object> output = new List<object>();
                    Action list = () => service.Run(cmdlet, output, onWrite: () =>
                    {
                        if (output.Count == 1)
                        {
                            service.SwitchKey();
                        }
                    });

                    if (maxCount == 0)
                    {
                        service.AssertClosed(list, requests: 1);
                    }
                    else
                    {
                        list();
                    }

                    Assert.Equal(2, output.Count);
                    Assert.Single(service.Requests, r => r.Method + " " + Path(r) == "GET " + path);
                    service.AssertApiVersion(service.Requests.Last());
                }
            }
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

        /// <summary>
        /// The text that a script logs for an error with ToString, without the lines about the code it came through.
        /// </summary>
        public static string TextWithoutStack(Exception error)
        {
            return string.Join("\n", error.ToString().Split('\n').Where(line => !Regex.IsMatch(line, "^( +at |--- End of stack trace)")));
        }

        public void Dispose()
        {
            foreach (RecordedRequest request in Requests)
            {
                testOutput.WriteLine(request.Method + " " + request.Uri.PathAndQuery + (string.IsNullOrEmpty(request.Body) ? string.Empty : " " + request.Body));
            }
        }

        private BatchException RunIntoAnError(BatchObjectModelCmdletBase cmdlet)
        {
            // The answer to whatever the cmdlet sends. Neither SDK tries again after a conflict.
            Handler.On(string.Empty, HttpStatusCode.Conflict, Json(@"{
                'code': 'TestConflict', 'message': { 'lang': 'en-US', 'value': 'Not now.' }, 'values': [ { 'key': 'Reason', 'value': 'A test.' } ]
            }"), new Dictionary<string, string> { { "request-id", "7d1e2f3a-8b9c-4d0e-a1f2-b3c4d5e6f701" } });

            BatchException error = Assert.Throws<BatchException>(() => Run(cmdlet));

            AssertApiVersion(Assert.Single(Requests));
            return error;
        }

        /// <summary>
        /// What a cmdlet wrote with -Verbose, without the time that each line starts with.
        /// </summary>
        private static List<string> VerboseTexts(AzureRMCmdlet cmdlet)
        {
            return Mock.Get(cmdlet.CommandRuntime).Invocations
                .Where(i => i.Method.Name == nameof(ICommandRuntime.WriteVerbose))
                .Select(i => ((string)i.Arguments[0]).Split(new[] { " - " }, 2, StringSplitOptions.None).Last())
                .ToList();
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
        /// Keeps the token that a cmdlet gives its call to Track 2.
        /// </summary>
        public sealed class CallToken : HttpPipelineSynchronousPolicy
        {
            public CancellationToken Value { get; private set; }

            public override void OnSendingRequest(HttpMessage message)
            {
                Value = message.CancellationToken;
            }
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
