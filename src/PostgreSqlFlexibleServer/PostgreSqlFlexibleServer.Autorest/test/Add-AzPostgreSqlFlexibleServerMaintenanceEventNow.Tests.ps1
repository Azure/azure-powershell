if(($null -eq $TestName) -or ($TestName -contains 'Add-AzPostgreSqlFlexibleServerMaintenanceEventNow'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Add-AzPostgreSqlFlexibleServerMaintenanceEventNow.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Add-AzPostgreSqlFlexibleServerMaintenanceEventNow' {
    BeforeAll {
        $hasPendingEvent = $false
        # Azure does not accept api-version 2026-10-01 for this resource type yet; these tests run once a recording exists.
        if ($TestMode -eq 'playback' -and -not (Test-Path -Path $TestRecordingFile)) {
            return
        }
        # Maintenance events are created by the platform, so these tests run only when a test server has a pending deferrable event.
        $eventTarget = $null
        $pendingEvent = $null
        for ($i = 1; $i -le 6 -and -not $pendingEvent; $i++) {
            $resourceGroupName = $env."ResourceGroupName$i"
            $serverName = $env."ServerName$i"
            if (-not $resourceGroupName -or -not $serverName) {
                continue
            }

            $events = @(Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName $resourceGroupName -ServerName $serverName)
            $pendingEvent = $events | Where-Object { $_.Deferrable -and $_.DeferralDeadline -and $_.StartTime -and ($_.DeferralDeadline -gt $_.StartTime) } | Select-Object -First 1
            if ($pendingEvent) {
                $eventTarget = [ordered]@{ ResourceGroupName = $resourceGroupName; ServerName = $serverName }
            }
        }
        $hasPendingEvent = $null -ne $pendingEvent
    }
    It 'Apply' -Skip:(-not $hasPendingEvent) {
        $result = Add-AzPostgreSqlFlexibleServerMaintenanceEventNow -ResourceGroupName $eventTarget.ResourceGroupName -ServerName $eventTarget.ServerName -MaintenanceEventId $pendingEvent.Name
        $result.MaintenanceEventId | Should -Be $pendingEvent.Name
        $result.AppliedNow | Should -BeTrue
    }

    It 'ApplyViaIdentityFlexibleServer' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'ApplyViaIdentity' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }
}
