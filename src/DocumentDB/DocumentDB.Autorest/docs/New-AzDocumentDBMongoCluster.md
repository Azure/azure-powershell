---
external help file: Az.DocumentDB-help.xml
Module Name: Az.DocumentDB
online version: https://learn.microsoft.com/powershell/module/az.documentdb/new-azdocumentdbmongocluster
schema: 2.0.0
---

# New-AzDocumentDBMongoCluster

## SYNOPSIS
Create a DocumentDB cluster.
create overwrites all properties for the resource.
To change selected settings, use `Update-AzDocumentDBMongoCluster`.

## SYNTAX

### CreateExpanded (Default)
```
New-AzDocumentDBMongoCluster -Name <String> -ResourceGroupName <String> -Location <String>
 [-SubscriptionId <String>] [-AdministratorPassword <SecureString>] [-AdministratorUserName <String>]
 [-AuthConfigAllowedMode <String[]>] [-ComputeTier <String>] [-CreateMode <String>]
 [-CustomerManagedKeyEncryptionKeyUrl <String>] [-DataApiMode <String>] [-EnableSystemAssignedIdentity]
 [-HighAvailabilityTargetMode <String>] [-KeyEncryptionKeyIdentityType <String>]
 [-KeyEncryptionKeyIdentityUserAssignedIdentityResourceId <String>] [-NetworkBypassMode <String>]
 [-PreviewFeature <String[]>] [-PublicNetworkAccess <String>] [-ReplicaParameterSourceLocation <String>]
 [-ReplicaParameterSourceResourceId <String>] [-RestoreParameterPointInTimeUtc <DateTime>]
 [-RestoreParameterSourceResourceId <String>] [-ServerVersion <String>] [-ServiceManagedFailoverMode <String>]
 [-ShardingShardCount <Int32>] [-StorageSizeGb <Int64>] [-StorageType <String>] [-Tag <Hashtable>]
 [-UserAssignedIdentity <String[]>] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### CreateViaJsonFilePath
```
New-AzDocumentDBMongoCluster -Name <String> -ResourceGroupName <String> -JsonFilePath <String>
 [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### CreateViaJsonString
```
New-AzDocumentDBMongoCluster -Name <String> -ResourceGroupName <String> -JsonString <String>
 [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

## DESCRIPTION
Create a DocumentDB cluster.
create overwrites all properties for the resource.
To change selected settings, use `Update-AzDocumentDBMongoCluster`.

Use `-ServiceManagedFailoverMode` to configure service-managed automatic failover to a
cross-region replica during a regional outage. Known values are `Enabled` and `Disabled`.
The parameter is optional and has no declared default; omitting it does not explicitly
select `Disabled`.

`Enabled` allows the service to automatically promote a cross-region replica when it
detects a regional outage on the primary cluster. Writes not yet replicated to that
replica can be lost. `Disabled` means the service does not automatically promote a
cross-region replica during a regional outage.

This setting is separate from `-HighAvailabilityTargetMode` and from the manual `Planned`
or `Forced` promotion options used by `Switch-AzDocumentDBMongoCluster`.

## EXAMPLES

### Example 1: Create a mongo cluster
```powershell
$password = Read-Host -Prompt 'Enter the administrator password' -AsSecureString
New-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup -Location eastus2 `
    -AdministratorUserName testadmin -AdministratorPassword $password `
    -ComputeTier M30 -StorageSizeGb 128 -StorageType PremiumSSD `
    -ShardingShardCount 1 -HighAvailabilityTargetMode Disabled
```

```output
Name        Location ProvisioningState
----        -------- -----------------
myCluster   eastus2  Succeeded
```

Create a mongo cluster with native authentication, an M30 compute tier, 128 GB of
PremiumSSD storage, a single shard, and high availability disabled.

### Example 2: Create a mongo cluster with Microsoft Entra authentication and additional properties
```powershell
$password = Read-Host -Prompt 'Enter the administrator password' -AsSecureString
New-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup -Location eastus2 `
    -AdministratorUserName testadmin -AdministratorPassword $password `
    -ComputeTier M30 -StorageSizeGb 128 -StorageType PremiumSSD `
    -ShardingShardCount 1 -HighAvailabilityTargetMode Disabled `
    -ServerVersion 7.0 -PublicNetworkAccess Enabled `
    -AuthConfigAllowedMode NativeAuth,MicrosoftEntraID -Tag @{ env = 'prod'; team = 'cli' }
```

```output
Name        Location ProvisioningState
----        -------- -----------------
myCluster   eastus2  Succeeded
```

Create a mongo cluster that allows both native and Microsoft Entra ID authentication,
pins the server version, enables public network access, and applies resource tags.

### Example 3: Request automatic failover when creating a cluster
```powershell
$password = Read-Host -Prompt 'Enter the administrator password' -AsSecureString
New-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup `
    -Location eastus2 -AdministratorUserName testadmin -AdministratorPassword $password `
    -ComputeTier M30 -StorageSizeGb 128 -StorageType PremiumSSD `
    -ShardingShardCount 1 -ServiceManagedFailoverMode Enabled
```

Request service-managed automatic failover when creating a cluster. Choose a location
and cluster configuration supported by the service. This setting is separate from high
availability and does not request an immediate manual promotion. During automatic
promotion of a cross-region replica, writes that have not yet replicated can be lost.

## PARAMETERS

### -AdministratorPassword
The administrator password.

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

### -AdministratorUserName
The administrator user name.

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

### -AuthConfigAllowedMode
Allowed authentication modes for data access on the cluster.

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

### -ComputeTier
The compute tier to assign to the cluster, where each tier maps to a virtual-core and memory size.
Example values: 'M30', 'M40'.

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

### -CreateMode
The mode to create a DocumentDB cluster.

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

### -CustomerManagedKeyEncryptionKeyUrl
The URI of the key vault key used for encryption.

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

### -DataApiMode
The mode to indicate whether the Mongo Data API is enabled for a cluster.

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

### -HighAvailabilityTargetMode
The target high availability mode requested for the cluster.
High availability is separate from service-managed automatic regional failover.
Use `-ServiceManagedFailoverMode` to configure the latter.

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

### -KeyEncryptionKeyIdentityType
The type of identity.
Only 'UserAssignedIdentity' is supported.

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

### -KeyEncryptionKeyIdentityUserAssignedIdentityResourceId
The user assigned identity resource id.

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
The name of the DocumentDB cluster.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases: MongoClusterName

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NetworkBypassMode
The network bypass mode for the cluster.
Setting to 'AzureCosmosDB' allows the Azure Cosmos DB service to bypass network restrictions.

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

### -PreviewFeature
List of private endpoint connections.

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

### -PublicNetworkAccess
Whether or not public endpoint access is allowed for this DocumentDB cluster.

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

### -ReplicaParameterSourceLocation
The location of the source cluster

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

### -ReplicaParameterSourceResourceId
The id of the replication source cluster.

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

### -RestoreParameterPointInTimeUtc
UTC point in time to restore a DocumentDB cluster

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

### -RestoreParameterSourceResourceId
Resource ID to locate the source cluster to restore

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

### -ServerVersion
The Mongo DB server version.
Defaults to the latest available version if not specified.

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

### -ServiceManagedFailoverMode
Configures service-managed automatic failover to a cross-region replica during a regional
outage. Known values are Enabled and Disabled.

Enabled allows the service to automatically promote a cross-region replica when it detects a
regional outage on the primary cluster. Writes not yet replicated to that replica can be
lost. Disabled means the service does not automatically promote a cross-region replica
during a regional outage.

This parameter is optional and has no declared default. Omitting it does not explicitly
select Disabled.

This setting is separate from HighAvailabilityTargetMode and from the manual Planned or
Forced promotion options used by Switch-AzDocumentDBMongoCluster.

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

### -ShardingShardCount
Number of shards to provision on the cluster.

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
The size of the data disk assigned to each server.

```yaml
Type: System.Int64
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -StorageType
The type of storage to provision the cluster servers with.
Defaults to 'PremiumSSDv2' when omitted during cluster creation.
Omitting this property during an update leaves the storage type unchanged.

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

### Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models.IMongoCluster

## NOTES

Automatic-failover configuration does not promise a recovery time, successful promotion,
or zero data loss. An omitted setting is not an explicit disable request, and passing
null is not a documented way to reset the setting.

## RELATED LINKS
