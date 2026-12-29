---
external help file: Az.PostgreSqlFlexibleServer-help.xml
Module Name: Az.PostgreSqlFlexibleServer
online version: https://learn.microsoft.com/powershell/module/az.postgresqlflexibleserver/new-azpostgresqlflexibleserver
schema: 2.0.0
---

# New-AzPostgreSqlFlexibleServer

## SYNOPSIS
Create a new server.

## SYNTAX

### CreateExpanded (Default)
```
New-AzPostgreSqlFlexibleServer -Name <String> -ResourceGroupName <String> [-SubscriptionId <String>]
 -Location <String> [-AdministratorLogin <String>] [-AdministratorLoginPassword <SecureString>]
 [-AuthConfigActiveDirectoryAuth <String>] [-AuthConfigPasswordAuth <String>] [-AuthConfigTenantId <String>]
 [-AvailabilityZone <String>] [-BackupGeoRedundantBackup <String>] [-BackupImmutableBackup <String>]
 [-BackupRetentionDay <Int32>] [-ClusterDefaultDatabaseName <String>] [-ClusterSize <Int32>]
 [-CreateMode <String>] [-DataEncryptionGeoBackupFederatedIdentityClientId <String>]
 [-DataEncryptionGeoBackupKeyUri <String>] [-DataEncryptionGeoBackupUserAssignedIdentityId <String>]
 [-DataEncryptionPrimaryFederatedIdentityClientId <String>] [-DataEncryptionPrimaryKeyUri <String>]
 [-DataEncryptionPrimaryUserAssignedIdentityId <String>] [-DataEncryptionType <String>]
 [-EnableSystemAssignedIdentity] [-FipsMode <String>] [-HighAvailabilityMode <String>]
 [-HighAvailabilityStandbyAvailabilityZone <String>] [-IdentityPrincipalId <String>]
 [-NetworkDelegatedSubnetResourceId <String>] [-NetworkPrivateDnsZoneArmResourceId <String>]
 [-NetworkPublicNetworkAccess <String>] [-PointInTimeUtc <DateTime>] [-ReplicationRole <String>]
 [-SkuName <String>] [-SkuTier <String>] [-SourceServerResourceId <String>] [-StorageAutoGrow <String>]
 [-StorageAutoGrowIncrementPercent <Int32>] [-StorageAutoGrowMaxThresholdMb <Int32>] [-StorageIop <Int32>]
 [-StorageSizeGb <Int32>] [-StorageThroughput <Int32>] [-StorageTier <String>] [-StorageType <String>]
 [-Tag <Hashtable>] [-UserAssignedIdentity <String[]>] [-Version <String>] [-DefaultProfile <PSObject>]
 [-AsJob] [-NoWait] [-WhatIf] [-Confirm] [-AcquirePolicyToken]
 [-ChangeReference <String>] [<CommonParameters>]
```

### CreateViaJsonFilePath
```
New-AzPostgreSqlFlexibleServer -Name <String> -ResourceGroupName <String> [-SubscriptionId <String>]
 -JsonFilePath <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

### CreateViaJsonString
```
New-AzPostgreSqlFlexibleServer -Name <String> -ResourceGroupName <String> [-SubscriptionId <String>]
 -JsonString <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

## DESCRIPTION
Create a new server.

## EXAMPLES

### Example 1: Create a new flexible server
```powershell
$exampleAdministratorPassword = Read-Host "Enter admin password" -AsSecureString
New-AzPostgreSqlFlexibleServer -SubscriptionId aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e -ResourceGroupName example-resource-group -Name example-server -Location example-location -AdministratorLogin example-administrator-login -AdministratorLoginPassword $exampleAdministratorPassword -AuthConfigPasswordAuth Enabled -AuthConfigActiveDirectoryAuth Disabled -AvailabilityZone 2 -BackupGeoRedundantBackup Disabled -HighAvailabilityMode Enabled -Version 18 -SkuTier GeneralPurpose -SkuName Standard_D2ads_v5 -StorageSizeGb 32 -CreateMode Create
```

