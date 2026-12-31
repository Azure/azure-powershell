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
using Azure.Core.Pipeline;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Closes a Track 2 client after a change of <see cref="BatchAccountContext.KeyInUse"/>. The context disposes its Track 1 client
    /// then, but Track 2's has no such method. With this, the next page of a list and any new call for an object that was read before
    /// end with Track 1's error, and nothing is sent. It's added per call, so a call that has started goes on to its end, with its
    /// retries, as with Track 1.
    /// </summary>
    internal sealed class BatchClosedClientPolicy : HttpPipelineSynchronousPolicy
    {
        private volatile bool closed;

        internal void Close()
        {
            this.closed = true;
        }

        public override void OnSendingRequest(HttpMessage message)
        {
            if (this.closed)
            {
                Track2Errors.ThrowClosedClient();
            }
        }
    }
}
