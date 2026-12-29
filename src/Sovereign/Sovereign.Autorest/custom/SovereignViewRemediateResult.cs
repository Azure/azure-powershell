// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.

namespace Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.Json;

    public partial class SovereignViewRemediateResult
    {
        partial void AfterFromJson(JsonObject json)
        {
            // Completed operation-status responses wrap the result in properties.
            if (string.IsNullOrEmpty(RemediationId))
            {
                var remediationId = json?.PropertyT<JsonObject>("properties")?.PropertyT<JsonString>("remediationId");
                if (remediationId != null)
                {
                    RemediationId = (string)remediationId;
                }
            }
        }
    }
}
