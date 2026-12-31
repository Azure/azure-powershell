if(($null -eq $TestName) -or ($TestName -contains 'Get-AzPostgreSqlFlexibleServerMaintenanceEvent'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $TestRecordingFile = Join-Path $PSScriptRoot 'Get-AzPostgreSqlFlexibleServerMaintenanceEvent.Recording.json'
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
  . ($mockingPath | Select-Object -First 1).FullName
}

Describe 'Get-AzPostgreSqlFlexibleServerMaintenanceEvent' {
    BeforeAll {
        $hasServers = $false
        $hasEvent = $false
        # Azure does not accept api-version 2026-10-01 for this resource type yet; these tests run once a recording exists.
        if ($TestMode -eq 'playback' -and -not (Test-Path -Path $TestRecordingFile)) {
            return
        }
        $serverTargets = @()
        for ($i = 1; $i -le 6; $i++) {
            if ($env."ResourceGroupName$i" -and $env."ServerName$i") {
                $serverTargets += [ordered]@{ ResourceGroupName = $env."ResourceGroupName$i"; ServerName = $env."ServerName$i" }
            }
        }
        $hasServers = $serverTargets.Count -gt 0

        $eventsByServer = @{}
        $sampleTarget = $null
        $sampleEvent = $null
        foreach ($target in $serverTargets) {
            $events = @(Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName $target.ResourceGroupName -ServerName $target.ServerName)
            $eventsByServer[$target.ServerName] = $events
            if (-not $sampleEvent -and $events.Count -gt 0) {
                $sampleTarget = $target
                $sampleEvent = $events[0]
            }
        }
        # Maintenance events are created by the platform, so new test servers may not have any.
        $hasEvent = $null -ne $sampleEvent
    }

    It 'List' -Skip:(-not $hasServers) {
        foreach ($target in $serverTargets) {
            foreach ($maintenanceEvent in $eventsByServer[$target.ServerName]) {
                $maintenanceEvent.Name | Should -Not -BeNullOrEmpty
                $maintenanceEvent.Id | Should -Match "/flexibleServers/$($target.ServerName)/maintenanceEvents/"
            }
        }
    }

    It 'Get' -Skip:(-not $hasEvent) {
        $maintenanceEvent = Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName $sampleTarget.ResourceGroupName -ServerName $sampleTarget.ServerName -Id $sampleEvent.Name
        $maintenanceEvent.Name | Should -Be $sampleEvent.Name
        $maintenanceEvent.Status | Should -Not -BeNullOrEmpty
    }

    It 'GetViaIdentityFlexibleServer' -Skip:(-not $hasEvent) {
        $server = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $sampleTarget.ResourceGroupName -Name $sampleTarget.ServerName
        $maintenanceEvent = Get-AzPostgreSqlFlexibleServerMaintenanceEvent -FlexibleServerInputObject $server -Id $sampleEvent.Name
        $maintenanceEvent.Name | Should -Be $sampleEvent.Name
    }

    It 'GetViaIdentity' -Skip:(-not $hasEvent) {
        $maintenanceEvent = Get-AzPostgreSqlFlexibleServerMaintenanceEvent -InputObject $sampleEvent
        $maintenanceEvent.Name | Should -Be $sampleEvent.Name
    }
}
