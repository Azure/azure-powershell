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
using Microsoft.Azure.Commands.Batch.Track2;
using System;
using System.Collections.Generic;
using Track2BatchClient = Azure.Compute.Batch.BatchClient;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public class BatchClientParametersBase
    {
        private Track2BatchClient track2Client;

        protected BatchClientParametersBase(BatchAccountContext context, IEnumerable<BatchClientBehavior> additionalBehaviors = null)
        {
            if (context == null)
            {
                throw new ArgumentNullException("context");
            }

            this.Context = context;
            this.AdditionalBehaviors = additionalBehaviors;
        }

        /// <summary>
        /// For the IDs of an object that Track 2 (Azure.Compute.Batch) read. The calls go to its owner.
        /// </summary>
        internal BatchClientParametersBase(Track2Owner owner)
            : this(owner.Context)
        {
            this.Track2Owner = owner;
            this.track2Client = owner.Client;
        }

        /// <summary>
        /// The owner of the object. Null if the IDs come from the customer.
        /// </summary>
        internal Track2Owner Track2Owner { get; }

        /// <summary>
        /// The client for all calls to Track 2 with these parameters. It stays the same after a change of KeyInUse, which closes it.
        /// </summary>
        internal Track2BatchClient Track2Client => this.track2Client ?? (this.track2Client = this.Context.Track2Client);

        /// <summary>
        /// The account details
        /// </summary>
        public BatchAccountContext Context { get; private set; }

        /// <summary>
        /// Additional client behaviors to perform
        /// </summary>
        public IEnumerable<BatchClientBehavior> AdditionalBehaviors { get; private set; }
    }
}
