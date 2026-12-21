# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

. (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1')

Describe 'Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'queries the selected resource and dimension with <Variant> input' -TestCases $sovereignActionVariants {
        param($Variant)
        $resourceId = "$sovereignTestGroupId/providers/Microsoft.Storage/storageAccounts/teststorage"
        $result = Invoke-SovereignMockAction -Command Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail `
            -Action complianceResourceDetails -Variant $Variant -Model SovereignViewComplianceResourceDetailsContent `
            -Expanded @{ ResourceId = $resourceId; Dimension = 'DataResidency' } `
            -Body @{ resourceId = $resourceId; dimension = 'DataResidency' } `
            -Response @{ resourceId = $resourceId; dimension = 'DataResidency'; state = 'Compliant' }

        $result.ResourceId | Should Be $resourceId
        $result.Dimension | Should Be 'DataResidency'
        $result.State | Should Be 'Compliant'
    }
}
