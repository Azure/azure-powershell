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
using Microsoft.Rest;
using Microsoft.Rest.Serialization;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.ExceptionServices;
using BatchClient = Microsoft.Azure.Batch.BatchClient;
using BatchErrorException = Microsoft.Azure.Batch.Protocol.Models.BatchErrorException;
using BatchServiceClient = Microsoft.Azure.Batch.Protocol.BatchServiceClient;
using HttpHeader = Azure.Core.HttpHeader;
using ProtocolBatchError = Microsoft.Azure.Batch.Protocol.Models.BatchError;
using RequestFailedException = Azure.RequestFailedException;
using Response = Azure.Response;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Turns a Track 2 (Azure.Compute.Batch) error into the BatchException that Track 1 (Microsoft.Azure.Batch 16.3.1)
    /// throws for the same answer from the service, so cmdlets show today's errors after they move to Track 2. Only the
    /// service's request ID can be new there: Track 1 misses it when the service sends "Request-Id", not "request-id".
    /// </summary>
    internal static class Track2Errors
    {
        // Track 1 fills BatchException.RequestInformation only in this internal constructor, from its protocol-layer
        // error. Calling it gives the same values as Track 1 by construction, apart from the request ID (FromResponse).
        private static readonly ConstructorInfo BatchExceptionFromProtocolError = typeof(BatchException).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(BatchErrorException) }, null);

        // The settings Track 1 uses to read service responses (BatchServiceClient.DeserializationSettings).
        internal static readonly JsonSerializerSettings Track1AnswerSettings = new JsonSerializerSettings
        {
            DateFormatHandling = DateFormatHandling.IsoDateFormat,
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            NullValueHandling = NullValueHandling.Ignore,
            ReferenceLoopHandling = ReferenceLoopHandling.Serialize,
            ContractResolver = new ReadOnlyJsonContractResolver(),
            Converters = new List<JsonConverter> { new Iso8601TimeSpanConverter() }
        };

        /// <summary>
        /// Returns the BatchException Track 1 throws for the same answer, with the request ID even if Track 1 misses it. Null
        /// when there is no answer from the service (<see cref="Call{T}(Func{T})"/> is for that) or it can't be converted; the
        /// caller then keeps the original error.
        /// </summary>
        internal static BatchException ToBatchException(RequestFailedException exception)
        {
            Response response = exception?.GetRawResponse();
            if (response == null || BatchExceptionFromProtocolError == null)
            {
                return null;
            }

            try
            {
                return FromResponse(response, exception);
            }
            catch (Exception e) when (e is TargetInvocationException || e is InvalidOperationException || e is FormatException)
            {
                // For example a body that wasn't read, or a client-request-id that isn't a GUID: keep the original
                // error rather than hide it.
                return null;
            }
        }

        /// <summary>
        /// Makes one call to Track 2. When no answer comes from the service, because of no connection, a time-out or a canceled
        /// sign-in, it throws the error Track 1 throws for that. Every other error stays as it is. Put only the call itself in
        /// here, so that no other error can change.
        /// </summary>
        internal static T Call<T>(Func<T> call)
        {
            try
            {
                return call();
            }
            catch (Exception ex) when (ToErrorWithoutAnswer(ex) is Exception noAnswer)
            {
                ExceptionDispatchInfo.Capture(noAnswer).Throw();
                throw; // Not reached. The compiler needs it.
            }
        }

        /// <summary>
        /// Throws the error for a call through a client that a change of <see cref="BatchAccountContext.KeyInUse"/> has closed. It
        /// comes from a closed Track 1 client, so it's the same as with Track 1.
        /// </summary>
        internal static void ThrowClosedClient()
        {
            using (BatchServiceClient notUsed = new BatchServiceClient(new TokenCredentials("not used")))
            {
                BatchClient closed = BatchClient.Open(notUsed);
                closed.Dispose();
                _ = closed.CustomBehaviors;
            }
        }

        /// <summary>
        /// Returns the error of a call without an answer as Track 1 throws it: what HttpClient threw in the last try, or what the
        /// sign-in threw if it was canceled by itself. Azure.Core wraps HttpClient's error, and after more than one try without an
        /// answer it throws an AggregateException with the errors of all of them. Null for any other error.
        /// </summary>
        private static Exception ToErrorWithoutAnswer(Exception exception)
        {
            Exception lastTry;
            if (exception is SignInCanceledException || (exception is RequestFailedException && IsWithoutAnswer(exception))
                || (exception is OperationCanceledException && exception.InnerException is OperationCanceledException))
            {
                // A time-out comes alone too, if the tries before it got an answer, such as a 503.
                lastTry = exception;
            }
            else if (exception.GetType() == typeof(AggregateException)
                && ((AggregateException)exception).InnerExceptions.Count > 1
                && IsWithoutAnswer(((AggregateException)exception).InnerExceptions[0]))
            {
                // Azure.Core's own has the errors of two tries or more. Any other error of this kind stays as it is.
                lastTry = ((AggregateException)exception).InnerExceptions.Last();
            }
            else
            {
                return null;
            }

            // Azure.Core puts HttpClient's error in a RequestFailedException, and a time-out in an error with its own text. Any
            // other error is shown whole, such as a failed sign-in with a network error inside.
            Exception inner = lastTry.InnerException;
            return lastTry is SignInCanceledException
                || (lastTry is RequestFailedException && inner is HttpRequestException)
                || (lastTry is OperationCanceledException && inner is OperationCanceledException) ? inner : lastTry;
        }

        // The errors after which Azure.Core tries again.
        private static bool IsWithoutAnswer(Exception exception)
        {
            return exception is RequestFailedException failed
                ? failed.GetRawResponse() == null
                : exception is IOException || exception is OperationCanceledException;
        }

        private static BatchException FromResponse(Response response, RequestFailedException exception)
        {
            string content = response.Content.ToString();
            // Only the error of a moved cmdlet's call has one. Any other error, such as one from a customer's own cmdlet, is
            // converted as before the first cmdlet moved.
            HttpRequestMessageWrapper request = BatchFailedRequestPolicy.RequestOf(response);
            using (HttpResponseMessage httpResponse = new HttpResponseMessage((HttpStatusCode)response.Status))
            {
                httpResponse.ReasonPhrase = response.ReasonPhrase;
                httpResponse.Content = request == null ? null : new ByteArrayContent(new byte[0]);
                foreach (HttpHeader header in response.Headers)
                {
                    if (request == null)
                    {
                        httpResponse.Headers.TryAddWithoutValidation(header.Name, header.Value);
                        continue;
                    }

                    // The service sends this one because Track 2 asks for it. Track 1 doesn't, so the ClientRequestId line of an
                    // error is empty today. It stays empty: a script that looks for "RequestId: " would find the client's ID first.
                    if (header.Name.Equals("client-request-id", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // header.Value has the values of a repeated header as one text. .NET keeps some headers, such as
                    // Content-Type, with the content.
                    if (response.Headers.TryGetValues(header.Name, out IEnumerable<string> values)
                        && !httpResponse.Headers.TryAddWithoutValidation(header.Name, values))
                    {
                        httpResponse.Content.Headers.TryAddWithoutValidation(header.Name, values);
                    }
                }

                // The same steps as Track 1's protocol layer when the service returns an error. A moved cmdlet's error has nothing
                // below this one either: the text of the SDK's own error has the whole answer, and a script that logs
                // $_.Exception.ToString() would then log more than today.
                BatchErrorException protocolError = new BatchErrorException(
                    string.Format("Operation returned an invalid status code '{0}'", httpResponse.StatusCode), request == null ? exception : null);
                protocolError.Request = request;
                ProtocolBatchError body = ReadErrorBody(content);
                if (body != null)
                {
                    protocolError.Body = body;
                }
                protocolError.Response = new HttpResponseMessageWrapper(httpResponse, content);
                // Track 1 looks for "request-id" in this case-sensitive list, but the service can send "Request-Id".
                if (!protocolError.Response.Headers.ContainsKey("request-id")
                    && response.Headers.TryGetValue("request-id", out string requestId))
                {
                    protocolError.Response.Headers["request-id"] = new[] { requestId };
                }

                BatchException converted = (BatchException)BatchExceptionFromProtocolError.Invoke(new object[] { protocolError });
                if (request != null)
                {
                    TraceStack(exception);
                }

                return converted;
            }
        }

        /// <summary>
        /// Shows with -Debug where the SDK threw the error that a moved cmdlet leaves out. Only its type and stack: the rest of it
        /// is the service's answer, which -Debug shows already.
        /// </summary>
        private static void TraceStack(RequestFailedException exception)
        {
            try
            {
                ServiceClientTracing.Information(exception.GetType() + Environment.NewLine + exception.StackTrace);
            }
            catch (Exception)
            {
                // From one of the listeners. The customer needs the service's error, not this one.
            }
        }

        private static ProtocolBatchError ReadErrorBody(string content)
        {
            try
            {
                return SafeJsonConvert.DeserializeObject<ProtocolBatchError>(content, Track1AnswerSettings);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