```output
AdministratorLogin                            : example-administrator-login
AdministratorLoginPassword                    : 
AuthConfigActiveDirectoryAuth                 : Disabled
AuthConfigPasswordAuth                        : Enabled
AuthConfigTenantId                            : 
AvailabilityZone                              : 2
BackupEarliestRestoreDate                     : 
BackupGeoRedundantBackup                      : Disabled
BackupRetentionDay                            : 7
Capacity                                      : 6
ClusterDefaultDatabaseName                    : 
ClusterSize                                   : 
CreateMode                                    : 
DataEncryptionGeoBackupEncryptionKeyStatus    : 
DataEncryptionGeoBackupKeyUri                 : 
DataEncryptionGeoBackupUserAssignedIdentityId : 
DataEncryptionPrimaryEncryptionKeyStatus      : 
DataEncryptionPrimaryKeyUri                   : 
DataEncryptionPrimaryUserAssignedIdentityId   : 
DataEncryptionType                            : SystemManaged
FullyQualifiedDomainName                      : example-server.postgres.database.azure.com
HighAvailabilityMode                          : Disabled
HighAvailabilityStandbyAvailabilityZone       : 
HighAvailabilityState                         : NotEnabled
Id                                            : /subscriptions/aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e/resourceGroups/example-resource-group/providers/Microsoft.DBforPostgreSQL/flexibleServers/example-server
IdentityPrincipalId                           : 
IdentityTenantId                              : 
IdentityType                                  : 
IdentityUserAssignedIdentity                  : {
                                                }
Location                                      : example-location
MaintenanceWindowCustomWindow                 : Disabled
MaintenanceWindowDayOfWeek                    : 0
MaintenanceWindowStartHour                    : 0
MaintenanceWindowStartMinute                  : 0
MinorVersion                                  : 9
Name                                          : example-server
NetworkDelegatedSubnetResourceId              : 
NetworkPrivateDnsZoneArmResourceId            : 
NetworkPublicNetworkAccess                    : Enabled
PointInTimeUtc                                : 
PrivateEndpointConnection                     : {}
ReplicaCapacity                               : 6
ReplicaPromoteMode                            : 
ReplicaPromoteOption                          : 
ReplicaReplicationState                       : 
ReplicaRole                                   : Primary
ReplicationRole                               : Primary
ResourceGroupName                             : example-resource-group
SkuName                                       : Standard_D2ads_v5
SkuTier                                       : GeneralPurpose
SourceServerResourceId                        : 
State                                         : Ready
StorageAutoGrow                               : Disabled
StorageIop                                    : 120
StorageSizeGb                                 : 32
StorageThroughput                             : 
StorageTier                                   : P4
StorageType                                   : 
SystemDataCreatedAt                           : 3/22/2026 11:50:44 AM
SystemDataCreatedBy                           : 
SystemDataCreatedByType                       : 
SystemDataLastModifiedAt                      : 
SystemDataLastModifiedBy                      : 
SystemDataLastModifiedByType                  : 
Tag                                           : {
                                                }
Type                                          : Microsoft.DBforPostgreSQL/flexibleServers
Version                                       : 18
```

Creates a new Azure Database for PostgreSQL flexible server with a specific configuration.
If subscription is not passed explicitly, it's taken from default context.

### Example 2: Create a new flexible server elastic cluster
```powershell
$exampleAdministratorPassword = Read-Host "Enter admin password" -AsSecureString
New-AzPostgreSqlFlexibleServer -SubscriptionId aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e -ResourceGroupName example-resource-group -Name example-server -Location example-location -AdministratorLogin example-administrator-login -AdministratorLoginPassword $exampleAdministratorPassword -AuthConfigPasswordAuth Enabled -AuthConfigActiveDirectoryAuth Disabled -AvailabilityZone 2 -BackupGeoRedundantBackup Disabled -HighAvailabilityMode Enabled -Version 18 -SkuTier GeneralPurpose -SkuName Standard_D2ads_v5 -StorageSizeGb 32 -ClusterSize 2 -ClusterDefaultDatabaseName example-default-database -CreateMode Create
```

