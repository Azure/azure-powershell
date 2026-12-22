# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

. (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1')

Describe 'Invoke-AzSovereignOperationalSovereignViewOperationStatus' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'requests detailed evaluation and returns health with <Variant> input' -TestCases $sovereignActionVariants {
        param($Variant)
        $evaluations = @('PermissionsEvaluation', 'PolicyAssignmentEvaluation')
        $result = Invoke-SovereignMockAction -Command Invoke-AzSovereignOperationalSovereignViewOperationStatus `
            -Action operationalStatus -Variant $Variant -Model SovereignViewOperationalStatusContent `
            -Expanded @{ Mode = 'Detailed'; EvaluationParameter = $evaluations } `
            -Body @{ mode = 'Detailed'; evaluationParameters = $evaluations } `
            -Response @{ name = 'test-view'; status = 'Healthy' }

        $result.Name | Should Be 'test-view'
        $result.Status | Should Be 'Healthy'
    }
}
