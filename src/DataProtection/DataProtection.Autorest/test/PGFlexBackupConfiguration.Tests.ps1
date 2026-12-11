$loadEnvPath = Join-Path $PSScriptRoot 'loadEnv.ps1'
if (-Not (Test-Path -Path $loadEnvPath)) {
    $loadEnvPath = Join-Path $PSScriptRoot '..\loadEnv.ps1'
}
. ($loadEnvPath)
$TestRecordingFile = Join-Path $PSScriptRoot 'PGFlexBackupConfiguration.Recording.json'
$currentPath = $PSScriptRoot
while(-not $mockingPath) {
    $mockingPath = Get-ChildItem -Path $currentPath -Recurse -Include 'HttpPipelineMocking.ps1' -File
    $currentPath = Split-Path -Path $currentPath -Parent
}
. ($mockingPath | Select-Object -First 1).FullName

Describe 'PGFlexBackupConfiguration' {

    It 'BackupConfigPhysicalBackup' {
        $backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer -BackupSolutionType PhysicalBackup

        ($backupConfig -ne $null) | Should Be $true
        $backupConfig.ObjectType | Should Be "PostgreSqlFlexibleServerBackupDatasourceParameters"
        $backupConfig.BackupSolutionType | Should Be "PhysicalBackup"
    }

    It 'BackupConfigLogicalBackup' {
        $backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer -BackupSolutionType LogicalBackup

        $backupConfig.ObjectType | Should Be "PostgreSqlFlexibleServerBackupDatasourceParameters"
        $backupConfig.BackupSolutionType | Should Be "LogicalBackup"
    }

    It 'BackupConfigThrowsWhenBackupSolutionTypeMissing' {
        { New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer } | Should -Throw "BackupSolutionType"
    }

    It 'BackupConfigThrowsWhenForeignParametersSupplied' {
        { New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer -BackupSolutionType PhysicalBackup -IncludedNamespace @("ns1") } | Should -Throw "Invalid parameters"
    }

    It 'BackupConfigThrowsWhenBackupSolutionTypeSuppliedForAnotherDatasourceType' {
        { New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureKubernetesService -BackupSolutionType PhysicalBackup } | Should -Throw "only supported for DatasourceType AzureDatabaseForPGFlexServer"
    }

    It 'InitializeBackupInstanceWithPhysicalBackupConfig' {
        $policyId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.DataProtection/backupVaults/vault/backupPolicies/policy"
        $datasourceId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.DBforPostgreSQL/flexibleServers/server"
        $backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer -BackupSolutionType PhysicalBackup

        $backupInstance = Initialize-AzDataProtectionBackupInstance -DatasourceType AzureDatabaseForPGFlexServer -DatasourceLocation eastus -PolicyId $policyId -DatasourceId $datasourceId -BackupConfiguration $backupConfig

        $parametersList = $backupInstance.Property.PolicyInfo.PolicyParameter.BackupDatasourceParametersList
        $parametersList.Count | Should Be 1
        $parametersList[0].ObjectType | Should Be "PostgreSqlFlexibleServerBackupDatasourceParameters"
        $parametersList[0].BackupSolutionType | Should Be "PhysicalBackup"

        $json = $backupInstance.ToJsonString() | ConvertFrom-Json
        $json.properties.policyInfo.policyParameters.backupDatasourceParametersList[0].objectType | Should Be "PostgreSqlFlexibleServerBackupDatasourceParameters"
        $json.properties.policyInfo.policyParameters.backupDatasourceParametersList[0].backupSolutionType | Should Be "PhysicalBackup"
    }

    It 'InitializeBackupInstanceWithoutBackupConfigRemainsSupported' {
        $policyId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.DataProtection/backupVaults/vault/backupPolicies/policy"
        $datasourceId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.DBforPostgreSQL/flexibleServers/server"

        $backupInstance = Initialize-AzDataProtectionBackupInstance -DatasourceType AzureDatabaseForPGFlexServer -DatasourceLocation eastus -PolicyId $policyId -DatasourceId $datasourceId

        $json = $backupInstance.ToJsonString() | ConvertFrom-Json
        $json.properties.policyInfo.policyId | Should Be $policyId
        ($null -eq $json.properties.policyInfo.policyParameters) | Should Be $true
    }
}
