if(($null -eq $TestName) -or ($TestName -contains 'Update-AzPostgreSqlFlexibleServer'))
{
  $loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
  if (-Not (Test-Path -Path $loadEnvPath)) {
      $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
  }
  . ($loadEnvPath)
  $recordingPath = Join-Path $PSScriptRoot 'Update-AzPostgreSqlFlexibleServer.Recording.json'
  $TestRecordingFile = $recordingPath
  $currentPath = $PSScriptRoot
  while(-not $mockingPath) {
      $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
      $currentPath = Split-Path -Path $currentPath -Parent
  }
}

$updateServerTests = {
    BeforeAll {
        $serverTargets = @()
        for ($i = 1; $i -le 6; $i++) {
            $resourceGroupName = $env."ResourceGroupName$i"
            $serverName = $env."ServerName$i"
            if ($resourceGroupName -and $serverName) {
                $serverTargets += [ordered]@{
                    ResourceGroupName = $resourceGroupName
                    ServerName = $serverName
                    HighAvailabilityMode = $env."ServerHighAvailabilityMode$i"
                }
            }
        }

        $hasAllServers = $serverTargets.Count -eq 6
        $haTargets = @($serverTargets | Where-Object { $_.HighAvailabilityMode -eq 'SameZone' -or $_.HighAvailabilityMode -eq 'ZoneRedundant' })
        $hasHaServers = $haTargets.Count -gt 0

        function Wait-ServerReady {
            param(
                [Parameter(Mandatory = $true)]
                [string]$ResourceGroupName,

                [Parameter(Mandatory = $true)]
                [string]$ServerName,

                [int]$TimeoutSeconds = 1800,
                [int]$PollSeconds = 15
            )

            $timeoutAt = (Get-Date).AddSeconds($TimeoutSeconds)
            while ((Get-Date) -lt $timeoutAt) {
                $server = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $ResourceGroupName -Name $ServerName
                if ($server.State -eq 'Ready') {
                    return $server
                }

                Start-TestSleep -Seconds $PollSeconds
            }

            throw "Timed out waiting for server '$ServerName' in resource group '$ResourceGroupName' to reach Ready state."
        }

        function Ensure-ServerReady {
            param(
                [Parameter(Mandatory = $true)]
                [string]$ResourceGroupName,

                [Parameter(Mandatory = $true)]
                [string]$ServerName
            )

            $server = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $ResourceGroupName -Name $ServerName
            if ($server.State -eq 'Ready') {
                return $server
            }

            Start-AzPostgreSqlFlexibleServer -ResourceGroupName $ResourceGroupName -Name $ServerName | Out-Null
            return Wait-ServerReady -ResourceGroupName $ResourceGroupName -ServerName $ServerName
        }
    }

    It 'UpdateExpandedEnableStorageAutoGrowAllServers' -Skip:(-not $hasAllServers) {
        foreach ($target in $serverTargets) {
            Ensure-ServerReady -ResourceGroupName $target.ResourceGroupName -ServerName $target.ServerName | Out-Null

            $updatedServer = Update-AzPostgreSqlFlexibleServer `
                -ResourceGroupName $target.ResourceGroupName `
                -Name $target.ServerName `
                -StorageAutoGrow Enabled

            $updatedServer.StorageAutoGrow | Should -Be 'Enabled'

            $fetchedServer = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $target.ResourceGroupName -Name $target.ServerName
            $fetchedServer.StorageAutoGrow | Should -Be 'Enabled'
        }
    }

    It 'UpdateExpandedDisableStorageAutoGrowAllServers' -Skip:(-not $hasAllServers) {
        foreach ($target in $serverTargets) {
            Ensure-ServerReady -ResourceGroupName $target.ResourceGroupName -ServerName $target.ServerName | Out-Null

            $updatedServer = Update-AzPostgreSqlFlexibleServer `
                -ResourceGroupName $target.ResourceGroupName `
                -Name $target.ServerName `
                -StorageAutoGrow Disabled

            $updatedServer.StorageAutoGrow | Should -Be 'Disabled'

            $fetchedServer = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $target.ResourceGroupName -Name $target.ServerName
            $fetchedServer.StorageAutoGrow | Should -Be 'Disabled'
        }
    }

    It 'UpdateExpandedResetAdministratorLoginPasswordAllServers' -Skip:(-not $hasAllServers) {
        foreach ($target in $serverTargets) {
            Ensure-ServerReady -ResourceGroupName $target.ResourceGroupName -ServerName $target.ServerName | Out-Null

            $passwordText = '[Filtered]'
            if ($TestMode -ne 'playback') {
                $bytes = [byte[]]::new(24)
                $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
                try {
                    $random.GetBytes($bytes)
                } finally {
                    $random.Dispose()
                }
                $passwordText = 'Az1!' + [System.BitConverter]::ToString($bytes).Replace('-', '')
                if ($TestMode -eq 'record') {
                    $recordingSecrets.Add($passwordText)
                }
            }
            $newPassword = ConvertTo-SecureString $passwordText -AsPlainText -Force

            $updatedServer = Update-AzPostgreSqlFlexibleServer `
                -ResourceGroupName $target.ResourceGroupName `
                -Name $target.ServerName `
                -AdministratorLoginPassword $newPassword

            $updatedServer.Name | Should -Be $target.ServerName
        }
    }

    It 'UpdateExpandedSwitchHighAvailabilityModeShouldFailForAllHaServers' -Skip:(-not $hasHaServers) {
        foreach ($target in $haTargets) {
            $server = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $target.ResourceGroupName -Name $target.ServerName
            $currentMode = $server.HighAvailabilityMode
            $oppositeMode = if ($currentMode -eq 'SameZone') { 'ZoneRedundant' } else { 'SameZone' }

            {
                Update-AzPostgreSqlFlexibleServer `
                    -ResourceGroupName $target.ResourceGroupName `
                    -Name $target.ServerName `
                    -HighAvailabilityMode $oppositeMode `
                    -ErrorAction Stop
            } | Should -Throw

            $postAttemptServer = Get-AzPostgreSqlFlexibleServer -ResourceGroupName $target.ResourceGroupName -Name $target.ServerName
            $postAttemptServer.HighAvailabilityMode | Should -Be $currentMode
        }
    }
}

$recordingSecrets = $null
try {
    if (($null -eq $TestName) -or ($TestName -contains 'Update-AzPostgreSqlFlexibleServer')) {
        if ($TestMode -eq 'record') {
            # Keep raw captures out of the worktree until their credentials are redacted.
            $TestRecordingFile = (New-TemporaryFile -ErrorAction Stop).FullName
            $recordingSecrets = [System.Collections.Generic.List[string]]::new()
        }
        . ($mockingPath | Select-Object -First 1).FullName
    }
    Describe 'Update-AzPostgreSqlFlexibleServer' $updateServerTests
} finally {
    if ($null -ne $recordingSecrets -and (Test-Path -LiteralPath $TestRecordingFile)) {
        try {
            $recording = Get-Content -LiteralPath $TestRecordingFile -Raw
            if ($recording) {
                foreach ($secret in $recordingSecrets) {
                    $recording = $recording.Replace($secret, '[Filtered]')
                }
                foreach ($identifier in @($env.SubscriptionId, $env.Tenant)) {
                    if ($identifier) {
                        $recording = $recording.Replace($identifier, 'ffffffff-ffff-ffff-ffff-ffffffffffff')
                    }
                }
                Set-Content -LiteralPath $recordingPath -Value $recording -NoNewline -Encoding utf8 -ErrorAction Stop
            }
        } finally {
            Remove-Item -LiteralPath $TestRecordingFile -Force
        }
    }
}
