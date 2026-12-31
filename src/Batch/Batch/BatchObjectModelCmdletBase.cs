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

using Microsoft.Azure.Batch;
using Microsoft.Azure.Commands.Batch.Properties;
using System.Collections.Generic;
using System.Management.Automation;
using System.Threading;

namespace Microsoft.Azure.Commands.Batch
{
    /// <summary>
    /// Base class for cmdlets that use the Batch OM.
    /// </summary>
    public abstract class BatchObjectModelCmdletBase : BatchCmdletBase
    {
        private readonly CancellationTokenSource stop = new CancellationTokenSource();

        private bool stopDisposed;

        /// <summary>
        /// Collection of custom behaviors to perform on service calls
        /// </summary>
        internal IEnumerable<BatchClientBehavior> AdditionalBehaviors { get; set; }

        [Parameter(Mandatory = true, ValueFromPipeline = true, HelpMessage = "The BatchAccountContext instance to use when interacting with the Batch service. " +
            "If you use the Get-AzBatchAccount cmdlet to get your BatchAccountContext, then Microsoft Entra authentication will be used when interacting " +
            "with the Batch service. To use shared key authentication instead, use the Get-AzBatchAccountKeys cmdlet to get a BatchAccountContext object with " +
            "its access keys populated. When using shared key authentication, the primary access key is used by default. To change the key to use, set the " +
            "BatchAccountContext.KeyInUse property.")]
        [ValidateNotNullOrEmpty]
        public BatchAccountContext BatchContext { get; set; }

        /// <summary>
        /// Which SDK a moved cmdlet uses for this record: Track 2 (Azure.Compute.Batch) for our own cmdlet and client, with the
        /// context our own cmdlets create and nothing extra attached. Track 1 for a class derived from the cmdlet, the client
        /// or the context (<see cref="BatchAccountContext.AllowsTrack2"/>), and with behaviors, which only work on Track 1's
        /// requests. A job, task, node or other object can also keep its call on Track 1, if it has no
        /// <see cref="Track2.Track2Owner"/>. Ask before the context signs in or creates a client, and keep the answer for every
        /// page and retry. Never change it after a failure.
        /// </summary>
        internal bool UseTrack2()
        {
            return this.BatchContext.AllowsTrack2 && this.AdditionalBehaviors == null
                && this.GetType().Assembly == typeof(BatchObjectModelCmdletBase).Assembly
                && this.BatchClient.GetType() == typeof(Models.BatchClient);
        }

        /// <summary>
        /// Canceled by Ctrl+C. A moved cmdlet passes it to each Track 2 call. A call that honors it then ends, also while it waits for
        /// the next try. RemoveNodes doesn't, and a sign-in that has started goes on to its end first.
        /// </summary>
        internal CancellationToken StopToken => this.stop.Token;

        protected override void StopProcessing()
        {
            // PowerShell calls this on another thread, so the cmdlet can be done by now, or just about to be.
            lock (this.stop)
            {
                if (!this.stopDisposed)
                {
                    this.stop.Cancel();
                }
            }

            base.StopProcessing();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (this.stop)
                {
                    this.stopDisposed = true;
                    this.stop.Dispose();
                }
            }

            base.Dispose(disposing);
        }

        protected override void BeginProcessing()
        {
            base.BeginProcessing();
            string verboseMessage = this.BatchContext.HasKeys ?
                string.Format(Resources.UsingSharedKeyAuth, this.BatchContext.KeyInUse) :
                Resources.UsingAadAuth;
            WriteVerboseWithTimestamp(verboseMessage);
        }
    }
}
