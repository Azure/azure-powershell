# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

if ($null -ne $TestName -and $TestName -notcontains 'FileShare-ServiceFeatures') {
    return
}
if ($TestMode -notin @('record', 'playback', 'live')) {
    throw 'Set TestMode to record, playback, or live before running service feature tests.'
}

. (Join-Path $PSScriptRoot 'utils.ps1')
. (Join-Path $PSScriptRoot 'loadEnv.ps1')
. (Join-Path $PSScriptRoot 'FileShare-ServiceFeatures.Helpers.ps1')
$testEnvironment = $env
if ($TestMode -eq 'live') {
    $testEnvironment = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'env.json') -Raw -ErrorAction Stop | ConvertFrom-Json
    foreach ($property in $env.PSObject.Properties) {
        $testEnvironment | Add-Member -NotePropertyName $property.Name -NotePropertyValue $property.Value -Force
    }
}
$featureSettings = $testEnvironment.fileShareServiceFeatures
$script:fileShareFeatureConfig = [PSCustomObject]@{
    SubscriptionId = $testEnvironment.SubscriptionId
    ResourceGroupName = $testEnvironment.resourceGroup
    Location = $testEnvironment.location
    FixtureNamePrefix = $testEnvironment.fileShareName01
    TimeoutSeconds = $featureSettings.TimeoutSeconds
    CreateParameters = [PSCustomObject]@{
        Protocol = $testEnvironment.testProtocol
        MediaTier = $testEnvironment.testMediaTier
        ScaleMode = 'Compatibility'
        Redundancy = 'Local'
        ProvisionedStorageGiB = $testEnvironment.testProvisionedStorageGiB
        ProvisionedIoPerSec = $testEnvironment.testProvisionedIoPerSec
        ProvisionedThroughputMiBPerSec = $testEnvironment.testProvisionedThroughputMiBPerSec
        PublicNetworkAccess = 'Disabled'
    }
    Offer = [PSCustomObject]@{
        Protocol = $testEnvironment.testProtocol
        MediaTier = $testEnvironment.testMediaTier
        ScaleMode = 'Scale'
        ProvisionedStorageGiB = $testEnvironment.testProvisionedStorageGiB
    }
    Redundancy = [PSCustomObject]@{TargetRedundancy = 'Zone'}
    Encryption = $featureSettings.Encryption
    Hdd = $featureSettings.Hdd
}
if (-not $fileShareFeatureConfig.Encryption) {
    Write-Warning 'Skipping encryption: fileShareServiceFeatures.Encryption must contain the test identity and key version URLs in the test environment.'
}
if (-not $fileShareFeatureConfig.Hdd) {
    Write-Warning 'Skipping HDD: configure fileShareServiceFeatures.Hdd after the test subscription and region support it.'
}

$TestRecordingFile = Join-Path $PSScriptRoot 'FileShare-ServiceFeatures.Recording.json'
$skipConversionPlayback = $TestMode -eq 'playback' -and -not (Test-Path -LiteralPath $TestRecordingFile)
if ($skipConversionPlayback) {
    Write-Warning 'Skipping redundancy conversion playback: no successful service recording is available. Record this scenario in an authorized canary subscription to enable it.'
}
if (-not $mockingPath) {
    $fileShareModule = Get-Module -Name Az.FileShare | Select-Object -First 1
    if (-not $fileShareModule) {
        throw 'Import the built Az.FileShare module before running service feature tests.'
    }
    $runtimePath = Join-Path (Join-Path $fileShareModule.ModuleBase 'generated') 'runtime'
    $mockingPath = Get-Item -LiteralPath (Join-Path $runtimePath 'HttpPipelineMocking.ps1') -ErrorAction Stop
}
. ($mockingPath | Select-Object -First 1).FullName

