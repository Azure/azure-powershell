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
using System.Linq;
using System.Net;
using System.Net.Http;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Makes -Debug show the Track 2 client's requests and answers in the same text as Track 1's (Microsoft.Azure.Batch
    /// 16.3.1). Like Track 1, it hands them to ServiceClientTracing, with or without -Debug, and each running Az cmdlet turns
    /// them into its debug text there. Added per retry, so every try is shown.
    /// It also puts the cmdlet's own ID into the real request's x-ms-client-request-id, as Track 1 does, even without -Debug.
    /// </summary>
    internal sealed class BatchDebugTextPolicy : HttpPipelineSynchronousPolicy
    {
        private const string ClientRequestIdHeader = "x-ms-client-request-id";

        /// <summary>
        /// Adds this policy to a client and turns off the SDK's own text for requests and answers. It would show each of them a
        /// second time, without the body and with the filter hidden. The SDK's line about each new try stays.
        /// </summary>
        internal static void AddTo(ClientOptions options)
        {
            options.Diagnostics.IsLoggingEnabled = false;
            options.AddPolicy(new BatchDebugTextPolicy(), HttpPipelinePosition.PerRetry);
        }

        public override void OnSendingRequest(HttpMessage message)
        {
            Trace("request", () => TraceRequest(message));
        }

        public override void OnReceivedResponse(HttpMessage message)
        {
            Trace("response", () => TraceAnswer(message));
        }

        /// <summary>
        /// Does nothing when tracing is off, like Track 1. An error while the text is made must not reach the SDK: the cmdlet
        /// would fail, or the SDK would send the request again, although the service may have carried it out. So -Debug shows a
        /// line about the error instead.
        /// </summary>
        private static void Trace(string what, Action trace)
        {
            if (!ServiceClientTracing.IsEnabled)
            {
                return;
            }

            try
            {
                trace();
            }
            catch (Exception ex)
            {
                try
                {
                    // Only the type: the message can quote a part of the body that the text hides.
                    ServiceClientTracing.Information($"Failed to show the HTTP {what}: {ex.GetBaseException().GetType().Name}");
                }
                catch (Exception)
                {
                    // The same listeners get this line. If one of them fails again, there's no other way to show it.
                }
            }
        }

        private static void TraceRequest(HttpMessage message)
        {
            Request sent = message.Request;
            using (HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(sent.Method.Method), sent.Uri.ToUri()))
            {
                foreach (HttpHeader header in sent.Headers)
                {
                    // .NET refuses Content-Type and the other headers of a body here. Track 1 doesn't show those either.
                    request.Headers.TryAddWithoutValidation(header.Name, header.Value);
                }

                // Track 1 doesn't show these two.
                request.Headers.Authorization = null;
                request.Headers.UserAgent.Clear();

                if (sent.Content != null)
                {
                    using (MemoryStream body = new MemoryStream())
                    {
                        sent.Content.WriteTo(body, message.CancellationToken);
                        request.Content = new ByteArrayContent(body.ToArray());
                    }
                }

                try
                {
                    ServiceClientTracing.SendRequest(sent.ClientRequestId, request);
                }
                finally
                {
                    // Before it makes the text, the cmdlet puts its own ID in this header. Track 1 sends that ID, so it's sent
                    // here too, even if the text fails.
                    sent.Headers.SetValue(ClientRequestIdHeader, request.Headers.GetValues(ClientRequestIdHeader).First());
                }
            }
        }

        private static void TraceAnswer(HttpMessage message)
        {
            Response received = message.Response;
            using (HttpResponseMessage answer = new HttpResponseMessage((HttpStatusCode)received.Status))
            {
                foreach (HttpHeader header in received.Headers)
                {
                    answer.Headers.TryAddWithoutValidation(header.Name, header.Value);
                }

                if (received.ContentStream is MemoryStream body)
                {
                    answer.Content = new ByteArrayContent(body.ToArray());
                    // This header can name the character set of the body.
                    answer.Content.Headers.TryAddWithoutValidation(HttpHeader.Names.ContentType, received.Headers.ContentType);
                }

                ServiceClientTracing.ReceiveResponse(message.Request.ClientRequestId, answer);
            }
        }
    }
}
