// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.

namespace Microsoft.Azure.PowerShell.Cmdlets.MySql
{
    using System;
    using System.Net.Http;
    using System.Text;
    using System.Text.RegularExpressions;
    using Runtime;
    using Runtime.Json;

    /// <summary>Bridges the private outbound preview contract until it is modeled by the generator.</summary>
    public static class PrivateOutbound
    {
        /// <summary>Creates a request-scoped step without changing other operations or the default API version.</summary>
        public static SendAsyncStep CreateStep(string subnetResourceId)
        {
            return async (request, listener, next) =>
            {
                // Include the final server GET of a long-running operation, but not its status endpoint.
                if (Regex.IsMatch(request.RequestUri.AbsolutePath,
                    @"^/subscriptions/[^/]+/resourceGroups/[^/]+/providers/Microsoft\.DBforMySQL/flexibleServers/[^/]+$",
                    RegexOptions.IgnoreCase))
                {
                    var uri = new UriBuilder(request.RequestUri);
                    uri.Query = Regex.Replace(uri.Query.TrimStart('?'), @"(^|&)api-version=[^&]*",
                        "$1api-version=2025-12-01-preview", RegexOptions.IgnoreCase);
                    request.RequestUri = uri.Uri;

                    if (request.Method == HttpMethod.Put || request.Method == new HttpMethod("PATCH"))
                    {
                        var body = JsonNode.Parse(await request.Content.ReadAsStringAsync()) as JsonObject;
                        if (body == null)
                        {
                            throw new InvalidOperationException("The MySQL server request must contain a JSON object.");
                        }
                        var properties = body.PropertyT<JsonObject>("properties");
                        if (properties == null)
                        {
                            properties = new JsonObject();
                            body.Add("properties", (JsonNode)properties);
                        }
                        properties["privateOutboundSubnetResourceId"] = new JsonString(subnetResourceId);
                        var content = new StringContent(body.ToString(), Encoding.UTF8, "application/json");
                        request.Content.Dispose();
                        request.Content = content;
                    }
                }
                return await next.SendAsync(request, listener);
            };
        }
    }
}
