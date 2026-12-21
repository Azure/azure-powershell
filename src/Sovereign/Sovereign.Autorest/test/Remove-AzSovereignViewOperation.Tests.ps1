# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

Describe 'Remove-AzSovereignViewOperation' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'deletes by <Mode> and honors PassThru' -TestCases @(
        @{ Mode = 'name'; ViaIdentity = $false; PassThru = $true }
        @{ Mode = 'identity'; ViaIdentity = $true; PassThru = $false }
    ) {
        param($Mode, $ViaIdentity, $PassThru)
        $target = Get-SovereignTestTarget -ViaIdentity:$ViaIdentity
        $target.Confirm = $false
        if ($PassThru) { $target.PassThru = $true }
        $result = @(Invoke-SovereignMockRequest -Command Remove-AzSovereignViewOperation -Parameters $target `
            -Method DELETE -Path $sovereignTestViewId -StatusCode NoContent)

        if ($PassThru) {
            $result.Count | Should Be 1
            $result[0] | Should Be $true
        }
        else {
            $result.Count | Should Be 0
        }
    }
}
