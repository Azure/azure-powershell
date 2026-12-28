# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

if (-not (Get-Module Az.Sovereign)) {
    Import-Module (Join-Path $PSScriptRoot '..\Az.Sovereign.psd1') -ErrorAction Stop
}

$sovereignTestSubscription = '11111111-1111-1111-1111-111111111111'
$sovereignTestSubscriptionId = "/subscriptions/$sovereignTestSubscription"
$sovereignTestGroupId = "$sovereignTestSubscriptionId/resourceGroups/test-rg"
$sovereignTestViewId = "$sovereignTestGroupId/providers/Microsoft.Sovereign/sovereignViews/test-view"
$sovereignTestResource = @{
    id = $sovereignTestViewId
    name = 'test-view'
    type = 'Microsoft.Sovereign/sovereignViews'
    location = 'swedencentral'
    properties = @{ provisioningState = 'Succeeded' }
}

function Get-SovereignTestTarget {
    param([switch]$ViaIdentity)

    if ($ViaIdentity) {
        return @{ InputObject = @{ Id = $sovereignTestViewId } }
    }
    @{ SubscriptionId = $sovereignTestSubscription; ResourceGroupName = 'test-rg'; SovereignViewName = 'test-view' }
}

function Invoke-SovereignMockRequest {
    param(
        [string]$Command,
        [hashtable]$Parameters,
        [string]$Method,
        [string]$Path,
        [hashtable]$RequestBody,
        [object]$ResponseBody,
        [System.Net.HttpStatusCode]$StatusCode = [System.Net.HttpStatusCode]::OK
    )

    Invoke-SovereignMockExchange -Command $Command -Parameters $Parameters -Exchange @(
        @{ Method = $Method; Path = $Path; RequestBody = $RequestBody; ResponseBody = $ResponseBody; StatusCode = $StatusCode }
    )
}

function Invoke-SovereignMockExchange {
    param([string]$Command, [hashtable]$Parameters, [hashtable[]]$Exchange)

    $requests = [System.Collections.Generic.List[object]]::new()
    # The proxy requires a playback marker when no Azure context is present. The last prepended step
    # responds first and never forwards the request; if that changes, the missing recording fails closed.
    $playback = [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.PipelineMock]::new(
        (Join-Path $TestDrive 'unexpected-sovereign-request.json'))
    $playback.SetPlayback()
    $respond = [Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Runtime.SendAsyncStep]{
        param($request, $callback, $next)
        if ($requests.Count -ge $Exchange.Count) {
            throw "Unexpected request: $($request.Method) $($request.RequestUri.PathAndQuery)"
        }
        $step = $Exchange[$requests.Count]
        $body = if ($request.Content) { $request.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
        $requests.Add(@{ Method = $request.Method.Method; Path = $request.RequestUri.PathAndQuery; Body = $body })
        $status = if ($step.ContainsKey('StatusCode')) { $step.StatusCode } else { [System.Net.HttpStatusCode]::OK }
        $response = [System.Net.Http.HttpResponseMessage]::new($status)
        $response.Headers.Add('Retry-After', '0')
        if ($null -ne $step.ResponseBody) {
            $json = ConvertTo-Json -InputObject $step.ResponseBody -Depth 20 -Compress
            $response.Content = [System.Net.Http.StringContent]::new($json, [System.Text.Encoding]::UTF8, 'application/json')
        }
        [System.Threading.Tasks.Task]::FromResult($response)
    }.GetNewClosure()

    $result = & $Command @Parameters -HttpPipelinePrepend @($playback, $respond) -ErrorAction Stop
    $null = $requests.Count | Should Be $Exchange.Count
    for ($i = 0; $i -lt $Exchange.Count; $i++) {
        $step = $Exchange[$i]
        $null = $requests[$i].Method | Should Be $step.Method
        $null = $requests[$i].Path | Should Be "$($step.Path)?api-version=2026-10-31-preview"
        if ($step.RequestBody) {
            $actual = ConvertFrom-Json -InputObject $requests[$i].Body
            foreach ($key in $step.RequestBody.Keys) {
                $null = (ConvertTo-Json -InputObject $actual.$key -Depth 10 -Compress) |
                    Should Be (ConvertTo-Json -InputObject $step.RequestBody[$key] -Depth 10 -Compress)
            }
        }
    }
    if ($null -ne $result) { $result }
}

function Invoke-SovereignMockAction {
    param(
        [string]$Command,
        [string]$Action,
        [string]$Variant,
        [hashtable]$Expanded,
        [hashtable]$Body,
        [string]$Model,
        [object]$Response
    )

    $parameters = Get-SovereignTestTarget -ViaIdentity:($Variant -like 'Identity*')
    $parameters.Confirm = $false
    if ($Body) {
        $json = ConvertTo-Json -InputObject $Body -Depth 10 -Compress
        switch ($Variant) {
            { $_ -in 'Expanded', 'IdentityExpanded' } {
                foreach ($key in $Expanded.Keys) { $parameters[$key] = $Expanded[$key] }
            }
            { $_ -in 'Body', 'IdentityBody' } {
                $modelType = [type]"Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.$Model"
                $parameters.Body = $modelType::FromJsonString($json)
            }
            'JsonString' { $parameters.JsonString = $json }
            'JsonFile' {
                $parameters.JsonFilePath = Join-Path $TestDrive 'request.json'
                [System.IO.File]::WriteAllText($parameters.JsonFilePath, $json)
            }
            default { throw "Unknown test input variant '$Variant'." }
        }
    }
    Invoke-SovereignMockRequest -Command $Command -Parameters $parameters -Method POST `
        -Path "$sovereignTestViewId/$Action" -RequestBody $Body -ResponseBody $Response
}

$sovereignActionVariants = @(
    @{ Variant = 'Expanded' }
    @{ Variant = 'Body' }
    @{ Variant = 'IdentityExpanded' }
    @{ Variant = 'IdentityBody' }
    @{ Variant = 'JsonString' }
    @{ Variant = 'JsonFile' }
)
