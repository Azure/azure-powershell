Describe 'FileShare playback setup' {
    BeforeAll {
        $script:previousTestMode = Get-Variable -Name TestMode -Scope Global -ErrorAction SilentlyContinue
        $script:previousPlaybackMode = $env:AzPSAutorestTestPlaybackMode
        $script:previousMockingPath = $mockingPath
    }

    AfterAll {
        if ($script:previousTestMode) {
            Set-Variable -Name TestMode -Scope Global -Value $script:previousTestMode.Value
        } else {
            Remove-Variable -Name TestMode -Scope Global -ErrorAction SilentlyContinue
        }
        $env:AzPSAutorestTestPlaybackMode = $script:previousPlaybackMode
        $mockingPath = $script:previousMockingPath
    }

    It 'Replaces a recorder from another module with the FileShare recorder' {
        $previousPath = $mockingPath
        $wrongRecorder = Join-Path $TestDrive 'ElasticSan.HttpPipelineMocking.ps1'
        Set-Content -LiteralPath $wrongRecorder -Value 'Microsoft.Azure.PowerShell.Cmdlets.ElasticSan.Runtime.PipelineMock'
        try {
            $mockingPath = Get-Item -LiteralPath $wrongRecorder
            . (Join-Path $PSScriptRoot 'loadEnv.ps1')

            $mockingPath.FullName | Should -Not -Be $wrongRecorder
            $mockingPath.Name | Should -Be 'HttpPipelineMocking.ps1'
            Select-String -LiteralPath $mockingPath.FullName -Pattern 'Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PipelineMock' -Quiet | Should -Be $true
        }
        finally {
            $mockingPath = $previousPath
        }
    }

    It 'Loads the sleep helper when tests run directly through Pester' {
        $previousPlaybackMode = $env:AzPSAutorestTestPlaybackMode
        try {
            $TestMode = 'playback'
            . (Join-Path $PSScriptRoot 'loadEnv.ps1')
            Mock Start-Sleep {}

            Start-TestSleep -Seconds 10
            Assert-MockCalled Start-Sleep -Times 0 -Exactly -Scope It

            $TestMode = 'record'
            Start-TestSleep -Milliseconds 1
            Assert-MockCalled Start-Sleep -Times 1 -Exactly -Scope It -ParameterFilter { $Milliseconds -eq 1 }
        }
        finally {
            $env:AzPSAutorestTestPlaybackMode = $previousPlaybackMode
        }
    }

    It 'Binds a piped identity without prompting for named-resource parameters' {
        $previousPlaybackMode = $env:AzPSAutorestTestPlaybackMode
        try {
            $TestMode = 'playback'
            $PSDefaultParameterValues = @{'*:SubscriptionId' = 'stale-subscription'}
            . (Join-Path $PSScriptRoot 'loadEnv.ps1')
            $PSDefaultParameterValues.ContainsKey('*:SubscriptionId') | Should -Be $false
            $env:AzPSAutorestTestPlaybackMode | Should -Be 'true'

            $pipelineMock = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PipelineMock]::new(
                (Join-Path $TestDrive 'unused.Recording.json')
            )
            $pipelineMock.SetPlayback()
            $identity = [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareIdentity]@{
                Id = "/subscriptions/$($env.SubscriptionId)/resourceGroups/$($env.resourceGroup)/providers/Microsoft.FileShares/fileShares/pipeline-share-fixed01"
            }
            $identity | Update-AzFileShare -Tag @{test = 'pipeline'} -HttpPipelinePrepend $pipelineMock -WhatIf -ErrorAction Stop
        }
        finally {
            $env:AzPSAutorestTestPlaybackMode = $previousPlaybackMode
        }
    }

    It 'Reads the recorded subscription through the generated helper' {
        $previousPlaybackMode = $env:AzPSAutorestTestPlaybackMode
        try {
            $TestMode = 'playback'
            . (Join-Path $PSScriptRoot 'loadEnv.ps1')
            $helperPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'utils'
            $subscription = & (Join-Path $helperPath 'Get-SubscriptionIdTestSafe.ps1')
            $subscription | Should -Be $env.SubscriptionId
            $PSDefaultParameterValues.ContainsKey('*:SubscriptionId') | Should -Be $false
        }
        finally {
            $env:AzPSAutorestTestPlaybackMode = $previousPlaybackMode
        }
    }

    It 'Preserves playback mode when the subscription helper loads it without TestMode' {
        $previousPlaybackMode = $env:AzPSAutorestTestPlaybackMode
        $previousGlobalMode = Get-Variable -Name TestMode -Scope Global -ErrorAction SilentlyContinue
        try {
            Remove-Variable -Name TestMode -Scope Global -ErrorAction SilentlyContinue
            $env:AzPSAutorestTestPlaybackMode = 'true'
            $loader = Join-Path $PSScriptRoot 'loadEnv.ps1'
            $module = New-Module -Name FileSharePlaybackScope -ScriptBlock {
                function Get-FileSharePlaybackEnvironment {
                    param($Loader)
                    . $Loader
                    [PSCustomObject]@{Mode = $env:AzPSAutorestTestPlaybackMode; Subscription = $env.SubscriptionId}
                }
                Export-ModuleMember -Function Get-FileSharePlaybackEnvironment
            }
            $result = & $module { param($Path) Get-FileSharePlaybackEnvironment $Path } $loader
            $result.Mode | Should -Be 'true'
            $result.Subscription | Should -Not -BeNullOrEmpty
        }
        finally {
            if ($previousGlobalMode) {
                Set-Variable -Name TestMode -Scope Global -Value $previousGlobalMode.Value
            }
            $env:AzPSAutorestTestPlaybackMode = $previousPlaybackMode
        }
    }

    It 'Clears playback mode when switching to record or live' {
        $previousPlaybackMode = $env:AzPSAutorestTestPlaybackMode
        try {
            foreach ($mode in @('record', 'live')) {
                $env:AzPSAutorestTestPlaybackMode = 'true'
                $TestMode = $mode
                . (Join-Path $PSScriptRoot 'loadEnv.ps1')
                $env:AzPSAutorestTestPlaybackMode | Should -BeNullOrEmpty
                $PSDefaultParameterValues.ContainsKey('*:SubscriptionId') | Should -Be $false
            }
        }
        finally {
            $env:AzPSAutorestTestPlaybackMode = $previousPlaybackMode
        }
    }
}
