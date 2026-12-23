### Example 1: Create a BackupConfiguration for configuring protection with AzureKubernetesService
```powershell
$backupConfig = New-AzDataProtectionBackupConfigurationClientObject -SnapshotVolume $true -IncludeClusterScopeResource $true -DatasourceType AzureKubernetesService -LabelSelector "key=val","foo=bar" -ExcludedNamespace "excludeNS1","excludeNS2" -BackupHookReference @(@{name='bkphookname';namespace='default'},@{name='bkphookname1';namespace='hrweb'})
```

```output
ObjectType                                  ExcludedNamespace        ExcludedResourceType IncludeClusterScopeResource IncludedNamespace IncludedResourceType LabelSelector      SnapshotVolume
----------                                  -----------------        -------------------- --------------------------- ----------------- -------------------- -------------      --------------
KubernetesClusterBackupDatasourceParameters {excludeNS1, excludeNS2}                      True                                                               {key=val, foo=bar} True
```

This command can be used to create a backup configuration client object used for configuring backup for a Kubernetes cluster. BackupHookReferences is a list of references to BackupHooks that should be executed before and after the backup is executed.

### Example 2: Create a BackupConfiguration to select specific containers for configuring vaulted backups for AzureBlob. 
```powershell
$storageAccount = Get-AzStorageAccount -ResourceGroupName $resourceGroupName -Name $storageAccountName 
$containers=Get-AzStorageContainer -Context $storageAccount.Context        
$backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureBlob -VaultedBackupContainer $containers.Name[1,3,4]
```

```output
ObjectType                     ContainersList
----------                     --------------
BlobBackupDatasourceParameters {conabb, conwxy, conzzz}
```

This command can be used to create a backup configuration client object used for configuring backup for vaulted Blob backup containers.

### Example 3: Create a BackupConfiguration for enabling auto-protection for AzureBlob.
```powershell
$backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureBlob -AutoProtection
```

```output
ObjectType                                          AutoProtectionSettingEnabled AutoProtectionSettingObjectType
----------                                          --------------------------- ------------------------------
BlobBackupDatasourceParametersForAutoProtection      True                        BlobBackupRuleBasedAutoProtectionSettings
```

This command creates a backup configuration client object with auto-protection enabled for Azure Blob. When auto-protection is enabled, new containers will be automatically protected without requiring manual configuration.

### Example 4: Create a BackupConfiguration for enabling auto-protection for AzureDataLakeStorage with exclusion rules.
```powershell
$rule = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.BlobBackupAutoProtectionRule]::new()
$rule.ObjectType = "BlobBackupAutoProtectionRule"
$rule.Pattern = "logs-"
$backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDataLakeStorage -AutoProtection -AutoProtectionExclusionRule @($rule)
```

```output
ObjectType                                              AutoProtectionSettingEnabled AutoProtectionSettingObjectType
----------                                              --------------------------- ------------------------------
AdlsBlobBackupDatasourceParametersForAutoProtection      True                        BlobBackupRuleBasedAutoProtectionSettings
```

This command creates a backup configuration client object with auto-protection enabled for Azure Data Lake Storage. The exclusion rule excludes containers whose names match the prefix "logs-" from auto-protection.

### Example 5: Create a BackupConfiguration for configuring protection with AzureElasticSAN
```powershell
$backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureElasticSAN -ResourceSelector @("volume001")
```

```output
ObjectType                          ResourceSelector
----------                          ----------------
GenericBackupDatasourceParameters   {volume001}
```

This command creates a backup configuration client object for configuring backup of an Azure Elastic SAN volume group. The service currently supports protecting exactly one volume per backup instance, so ResourceSelector must contain a single volume name.

### Example 6: Create a BackupConfiguration for configuring physical backup for AzureDatabaseForPGFlexServer.
```powershell
$backupConfig = New-AzDataProtectionBackupConfigurationClientObject -DatasourceType AzureDatabaseForPGFlexServer -BackupSolutionType PhysicalBackup
```

```output
ObjectType                                         BackupSolutionType
----------                                         ------------------
PostgreSqlFlexibleServerBackupDatasourceParameters PhysicalBackup
```

This command creates a backup configuration client object that selects physical backup for an Azure Database for PostgreSQL flexible server. Pass it to Initialize-AzDataProtectionBackupInstance with the -BackupConfiguration parameter.
