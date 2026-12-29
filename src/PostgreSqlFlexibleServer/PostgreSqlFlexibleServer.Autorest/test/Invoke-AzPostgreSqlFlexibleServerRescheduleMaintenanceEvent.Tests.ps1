if(($null -eq $TestName) -or ($TestName -contains 'Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent' {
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
    It 'RescheduleExpanded' -Skip:(-not $hasPendingEvent) {
        $postponeTo = $pendingEvent.StartTime.AddHours(1)
        $result = Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -ResourceGroupName $eventTarget.ResourceGroupName -ServerName $eventTarget.ServerName -MaintenanceEventId $pendingEvent.Name -PostponeToDateTime $postponeTo
        $result.MaintenanceEventId | Should -Be $pendingEvent.Name
        $result.AppliedNow | Should -BeFalse
    }

    It 'RescheduleViaIdentityExpanded' -Skip:(-not $hasPendingEvent) {
        $postponeTo = $pendingEvent.StartTime.AddHours(2)
        $result = Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -InputObject $pendingEvent -PostponeToDateTime $postponeTo
        $result.MaintenanceEventId | Should -Be $pendingEvent.Name
    }

    It 'RescheduleViaJsonString' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'RescheduleViaJsonFilePath' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'RescheduleViaIdentityFlexibleServerExpanded' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'RescheduleViaIdentityFlexibleServer' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'Reschedule' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }

    It 'RescheduleViaIdentity' -skip {
        { throw [System.NotImplementedException] } | Should -Not -Throw
    }
}
