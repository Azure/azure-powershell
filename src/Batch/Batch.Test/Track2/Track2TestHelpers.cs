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

using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions.Interfaces;
using Microsoft.Azure.Commands.TestFx.Mocks;
using Microsoft.Rest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HttpClientTransport = Azure.Core.Pipeline.HttpClientTransport;
using Track2BatchClientOptions = Azure.Compute.Batch.BatchClientOptions;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// A BatchAccountContext whose Track 1 and Track 2 clients send their requests to a test handler instead of the
    /// network.
    /// </summary>
    internal class Track2TestContext : BatchAccountContext
    {
        private readonly HttpMessageHandler handler;

        public Track2TestContext(IAzureContext azureContext, string accountName, string accountUrl, HttpMessageHandler handler, string primaryKey = null)
            : base(azureContext)
        {
            this.AccountName = accountName;
            this.TaskTenantUrl = accountUrl;
            this.PrimaryAccountKey = primaryKey;
            this.handler = handler;
        }

        /// <summary>
        /// Moved cmdlets use Track 2 with this context, as in normal use. Without it they stay on Track 1.
        /// </summary>
        public bool OnTrack2 { get; set; }

        /// <summary>
        /// Changes the options of the Track 2 client, which doesn't retry otherwise.
        /// </summary>
        public Action<Track2BatchClientOptions> ConfigureTrack2 { get; set; }

        internal override bool AllowsTrack2 => this.OnTrack2;

        protected override Track2BatchClientOptions CreateTrack2ClientOptions()
        {
            Track2BatchClientOptions options = base.CreateTrack2ClientOptions();
            options.Transport = new HttpClientTransport(new HttpClient(this.handler));
            options.Retry.MaxRetries = 0;
            this.ConfigureTrack2?.Invoke(options);
            return options;
        }

        protected override BatchServiceClient CreateBatchRestClient(string url, ServiceClientCredentials creds, DelegatingHandler handler = default(DelegatingHandler))
        {
            return base.CreateBatchRestClient(url, creds, new ForwardingHandler(this.handler));
        }
    }

    /// <summary>
    /// The clients a context has created so far. They come from its private fields, because its properties create them.
    /// </summary>
    internal static class CreatedClients
    {
        public static object Track1(BatchAccountContext context) => Field("batchOMClient").GetValue(context);

        public static object Track2(BatchAccountContext context) => Field("track2Client").GetValue(context);

        /// <summary>
        /// Gives a context both clients of another one, so its requests go where that one's go.
        /// </summary>
        public static void Copy(BatchAccountContext from, BatchAccountContext to)
        {
            Field("batchOMClient").SetValue(to, from.BatchOMClient);
            Field("track2Client").SetValue(to, from.Track2Client);
        }

        private static FieldInfo Field(string name)
        {
            return typeof(BatchAccountContext).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        }
    }

    /// <summary>
    /// Stops a cmdlet as PowerShell does after Ctrl+C. By reflection, because a class derived from the cmdlet, which could call
    /// the method, would use Track 1.
    /// </summary>
    internal static class CtrlC
    {
        public static void Press(BatchObjectModelCmdletBase cmdlet)
        {
            typeof(BatchObjectModelCmdletBase).GetMethod("StopProcessing", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(cmdlet, null);
        }
    }

    /// <summary>
    /// Sends the Track 1 client's requests to the test handler.
    /// </summary>
    internal class ForwardingHandler : DelegatingHandler
    {
        private readonly HttpMessageInvoker target;

        public ForwardingHandler(HttpMessageHandler target)
        {
            this.target = new HttpMessageInvoker(target, disposeHandler: false);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return this.target.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>
    /// Records every request and answers with canned responses (first match on "METHOD path" wins, else the default).
    /// </summary>
    internal class RecordingHandler : HttpMessageHandler
    {
        private readonly List<KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>>> routes =
            new List<KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>>>();

        public List<RecordedRequest> Requests { get; } = new List<RecordedRequest>();

        public RecordingHandler On(string methodAndPathPrefix, HttpStatusCode status, string json = null, IDictionary<string, string> headers = null, string reasonPhrase = null)
        {
            this.routes.Add(new KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>>(methodAndPathPrefix, request =>
            {
                HttpResponseMessage response = new HttpResponseMessage(status) { RequestMessage = request };
                if (reasonPhrase != null)
                {
                    response.ReasonPhrase = reasonPhrase;
                }
                response.Content = new StringContent(json ?? string.Empty, Encoding.UTF8, "application/json");
                if (headers != null)
                {
                    foreach (KeyValuePair<string, string> h in headers)
                    {
                        // Batch sends the client's ID back only to a request that asks for it, as Track 2's do.
                        if (h.Key.Equals("client-request-id", StringComparison.OrdinalIgnoreCase) && !request.Headers.Contains("return-client-request-id"))
                        {
                            continue;
                        }

                        // Response.Headers refuses content headers (Last-Modified, Content-Length, Content-Type, ...); they
                        // go on the content, in place of the content's own. A name neither takes is a mistake in the test
                        // (Remove would throw its own error for it, so it's called only for a header the content has).
                        if (!response.Headers.TryAddWithoutValidation(h.Key, h.Value))
                        {
                            if (response.Content.Headers.TryGetValues(h.Key, out _))
                            {
                                response.Content.Headers.Remove(h.Key);
                            }

                            if (!response.Content.Headers.TryAddWithoutValidation(h.Key, h.Value))
                            {
                                throw new ArgumentException("A canned response can't carry the header '" + h.Key + "'.", nameof(headers));
                            }
                        }
                    }
                }
                return response;
            }));
            return this;
        }

        /// <summary>
        /// Answers each request that matches with what the test makes for it.
        /// </summary>
        public RecordingHandler On(string methodAndPathPrefix, Func<HttpResponseMessage> answer)
        {
            this.routes.Add(new KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>>(methodAndPathPrefix, request => answer()));
            return this;
        }

        /// <summary>
        /// Answers the requests that match with the given pages, one after another (the last page keeps answering).
        /// </summary>
        public RecordingHandler OnPages(string methodAndPathPrefix, params string[] pages)
        {
            if (pages == null || pages.Length == 0)
            {
                throw new ArgumentException("OnPages needs at least one page to answer with.", nameof(pages));
            }

            int next = 0;
            this.routes.Add(new KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>>(methodAndPathPrefix, request =>
            {
                string page = pages[Math.Min(next++, pages.Length - 1)];
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent(page, Encoding.UTF8, "application/json")
                };
            }));
            return this;
        }

        /// <summary>
        /// Gives the requests that match no answer, only this error, as when there's no connection.
        /// </summary>
        public RecordingHandler OnNoAnswer(string methodAndPathPrefix, Func<Exception> error)
        {
            this.routes.Add(new KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>>(methodAndPathPrefix, request => throw error()));
            return this;
        }

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return SendAsync(request, cancellationToken).GetAwaiter().GetResult();
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Taken before the Authorization and User-Agent lookups below: they parse those headers, which changes how
            // they read afterwards.
            Dictionary<string, string> headers = HeadersOf(request.Headers);
            Dictionary<string, string> contentHeaders = request.Content == null
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : HeadersOf(request.Content.Headers);
            RecordedRequest recorded = new RecordedRequest
            {
                Method = request.Method.Method,
                Uri = request.RequestUri,
                Authorization = request.Headers.Authorization?.ToString(),
                UserAgent = request.Headers.TryGetValues("User-Agent", out IEnumerable<string> ua) ? string.Join(" ", ua) : null,
                Headers = headers,
                ContentHeaders = contentHeaders,
                Body = request.Content == null ? null : await request.Content.ReadAsStringAsync().ConfigureAwait(false),
                BodyBytes = request.Content == null ? null : await request.Content.ReadAsByteArrayAsync().ConfigureAwait(false),
            };
            this.Requests.Add(recorded);

            string key = recorded.Method + " " + request.RequestUri.AbsolutePath;
            foreach (KeyValuePair<string, Func<HttpRequestMessage, HttpResponseMessage>> route in this.routes)
            {
                if (key.StartsWith(route.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return route.Value(request);
                }
            }
            return new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request, Content = new StringContent("{\"code\":\"NotRouted\",\"message\":{\"lang\":\"en-US\",\"value\":\"No canned response for " + key + "\"}}", Encoding.UTF8, "application/json") };
        }

        /// <summary>
        /// One collection of headers as they're sent. HeaderStringValues joins a header's values the way HTTP sends them
        /// (", ", or " " for User-Agent).
        /// </summary>
        private static Dictionary<string, string> HeadersOf(HttpHeaders headers)
        {
            return headers.NonValidated.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        }
    }

    internal class RecordedRequest
    {
        public string Method { get; set; }
        public Uri Uri { get; set; }
        public string Authorization { get; set; }
        public string UserAgent { get; set; }
        public string Body { get; set; }
        public byte[] BodyBytes { get; set; }

        /// <summary>
        /// The request's own headers as sent, by name in any case. Several values are joined as HTTP joins them.
        /// </summary>
        public IDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The headers of the request's content (Content-Type, ...), the same way. They're kept apart from
        /// <see cref="Headers"/> because .NET sends the two collections as separate fields, even for the same name.
        /// </summary>
        public IDictionary<string, string> ContentHeaders { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Az.Accounts sign-in stand-in: records which environment and resource were asked for and returns
    /// "token-for-{resource}" so the test can see which resource the token was issued for, or the next of
    /// <see cref="Tokens"/> if the test gave some.
    /// </summary>
    internal class RecordingAuthenticationFactory : IAuthenticationFactory
    {
        private readonly MockTokenAuthenticationFactory inner = new MockTokenAuthenticationFactory();

        public IAzureEnvironment Environment { get; private set; }

        public string ResourceId { get; private set; }

        public int Calls { get; private set; }

        public Queue<string> Tokens { get; } = new Queue<string>();

        /// <summary>
        /// Called in each sign-in. It can throw, as a sign-in that fails.
        /// </summary>
        public Action OnSignIn { get; set; }

        public IAccessToken Authenticate(IAzureAccount account, IAzureEnvironment environment, string tenant, SecureString password, string promptBehavior, Action<string> promptAction, IAzureTokenCache tokenCache, string resourceId = "ActiveDirectoryServiceEndpointResourceId")
        {
            return Record(account, environment, tenant, resourceId);
        }

        public IAccessToken Authenticate(IAzureAccount account, IAzureEnvironment environment, string tenant, SecureString password, string promptBehavior, Action<string> promptAction, string resourceId = "ActiveDirectoryServiceEndpointResourceId")
        {
            return Record(account, environment, tenant, resourceId);
        }

        public IAccessToken Authenticate(IAzureAccount account, IAzureEnvironment environment, string tenant, SecureString password, string promptBehavior, Action<string> promptAction, IDictionary<string, object> optionalParameters)
        {
            object resourceId = null;
            optionalParameters?.TryGetValue("resourceId", out resourceId);
            return Record(account, environment, tenant, resourceId as string);
        }

        private IAccessToken Record(IAzureAccount account, IAzureEnvironment environment, string tenant, string resourceId)
        {
            this.Calls++;
            this.Environment = environment;
            this.ResourceId = resourceId;
            this.OnSignIn?.Invoke();
            string token = this.Tokens.Count > 0 ? this.Tokens.Dequeue() : "token-for-" + (environment.GetEndpoint(resourceId) ?? resourceId);
            return new MockAccessToken { AccessToken = token, UserId = account?.Id, TenantId = tenant, LoginType = LoginType.OrgId };
        }

        public ServiceClientCredentials GetServiceClientCredentials(IAzureContext context) => this.inner.GetServiceClientCredentials(context);

        public ServiceClientCredentials GetServiceClientCredentials(IAzureContext context, string targetEndpoint) => this.inner.GetServiceClientCredentials(context, targetEndpoint);

        public ServiceClientCredentials GetServiceClientCredentials(IAzureContext context, ICmdletContext cmdletContext) => this.inner.GetServiceClientCredentials(context, cmdletContext);

        public ServiceClientCredentials GetServiceClientCredentials(IAzureContext context, string targetEndpoint, ICmdletContext cmdletContext) => this.inner.GetServiceClientCredentials(context, targetEndpoint, cmdletContext);

        public ServiceClientCredentials GetServiceClientCredentials(string accessToken, Func<string> renew = null) => this.inner.GetServiceClientCredentials(accessToken, renew);

        public void RemoveUser(IAzureAccount account, IAzureTokenCache tokenCache) => this.inner.RemoveUser(account, tokenCache);

        public void RemoveUser(IAzureAccount account, IAzureEnvironment environment) => this.inner.RemoveUser(account, environment);

        public SubscriptionCloudCredentials GetSubscriptionCloudCredentials(IAzureContext context) => this.inner.GetSubscriptionCloudCredentials(context);

        public SubscriptionCloudCredentials GetSubscriptionCloudCredentials(IAzureContext context, string targetEndpoint) => this.inner.GetSubscriptionCloudCredentials(context, targetEndpoint);
    }
}
