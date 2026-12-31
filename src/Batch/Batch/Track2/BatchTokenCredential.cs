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

using Azure.Core;
using Microsoft.Azure.Commands.Batch.Utils;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Track 2 credential for Microsoft Entra ID sign-in. Azure.Compute.Batch always asks for the public-cloud scope
    /// (https://batch.core.windows.net//.default), so this credential ignores the requested scope and returns the token
    /// that Az.Accounts issues for the Batch resource of the current cloud (BatchEndpointResourceId), the same way
    /// KeyVault, Storage and CosmosDB wrap their tokens.
    /// </summary>
    /// <remarks>
    /// The token expires "now", so Azure.Core uses it for one request and asks again for the next one, as Track 1 does. A
    /// context keeps its client, which would otherwise keep the token after a sign-out. The account stays the context's own.
    /// </remarks>
    internal sealed class BatchTokenCredential : TokenCredential
    {
        private readonly BatchAadTokenProvider tokenProvider;

        public BatchTokenCredential(BatchAadTokenProvider tokenProvider)
        {
            this.tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
        }

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            // Nothing can stop a sign-in that has started, so look for Ctrl+C before it and after it.
            cancellationToken.ThrowIfCancellationRequested();
            string token;
            try
            {
                token = this.tokenProvider.GetAccessToken();
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new SignInCanceledException(ex);
            }

            cancellationToken.ThrowIfCancellationRequested();
            return new AccessToken(token, DateTimeOffset.UtcNow);
        }

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            return new ValueTask<AccessToken>(GetToken(requestContext, cancellationToken));
        }
    }

    /// <summary>
    /// A sign-in that was canceled, but not by Ctrl+C, for example because it took too long. Azure.Core asks again after a
    /// canceled sign-in, without an end if Ctrl+C can stop the call. So it gets this error instead, which ends the call like any
    /// other failed sign-in. <see cref="Track2Errors.Call{T}(Func{T})"/> then throws the error inside, as Track 1 does.
    /// </summary>
    internal sealed class SignInCanceledException : Exception
    {
        public SignInCanceledException(OperationCanceledException canceled)
            : base(canceled.Message, canceled)
        {
        }
    }
}
