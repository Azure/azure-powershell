# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

function Invoke-FileShareFeatureArmRequest {
    param(
        [ValidateSet('GET', 'PUT', 'DELETE')]
        [string]$Method,
        [string]$ResourceId,
        [string]$ApiVersion,
        $Body,
        [switch]$AllowNotFound
    )

    if ($Mock -isnot [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PipelineMock] -or
            [string]$Mock.Mode -ne $TestMode) {
        throw 'Initialize the FileShare recording pipeline in the selected TestMode before sending fixture requests.'
    }
    $request = [System.Net.Http.HttpRequestMessage]::new(
        [System.Net.Http.HttpMethod]::new($Method),
        "https://management.azure.com${ResourceId}?api-version=$ApiVersion"
    )
    $listener = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.EventListener]::new()
    $response = $null
    try {
        if ($null -ne $Body) {
            $request.Content = [System.Net.Http.StringContent]::new(
                ($Body | ConvertTo-Json -Depth 15), [System.Text.Encoding]::UTF8, 'application/json'
            )
        }
        # Share the cmdlet recorder so network setup and cleanup replay without authentication.
        $pipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Module]::Instance.CreatePipeline(
            $MyInvocation, [guid]::NewGuid().ToString(), [guid]::NewGuid().ToString()
        )
        $null = $pipeline.Prepend([Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep]$Mock)
        $response = $pipeline.SendAsync($request, $listener).GetAwaiter().GetResult()
        $content = if ($null -ne $response.Content) {
            $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        }
        if (-not $response.IsSuccessStatusCode -and -not ($AllowNotFound -and [int]$response.StatusCode -eq 404)) {
            throw "Fixture ARM $Method $ResourceId failed with HTTP $([int]$response.StatusCode): $content"
        }
        [PSCustomObject]@{
            StatusCode = [int]$response.StatusCode
            Body = if (-not [string]::IsNullOrWhiteSpace($content)) { $content | ConvertFrom-Json }
        }
    }
    finally {
        if ($null -ne $response) {
            $response.Dispose()
        }
        $listener.Dispose()
        $request.Dispose()
    }
}

function Wait-FileShareFeatureNetworkResource {
    param(
        [string]$ResourceId,
        [ValidateRange(1, 2147483647)]
        [int]$MaxPolls,
        [switch]$Deleted,
        [switch]$RequireApprovedConnection
    )

    for ($attempt = 0; $attempt -lt $MaxPolls; $attempt++) {
        $result = Invoke-FileShareFeatureArmRequest -Method GET -ResourceId $ResourceId `
            -ApiVersion '2024-05-01' -AllowNotFound:$Deleted
        if ($Deleted -and $result.StatusCode -eq 404) {
            return
        }
        $state = $result.Body.properties.provisioningState
        if ($state -in @('Failed', 'Canceled')) {
            throw "Network fixture $ResourceId provisioning ended in $state. Deleted=$Deleted."
        }
        if (-not $Deleted) {
            $connections = @($result.Body.properties.privateLinkServiceConnections)
            $connectionStates = @($connections | ForEach-Object { $_.properties.privateLinkServiceConnectionState.status })
            if ($RequireApprovedConnection -and @($connectionStates | Where-Object { $_ -in @('Rejected', 'Disconnected') }).Count -gt 0) {
                throw "Private endpoint $ResourceId has a rejected or disconnected connection."
            }
            if ($state -eq 'Succeeded' -and (-not $RequireApprovedConnection -or
                    ($connectionStates.Count -gt 0 -and @($connectionStates | Where-Object { $_ -ne 'Approved' }).Count -eq 0))) {
                return
            }
        }
        if ($attempt -lt $MaxPolls - 1) {
            Start-TestSleep -Seconds 10
        }
    }
    throw "Timed out waiting for network fixture $ResourceId. Deleted=$Deleted; approval required=$RequireApprovedConnection."
}

function New-FileShareFeaturePrivateEndpoint {
    param(
        [string]$ShareId,
        [string]$ResourceGroupId,
        [string]$Location,
        [string]$Name,
        [int]$MaxPolls,
        [System.Collections.Generic.List[string]]$NetworkResources
    )

    $links = Invoke-FileShareFeatureArmRequest -Method GET -ResourceId "$ShareId/privateLinkResources" -ApiVersion '2026-09-01'
    $group = @($links.Body.value | Where-Object { $_.properties.groupId -eq 'fileshare' })
    if ($group.Count -ne 1) {
        throw 'Expected the share to expose exactly one fileshare private-link resource.'
    }
    $vnetId = "$ResourceGroupId/providers/Microsoft.Network/virtualNetworks/$Name-vnet"
    $subnetId = "$vnetId/subnets/private-endpoints"
    $endpointId = "$ResourceGroupId/providers/Microsoft.Network/privateEndpoints/$Name-pe"
    $NetworkResources.Add($vnetId)
    Invoke-FileShareFeatureArmRequest -Method PUT -ResourceId $vnetId -ApiVersion '2024-05-01' -Body @{
        location = $Location
        properties = @{
            addressSpace = @{addressPrefixes = @('10.77.0.0/24')}
            subnets = @(@{
                name = 'private-endpoints'
                properties = @{
                    addressPrefix = '10.77.0.0/28'
                    privateEndpointNetworkPolicies = 'Disabled'
                }
            })
        }
    } | Out-Null
    Wait-FileShareFeatureNetworkResource -ResourceId $vnetId -MaxPolls $MaxPolls

    $NetworkResources.Add($endpointId)
    Invoke-FileShareFeatureArmRequest -Method PUT -ResourceId $endpointId -ApiVersion '2024-05-01' -Body @{
        location = $Location
        properties = @{
            subnet = @{id = $subnetId}
            privateLinkServiceConnections = @(@{
                name = "$Name-connection"
                properties = @{
                    privateLinkServiceId = $ShareId
                    groupIds = @($group[0].properties.groupId)
                }
            })
        }
    } | Out-Null
    Wait-FileShareFeatureNetworkResource -ResourceId $endpointId -MaxPolls $MaxPolls -RequireApprovedConnection
}

function Remove-FileShareFeatureNetworkResources {
    param(
        [System.Collections.Generic.List[string]]$NetworkResources,
        [int]$MaxPolls
    )

    for ($index = $NetworkResources.Count - 1; $index -ge 0; $index--) {
        $id = $NetworkResources[$index]
        Invoke-FileShareFeatureArmRequest -Method DELETE -ResourceId $id -ApiVersion '2024-05-01' -AllowNotFound | Out-Null
        Wait-FileShareFeatureNetworkResource -ResourceId $id -MaxPolls $MaxPolls -Deleted
    }
}
