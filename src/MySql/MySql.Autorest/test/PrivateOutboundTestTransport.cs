// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.

using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Azure.PowerShell.Cmdlets.MySql.Runtime;

public sealed class PrivateOutboundTestTransport : ISendAsync
{
    public int Calls { get; private set; }
    public HttpRequestMessage LastRequest { get; private set; }
    public string RequestBody { get; private set; }
    public System.Uri WriteRequestUri { get; private set; }

    public SendAsyncStep CreateStep()
    {
        return (request, listener, next) => SendAsync(request, listener);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, IEventListener listener)
    {
        Calls++;
        LastRequest = request;
        if (request.Content != null)
        {
            RequestBody = await request.Content.ReadAsStringAsync();
            WriteRequestUri = request.RequestUri;
        }
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = new StringContent("{\"name\":\"mysql\",\"properties\":{\"state\":\"Ready\"}}")
        };
    }
}
