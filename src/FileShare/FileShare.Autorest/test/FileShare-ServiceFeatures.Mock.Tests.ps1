# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

Describe 'FileShare service feature requests' {
    BeforeEach {
        $script:featureRequests = [System.Collections.Generic.List[object]]::new()
        $script:featureStatus = [System.Net.HttpStatusCode]::OK
        $script:featureResponse = $null
        $script:featureWrittenResponse = $null
        $script:featureSubscription = '00000000-0000-0000-0000-000000000000'
        $script:featureIdentityId = "/subscriptions/$featureSubscription/resourceGroups/test-rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/test-identity"
        $script:featureResourcePath = "/subscriptions/$featureSubscription/resourceGroups/test-rg/providers/Microsoft.FileShares/fileShares/test-share"
        $script:featureGetResponse = @{
            id = $featureResourcePath
            name = 'test-share'
            location = 'eastus'
            identity = @{
                type = 'SystemAssigned,UserAssigned'
                userAssignedIdentities = @{$featureIdentityId = @{}}
            }

            properties = @{
                mediaTier = 'SSD'
                protocol = 'NFS'
                scaleMode = 'Scale'
                redundancy = 'Local'
                provisionedStorageGiB = 1024
                encryption = @{
                    infrastructureEncryption = 'enabled'
                    customerManagedKeyEncryption = @{
                        keyEncryptionKeyUrl = 'https://test-vault.vault.azure.net/keys/test-key/version-one'
                        keyEncryptionKeyIdentity = @{
                            identityType = 'userAssignedIdentity'
                            userAssignedIdentityResourceId = $featureIdentityId
                        }
                    }
                    currentKeyEncryptionKeyUrl = 'https://test-vault.vault.azure.net/keys/test-key/version-one'
                    lastKeyRotationTimestamp = '2026-09-01T00:00:00Z'
                }
            }
        } | ConvertTo-Json -Depth 10
        $script:featurePipeline = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SendAsyncStep] {
            param($request, $callback, $next)
            $body = if ($null -ne $request.Content) {
                $request.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            }
            $script:featureRequests.Add([PSCustomObject]@{
                Method = $request.Method.Method
                Path = $request.RequestUri.AbsolutePath
                Query = $request.RequestUri.Query
                Body = $body
            })
            $content = if ($request.Method.Method -eq 'GET') {
                if ($null -ne $script:featureWrittenResponse) {
                    $script:featureWrittenResponse
                } else {
                    $script:featureGetResponse
                }
            } elseif ($null -ne $script:featureResponse) {
                $script:featureResponse
            } else {
                $body | ConvertTo-Json -Depth 15
            }
            if ($request.Method.Method -eq 'PUT') {
                $script:featureWrittenResponse = $content
            }
            $response = [System.Net.Http.HttpResponseMessage]::new($script:featureStatus)
            $response.RequestMessage = $request
            $response.Headers.RetryAfter = [System.Net.Http.Headers.RetryConditionHeaderValue]::new([TimeSpan]::Zero)
            $response.Content = [System.Net.Http.StringContent]::new([string]$content)
            [System.Threading.Tasks.Task[System.Net.Http.HttpResponseMessage]]::FromResult($response)
        }
        $script:featurePlayback = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PipelineMock]::new(
            (Join-Path $TestDrive 'unused-feature.Recording.json')
        )
        $featurePlayback.SetPlayback()
        $script:featureScope = @{
            SubscriptionId = $featureSubscription
            HttpPipelinePrepend = @($featurePlayback, $featurePipeline)
            ErrorAction = 'Stop'
        }
        $script:featureTarget = $featureScope.Clone()
        $script:featureTarget.ResourceGroupName = 'test-rg'
        $script:featureTarget.ResourceName = 'test-share'
    }

    It 'Creates a share with managed identities and customer-managed encryption' {
        $result = New-AzFileShare @featureTarget -Location eastus -EnableSystemAssignedIdentity `
            -UserAssignedIdentity $featureIdentityId -EncryptionInfrastructureEncryption enabled `
            -CustomerManagedKeyEncryptionKeyUrl 'https://test-vault.vault.azure.net/keys/test-key/version-one' `
            -KeyEncryptionKeyIdentityType userAssignedIdentity `
            -KeyEncryptionKeyIdentityUserAssignedIdentityResourceId $featureIdentityId -Confirm:$false

        ($featureRequests.Method -join ',') | Should -Be 'PUT,GET'
        $request = $featureRequests[0]
        $request.Method | Should -Be 'PUT'
        $request.Path | Should -Be $featureResourcePath
        $request.Query | Should -Be '?api-version=2026-09-01'
        $request.Body.identity.type | Should -Be 'SystemAssigned,UserAssigned'
        $request.Body.identity.userAssignedIdentities.PSObject.Properties.Name | Should -Contain $featureIdentityId
        $encryption = $request.Body.properties.encryption
        $encryption.infrastructureEncryption | Should -Be 'enabled'
        $encryption.customerManagedKeyEncryption.keyEncryptionKeyIdentity.identityType | Should -Be 'userAssignedIdentity'
        $encryption.customerManagedKeyEncryption.keyEncryptionKeyIdentity.userAssignedIdentityResourceId | Should -Be $featureIdentityId
        $encryption.customerManagedKeyEncryption.keyEncryptionKeyUrl | Should -Be 'https://test-vault.vault.azure.net/keys/test-key/version-one'
        $result.CustomerManagedKeyEncryptionKeyUrl | Should -Be $encryption.customerManagedKeyEncryption.keyEncryptionKeyUrl
    }

    It 'Rotates the key without dropping identities or other share properties' {
        $newKey = 'https://test-vault.vault.azure.net/keys/test-key/version-two'
        $script:featureResponse = $featureGetResponse.Replace('version-one', 'version-two')
        $result = Update-AzFileShare @featureTarget -CustomerManagedKeyEncryptionKeyUrl $newKey -Confirm:$false

        ($featureRequests.Method -join ',') | Should -Be 'GET,PUT,GET'
        $request = $featureRequests[1]
        $request.Path | Should -Be $featureResourcePath
        $request.Body.identity.type | Should -Be 'SystemAssigned,UserAssigned'
        $request.Body.identity.userAssignedIdentities.PSObject.Properties.Name | Should -Contain $featureIdentityId
        $request.Body.properties.mediaTier | Should -Be 'SSD'
        $request.Body.properties.scaleMode | Should -Be 'Scale'
        $request.Body.properties.provisionedStorageGiB | Should -Be 1024
        $encryption = $request.Body.properties.encryption
        $encryption.customerManagedKeyEncryption.keyEncryptionKeyUrl | Should -Be $newKey
        $encryption.customerManagedKeyEncryption.keyEncryptionKeyIdentity.userAssignedIdentityResourceId | Should -Be $featureIdentityId
        $encryption.infrastructureEncryption | Should -Be 'enabled'
        $encryption.PSObject.Properties.Name | Should -Not -Contain 'currentKeyEncryptionKeyUrl'
        $encryption.PSObject.Properties.Name | Should -Not -Contain 'lastKeyRotationTimestamp'
        $result.EncryptionCurrentKeyEncryptionKeyUrl | Should -Be $newKey
        $result.EncryptionLastKeyRotationTimestamp | Should -Not -BeNullOrEmpty
    }

    It 'Preserves customer-managed encryption during an unrelated update' {
        Update-AzFileShare @featureTarget -Tag @{test = 'preserve-encryption'} -Confirm:$false | Out-Null

        ($featureRequests.Method -join ',') | Should -Be 'GET,PUT,GET'
        $body = $featureRequests[1].Body
        $body.tags.test | Should -Be 'preserve-encryption'
        $body.properties.encryption.customerManagedKeyEncryption.keyEncryptionKeyUrl | Should -Be 'https://test-vault.vault.azure.net/keys/test-key/version-one'
        $body.properties.encryption.infrastructureEncryption | Should -Be 'enabled'
        $body.identity.type | Should -Be 'SystemAssigned,UserAssigned'
    }

    It 'Serializes <MediaTier> provisioning with an explicit scale mode' -TestCases @(
        @{MediaTier = 'SSD'}
        @{MediaTier = 'HDD'}
    ) {
        param($MediaTier)
        $result = New-AzFileShare @featureTarget -Location eastus -MediaTier $MediaTier `
            -ScaleMode Scale -Protocol NFS -Confirm:$false

        ($featureRequests.Method -join ',') | Should -Be 'PUT,GET'
        $featureRequests[0].Body.properties.mediaTier | Should -Be $MediaTier
        $featureRequests[0].Body.properties.scaleMode | Should -Be 'Scale'
        $featureRequests[0].Body.properties.protocol | Should -Be 'NFS'
        $result.MediaTier | Should -Be $MediaTier
        $result.ScaleMode | Should -Be 'Scale'
    }

    It 'Sends offer filters with <CommandName>' -TestCases @(
        @{CommandName = 'Get-AzFileShareLimit'; Action = 'getLimits'}
        @{CommandName = 'Get-AzFileShareProvisioningRecommendation'; Action = 'getProvisioningRecommendation'}
    ) {
        param($CommandName, $Action)
        $parameters = $featureScope.Clone()
        if ($CommandName -eq 'Get-AzFileShareProvisioningRecommendation') {
            $parameters.ProvisionedStorageGiB = 1024
            $script:featureResponse = '{"properties":{"provisionedIOPerSec":3000,"provisionedThroughputMiBPerSec":100}}'
        } else {
            $script:featureResponse = '{"properties":{"limits":{"maxFileShares":10000}}}'
        }
        $result = & $CommandName @parameters -Location eastus -Protocol NFS -MediaTier HDD -ScaleMode Scale

        $featureRequests.Count | Should -Be 1
        $request = $featureRequests[0]
        $request.Method | Should -Be 'POST'
        $request.Path | Should -Be "/subscriptions/$featureSubscription/providers/Microsoft.FileShares/locations/eastus/$Action"
        $request.Query | Should -Be '?api-version=2026-09-01'
        $request.Body.properties.protocol | Should -Be 'NFS'
        $request.Body.properties.mediaTier | Should -Be 'HDD'
        $request.Body.properties.scaleMode | Should -Be 'Scale'
        if ($CommandName -eq 'Get-AzFileShareProvisioningRecommendation') {
            $request.Body.properties.provisionedStorageGiB | Should -Be 1024
            $result.ProvisionedIoPerSec | Should -Be 3000
        } else {
            $result.LimitMaxFileShare | Should -Be 10000
        }
    }

    It 'Starts redundancy conversion using <Addressing> addressing' -TestCases @(
        @{Addressing = 'named'}
        @{Addressing = 'identity'}
    ) {
        param($Addressing)
        $script:featureStatus = [System.Net.HttpStatusCode]::NoContent
        $parameters = $featureTarget.Clone()
        if ($Addressing -eq 'identity') {
            $parameters = @{InputObject = @{Id = $featureResourcePath}; HttpPipelinePrepend = @($featurePlayback, $featurePipeline); ErrorAction = 'Stop'}
        }
        Start-AzFileShareRedundancyConversion @parameters -TargetRedundancy Zone -Confirm:$false

        $featureRequests.Count | Should -Be 1
        $request = $featureRequests[0]
        $request.Method | Should -Be 'POST'
        $request.Path | Should -Be "$featureResourcePath/startRedundancyConversion"
        $request.Query | Should -Be '?api-version=2026-09-01'
        $request.Body.properties.targetRedundancy | Should -Be 'Zone'
    }

    It 'Starts redundancy conversion using the <Variant> parameter set' -TestCases @(
        @{Variant = 'JsonString'}
        @{Variant = 'JsonFilePath'}
        @{Variant = 'Body'}
        @{Variant = 'IdentityBody'}
    ) {
        param($Variant)
        $script:featureStatus = [System.Net.HttpStatusCode]::NoContent
        $parameters = $featureTarget.Clone()
        $json = '{"properties":{"targetRedundancy":"Zone"}}'
        switch ($Variant) {
            'JsonString' { $parameters.JsonString = $json }
            'JsonFilePath' {
                $path = Join-Path $TestDrive 'conversion.json'
                Set-Content -LiteralPath $path -Value $json
                $parameters.JsonFilePath = $path
            }
            'Body' { $parameters.Body = @{TargetRedundancy = 'Zone'} }
            'IdentityBody' {
                $parameters = @{
                    InputObject = @{Id = $featureResourcePath}
                    Body = @{TargetRedundancy = 'Zone'}
                    HttpPipelinePrepend = @($featurePlayback, $featurePipeline)
                    ErrorAction = 'Stop'
                }
            }
        }
        Start-AzFileShareRedundancyConversion @parameters -Confirm:$false

        $featureRequests.Count | Should -Be 1
        $request = $featureRequests[0]
        $request.Method | Should -Be 'POST'
        $request.Path | Should -Be "$featureResourcePath/startRedundancyConversion"
        $request.Body.properties.targetRedundancy | Should -Be 'Zone'
    }

    It 'Deserializes redundancy conversion status and failure details' {
        $script:featureResponse = '{"properties":{"targetRedundancy":"Zone","conversionStatus":"Failed","conversionFailedReason":"TestFailure","conversionFailedDetailedReason":"Test failure details"}}'
        $result = Get-AzFileShareRedundancyConversionStatus @featureTarget

        $featureRequests.Count | Should -Be 1
        $featureRequests[0].Method | Should -Be 'POST'
        $featureRequests[0].Path | Should -Be "$featureResourcePath/getRedundancyConversionStatus"
        $result.TargetRedundancy | Should -Be 'Zone'
        $result.ConversionStatus | Should -Be 'Failed'
        $result.ConversionFailedReason | Should -Be 'TestFailure'
        $result.ConversionFailedDetailedReason | Should -Be 'Test failure details'
    }

    It 'Gets redundancy conversion status using a file share identity' {
        $script:featureResponse = '{"properties":{"targetRedundancy":"Zone","conversionStatus":"Complete"}}'
        $result = Get-AzFileShareRedundancyConversionStatus -InputObject @{Id = $featureResourcePath} `
            -HttpPipelinePrepend @($featurePlayback, $featurePipeline) -ErrorAction Stop

        $featureRequests.Count | Should -Be 1
        $featureRequests[0].Method | Should -Be 'POST'
        $featureRequests[0].Path | Should -Be "$featureResourcePath/getRedundancyConversionStatus"
        $result.ConversionStatus | Should -Be 'Complete'
        $result.TargetRedundancy | Should -Be 'Zone'
    }

    It 'Exposes migration state on a retrieved share' {
        $body = $featureGetResponse | ConvertFrom-Json
        $body.properties | Add-Member -NotePropertyName migrationState -NotePropertyValue @{redundancyConversionInProgress = $true}
        $script:featureGetResponse = $body | ConvertTo-Json -Depth 10
        $result = Get-AzFileShare @featureTarget

        $featureRequests.Count | Should -Be 1
        $result.MigrationStateRedundancyConversionInProgress | Should -Be $true
    }

    It 'Returns snapshot properties from a single create request' {
        $script:featureResponse = '{"name":"test-snapshot","properties":{"metadata":{"purpose":"test"},"initiatorId":"test-initiator"}}'
        $result = New-AzFileShareSnapshot @featureTarget -Name test-snapshot `
            -Metadata @{purpose = 'test'} -InitiatorId test-initiator -Confirm:$false

        ($featureRequests.Method -join ',') | Should -Be 'PUT,GET'
        $featureRequests[0].Path | Should -Be "$featureResourcePath/fileShareSnapshots/test-snapshot"
        $featureRequests[0].Body.properties.metadata.purpose | Should -Be 'test'
        $featureRequests[0].Body.properties.initiatorId | Should -Be 'test-initiator'
        $result.Metadata['purpose'] | Should -Be 'test'
        $result.InitiatorId | Should -Be 'test-initiator'
    }
}

Describe 'FileShare private endpoint fixture' {
    BeforeAll {
        . (Join-Path $PSScriptRoot 'utils.ps1')
        . (Join-Path $PSScriptRoot 'FileShare-ServiceFeatures.Helpers.ps1')
    }

    BeforeEach {
        $script:networkRequests = [System.Collections.Generic.List[object]]::new()
        $script:connectionStates = [System.Collections.Generic.Queue[string]]::new()
        $connectionStates.Enqueue('Pending')
        $connectionStates.Enqueue('Approved')
        $script:networkGroupId = '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/test-rg'
        $script:networkShareId = "$networkGroupId/providers/Microsoft.FileShares/fileShares/test-share"
        Mock Start-TestSleep {}
        Mock Invoke-FileShareFeatureArmRequest {
            param($Method, $ResourceId, $ApiVersion, $Body, $AllowNotFound)
            $script:networkRequests.Add([PSCustomObject]@{Method = $Method; Id = $ResourceId; Body = $Body})
            if ($ResourceId.EndsWith('/privateLinkResources')) {
                return [PSCustomObject]@{StatusCode = 200; Body = @{value = @(@{properties = @{groupId = 'fileshare'}})}}
            }
            $properties = @{provisioningState = 'Succeeded'}
            if ($Method -eq 'GET' -and $ResourceId -like '*/privateEndpoints/*') {
                $properties.privateLinkServiceConnections = @(@{
                    properties = @{privateLinkServiceConnectionState = @{status = $script:connectionStates.Dequeue()}}
                })
            }
            [PSCustomObject]@{StatusCode = 200; Body = @{properties = $properties}}
        }
    }

    It 'Creates isolated networking and waits for private endpoint approval' {
        $resources = [System.Collections.Generic.List[string]]::new()
        New-FileShareFeaturePrivateEndpoint -ShareId $networkShareId -ResourceGroupId $networkGroupId `
            -Location eastus2euap -Name test-conversion -MaxPolls 3 -NetworkResources $resources

        $resources.Count | Should -Be 2
        $vnet = @($networkRequests | Where-Object { $_.Method -eq 'PUT' -and $_.Id -like '*/virtualNetworks/*' })[0]
        $endpoint = @($networkRequests | Where-Object { $_.Method -eq 'PUT' -and $_.Id -like '*/privateEndpoints/*' })[0]
        $vnet.Body.location | Should -Be 'eastus2euap'
        $subnet = $vnet.Body.properties.subnets[0]
        $subnet.properties.privateEndpointNetworkPolicies | Should -Be 'Disabled'
        $subnet.properties.ContainsKey('serviceEndpoints') | Should -Be $false
        $endpoint.Body.properties.subnet.id | Should -Be "$($vnet.Id)/subnets/private-endpoints"
        $connection = $endpoint.Body.properties.privateLinkServiceConnections[0].properties
        $connection.privateLinkServiceId | Should -Be $networkShareId
        $connection.groupIds[0] | Should -Be 'fileshare'
        Assert-MockCalled Start-TestSleep -Times 1 -Exactly -Scope It
        @($networkRequests | Where-Object { $_.Method -eq 'GET' -and $_.Id -eq $endpoint.Id }).Count | Should -Be 2
    }

    It 'Fails rather than attempting conversion with a rejected endpoint' {
        $connectionStates.Clear()
        $connectionStates.Enqueue('Rejected')
        $resources = [System.Collections.Generic.List[string]]::new()
        {
            New-FileShareFeaturePrivateEndpoint -ShareId $networkShareId -ResourceGroupId $networkGroupId `
                -Location eastus2euap -Name test-conversion -MaxPolls 3 -NetworkResources $resources
        } | Should -Throw 'rejected or disconnected'
        Assert-MockCalled Start-TestSleep -Times 0 -Exactly -Scope It
    }

    It 'Deletes the private endpoint before the VNet and waits for deletion' {
        Mock Invoke-FileShareFeatureArmRequest {
            param($Method, $ResourceId, $ApiVersion, $Body, $AllowNotFound)
            $script:networkRequests.Add([PSCustomObject]@{Method = $Method; Id = $ResourceId})
            [PSCustomObject]@{StatusCode = if ($Method -eq 'GET') {404} else {202}; Body = $null}
        }
        $resources = [System.Collections.Generic.List[string]]::new()
        $resources.Add("$networkGroupId/providers/Microsoft.Network/virtualNetworks/test-vnet")
        $resources.Add("$networkGroupId/providers/Microsoft.Network/privateEndpoints/test-pe")
        Remove-FileShareFeatureNetworkResources -NetworkResources $resources -MaxPolls 3

        ($networkRequests.Method -join ',') | Should -Be 'DELETE,GET,DELETE,GET'
        $networkRequests[0].Id | Should -Be $resources[1]
        $networkRequests[2].Id | Should -Be $resources[0]
    }

    It 'Stops cleanup if endpoint deletion fails without deleting the dependent VNet' {
        Mock Invoke-FileShareFeatureArmRequest {
            param($Method, $ResourceId, $ApiVersion, $Body, $AllowNotFound)
            $script:networkRequests.Add([PSCustomObject]@{Method = $Method; Id = $ResourceId})
            [PSCustomObject]@{StatusCode = 200; Body = @{properties = @{provisioningState = 'Failed'}}}
        }
        $resources = [System.Collections.Generic.List[string]]::new()
        $resources.Add("$networkGroupId/providers/Microsoft.Network/virtualNetworks/test-vnet")
        $resources.Add("$networkGroupId/providers/Microsoft.Network/privateEndpoints/test-pe")

        {
            Remove-FileShareFeatureNetworkResources -NetworkResources $resources -MaxPolls 3
        } | Should -Throw 'provisioning ended in Failed'

        ($networkRequests.Method -join ',') | Should -Be 'DELETE,GET'
        $networkRequests[0].Id | Should -Be $resources[1]
        Assert-MockCalled Start-TestSleep -Times 0 -Exactly -Scope It
    }
}
