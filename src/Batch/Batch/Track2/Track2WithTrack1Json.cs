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

using Azure;
using Azure.Core;
using Azure.Core.Pipeline;
using Microsoft.Azure.Batch.Protocol;
using Microsoft.Rest;
using Microsoft.Rest.Azure;
using Microsoft.Rest.Serialization;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Calls Track 2 (Azure.Compute.Batch) with the JSON of Track 1 (Microsoft.Azure.Batch 16.3.1), for reads and saves of jobs, job
    /// schedules and pools, and for reads of tasks. Track 1's own classes read the answers and write the bodies. So every value that
    /// a script sees or saves is the same as today by construction.
    /// The calls keep Track 1's API version too. 2025-06-01 leaves some settings out of its answers, such as the resource tags of an
    /// auto pool, and the authentication token settings of a task. A save replaces what's there, so settings that a script never saw
    /// would be lost.
    /// </summary>
    internal static class Track2WithTrack1Json
    {
        // Only for its API version and its JSON settings. It sends nothing.
        private static readonly BatchServiceClient Track1 = new BatchServiceClient(new TokenCredentials("not used"));

        /// <summary>
        /// Reads one object.
        /// </summary>
        /// <param name="get">Calls the SDK's method that takes a RequestContext.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal static T Read<T>(Func<RequestContext, Response> get, CancellationToken stopToken)
        {
            T answer = default(T);
            RequestContext call = CreateCall(stopToken, readAnswer: json =>
            {
                answer = ReadAsTrack1<T>(json);
                return null;
            });
            Track2Errors.Call(() => get(call));
            return answer;
        }

        /// <summary>
        /// Lists objects. As with Track 1, a page is read as a whole before the first of its objects comes out.
        /// </summary>
        /// <param name="list">Calls the SDK's method that takes a RequestContext.</param>
        /// <param name="stopToken">Ends the calls when the cmdlet is stopped.</param>
        internal static Pageable<T> List<T>(Func<RequestContext, Pageable<BinaryData>> list, CancellationToken stopToken)
        {
            return Pageable<T>.FromPages(ListPages<T>(list, stopToken));
        }

        private static IEnumerable<Page<T>> ListPages<T>(Func<RequestContext, Pageable<BinaryData>> list, CancellationToken stopToken)
        {
            T1P.Page<T> items = null;
            RequestContext call = CreateCall(stopToken, readAnswer: json =>
            {
                items = ReadAsTrack1<T1P.Page<T>>(json);
                return items.NextPageLink;
            });

            foreach (Page<BinaryData> page in list(call).AsPages())
            {
                yield return Page<T>.FromValues(items.ToList(), items.NextPageLink, page.GetRawResponse());
            }
        }

        /// <summary>
        /// Saves an object. Track 1 makes the body and freezes the object, exactly as it does today, and then Track 2 sends the body.
        /// </summary>
        /// <typeparam name="TBody">Track 1's class for the body.</typeparam>
        /// <typeparam name="TOptions">Track 1's class for the options of the request.</typeparam>
        /// <typeparam name="THeaders">Track 1's class for the headers of the answer.</typeparam>
        /// <param name="commit">The Commit method of the Track 1 object.</param>
        /// <param name="send">Calls the SDK's method that takes a body and a RequestContext.</param>
        /// <param name="stopToken">Ends the call when the cmdlet is stopped.</param>
        internal static void Save<TBody, TOptions, THeaders>(
            Action<IEnumerable<T1.BatchClientBehavior>> commit, Func<RequestContent, RequestContext, Response> send, CancellationToken stopToken)
            where TOptions : T1P.IOptions, new()
        {
            string json = null;
            commit(new T1.BatchClientBehavior[]
            {
                new RequestInterceptor(request =>
                {
                    var save = (BatchRequest<TBody, TOptions, AzureOperationHeaderResponse<THeaders>>)request;
                    json = SafeJsonConvert.SerializeObject(save.Parameters, save.RestClient.SerializationSettings);
                    // Track 1 sends nothing, and gets this as the answer.
                    save.ServiceRequestFunc = token => Task.FromResult(new AzureOperationHeaderResponse<THeaders>());
                })
            });

            RequestContent body = RequestContent.Create(Encoding.UTF8.GetBytes(json));
            RequestContext call = CreateCall(stopToken, body: body);
            Track2Errors.Call(() => send(body, call));
        }

        private static RequestContext CreateCall(CancellationToken stopToken, RequestContent body = null, Func<string, string> readAnswer = null)
        {
            RequestContext call = new RequestContext { CancellationToken = stopToken };
            call.AddPolicy(new Track1JsonPolicy(body, readAnswer), HttpPipelinePosition.PerCall);
            return call;
        }

        private static T ReadAsTrack1<T>(string json)
        {
            try
            {
                return SafeJsonConvert.DeserializeObject<T>(json, Track1.DeserializationSettings);
            }
            catch (JsonException ex)
            {
                // Track 1's error for an answer that it can't read.
                throw new SerializationException("Unable to deserialize the response.", json, ex);
            }
        }

        /// <summary>
        /// Does the work for one call. It's closer to the network than the client's own policies per call. So
        /// <see cref="Workarounds.BatchWorkaroundsPolicy"/>, which changes JSON for the SDK's classes, doesn't change this JSON.
        /// </summary>
        private sealed class Track1JsonPolicy : HttpPipelineSynchronousPolicy
        {
            // The names in a URL's query can have any case. The same text inside a value isn't a name.
            private static readonly Regex SentVersion = new Regex(@"(?<=(?:^\?|&)api-version=)[^&]*", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

            private readonly RequestContent body;
            private readonly Func<string, string> readAnswer;

            /// <param name="body">The body to send, or null for a read.</param>
            /// <param name="readAnswer">Reads the answer and returns the link to the next page, if there's one. Null for a save.</param>
            internal Track1JsonPolicy(RequestContent body, Func<string, string> readAnswer)
            {
                this.body = body;
                this.readAnswer = readAnswer;
            }

            public override void OnSendingRequest(HttpMessage message)
            {
                RequestUriBuilder uri = message.Request.Uri;
                if (SentVersion.Matches(uri.Query).Count != 1)
                {
                    // Don't send it: with another version, settings could be missing in the answer, or a save could remove them.
                    throw new InvalidOperationException("The request must have exactly one api-version.");
                }

                // Also for the next page of a list, because the SDK puts its own version into the service's link.
                uri.Query = SentVersion.Replace(uri.Query, Track1.ApiVersion);
                if (this.body != null)
                {
                    message.Request.Content = this.body;
                }
            }

            public override void OnReceivedResponse(HttpMessage message)
            {
                if (this.readAnswer == null || message.Response.IsError)
                {
                    return;
                }

                string nextLink = this.readAnswer(message.Response.Content.ToString());
                // Before the SDK gives out a page of a list, it reads all of it into its own classes. That fails for some values that
                // Track 1 can read. So the SDK only gets what it needs for the next page.
                string rest = string.IsNullOrEmpty(nextLink) ? "{}" : "{\"odata.nextLink\":" + JsonConvert.ToString(nextLink) + "}";
                message.Response.ContentStream = new MemoryStream(Encoding.UTF8.GetBytes(rest));
            }
        }
    }
}
