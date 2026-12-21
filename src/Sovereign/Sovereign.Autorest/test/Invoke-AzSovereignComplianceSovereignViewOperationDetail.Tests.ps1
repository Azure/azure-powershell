# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

. (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1')

Describe 'Invoke-AzSovereignComplianceSovereignViewOperationDetail' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'sends pagination and returns the compliance details with <Variant> input' -TestCases $sovereignActionVariants {
        param($Variant)
        $result = Invoke-SovereignMockAction -Command Invoke-AzSovereignComplianceSovereignViewOperationDetail `
            -Action complianceDetails -Variant $Variant -Model SovereignViewComplianceDetailsContent `
            -Expanded @{ Top = 10; Skip = 20 } -Body @{ top = 10; skip = 20 } `
            -Response @{ totalResources = 31; resources = @(@{ resourceId = $sovereignTestViewId }) }

        $result.TotalResource | Should Be 31
        @($result.Resource).Count | Should Be 1
        $result.Resource[0].ResourceId | Should Be $sovereignTestViewId
    }
}
