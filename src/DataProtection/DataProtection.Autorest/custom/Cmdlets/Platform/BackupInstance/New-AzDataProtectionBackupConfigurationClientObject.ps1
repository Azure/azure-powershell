
function New-AzDataProtectionBackupConfigurationClientObject{
    [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.ModelCmdletAttribute()]
	[OutputType('PSObject')]
    [CmdletBinding(PositionalBinding=$false)]
    [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Description('Creates new backup configuration object')]

    param(
        [Parameter(Mandatory, HelpMessage='Datasource Type')]
        [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Support.DatasourceTypes]
        [ValidateSet('AzureKubernetesService', 'AzureBlob', 'AzureDataLakeStorage', 'AzureElasticSAN', 'AzureDatabaseForPGFlexServer')]
        ${DatasourceType},
        
        [Parameter(Mandatory=$false, HelpMessage='List of resource types to be excluded from backup')]
        [System.String[]]
        ${ExcludedResourceType},

        [Parameter(Mandatory=$false, HelpMessage='List of resource types to be included for backup')]
        [System.String[]]
        ${IncludedResourceType},

        [Parameter(Mandatory=$false, HelpMessage='List of namespaces to be excluded from backup')]
        [System.String[]]
        ${ExcludedNamespace},

        [Parameter(Mandatory=$false, HelpMessage='List of namespaces to be included for backup')]
        [System.String[]]
        ${IncludedNamespace},

        [Parameter(Mandatory=$false, HelpMessage='List of labels for internal filtering for backup')]
        [System.String[]]
        ${LabelSelector},

        [Parameter(Mandatory=$false, HelpMessage='Boolean parameter to decide whether snapshot volumes are included for backup. By default this is taken as true.')]        
        [Nullable[System.Boolean]]
        ${SnapshotVolume},

        [Parameter(Mandatory=$false, HelpMessage='Boolean parameter to decide whether cluster scope resources are included for backup. By default this is taken as true.')]        
        [Nullable[System.Boolean]]
        ${IncludeClusterScopeResource},

        [Parameter(Mandatory=$false, HelpMessage='Hook reference to be executed during backup.')]
        [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.NamespacedNameResource[]]
        ${BackupHookReference},
        
        [Parameter(Mandatory=$false, HelpMessage='List of containers to be backed up inside the VaultStore. Use this parameter for DatasourceType AzureBlob.')]
        [System.String[]]
        ${VaultedBackupContainer},
        
        [Parameter(Mandatory=$false, HelpMessage='Switch parameter to include all containers to be backed up inside the VaultStore. Use this parameter for DatasourceType AzureBlob.')]
        [Switch]
        ${IncludeAllContainer},
        
        [Parameter(Mandatory=$false, HelpMessage='Storage account where the Datasource is present. Use this parameter for DatasourceType AzureBlob.')]
        [System.String]
        ${StorageAccountName},
        
        [Parameter(Mandatory=$false, HelpMessage='Storage account resource group name where the Datasource is present. Use this parameter for DatasourceType AzureBlob.')]
        [System.String]
        ${StorageAccountResourceGroupName},

        [Parameter(Mandatory=$false, HelpMessage='Switch parameter to enable auto-protection. When enabled, new containers matching the rules will be automatically protected. Use this parameter for DatasourceType AzureBlob or AzureDataLakeStorage.')]
        [Switch]
        ${AutoProtection},

        [Parameter(Mandatory=$false, HelpMessage='List of auto-protection exclusion rules. Each rule is a BlobBackupAutoProtectionRule object specifying container name prefix patterns to exclude. Use this parameter along with -AutoProtection.')]
        [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.IBlobBackupAutoProtectionRule[]]
        ${AutoProtectionExclusionRule},

        [Parameter(Mandatory=$false, HelpMessage='List of resource selectors (volume names) to be backed up. Use this parameter for DatasourceType AzureElasticSAN. The service currently supports exactly one volume per backup instance.')]
        [System.String[]]
        ${ResourceSelector},

        [Parameter(Mandatory=$false, HelpMessage='Type of backup to be taken, LogicalBackup or PhysicalBackup. Use this parameter for DatasourceType AzureDatabaseForPGFlexServer.')]
        [ValidateSet('LogicalBackup', 'PhysicalBackup')]
        [System.String]
        ${BackupSolutionType}
    )

    process {        
        # need to have parameter validation when this command supports another DatasourceType           
        $dataSourceParam = $null

        if(-not [System.String]::IsNullOrEmpty($BackupSolutionType) -and $DatasourceType.ToString() -ne "AzureDatabaseForPGFlexServer"){
            throw "BackupSolutionType is only supported for DatasourceType AzureDatabaseForPGFlexServer."
        }

        if($DatasourceType.ToString() -eq "AzureKubernetesService"){

            # parameter validation
            if($VaultedBackupContainer -ne $null -or $IncludeAllContainer){
                $message = "Invalid parameter VaultedBackupContainer or IncludeAllContainer for given DatasourceType."
                throw $message
            }

            $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.KubernetesClusterBackupDatasourceParameters]::new()
            $dataSourceParam.ObjectType = "KubernetesClusterBackupDatasourceParameters"
        
            $dataSourceParam.ExcludedResourceType = $ExcludedResourceType
            $dataSourceParam.IncludedResourceType = $IncludedResourceType
            $dataSourceParam.ExcludedNamespace = $ExcludedNamespace
            $dataSourceParam.IncludedNamespace = $IncludedNamespace
            $dataSourceParam.LabelSelector = $LabelSelector
            $dataSourceParam.BackupHookReference = $BackupHookReference

            if ($SnapshotVolume -ne $null) {
                $dataSourceParam.SnapshotVolume = $SnapshotVolume
            }
            else{
                $dataSourceParam.SnapshotVolume = $true
            }

            if($IncludeClusterScopeResource -ne $null){
                $dataSourceParam.IncludeClusterScopeResource = $IncludeClusterScopeResource
            }
            else{
                $dataSourceParam.IncludeClusterScopeResource = $true        
            }
        }

        if($DatasourceType.ToString() -eq "AzureBlob" -or $DatasourceType.ToString() -eq "AzureDataLakeStorage"){
            $dataSourceParam = $null

            if($AutoProtection){
                # auto-protection: mutually exclusive with container-based params
                if($VaultedBackupContainer -ne $null -or $IncludeAllContainer){
                    $message = "VaultedBackupContainer and IncludeAllContainer parameters cannot be used with AutoProtection."
                    throw $message
                }

                if($DatasourceType.ToString() -eq "AzureBlob"){
                    $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.BlobBackupDatasourceParametersForAutoProtection]::new()
                    $dataSourceParam.ObjectType = "BlobBackupDatasourceParametersForAutoProtection"
                }
                elseif($DatasourceType.ToString() -eq "AzureDataLakeStorage"){
                    $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.AdlsBlobBackupDatasourceParametersForAutoProtection]::new()
                    $dataSourceParam.ObjectType = "AdlsBlobBackupDatasourceParametersForAutoProtection"
                }

                $dataSourceParam.AutoProtectionSettingEnabled = $true
                $dataSourceParam.AutoProtectionSettingObjectType = "BlobBackupRuleBasedAutoProtectionSettings"

                if($AutoProtectionExclusionRule -ne $null){
                    $dataSourceParam.AutoProtectionSettingRule = $AutoProtectionExclusionRule
                }
            }
            else{
                if($AutoProtectionExclusionRule -ne $null){
                    $message = "AutoProtectionExclusionRule parameter can only be used with -AutoProtection switch."
                    throw $message
                }

                if($DatasourceType.ToString() -eq "AzureBlob"){ 
                    $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.BlobBackupDatasourceParameters]::new()
                    $dataSourceParam.ObjectType = "BlobBackupDatasourceParameters"
                } 
                elseif($DatasourceType.ToString() -eq "AzureDataLakeStorage"){
                    $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.AdlsBlobBackupDatasourceParameters]::new()
                    $dataSourceParam.ObjectType = "AdlsBlobBackupDatasourceParameters"
                }
            
                if($VaultedBackupContainer -ne $null){
                    # exclude containers which start with $ except $web, $root
                    $unsupportedContainers = $VaultedBackupContainer | Where-Object { $_ -like '$*' -and $_ -ne "`$root" -and $_ -ne "`$web"}
                    if($unsupportedContainers.Count -gt 0){
                        $message = "Following containers are not allowed for configure protection with $($DatasourceType.ToString()) - $unsupportedContainers. Please remove them and proceed."
                        throw $message
                    }

                    $dataSourceParam.ContainersList = $VaultedBackupContainer
                }
                elseif($IncludeAllContainer){
                    if($StorageAccountName -eq $null -or $StorageAccountResourceGroupName -eq $null){
                        $message = "Please input StorageAccountName and StorageAccountResourceGroupName parameters for fetching all vaulted containers."
                        throw $message
                    }

                    CheckStorageModuleDependency
                    $storageAccount = Get-AzStorageAccount -ResourceGroupName $StorageAccountResourceGroupName -Name $StorageAccountName 
                    $containers = Get-AzStorageContainer -Context $storageAccount.Context

                    # exclude containers which start with $ except $web, $root
                    $allContainers = $containers.Name | Where-Object { -not($_ -like '$*' -and $_ -ne "`$root" -and $_ -ne "`$web")}
                    $dataSourceParam.ContainersList = $allContainers
                }
                elseif($ExcludedResourceType -ne $null -or $IncludedResourceType -ne $null -or $ExcludedNamespace -ne $null -or $IncludedNamespace -ne $null -or $LabelSelector -ne $null -or $SnapshotVolume -ne $null -or $IncludeClusterScopeResource -ne $null){
                    $message = "Invalid parameters ExcludedResourceType, IncludedResourceType, ExcludedNamespace, IncludedNamespace, LabelSelector, SnapshotVolume, IncludeClusterScopeResource for given DatasourceType."
                    throw $message
                }
                else {
                     $message = "Please input VaultedBackupContainer or IncludeAllContainer parameters for given workload type."
                     throw $message
                }
            }
        }

        if($DatasourceType.ToString() -eq "AzureElasticSAN"){

            # reject parameters that belong to other datasource types
            if($ExcludedResourceType -ne $null -or $IncludedResourceType -ne $null -or $ExcludedNamespace -ne $null -or $IncludedNamespace -ne $null -or $LabelSelector -ne $null -or $SnapshotVolume -ne $null -or $IncludeClusterScopeResource -ne $null -or $BackupHookReference -ne $null -or $VaultedBackupContainer -ne $null -or $IncludeAllContainer -or $AutoProtection -or $AutoProtectionExclusionRule -ne $null){
                $message = "Invalid parameters for DatasourceType AzureElasticSAN. Only ResourceSelector is supported."
                throw $message
            }

            if($ResourceSelector -eq $null -or $ResourceSelector.Count -eq 0){
                $message = "Please input parameter ResourceSelector for DatasourceType AzureElasticSAN."
                throw $message
            }

            # Current eSAN service supports protecting exactly one volume per backup instance.
            # The payload remains a list for forward compatibility when multi-volume support ships.
            if($ResourceSelector.Count -ne 1){
                $message = "DatasourceType AzureElasticSAN currently supports exactly one volume per backup instance. Please provide a single entry in ResourceSelector."
                throw $message
            }

            $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.GenericBackupDatasourceParameters]::new()
            $dataSourceParam.ObjectType = "GenericBackupDatasourceParameters"
            $dataSourceParam.ResourceSelector = $ResourceSelector
        }
        elseif($ResourceSelector -ne $null){
            throw "ResourceSelector is only supported for DatasourceType AzureElasticSAN."
        }

        if($DatasourceType.ToString() -eq "AzureDatabaseForPGFlexServer"){

            # reject parameters that belong to other datasource types
            if($ExcludedResourceType -ne $null -or $IncludedResourceType -ne $null -or $ExcludedNamespace -ne $null -or $IncludedNamespace -ne $null -or $LabelSelector -ne $null -or $SnapshotVolume -ne $null -or $IncludeClusterScopeResource -ne $null -or $BackupHookReference -ne $null -or $VaultedBackupContainer -ne $null -or $IncludeAllContainer -or $StorageAccountName -or $StorageAccountResourceGroupName -or $AutoProtection -or $AutoProtectionExclusionRule -ne $null){
                $message = "Invalid parameters for DatasourceType AzureDatabaseForPGFlexServer. Only BackupSolutionType is supported."
                throw $message
            }

            if([System.String]::IsNullOrEmpty($BackupSolutionType)){
                $message = "Please input parameter BackupSolutionType for DatasourceType AzureDatabaseForPGFlexServer."
                throw $message
            }

            $dataSourceParam = [Microsoft.Azure.PowerShell.Cmdlets.DataProtection.Models.PostgreSqlFlexibleServerBackupDatasourceParameters]::new()
            $dataSourceParam.ObjectType = "PostgreSqlFlexibleServerBackupDatasourceParameters"
            $dataSourceParam.BackupSolutionType = $BackupSolutionType
        }

        $dataSourceParam
    }
}