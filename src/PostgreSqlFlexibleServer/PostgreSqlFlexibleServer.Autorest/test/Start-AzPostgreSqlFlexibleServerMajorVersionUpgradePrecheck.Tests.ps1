if(($null -eq $TestName) -or ($TestName -contains 'Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck' {
    BeforeAll {
        $hasServers = $false
        # Azure does not accept api-version 2026-10-01 for this resource type yet; these tests run once a recording exists.
        if ($TestMode -eq 'playback' -and -not (Test-Path -Path $TestRecordingFile)) {
            return
        }
        function Wait-ServerReady {
            param(
                [Parameter(Mandatory = $true)][string]$ResourceGroupName,
                [Parameter(Mandatory = $true)][string]$ServerName
            )

            $timeoutAt = (Get-Date).AddMinutes(30)
            $startRequested = $false
            while ($true) {
                $server = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $ResourceGroupName -Name $ServerName
                if ($server.State -eq 'Ready') {
                    return $server
                }

                if ($server.State -eq 'Stopped' -and -not $startRequested) {
                    Start-AzPostgreSqlFlexibleServer -ResourceGroupName $ResourceGroupName -Name $ServerName | Out-Null
                    $startRequested = $true
                    continue
                }

                if ((Get-Date) -gt $timeoutAt) {
                    throw "Timed out waiting for server '$ServerName' in resource group '$ResourceGroupName' to reach Ready state."
                }

                Start-TestSleep -Seconds 15
            }
        }

        # Servers 1, 3 and 5 use Premium_LRS storage and run PostgreSQL 13, 15 and 17.
        $hasServers = $env.ResourceGroupName1 -and $env.ServerName1 -and $env.ResourceGroupName3 -and $env.ServerName3 -and $env.ResourceGroupName5 -and $env.ServerName5
        if ($hasServers) {
            $server1 = Wait-ServerReady -ResourceGroupName $env.ResourceGroupName1 -ServerName $env.ServerName1
            $server3 = Wait-ServerReady -ResourceGroupName $env.ResourceGroupName3 -ServerName $env.ServerName3
            $server5 = Wait-ServerReady -ResourceGroupName $env.ResourceGroupName5 -ServerName $env.ServerName5
        }
    }

    It 'StartExpanded' -Skip:(-not $hasServers) {
        $result = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $env.ResourceGroupName1 -ServerName $env.ServerName1 -TargetVersion '17'
        $result | Should -Not -BeNullOrEmpty
        $result.Name | Should -Not -BeNullOrEmpty
        $result.Status | Should -Not -BeNullOrEmpty
    }

    It 'StartViaJsonString' -Skip:(-not $hasServers) {
        $json = @{ targetVersion = '17' } | ConvertTo-Json
        $result = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $env.ResourceGroupName3 -ServerName $env.ServerName3 -JsonString $json
        $result.Name | Should -Not -BeNullOrEmpty
        $result.Status | Should -Not -BeNullOrEmpty
    }

    It 'StartViaJsonFilePath' -Skip:(-not $hasServers) {
        $jsonFilePath = Join-Path $TestDrive 'precheck.json'
        @{ targetVersion = '18' } | ConvertTo-Json | Set-Content -Path $jsonFilePath
        $result = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $env.ResourceGroupName5 -ServerName $env.ServerName5 -JsonFilePath $jsonFilePath
        $result.Name | Should -Not -BeNullOrEmpty
        $result.Status | Should -Not -BeNullOrEmpty
    }

    It 'Start' -Skip:(-not $hasServers) {
        $result = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName $env.ResourceGroupName1 -ServerName $env.ServerName1 -Body @{ TargetVersion = '18' }
        $result.Name | Should -Not -BeNullOrEmpty
        $result.Status | Should -Not -BeNullOrEmpty
    }

    It 'StartViaIdentityExpanded' -Skip:(-not $hasServers) {
        $result = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -InputObject $server3 -TargetVersion '18'
        $result.Name | Should -Not -BeNullOrEmpty
        $result.Status | Should -Not -BeNullOrEmpty
    }

    It 'StartViaIdentity' -Skip:(-not $hasServers) {
        $result = Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -InputObject $server1 -Body @{ TargetVersion = '16' }
        $result.Name | Should -Not -BeNullOrEmpty
        $result.Status | Should -Not -BeNullOrEmpty
    }
}
