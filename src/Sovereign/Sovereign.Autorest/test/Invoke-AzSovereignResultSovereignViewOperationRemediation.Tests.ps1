# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

. (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1')

Describe 'Invoke-AzSovereignResultSovereignViewOperationRemediation' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'queries remediation by ID and returns its outcome with <Variant> input' -TestCases $sovereignActionVariants {
        param($Variant)
        $id = '22222222-2222-2222-2222-222222222222'
        $result = Invoke-SovereignMockAction -Command Invoke-AzSovereignResultSovereignViewOperationRemediation `
            -Action remediationResult -Variant $Variant -Model SovereignViewRemediationResultContent `
            -Expanded @{ RemediationId = $id } -Body @{ remediationId = $id } `
            -Response @{ remediationId = $id; dimensionType = 'DataResidency'; status = 'Succeeded' }

        $result.RemediationId | Should Be $id
        $result.DimensionType | Should Be 'DataResidency'
        $result.Status | Should Be 'Succeeded'
    }
}
