# Copyright (c) Microsoft Corporation. All rights reserved.
# Licensed under the MIT License.

Describe 'Update-AzSovereignViewOperation' {
    BeforeAll { . (Join-Path $PSScriptRoot 'SovereignView.TestSupport.ps1') }

    It 'updates tags and returns the updated view by <Mode>' -TestCases @(
        @{ Mode = 'name'; ViaIdentity = $false }
        @{ Mode = 'identity'; ViaIdentity = $true }
    ) {
        param($Mode, $ViaIdentity)
        $target = Get-SovereignTestTarget -ViaIdentity:$ViaIdentity
        $target.Confirm = $false
        $target.Tag = @{ purpose = 'updated' }
        $updated = $sovereignTestResource.Clone()
        $updated.tags = @{ purpose = 'updated' }
        # The generated update reads the existing resource before issuing a PUT and polling it.
        $result = Invoke-SovereignMockExchange -Command Update-AzSovereignViewOperation -Parameters $target -Exchange @(
            @{ Method = 'GET'; Path = $sovereignTestViewId; ResponseBody = $sovereignTestResource }
            @{
                Method = 'PUT'
                Path = $sovereignTestViewId
                RequestBody = @{ tags = @{ purpose = 'updated' }; location = 'swedencentral' }
                ResponseBody = $updated
            }
            @{ Method = 'GET'; Path = $sovereignTestViewId; ResponseBody = $updated }
            @{ Method = 'GET'; Path = $sovereignTestViewId; ResponseBody = $updated }
        )

        $result.Id | Should Be $sovereignTestViewId
        $result.Tag['purpose'] | Should Be 'updated'
    }
}
