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
using Microsoft.Rest;
using System;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Keeps the request of a failed call for <see cref="Track2Errors"/>: Track 1's error shows it
    /// (BatchErrorException.Request), and a Track 2 error only has the answer. Added per call, so it sees the last try.
    /// </summary>
    internal sealed class BatchFailedRequestPolicy : HttpPipelineSynchronousPolicy
    {
        // An entry goes away with its answer.
        private static readonly ConditionalWeakTable<Response, HttpRequestMessageWrapper> Requests =
            new ConditionalWeakTable<Response, HttpRequestMessageWrapper>();

        /// <summary>
        /// The request that got this answer, or null if it isn't one of a failed call. Also null for the calls of any client but
        /// <see cref="BatchAccountContext.Track2Client"/>, so it tells the errors of moved cmdlets from all others.
        /// </summary>
        internal static HttpRequestMessageWrapper RequestOf(Response response)
        {
            return Requests.TryGetValue(response, out HttpRequestMessageWrapper request) ? request : null;
        }

        public override void OnReceivedResponse(HttpMessage message)
        {
            if (message.Response.IsError)
            {
                Requests.GetValue(message.Response, response => ToTrack1(message.Request));
            }
        }

        // Track 1's class hides the key's signature, the token and most other headers (REDACTED). It shows the body as it was
        // sent, with any password or signed link in it, so today's error has those too. Don't keep more of the request here:
        // it could be a secret that today's error doesn't have.
        private static HttpRequestMessageWrapper ToTrack1(Request request)
        {
            using (HttpRequestMessage track1 = new HttpRequestMessage(new HttpMethod(request.Method.Method), request.Uri.ToUri()))
            {
                string body = null;
                if (request.Content != null)
                {
                    body = ReadJson(request, out long? length);
                    // Empty: it only brings the headers that .NET keeps with a body.
                    track1.Content = new ByteArrayContent(new byte[0]);
                    track1.Content.Headers.ContentLength = length;
                }

                foreach (HttpHeader header in request.Headers)
                {
                    // .NET keeps Content-Type with the content.
                    if (!track1.Headers.TryAddWithoutValidation(header.Name, header.Value))
                    {
                        track1.Content?.Headers.TryAddWithoutValidation(header.Name, header.Value);
                    }
                }

                return new HttpRequestMessageWrapper(track1, body);
            }
        }

        /// <summary>
        /// The JSON body of a request. Null for an empty body, as in Track 1's error, and for any other body: JSON is in memory,
        /// and BatchWorkaroundsPolicy has read it before, but a stream can be at its end or closed by now. An error in here also
        /// gives null, because it must not hide the service's error.
        /// </summary>
        private static string ReadJson(Request request, out long? length)
        {
            length = null;
            try
            {
                if (request.Content.TryComputeLength(out long computed))
                {
                    length = computed;
                }

                if (!request.Headers.TryGetValue("Content-Type", out string contentType)
                    || contentType.IndexOf("json", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return null;
                }

                using (MemoryStream json = new MemoryStream((int)length.GetValueOrDefault()))
                {
                    request.Content.WriteTo(json, CancellationToken.None);
                    length = json.Length;
                    return length == 0 ? null : Encoding.UTF8.GetString(json.GetBuffer(), 0, (int)json.Length);
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
