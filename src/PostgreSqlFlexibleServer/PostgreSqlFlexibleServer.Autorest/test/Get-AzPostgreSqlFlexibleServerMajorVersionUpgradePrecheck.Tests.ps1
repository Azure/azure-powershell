if(($null -eq $TestName) -or ($TestName -contains 'Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck' {
    BeforeAll {
        $hasServer = $false
        # Azure does not accept api-version 2026-10-01 for this resource type yet; these tests run once a recording exists.
        if ($TestMode -eq 'playback' -and -not (Test-Path -Path $TestRecordingFile)) {
            return
        }
        $resourceGroupName = $env.ResourceGroupName5
        $serverName = $env.ServerName5
        $hasServer = $resourceGroupName -and $serverName
        if ($hasServer) {
            $server = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $resourceGroupName -Name $serverName
            # Run a precheck first so this file does not depend on the Start tests, which run later.
            $started = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $resourceGroupName -ServerName $serverName -TargetVersion '18'
            $precheckId = $started.Name
        }
    }

    It 'List' -Skip:(-not $hasServer) {
        $prechecks = @(Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $resourceGroupName -ServerName $serverName)
        $prechecks.Count | Should -BeGreaterOrEqual 1
        $prechecks.Name | Should -Contain $precheckId
    }

    It 'Get' -Skip:(-not $hasServer) {
        $precheck = Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $resourceGroupName -ServerName $serverName -PrecheckValidationId $precheckId
        $precheck.Name | Should -Be $precheckId
        $precheck.TargetVersion | Should -Be '18'
        $precheck.Status | Should -Not -BeNullOrEmpty
    }

    It 'GetViaIdentityFlexibleServer' -Skip:(-not $hasServer) {
        $precheck = Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -FlexibleServerInputObject $server -PrecheckValidationId $precheckId
        $precheck.Name | Should -Be $precheckId
    }

    It 'GetViaIdentity' -Skip:(-not $hasServer) {
        $byName = Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $resourceGroupName -ServerName $serverName -PrecheckValidationId $precheckId
        $precheck = Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -InputObject $byName
        $precheck.Name | Should -Be $precheckId
        $precheck.Id | Should -Be $byName.Id
    }
}
