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

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.Azure.Management.Batch.Models;

namespace Microsoft.Azure.Commands.Batch.Models
{
    public partial class PSCloudPool
    {
        private readonly Track2Owner track2Owner;

        /// <summary>
        /// A pool that Track 2 (Azure.Compute.Batch) read. Its <paramref name="omObject"/> is the pool that Track 1 makes from the
        /// same answer.
        /// </summary>
        internal PSCloudPool(Microsoft.Azure.Batch.CloudPool omObject, Track2Owner owner)
            : this(omObject)
        {
            this.track2Owner = this.Id == null ? null : owner;
        }

        /// <summary>
        /// The owner of this pool, for a call to Track 2. Null if the call has to go through Track 1: Track 1 read the pool, -Select
        /// left out its ID, or KeyInUse of its context was changed. Track 1 has the error for the last two.
        /// </summary>
        internal Track2Owner Track2Owner => this.track2Owner?.IsClosed == false ? this.track2Owner : null;

        /// <summary>
        /// This property is an alias of TaskSlotsPerNode.
        /// </summary>
        public int? MaxTasksPerComputeNode
        {
            get
            {
                return TaskSlotsPerNode;
            }
            set
            {
                TaskSlotsPerNode = value;
            }
        }
    }
}