Describe 'FileShare-ServiceFeatures' {
    BeforeAll {
        foreach ($property in @('SubscriptionId', 'ResourceGroupName', 'Location', 'FixtureNamePrefix')) {
            if ([string]::IsNullOrWhiteSpace($fileShareFeatureConfig.$property)) {
                throw "The test environment requires $property. Check env.json and localEnv.json."
            }
        }
        foreach ($property in @('ProvisionedStorageGiB', 'ProvisionedIoPerSec', 'ProvisionedThroughputMiBPerSec')) {
            if ($fileShareFeatureConfig.CreateParameters.$property -le 0) {
                throw "The test environment requires a positive test$property value."
            }
        }
        if ($TestMode -ne 'playback') {
            $context = Get-AzContext -ErrorAction Stop
            if ($context.Subscription.Id -ne $fileShareFeatureConfig.SubscriptionId) {
                throw 'Select the configured test subscription with Set-AzContext before recording service feature tests.'
            }
        }
        $script:featureServiceScope = @{
            SubscriptionId = $fileShareFeatureConfig.SubscriptionId
            ErrorAction = 'Stop'
        }
        $script:featureTimeoutSeconds = 1800
        if ($null -ne $fileShareFeatureConfig.TimeoutSeconds) {
            $script:featureTimeoutSeconds = [int]$fileShareFeatureConfig.TimeoutSeconds
            if ($featureTimeoutSeconds -le 0) {
                throw 'TimeoutSeconds must be positive.'
            }
        }
        $script:featureMaxPolls = [int][Math]::Ceiling($featureTimeoutSeconds / 10.0)

        function New-FileShareFeatureCreateParameters {
            param($Feature)

            $parameters = $featureServiceScope.Clone()
            foreach ($settings in @($fileShareFeatureConfig.CreateParameters, $Feature.CreateParameters)) {
                if ($null -eq $settings) {
                    continue
                }
                foreach ($property in $settings.PSObject.Properties) {
                    if ($property.Name -notin @('Protocol', 'MediaTier', 'ScaleMode', 'Redundancy',
                            'ProvisionedStorageGiB', 'ProvisionedIoPerSec', 'ProvisionedThroughputMiBPerSec',
                            'PublicNetworkAccess', 'RootSquash', 'EncryptionInTransitRequired')) {
                        throw "Unsupported fixture creation setting: $($property.Name)."
                    }
                    $parameters[$property.Name] = $property.Value
                }
            }
            $parameters.ResourceGroupName = $fileShareFeatureConfig.ResourceGroupName
            $parameters.Location = $fileShareFeatureConfig.Location
            $parameters.Confirm = $false
            return $parameters
        }
    }

    # Temporarily disabled: Scale mode is not deployed in canary (eastus2euap) yet.
    It 'Gets limits and recommendations for an explicit service offer' -Skip {
        $offer = $fileShareFeatureConfig.Offer
        foreach ($property in @('Protocol', 'MediaTier', 'ScaleMode', 'ProvisionedStorageGiB')) {
            if ([string]::IsNullOrWhiteSpace([string]$offer.$property)) {
                throw "Offer requires $property."
            }
        }
        $parameters = $featureServiceScope.Clone()
        $parameters.Location = $fileShareFeatureConfig.Location
        $parameters.Protocol = $offer.Protocol
        $parameters.MediaTier = $offer.MediaTier
        $parameters.ScaleMode = $offer.ScaleMode
        # Temporary regional ARM routing for this offer test only.
        $parameters.HttpPipelinePrepend = @(
            {
                param($request, $callback, $next)
                $uri = [System.UriBuilder]$request.RequestUri
                $uri.Host = 'eastus2euap.management.azure.com'
                $request.RequestUri = $uri.Uri
                Write-Host "Regional ARM request: $($request.Method) $($request.RequestUri)"
                return $next.SendAsync($request, $callback)
            },
            $Mock
        )
        $limits = Get-AzFileShareLimit @parameters
        $limits.LimitMaxProvisionedStorageGiB | Should -BeGreaterThan 0
        $recommendation = Get-AzFileShareProvisioningRecommendation @parameters -ProvisionedStorageGiB $offer.ProvisionedStorageGiB
        $recommendation.ProvisionedIoPerSec | Should -BeGreaterThan 0
        $recommendation.ProvisionedThroughputMiBPerSec | Should -BeGreaterThan 0
    }

    It 'Creates a customer-managed encrypted share and rotates its active key version' -Skip:(-not $fileShareFeatureConfig.Encryption) {
        $settings = $fileShareFeatureConfig.Encryption
        foreach ($property in @('UserAssignedIdentityResourceId', 'KeyUrl', 'RotatedKeyUrl')) {
            if ([string]::IsNullOrWhiteSpace($settings.$property)) {
                throw "Encryption requires $property."
            }
        }
        if ($settings.KeyUrl -eq $settings.RotatedKeyUrl) {
            throw 'KeyUrl and RotatedKeyUrl must identify different versions of the same test key.'
        }
        foreach ($keyUrl in @($settings.KeyUrl, $settings.RotatedKeyUrl)) {
            if ($keyUrl -notmatch '^https://[^/]+/keys/[^/]+/[^/]+$') {
                throw 'KeyUrl and RotatedKeyUrl must be versioned key URLs.'
            }
        }
        if (($settings.KeyUrl -replace '/[^/]+$', '') -ne ($settings.RotatedKeyUrl -replace '/[^/]+$', '')) {
            throw 'KeyUrl and RotatedKeyUrl must identify versions of the same test key.'
        }
        $name = "$($fileShareFeatureConfig.FixtureNamePrefix)-features-cmk"
        $target = $featureServiceScope.Clone()
        $target.ResourceGroupName = $fileShareFeatureConfig.ResourceGroupName
        $target.ResourceName = $name
        $created = $false
        Write-Host "Encryption fixture: $name"
        try {
            $parameters = New-FileShareFeatureCreateParameters -Feature $settings
            $share = New-AzFileShare @parameters -ResourceName $name `
                -UserAssignedIdentity $settings.UserAssignedIdentityResourceId `
                -CustomerManagedKeyEncryptionKeyUrl $settings.KeyUrl `
                -KeyEncryptionKeyIdentityType userAssignedIdentity `
                -KeyEncryptionKeyIdentityUserAssignedIdentityResourceId $settings.UserAssignedIdentityResourceId `
                -EncryptionInfrastructureEncryption enabled
            $created = $true
            $share.CustomerManagedKeyEncryptionKeyUrl | Should -Be $settings.KeyUrl
            $share.EncryptionInfrastructureEncryption | Should -Be 'enabled'

            Update-AzFileShare @target -CustomerManagedKeyEncryptionKeyUrl $settings.RotatedKeyUrl -Confirm:$false | Out-Null
            for ($attempt = 0; $attempt -lt $featureMaxPolls; $attempt++) {
                $share = Get-AzFileShare @target
                if ($share.EncryptionCurrentKeyEncryptionKeyUrl -eq $settings.RotatedKeyUrl) {
                    break
                }
                if ($attempt -eq $featureMaxPolls - 1) {
                    throw "Timed out waiting for key rotation on $name."
                }
                Start-TestSleep -Seconds 10
            }
            $share.CustomerManagedKeyEncryptionKeyUrl | Should -Be $settings.RotatedKeyUrl
            $share.KeyEncryptionKeyIdentityUserAssignedIdentityResourceId | Should -Be $settings.UserAssignedIdentityResourceId
            $share.IdentityType | Should -Match 'UserAssigned'
            $share.EncryptionLastKeyRotationTimestamp | Should -Not -BeNullOrEmpty
        }
        finally {
            if ($created) {
                Remove-AzFileShare @target -Confirm:$false
            }
        }
    }

    It 'Completes redundancy conversion on a dedicated share' -Skip:$skipConversionPlayback {
        $settings = $fileShareFeatureConfig.Redundancy
        if ($settings.TargetRedundancy -notin @('Local', 'Zone')) {
            throw 'Redundancy requires TargetRedundancy set to Local or Zone.'
        }
        $name = "$($fileShareFeatureConfig.FixtureNamePrefix)-features-convert"
        $target = $featureServiceScope.Clone()
        $target.ResourceGroupName = $fileShareFeatureConfig.ResourceGroupName
        $target.ResourceName = $name
        $created = $false
        $networkResources = [System.Collections.Generic.List[string]]::new()
        $conversionError = $null
        Write-Host "Redundancy fixture: $name"
        try {
            $parameters = New-FileShareFeatureCreateParameters -Feature $settings
            $parameters.PublicNetworkAccess = 'Disabled'
            $share = New-AzFileShare @parameters -ResourceName $name -AllowedSubnet @()
            $created = $true
            if ($share.Redundancy -eq $settings.TargetRedundancy) {
                throw 'The fixture must start with redundancy different from TargetRedundancy.'
            }
            $share.PublicNetworkAccess | Should -Be 'Disabled'
            @($share.AllowedSubnet | Where-Object { $null -ne $_ }).Count | Should -Be 0
            $resourceGroupId = "/subscriptions/$($fileShareFeatureConfig.SubscriptionId)/resourceGroups/$($fileShareFeatureConfig.ResourceGroupName)"
            New-FileShareFeaturePrivateEndpoint -ShareId $share.Id -ResourceGroupId $resourceGroupId `
                -Location $fileShareFeatureConfig.Location -Name $name -MaxPolls $featureMaxPolls `
                -NetworkResources $networkResources
            Start-AzFileShareRedundancyConversion @target -TargetRedundancy $settings.TargetRedundancy -Confirm:$false
            for ($attempt = 0; $attempt -lt $featureMaxPolls; $attempt++) {
                $status = Get-AzFileShareRedundancyConversionStatus @target
                if ($status.ConversionStatus -eq 'Failed') {
                    throw "Conversion failed: $($status.ConversionFailedReason). $($status.ConversionFailedDetailedReason)"
                }
                if ($status.ConversionStatus -eq 'Complete') {
                    break
                }
                if ($attempt -eq $featureMaxPolls - 1) {
                    throw "Timed out waiting for redundancy conversion on $name. Last status: $($status.ConversionStatus)."
                }
                Start-TestSleep -Seconds 10
            }
            $status.TargetRedundancy | Should -Be $settings.TargetRedundancy
            $share = Get-AzFileShare @target
            $share.Redundancy | Should -Be $settings.TargetRedundancy
            $share.MigrationStateRedundancyConversionInProgress | Should -Be $false
        }
        catch {
            $conversionError = $_
            throw
        }
        finally {
            try {
                Remove-FileShareFeatureNetworkResources -NetworkResources $networkResources -MaxPolls $featureMaxPolls
                if ($created) {
                    Remove-AzFileShare @target -Confirm:$false
                }
            }
            catch {
                if ($null -eq $conversionError) {
                    throw
                }
                Write-Warning "Cleanup failed for $name; fixture resources may remain: $_"
            }
        }
    }

    It 'Provisions HDD with an explicit scale mode when enabled for the test region' -Skip:(-not $fileShareFeatureConfig.Hdd) {
        $settings = $fileShareFeatureConfig.Hdd
        $parameters = New-FileShareFeatureCreateParameters -Feature $settings
        if ([string]::IsNullOrWhiteSpace($parameters.ScaleMode)) {
            throw 'Hdd requires an explicit ScaleMode in CreateParameters.'
        }
        $parameters.MediaTier = 'HDD'
        $name = "$($fileShareFeatureConfig.FixtureNamePrefix)-features-hdd"
        $target = $featureServiceScope.Clone()
        $target.ResourceGroupName = $fileShareFeatureConfig.ResourceGroupName
        $target.ResourceName = $name
        $created = $false
        Write-Host "HDD fixture: $name"
        try {
            $share = New-AzFileShare @parameters -ResourceName $name
            $created = $true
            $share.MediaTier | Should -Be 'HDD'
            $share.ScaleMode | Should -Be $parameters.ScaleMode
            $share = Get-AzFileShare @target
            $share.MediaTier | Should -Be 'HDD'
            $share.ScaleMode | Should -Be $parameters.ScaleMode
            $share.ProvisioningState | Should -Be 'Succeeded'
        }
        finally {
            if ($created) {
                Remove-AzFileShare @target -Confirm:$false
            }
        }
    }
}
