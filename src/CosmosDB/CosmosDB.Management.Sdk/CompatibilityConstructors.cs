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

namespace Microsoft.Azure.Management.CosmosDB.Models
{
    // Constructor signatures from before the generator inserted new parameters in the middle.
    // Kept outside the Generated folder so that regeneration does not remove them.
    public partial class ContinuousModeBackupPolicy
    {
        public ContinuousModeBackupPolicy(BackupPolicyMigrationState migrationState, ContinuousModeProperties continuousModeProperties)
            : this(migrationState, null, continuousModeProperties)
        {
        }
    }

    public partial class PeriodicModeBackupPolicy
    {
        public PeriodicModeBackupPolicy(BackupPolicyMigrationState migrationState, PeriodicModeProperties periodicModeProperties)
            : this(migrationState, null, periodicModeProperties)
        {
        }
    }

    public partial class ThroughputSettingsGetPropertiesResource
    {
        public ThroughputSettingsGetPropertiesResource(int? throughput, AutoscaleSettingsResource autoscaleSettings, string minimumThroughput, string offerReplacePending, string instantMaximumThroughput, string softAllowedMaximumThroughput, string rid, double? ts, string etag)
            : this(throughput, autoscaleSettings, minimumThroughput, offerReplacePending, instantMaximumThroughput, softAllowedMaximumThroughput, null, rid, ts, etag)
        {
        }
    }
}