```output
AdministratorLogin                            : example-administrator-login
AdministratorLoginPassword                    : 
AuthConfigActiveDirectoryAuth                 : Disabled
AuthConfigPasswordAuth                        : Enabled
AuthConfigTenantId                            : 
AvailabilityZone                              : 2
BackupEarliestRestoreDate                     : 
BackupGeoRedundantBackup                      : Disabled
BackupRetentionDay                            : 7
Capacity                                      : 6
ClusterDefaultDatabaseName                    : example-default-database
ClusterSize                                   : 2
CreateMode                                    : 
DataEncryptionGeoBackupEncryptionKeyStatus    : 
DataEncryptionGeoBackupKeyUri                 : 
DataEncryptionGeoBackupUserAssignedIdentityId : 
DataEncryptionPrimaryEncryptionKeyStatus      : 
DataEncryptionPrimaryKeyUri                   : 
DataEncryptionPrimaryUserAssignedIdentityId   : 
DataEncryptionType                            : SystemManaged
FullyQualifiedDomainName                      : example-server.postgres.database.azure.com
HighAvailabilityMode                          : Disabled
HighAvailabilityStandbyAvailabilityZone       : 
HighAvailabilityState                         : NotEnabled
Id                                            : /subscriptions/aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e/resourceGroups/example-resource-group/providers/Microsoft.DBforPostgreSQL/flexibleServers/example-server
IdentityPrincipalId                           : 
IdentityTenantId                              : 
IdentityType                                  : 
IdentityUserAssignedIdentity                  : {
                                                }
Location                                      : example-location
MaintenanceWindowCustomWindow                 : Disabled
MaintenanceWindowDayOfWeek                    : 0
MaintenanceWindowStartHour                    : 0
MaintenanceWindowStartMinute                  : 0
MinorVersion                                  : 9
Name                                          : example-server
NetworkDelegatedSubnetResourceId              : 
NetworkPrivateDnsZoneArmResourceId            : 
NetworkPublicNetworkAccess                    : Enabled
PointInTimeUtc                                : 
PrivateEndpointConnection                     : {}
ReplicaCapacity                               : 6
ReplicaPromoteMode                            : 
ReplicaPromoteOption                          : 
ReplicaReplicationState                       : 
ReplicaRole                                   : Primary
ReplicationRole                               : Primary
ResourceGroupName                             : example-resource-group
SkuName                                       : Standard_D2ads_v5
SkuTier                                       : GeneralPurpose
SourceServerResourceId                        : 
State                                         : Ready
StorageAutoGrow                               : Disabled
StorageIop                                    : 120
StorageSizeGb                                 : 32
StorageThroughput                             : 
StorageTier                                   : P4
StorageType                                   : 
SystemDataCreatedAt                           : 3/22/2026 11:50:44 AM
SystemDataCreatedBy                           : 
SystemDataCreatedByType                       : 
SystemDataLastModifiedAt                      : 
SystemDataLastModifiedBy                      : 
SystemDataLastModifiedByType                  : 
Tag                                           : {
                                                }
Type                                          : Microsoft.DBforPostgreSQL/flexibleServers
Version                                       : 18
```

Creates a new Azure Database for PostgreSQL flexible server elastic cluster with a specific configuration.
If subscription is not passed explicitly, it's taken from default context.

### Example 3: Restore a backup of an existing flexible server onto a new flexible server
```powershell
$exampleAdministratorPassword = Read-Host "Enter admin password" -AsSecureString
New-AzPostgreSqlFlexibleServer -SubscriptionId aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e -ResourceGroupName example-resource-group -Name example-server -Location example-location -AdministratorLogin example-administrator-login -AdministratorLoginPassword $exampleAdministratorPassword -AuthConfigPasswordAuth Enabled -AuthConfigActiveDirectoryAuth Disabled -AvailabilityZone 2 -BackupGeoRedundantBackup Disabled -HighAvailabilityMode Enabled -Version 18 -SkuTier GeneralPurpose -SkuName Standard_D2ads_v5 -StorageSizeGb 32 -PointInTimeUtc 2026-05-23T00:00:00.000Z -SourceServerResourceId /subscriptions/aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e/resourceGroups/example-resource-group/providers/Microsoft.DBforPostgreSQL/flexibleServers/example-restore-server -CreateMode PointInTimeRestore
```

