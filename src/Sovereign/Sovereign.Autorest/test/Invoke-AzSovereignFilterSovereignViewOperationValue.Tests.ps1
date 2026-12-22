# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

. (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1')

Describe 'Invoke-AzSovereignFilterSovereignViewOperationValue' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'searches for resource types with <Variant> input' -TestCases $sovereignActionVariants {
        param($Variant)
        $result = Invoke-SovereignMockAction -Command Invoke-AzSovereignFilterSovereignViewOperationValue `
            -Action filterValues -Variant $Variant -Model SovereignViewFilterValuesContent `
            -Expanded @{ RequestedFilter = 'ResourceType'; SearchTerm = 'Microsoft.Compute' } `
            -Body @{ requestedFilter = 'ResourceType'; searchTerm = 'Microsoft.Compute' } `
            -Response @{ dataState = 'Processed'; requestedFilter = 'ResourceType'; totalCount = 1; values = @(@{ value = 'Microsoft.Compute/virtualMachines'; count = 3 }) }

        $result.DataState | Should Be 'Processed'
        $result.TotalCount | Should Be 1
        $result.Value[0].Value | Should Be 'Microsoft.Compute/virtualMachines'
        $result.Value[0].Count | Should Be 3
    }
}
