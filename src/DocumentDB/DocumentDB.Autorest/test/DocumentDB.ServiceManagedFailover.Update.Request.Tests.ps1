# ----------------------------------------------------------------------------------
# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License. See License.txt in the project root for license information.
# ----------------------------------------------------------------------------------

#Requires -Version 5.1
<#
.SYNOPSIS
    Tests service-managed failover through the real generated Update GET + typed model + PUT.
.NOTES
    Requires Pester 4.10.1 and an already imported built Az.DocumentDB module.
    No environment, authentication, or recording loader is used. Import itself must be
    protected by an offline runner. NoWait tests request construction, not completion.
    ServiceManagedFailoverMode is an EXPECTED public parameter until October generation.
    These October assertions must not be changed to September to make the old build pass.
#>
param(
    [string] $RequestTestHelperPath = (Join-Path $PSScriptRoot 'DocumentDB.RequestTestHelpers.ps1'),
    [System.Collections.Generic.List[object]] $RequestEvidence
)

Describe 'DocumentDB service-managed failover update requests' {
    BeforeAll {
        if (-not (Get-Module Az.DocumentDB)) {
            throw 'Import the built Az.DocumentDB module before running the offline request tests.'
        }
        . $RequestTestHelperPath
        $script:failoverRequestTestState = Initialize-DocumentDBRequestTest
        $subscriptionId = '00000000-0000-0000-0000-000000000000'
        $resourceGroupName = 'failover-wire-rg'
        $clusterName = 'failover-wire-cluster'
        $clusterId = "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/providers/Microsoft.DocumentDB/mongoClusters/$clusterName"

        function New-FailoverResponse {
            param([bool] $HasMode, [string] $Mode)

            $properties = @{
                provisioningState = 'Succeeded'
                administrator = @{ userName = 'existing-admin' }
                serverVersion = '8.0'
                compute = @{ tier = 'M40' }
                storage = @{ sizeGb = 128; type = 'PremiumSSD' }
                sharding = @{ shardCount = 2 }
                highAvailability = @{ targetMode = 'ZoneRedundantPreferred' }
                publicNetworkAccess = 'Disabled'
            }
            if ($HasMode) {
                $properties.serviceManagedFailover = @{ mode = $Mode }
            }
            @{
                id = $clusterId
                name = $clusterName
                type = 'Microsoft.DocumentDB/mongoClusters'
                location = 'eastus'
                tags = @{ retained = 'original' }
                properties = $properties
            } | ConvertTo-Json -Depth 10
        }

        function Invoke-FailoverUpdate {
            param(
                [bool] $HasMode,
                [string] $ExistingMode,
                [ValidateSet('Tag', 'StorageSizeGb', 'Mode')]
                [string] $Change,
                [string] $ReplacementMode
            )

            $script:failoverCase = @{
                hasMode = $HasMode
                existingMode = $ExistingMode
                change = $Change
                replacementMode = $ReplacementMode
            }
            $response = New-FailoverResponse -HasMode $HasMode -Mode $ExistingMode
            $script:failoverCapture = New-DocumentDBRequestCapture -Responses @(
                @{ Method = 'GET'; Body = $response }
                # Return the old value, deliberately: only the outgoing PUT proves replacement.
                @{ Method = 'PUT'; Body = $response }
            )
            $parameters = @{
                Name = $clusterName
                ResourceGroupName = $resourceGroupName
                SubscriptionId = $subscriptionId
                HttpPipelinePrepend = $script:failoverCapture.Pipeline
                NoWait = $true
                Confirm = $false
                ErrorAction = 'Stop'
            }
            switch ($Change) {
                'Tag' { $parameters.Tag = @{ changed = 'tags-only' } }
                'StorageSizeGb' { $parameters.StorageSizeGb = 256 }
                'Mode' { $parameters.ServiceManagedFailoverMode = $ReplacementMode }
            }

            # Do not mock Get, Update, model deserialization, or model serialization.
            Update-AzDocumentDBMongoCluster @parameters | Out-Null
        }

        function Assert-FailoverUpdateRequest {
            param(
                [bool] $HasMode,
                [string] $ExpectedMode,
                [string] $Change
            )

            $script:failoverCapture.Requests.Count | Should -Be 2
            $methods = @('GET', 'PUT')
            for ($index = 0; $index -lt $methods.Count; $index++) {
                $request = $script:failoverCapture.Requests[$index]
                $request.Method | Should -BeExactly $methods[$index]
                $uri = [System.Uri]$request.RequestUri
                $uri.AbsolutePath | Should -BeExactly $clusterId
            }
            $script:failoverCapture.Requests[0].Content | Should -BeNullOrEmpty
            $script:failoverCapture.Requests[1].ContentType | Should -Match '^application/json'
            $body = $script:failoverCapture.Requests[1].Content | ConvertFrom-Json
            if ($HasMode) {
                $body.properties.PSObject.Properties.Name | Should -Contain 'serviceManagedFailover'
                @($body.properties.serviceManagedFailover.PSObject.Properties).Count | Should -Be 1
                $body.properties.serviceManagedFailover.PSObject.Properties.Name | Should -Contain 'mode'
                $body.properties.serviceManagedFailover.mode | Should -BeOfType 'System.String'
                $body.properties.serviceManagedFailover.mode | Should -BeExactly $ExpectedMode
            }
            else {
                # Absence is not a null-reset contract and must not synthesize Disabled.
                $body.properties.PSObject.Properties.Name | Should -Not -Contain 'serviceManagedFailover'
            }

            $body.location | Should -BeExactly 'eastus'
            $body.properties.administrator.userName | Should -BeExactly 'existing-admin'
            $body.properties.administrator.PSObject.Properties.Name | Should -Not -Contain 'password'
            $body.properties.serverVersion | Should -BeExactly '8.0'
            $body.properties.compute.tier | Should -BeExactly 'M40'
            $body.properties.storage.type | Should -BeExactly 'PremiumSSD'
            $body.properties.sharding.shardCount | Should -Be 2
            $body.properties.highAvailability.targetMode | Should -BeExactly 'ZoneRedundantPreferred'
            $body.properties.publicNetworkAccess | Should -BeExactly 'Disabled'
            $expectedSize = 128
            if ($Change -eq 'StorageSizeGb') { $expectedSize = 256 }
            $body.properties.storage.sizeGb | Should -Be $expectedSize
            @($body.tags.PSObject.Properties).Count | Should -Be 1
            if ($Change -eq 'Tag') {
                $body.tags.changed | Should -BeExactly 'tags-only'
            }
            else {
                $body.tags.retained | Should -BeExactly 'original'
            }
            foreach ($request in $script:failoverCapture.Requests) {
                ([System.Uri]$request.RequestUri).Query |
                    Should -BeExactly '?api-version=2026-10-15-preview'
            }
        }
    }

    BeforeEach {
        $script:failoverCapture = $null
        $script:failoverCase = $null
    }

    AfterEach {
        if ($null -ne $RequestEvidence -and $null -ne $script:failoverCapture) {
            $requests = @($script:failoverCapture.Requests | ForEach-Object {
                $uri = [System.Uri]$_.RequestUri
                [pscustomobject]@{
                    method = $_.Method
                    path = $uri.AbsolutePath
                    query = $uri.Query
                    contentType = $_.ContentType
                    syntheticBody = $_.Content
                }
            })
            $RequestEvidence.Add([pscustomobject]@{
                case = $script:failoverCase
                requestCount = $requests.Count
                requests = $requests
            })
        }
    }

    AfterAll {
        if ($script:failoverRequestTestState) {
            Restore-DocumentDBRequestTest -State $script:failoverRequestTestState
        }
    }

    It 'preserves <Mode> during an unrelated <Change> update' -TestCases @(
        @{ Mode = 'Enabled'; Change = 'Tag' }
        @{ Mode = 'Disabled'; Change = 'Tag' }
        @{ Mode = 'Enabled'; Change = 'StorageSizeGb' }
        @{ Mode = 'Disabled'; Change = 'StorageSizeGb' }
    ) {
        param($Mode, $Change)
        Invoke-FailoverUpdate -HasMode $true -ExistingMode $Mode -Change $Change
        Assert-FailoverUpdateRequest -HasMode $true -ExpectedMode $Mode -Change $Change
    }

    It 'preserves an unknown future mode verbatim during an unrelated <Change> update' -TestCases @(
        @{ Change = 'Tag' }
        @{ Change = 'StorageSizeGb' }
    ) {
        param($Change)
        $futureMode = 'FutureRegionalPolicyVNext'
        Invoke-FailoverUpdate -HasMode $true -ExistingMode $futureMode -Change $Change
        Assert-FailoverUpdateRequest -HasMode $true -ExpectedMode $futureMode -Change $Change
    }

    It 'leaves failover absent during an unrelated <Change> update without inserting a default' -TestCases @(
        @{ Change = 'Tag' }
        @{ Change = 'StorageSizeGb' }
    ) {
        param($Change)
        Invoke-FailoverUpdate -HasMode $false -Change $Change
        Assert-FailoverUpdateRequest -HasMode $false -Change $Change
    }

    It 'explicitly replaces <ExistingMode> with <ReplacementMode> in the PUT body' -TestCases @(
        @{ ExistingMode = 'Disabled'; ReplacementMode = 'Enabled' }
        @{ ExistingMode = 'Enabled'; ReplacementMode = 'Disabled' }
    ) {
        param($ExistingMode, $ReplacementMode)
        Invoke-FailoverUpdate -HasMode $true -ExistingMode $ExistingMode -Change Mode `
            -ReplacementMode $ReplacementMode
        Assert-FailoverUpdateRequest -HasMode $true -ExpectedMode $ReplacementMode -Change Mode
    }

    It 'fails closed when the terminal responder is omitted' {
        $sentinel = Join-Path (Split-Path -Parent $RequestTestHelperPath) `
            'DocumentDB.RequestTest.must-not-read.Recording.json'
        Test-Path -LiteralPath $sentinel | Should -Be $false
        $script:failoverCase = @{ change = 'MissingTerminalNegativeControl' }
        $script:failoverCapture = New-DocumentDBRequestCapture -Responses @(
            @{ Method = 'GET'; Body = '{}' }
        )
        $failure = $null
        try {
            Update-AzDocumentDBMongoCluster -Name $clusterName -ResourceGroupName $resourceGroupName `
                -SubscriptionId $subscriptionId -Tag @{ changed = 'guard-control' } `
                -HttpPipelinePrepend @($script:failoverCapture.Pipeline[0]) `
                -NoWait -Confirm:$false -ErrorAction Stop | Out-Null
        }
        catch {
            $failure = $_
        }
        $failure | Should -Not -BeNullOrEmpty
        $failure.Exception.GetType().FullName | Should -BeExactly 'System.ArgumentException'
        $failure.Exception.Message |
            Should -Match "^Missing recording file: '.*DocumentDB\.RequestTest\.must-not-read\.Recording\.json'"
        $script:failoverCapture.Requests.Count | Should -Be 0
    }
}