```output
AdministratorLogin                            : example-administrator-login
AdministratorLoginPassword                    : 
AuthConfigActiveDirectoryAuth                 : Disabled
AuthConfigPasswordAuth                        : Enabled
AuthConfigTenantId                            : 
AvailabilityZone                              : 2
BackupEarliestRestoreDate                     : 
BackupGeoRedundantBackup                      : Disabled
BackupRetentionDay                            : 7
Capacity                                      : 6
ClusterDefaultDatabaseName                    : 
ClusterSize                                   : 
CreateMode                                    : 
DataEncryptionGeoBackupEncryptionKeyStatus    : 
DataEncryptionGeoBackupKeyUri                 : 
DataEncryptionGeoBackupUserAssignedIdentityId : 
DataEncryptionPrimaryEncryptionKeyStatus      : 
DataEncryptionPrimaryKeyUri                   : 
DataEncryptionPrimaryUserAssignedIdentityId   : 
DataEncryptionType                            : SystemManaged
FullyQualifiedDomainName                      : example-restore-server.postgres.database.azure.com
HighAvailabilityMode                          : Disabled
HighAvailabilityStandbyAvailabilityZone       : 
HighAvailabilityState                         : NotEnabled
Id                                            : /subscriptions/aaaa0a0a-bb1b-cc2c-dd3d-eeeeee4e4e4e/resourceGroups/example-resource-group/providers/Microsoft.DBforPostgreSQL/flexibleServers/example-restore-server
IdentityPrincipalId                           : 
IdentityTenantId                              : 
IdentityType                                  : 
IdentityUserAssignedIdentity                  : {
                                                }
Location                                      : example-location
MaintenanceWindowCustomWindow                 : Disabled
MaintenanceWindowDayOfWeek                    : 0
MaintenanceWindowStartHour                    : 0
MaintenanceWindowStartMinute                  : 0
MinorVersion                                  : 9
Name                                          : example-restore-server
NetworkDelegatedSubnetResourceId              : 
NetworkPrivateDnsZoneArmResourceId            : 
NetworkPublicNetworkAccess                    : Enabled
PointInTimeUtc                                : 
PrivateEndpointConnection                     : {}
ReplicaCapacity                               : 6
ReplicaPromoteMode                            : 
ReplicaPromoteOption                          : 
ReplicaReplicationState                       : 
ReplicaRole                                   : Primary
ReplicationRole                               : Primary
ResourceGroupName                             : example-resource-group
SkuName                                       : Standard_D2ads_v5
SkuTier                                       : GeneralPurpose
SourceServerResourceId                        : 
State                                         : Ready
StorageAutoGrow                               : Disabled
StorageIop                                    : 120
StorageSizeGb                                 : 32
StorageThroughput                             : 
StorageTier                                   : P4
StorageType                                   : 
SystemDataCreatedAt                           : 3/22/2026 11:50:44 AM
SystemDataCreatedBy                           : 
SystemDataCreatedByType                       : 
SystemDataLastModifiedAt                      : 
SystemDataLastModifiedBy                      : 
SystemDataLastModifiedByType                  : 
Tag                                           : {
                                                }
Type                                          : Microsoft.DBforPostgreSQL/flexibleServers
Version                                       : 18
```

Restores a backup of an existing Azure Database for PostgreSQL flexible server onto a new server with its own specific configuration.
If subscription is not passed explicitly, it's taken from default context.

## PARAMETERS

### -AcquirePolicyToken
Acquire an Azure Policy token automatically for this resource operation.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AdministratorLogin
Name of the login designated as the first password based administrator assigned to your instance of PostgreSQL.
Must be specified the first time that you enable password based authentication on a server.
Once set to a given value, it cannot be changed for the rest of the life of a server.
If you disable password based authentication on a server which had it enabled, this password based role isn't deleted.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AdministratorLoginPassword
Password assigned to the administrator login.
As long as password authentication is enabled, this password can be changed at any time.

```yaml
Type: System.Security.SecureString
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AsJob
Run the command as a job

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AuthConfigActiveDirectoryAuth
Indicates if the server supports Microsoft Entra authentication.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AuthConfigPasswordAuth
Indicates if the server supports password based authentication.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AuthConfigTenantId
Identifier of the tenant of the delegated resource.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -AvailabilityZone
Availability zone of a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -BackupGeoRedundantBackup
Indicates if the server is configured to create geographically redundant backups.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -BackupImmutableBackup
Indicates if the server is configured to create immutable backups.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -BackupRetentionDay
Backup retention days for the server.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ChangeReference
The change reference resource ID for this resource operation.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ClusterDefaultDatabaseName
Default database name for the elastic cluster.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ClusterSize
Number of nodes assigned to the elastic cluster.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -CreateMode
Creation mode of a new server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionGeoBackupFederatedIdentityClientId
Client id of multi-tenant Microsoft Entra application for when it is configured to support geographically redundant backups.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionGeoBackupKeyUri
Identifier of the user assigned managed identity used to access the key in Azure Key Vault for data encryption of the geographically redundant storage associated to a server that is configured to support geographically redundant backups.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionGeoBackupUserAssignedIdentityId
Identifier of the user assigned managed identity used to access the key in Azure Key Vault for data encryption of the geographically redundant storage associated to a server that is configured to support geographically redundant backups.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionPrimaryFederatedIdentityClientId
Client id of multi-tenant Microsoft Entra application.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionPrimaryKeyUri
URI of the key in Azure Key Vault used for data encryption of the primary storage associated to a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionPrimaryUserAssignedIdentityId
Identifier of the user assigned managed identity used to access the key in Azure Key Vault for data encryption of the primary storage associated to a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DataEncryptionType
Data encryption type used by a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -DefaultProfile
The DefaultProfile parameter is not functional.
Use the SubscriptionId parameter when available if executing the cmdlet against a different subscription.

```yaml
Type: System.Management.Automation.PSObject
Parameter Sets: (All)
Aliases: AzureRMContext, AzureCredential

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -EnableSystemAssignedIdentity
Determines whether to enable a system-assigned identity for the resource.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -FipsMode
Indicates if FIPS (Federal Information Processing Standards) mode is enabled on the server.
If not specified on create, it defaults to Disabled.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -HighAvailabilityMode
High availability mode for a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -HighAvailabilityStandbyAvailabilityZone
Availability zone associated to the standby server created when high availability is set to SameZone or ZoneRedundant.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -IdentityPrincipalId
Identifier of the object of the service principal associated to the user assigned managed identity.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Create operation

