$loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
if (-Not (Test-Path -Path $loadEnvPath)) {
    $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
}
. ($loadEnvPath)
$TestRecordingFile = Join-Path $PSScriptRoot 'PGFlexPhysicalBackupScenario.Recording.json'
$currentPath = $PSScriptRoot
while(-not $mockingPath) {
    $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
    $currentPath = Split-Path -Path $currentPath -Parent
}
. ($mockingPath | Select-Object -First 1).FullName

Describe 'PGFlexPhysicalBackupScenario' {
    It 'ConfigureProtectionWithPhysicalBackup' {
        $subId = $env.TestPGFlexPhysicalBackup.SubscriptionId
        $resourceGroupName = $env.TestPGFlexPhysicalBackup.ResourceGroupName
        $vaultName = $env.TestPGFlexPhysicalBackup.VaultName
        $policyName = $env.TestPGFlexPhysicalBackup.PolicyName
        $location = $env.TestPGFlexPhysicalBackup.Location
        $serverId = $env.TestPGFlexPhysicalBackup.ServerId
        $backupInstanceName = $env.TestPGFlexPhysicalBackup.BackupInstanceName

        $policy = Get-AzDataProtectionBackupPolicy -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -Name $policyName
        $policy | Should -Not -BeNullOrEmpty

        # A PGFlex server can be protected in only one vault; remove leftovers from an earlier failed run.
        $existingInstance = Get-AzDataProtectionBackupInstance -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName | Where-Object { $_.Property.DataSourceInfo.ResourceId -eq $serverId }
        if ($null -ne $existingInstance) {
            Remove-AzDataProtectionBackupInstance -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -Name $existingInstance[0].Name
        }

        $backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer -BackupSolutionType PhysicalBackup
        $backupInstance = Initialize-AzDataProtectionBackupInstance -DatasourceType AzureDatabaseForPGFlexServer -DatasourceLocation $location -PolicyId $policy.Id -DatasourceId $serverId -BackupConfiguration $backupConfig
        # Initialize generates a random name; pin it so the recorded request URIs replay.
        $backupInstance.BackupInstanceName = $backupInstanceName

        try {
            $validation = Test-AzDataProtectionBackupInstanceReadiness -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -BackupInstance $backupInstance.Property
            ($null -ne $validation) | Should Be $true

            $createdInstance = New-AzDataProtectionBackupInstance -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -BackupInstance $backupInstance
            $createdInstance.Name | Should Be $backupInstanceName

            $instance = Get-AzDataProtectionBackupInstance -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -Name $backupInstanceName
            $retryCount = 0
            while ($instance.Property.ProtectionStatus.Status -ne 'ProtectionConfigured' -and $retryCount -lt 30) {
                Start-TestSleep -Seconds 10
                $retryCount++
                $instance = Get-AzDataProtectionBackupInstance -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -Name $backupInstanceName
            }
            $instance.Property.ProtectionStatus.Status | Should Be 'ProtectionConfigured'
            $instance.Property.DataSourceInfo.ResourceId | Should Be $serverId

            $parametersList = $instance.Property.PolicyInfo.PolicyParameter.BackupDatasourceParametersList
            $parametersList.Count | Should Be 1
            $parametersList[0].ObjectType | Should Be 'PostgreSqlFlexibleServerBackupDatasourceParameters'
            $parametersList[0].BackupSolutionType | Should Be 'PhysicalBackup'
        }
        finally {
            Remove-AzDataProtectionBackupInstance -SubscriptionId $subId -ResourceGroupName $resourceGroupName -VaultName $vaultName -Name $backupInstanceName
        }
    }
}
