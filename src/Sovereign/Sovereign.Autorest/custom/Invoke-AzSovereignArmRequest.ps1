# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

function Invoke-AzSovereignArmRequest {
    [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.DoNotExport()]
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]
        [string]$Path,

        [ValidateSet('GET', 'POST', 'PUT')]
        [string]$Method = 'GET',

        [hashtable]$Body,

        [int[]]$ExpectedStatusCode = @(200),

        [Parameter(Mandatory)]
        [psobject]$DefaultProfile
    )

    $parameters = @{
        Path = $Path
        Method = $Method
        DefaultProfile = $DefaultProfile
        ErrorAction = 'Stop'
        # Write requests are already covered by the orchestration's ShouldProcess confirmation.
        Confirm = $false
    }
    if ($PSBoundParameters.ContainsKey('Body')) {
        $parameters.Payload = ConvertTo-Json -InputObject $Body -Depth 100 -Compress
    }
    $response = Invoke-AzRestMethod @parameters
    if ($null -eq $response -or [int]$response.StatusCode -notin $ExpectedStatusCode) {
        throw "ARM $Method '$Path' returned an unexpected response: $($response.StatusCode) $($response.Content)"
    }

    [pscustomobject]@{
        StatusCode = [int]$response.StatusCode
        Body = if ([string]::IsNullOrWhiteSpace($response.Content)) { $null } else {
            ConvertFrom-Json -InputObject $response.Content -ErrorAction Stop
        }
    }
}