```yaml
Type: System.String
Parameter Sets: CreateViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Create operation

```yaml
Type: System.String
Parameter Sets: CreateViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Location
The geo-location where the resource lives

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Name
The name of the server.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases: ServerName

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NetworkDelegatedSubnetResourceId
Resource identifier of the delegated subnet.
Required during creation of a new server, in case you want the server to be integrated into your own virtual network.
For an update operation, you only have to provide this property if you want to change the value assigned for the private DNS zone.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NetworkPrivateDnsZoneArmResourceId
Identifier of the private DNS zone.
Required during creation of a new server, in case you want the server to be integrated into your own virtual network.
For an update operation, you only have to provide this property if you want to change the value assigned for the private DNS zone.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NetworkPublicNetworkAccess
Indicates if public network access is enabled or not.
This is only supported for servers that are not integrated into a virtual network which is owned and provided by customer when server is deployed.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NoWait
Run the command asynchronously

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -PointInTimeUtc
Creation time (in ISO8601 format) of the backup which you want to restore in the new server.
It's required when 'createMode' is 'PointInTimeRestore', 'GeoRestore', or 'ReviveDropped'.

```yaml
Type: System.DateTime
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ReplicationRole
Role of the server in a replication set.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ResourceGroupName
The name of the resource group.
The name is case insensitive.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SkuName
Name by which is known a given compute size assigned to a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SkuTier
Tier of the compute assigned to a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SourceServerResourceId
Identifier of the server to be used as the source of the new server.
Required when 'createMode' is 'PointInTimeRestore', 'GeoRestore', 'Replica', or 'ReviveDropped'.
This property is returned only when the target server is a read replica.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageAutoGrow
Flag to enable or disable the automatic growth of storage size of a server when available space is nearing zero and conditions allow for automatically growing storage size.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageAutoGrowIncrementPercent
Storage autogrow increment as a percentage of the current allocated storage size.
This value is not an absolute size increment or a utilization threshold.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageAutoGrowMaxThresholdMb
Maximum allocated storage size to which storage autogrow may grow, in MB.
This value is not a disk-utilization trigger threshold and must be at least the effective current or requested storage size.
Storage conversion uses 1 GB = 1,024 MB.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageIop
Maximum IOPS supported for storage.
Required when type of storage is PremiumV2_LRS or UltraSSD_LRS.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageSizeGb
Size of storage assigned to a server.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageThroughput
Maximum throughput supported for storage.
Required when type of storage is PremiumV2_LRS or UltraSSD_LRS.

```yaml
Type: System.Int32
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageTier
Storage tier of a server.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageType
Type of storage assigned to a server.
Allowed values are Premium_LRS, PremiumV2_LRS, or UltraSSD_LRS.
If not specified, it defaults to Premium_LRS.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SubscriptionId
The ID of the target subscription.
The value must be an UUID.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
Accept pipeline input: False
Accept wildcard characters: False
```

### -Tag
Resource tags.

```yaml
Type: System.Collections.Hashtable
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -UserAssignedIdentity
The array of user assigned identities associated with the resource.
The elements in array will be ARM resource ids in the form: '/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}/providers/Microsoft.ManagedIdentity/userAssignedIdentities/{identityName}.'

```yaml
Type: System.String[]
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Version
Major version of PostgreSQL database engine.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Confirm
Prompts you for confirmation before running the cmdlet.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases: cf

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -WhatIf
Shows what would happen if the cmdlet runs.
The cmdlet is not run.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: (All)
Aliases: wi

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IServer

## NOTES

## RELATED LINKS
