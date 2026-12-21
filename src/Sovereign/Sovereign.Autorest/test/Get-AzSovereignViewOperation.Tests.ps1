# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

Describe 'Get-AzSovereignViewOperation' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'lists Sovereign Views at <Scope> scope' -TestCases @(
        @{ Scope = 'subscription' }
        @{ Scope = 'resource group' }
    ) {
        param($Scope)
        $target = @{ SubscriptionId = $sovereignTestSubscription }
        $scopeId = $sovereignTestSubscriptionId
        if ($Scope -eq 'resource group') {
            $target.ResourceGroupName = 'test-rg'
            $scopeId = $sovereignTestGroupId
        }
        $result = @(Invoke-SovereignMockRequest -Command Get-AzSovereignViewOperation -Parameters $target `
            -Method GET -Path "$scopeId/providers/Microsoft.Sovereign/sovereignViews" `
            -ResponseBody @{ value = @($sovereignTestResource) })

        $result.Count | Should Be 1
        $result[0].Id | Should Be $sovereignTestViewId
    }

    It 'gets a Sovereign View by <Mode>' -TestCases @(
        @{ Mode = 'name'; ViaIdentity = $false }
        @{ Mode = 'identity'; ViaIdentity = $true }
    ) {
        param($Mode, $ViaIdentity)
        $result = Invoke-SovereignMockRequest -Command Get-AzSovereignViewOperation `
            -Parameters (Get-SovereignTestTarget -ViaIdentity:$ViaIdentity) `
            -Method GET -Path $sovereignTestViewId -ResponseBody $sovereignTestResource

        $result.Id | Should Be $sovereignTestViewId
        $result.ProvisioningState | Should Be 'Succeeded'
    }
}
