# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

Describe 'Invoke-AzSovereignComplianceSovereignViewOperationSummary' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'returns the compliance totals by <Mode>' -TestCases @(
        @{ Mode = 'name'; Variant = 'Body' }
        @{ Mode = 'identity'; Variant = 'IdentityBody' }
    ) {
        param($Mode, $Variant)
        $result = Invoke-SovereignMockAction -Command Invoke-AzSovereignComplianceSovereignViewOperationSummary `
            -Action complianceSummary -Variant $Variant `
            -Response @{ overallSummary = @{ totalResources = 7; compliantCount = 5; nonCompliantCount = 2 } }

        $result.OverallSummaryTotalResource | Should Be 7
        $result.OverallSummaryCompliantCount | Should Be 5
        $result.OverallSummaryNonCompliantCount | Should Be 2
    }
}
