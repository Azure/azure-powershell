# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the Apache License, Version 2.0.

param(
    [string] $PrivateOutboundSubnetResourceId,
    [string] $CreateServerName,
    [string] $UpdateServerName,
    [switch] $EnablePrivateOutboundConnectivityConfirmed
)

$TestRecordingFile = Join-Path $PSScriptRoot 'AzMySqlFlexibleServerPrivateOutbound.Recording.json'
$privateOutboundEnvironmentFile = Join-Path $PSScriptRoot 'PrivateOutbound.env.json'
$privateOutboundDefaultParameters = @{} + $PSDefaultParameterValues
$runtimePath = Join-Path (Join-Path (Split-Path $PSScriptRoot -Parent) 'generated') 'runtime'
if ($TestMode -notin 'live', 'record', 'playback') {
    throw 'Set TestMode to live, record, or playback before running these tests.'
}
. (Join-Path $runtimePath 'HttpPipelineMocking.ps1')

Describe 'AzMySqlFlexibleServerPrivateOutbound' {
    BeforeAll {
        $script:privateOutboundServers = New-Object 'System.Collections.Generic.List[string]'
        if ($TestMode -eq 'record' -or $TestMode -eq 'live') {
            if (-not $EnablePrivateOutboundConnectivityConfirmed) {
                throw 'EnablePrivateOutboundConnectivity must be enabled for both test servers before recording. Confirm the service-side prerequisite with -EnablePrivateOutboundConnectivityConfirmed.'
            }
            if ($PrivateOutboundSubnetResourceId -notmatch '^/subscriptions/([^/]+)/resourceGroups/([^/]+)/providers/Microsoft\.Network/virtualNetworks/([^/]+)/subnets/([^/]+)$') {
                throw 'Provide an existing delegated subnet with -PrivateOutboundSubnetResourceId.'
            }
            $subscriptionId, $resourceGroupName, $vnetName, $subnetName = $Matches[1], $Matches[2], $Matches[3], $Matches[4]
            foreach ($name in $CreateServerName, $UpdateServerName) {
                if ($name -cnotmatch '^[a-z0-9][a-z0-9-]{1,61}[a-z0-9]$') {
                    throw 'Provide valid -CreateServerName and -UpdateServerName values and enable the feature switch for those names before recording.'
                }
            }
            if ($CreateServerName -eq $UpdateServerName) {
                throw 'CreateServerName and UpdateServerName must identify two different test servers.'
            }
            $context = Get-AzContext -ErrorAction Stop
            if (-not $context -or $context.Subscription.Id -ne $subscriptionId) {
                throw "Select the subnet subscription $subscriptionId with Set-AzContext before recording."
            }
            foreach ($name in $CreateServerName, $UpdateServerName) {
                $serverId = "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/providers/Microsoft.DBforMySQL/flexibleServers/$name"
                $existing = Invoke-AzRestMethod -Method GET -Path "${serverId}?api-version=2021-05-01" -DefaultProfile $context -ErrorAction Stop
                if ($existing.StatusCode -eq 200) {
                    throw "Test server $name already exists. Choose a new name to avoid modifying or deleting an existing resource."
                }
                if ($existing.StatusCode -ne 404) {
                    throw "Could not verify that test server $name is unused: HTTP $($existing.StatusCode). $($existing.Content)"
                }
            }
            Import-Module Az.Network -ErrorAction Stop
            $vnet = Get-AzVirtualNetwork -ResourceGroupName $resourceGroupName -Name $vnetName -DefaultProfile $context -ErrorAction Stop
            $subnet = Get-AzVirtualNetworkSubnetConfig -VirtualNetwork $vnet -Name $subnetName -ErrorAction Stop
            if ($subnet.Delegations.ServiceName -notcontains 'Microsoft.DBforMySQL/flexibleServers') {
                throw 'The existing outbound subnet must be delegated to Microsoft.DBforMySQL/flexibleServers.'
            }
            $script:privateOutboundEnvironment = @{
                SubscriptionId = $subscriptionId
                ResourceGroupName = $resourceGroupName
                Location = $vnet.Location
                SubnetId = $PrivateOutboundSubnetResourceId
                CreateServerName = $CreateServerName
                UpdateServerName = $UpdateServerName
            }
            if ($TestMode -eq 'record') {
                $script:privateOutboundEnvironment | ConvertTo-Json | Set-Content -LiteralPath $privateOutboundEnvironmentFile -Encoding UTF8
            }
        } else {
            if (-not (Test-Path -LiteralPath $privateOutboundEnvironmentFile)) {
                throw 'PrivateOutbound.env.json is missing. Record the private outbound scenarios against Azure before running playback.'
            }
            $script:privateOutboundEnvironment = Get-Content -LiteralPath $privateOutboundEnvironmentFile -Raw | ConvertFrom-Json
            InModuleScope Az.MySql.custom {
                function Get-AzResourceGroup { param($Name) }
                Mock Import-Module {} -ParameterFilter { $Name -eq 'Az.Resources' }
                Mock Get-AzResourceGroup {}
                Mock New-AzMySqlFlexibleServerDatabase {}
            }
        }
        $outboundFixture = $script:privateOutboundEnvironment
        $PSDefaultParameterValues['*:SubscriptionId'] = $outboundFixture.SubscriptionId
        $password = New-Object System.Security.SecureString
        ("Az!9" + [guid]::NewGuid().ToString('N')).ToCharArray() | ForEach-Object { $password.AppendChar($_) }
        $script:privateOutboundServerParameters = @{
            SubscriptionId = $outboundFixture.SubscriptionId
            ResourceGroupName = $outboundFixture.ResourceGroupName
            Location = $outboundFixture.Location
            AdministratorUserName = 'mysqltestadmin'
            AdministratorLoginPassword = $password
            SkuTier = 'GeneralPurpose'
            Sku = 'Standard_D8ads_v5'
            PublicAccess = 'None'
            ErrorAction = 'Stop'
        }
    }

    AfterEach {
        # The generated recorder filters authorization headers, but not request-body passwords.
        if ($TestMode -eq 'record' -and (Test-Path -LiteralPath $TestRecordingFile)) {
            $recording = Get-Content -LiteralPath $TestRecordingFile -Raw | ConvertFrom-Json
            foreach ($entry in $recording.PSObject.Properties) {
                $request = $entry.Value.Request
                if ($request.Content -and -not $request.isContentBase64) {
                    $body = $request.Content | ConvertFrom-Json
                    if ($body.properties -and $body.properties.PSObject.Properties['administratorLoginPassword']) {
                        $body.properties.administratorLoginPassword = '[REDACTED]'
                        $request.Content = $body | ConvertTo-Json -Depth 100 -Compress
                    }
                }
            }
            $recording | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $TestRecordingFile -Encoding UTF8
        }
    }

    AfterAll {
        $cleanupFailures = @()
        try {
            foreach ($name in $script:privateOutboundServers) {
                try {
                    Remove-AzMySqlFlexibleServer -SubscriptionId $script:privateOutboundEnvironment.SubscriptionId `
                        -ResourceGroupName $script:privateOutboundEnvironment.ResourceGroupName -Name $name `
                        -Confirm:$false -ErrorAction Stop
                } catch {
                    $cleanupFailures += $name
                    Write-Warning "Cleanup failed for test server ${name}: $($_.Exception.Message)"
                }
            }
        } finally {
            $PSDefaultParameterValues.Clear()
            foreach ($key in $privateOutboundDefaultParameters.Keys) {
                $PSDefaultParameterValues[$key] = $privateOutboundDefaultParameters[$key]
            }
        }
        if ($cleanupFailures.Count) {
            throw "Could not clean up test servers: $($cleanupFailures -join ', '). Inspect these resources before rerunning."
        }
    }

    It 'creates a server with private outbound connectivity' {
        $outboundFixture = $script:privateOutboundEnvironment
        $parameters = $script:privateOutboundServerParameters
        $script:privateOutboundServers.Add($outboundFixture.CreateServerName)
        $server = New-AzMySqlFlexibleServer @parameters -Name $outboundFixture.CreateServerName `
            -PrivateOutboundSubnetResourceId $outboundFixture.SubnetId

        $server.State | Should -Be 'Ready'
        $server.PrivateOutboundSubnetResourceId | Should -Be $outboundFixture.SubnetId
        $server.NetworkDelegatedSubnetResourceId | Should -BeNullOrEmpty
    }

    It 'adds private outbound connectivity to an existing server while preserving another update' {
        $outboundFixture = $script:privateOutboundEnvironment
        $parameters = $script:privateOutboundServerParameters
        $script:privateOutboundServers.Add($outboundFixture.UpdateServerName)
        $server = New-AzMySqlFlexibleServer @parameters -Name $outboundFixture.UpdateServerName
        $server.PrivateOutboundSubnetResourceId | Should -BeNullOrEmpty
        $server.NetworkDelegatedSubnetResourceId | Should -BeNullOrEmpty

        $server = Update-AzMySqlFlexibleServer -SubscriptionId $outboundFixture.SubscriptionId `
            -ResourceGroupName $outboundFixture.ResourceGroupName -Name $outboundFixture.UpdateServerName `
            -PrivateOutboundSubnetResourceId $outboundFixture.SubnetId -BackupRetentionDay 12 -ErrorAction Stop

        $server.State | Should -Be 'Ready'
        $server.PrivateOutboundSubnetResourceId | Should -Be $outboundFixture.SubnetId
        $server.BackupRetentionDay | Should -Be 12
        $server.NetworkDelegatedSubnetResourceId | Should -BeNullOrEmpty
    }
}
