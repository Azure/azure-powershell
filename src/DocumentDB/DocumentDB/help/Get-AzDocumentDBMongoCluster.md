---
external help file: Az.DocumentDB-help.xml
Module Name: Az.DocumentDB
online version: https://learn.microsoft.com/powershell/module/az.documentdb/get-azdocumentdbmongocluster
schema: 2.0.0
---

# Get-AzDocumentDBMongoCluster

## SYNOPSIS
Gets information about a DocumentDB cluster.

## SYNTAX

### List1 (Default)
```
Get-AzDocumentDBMongoCluster [-SubscriptionId <String[]>] [-DefaultProfile <PSObject>] [<CommonParameters>]
```

### Get
```
Get-AzDocumentDBMongoCluster -Name <String> -ResourceGroupName <String> [-SubscriptionId <String[]>]
 [-DefaultProfile <PSObject>] [<CommonParameters>]
```

### GetViaIdentity
```
Get-AzDocumentDBMongoCluster -InputObject <IDocumentDbIdentity> [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### List
```
Get-AzDocumentDBMongoCluster -ResourceGroupName <String> [-SubscriptionId <String[]>]
 [-DefaultProfile <PSObject>] [<CommonParameters>]
```

## DESCRIPTION
Gets information about a DocumentDB cluster.

Inspect `ServiceManagedFailoverMode` on the returned cluster for its service-managed
automatic-failover configuration. Known values are `Enabled` and `Disabled`. The field
is optional and has no declared default; an absent value must not be treated as `Disabled`.

## EXAMPLES

### Example 1: Get a mongo cluster
```powershell
Get-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup
```

```output
Name        Location ProvisioningState
----        -------- -----------------
myCluster   eastus2  Succeeded
```

Get a single mongo cluster by name.

### Example 2: List the mongo clusters in a resource group
```powershell
Get-AzDocumentDBMongoCluster -ResourceGroupName myResourceGroup
```

```output
Name         Location ProvisioningState
----         -------- -----------------
myCluster    eastus2  Succeeded
otherCluster westus2  Succeeded
```

List all mongo clusters in a resource group.

### Example 3: List the mongo clusters in a subscription
```powershell
Get-AzDocumentDBMongoCluster
```

```output
Name         Location ProvisioningState
----         -------- -----------------
myCluster    eastus2  Succeeded
otherCluster westus2  Succeeded
```

List all mongo clusters in the current subscription.

### Example 4: Inspect the configured automatic-failover mode
```powershell
Get-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup |
    Select-Object Name, ServiceManagedFailoverMode
```

Inspect the automatic-failover configuration returned for a cluster. An absent mode is
not evidence that automatic failover is disabled. The setting does not report replica
readiness, confirm a completed failover, or guarantee that writes cannot be lost.

## PARAMETERS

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

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models.IDocumentDbIdentity
Parameter Sets: GetViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -Name
The name of the DocumentDB cluster.

```yaml
Type: System.String
Parameter Sets: Get
Aliases: MongoClusterName

Required: True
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
Parameter Sets: Get, List
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SubscriptionId
The ID of the target subscription.
The value must be an UUID.

```yaml
Type: System.String[]
Parameter Sets: Get, List, List1
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models.IDocumentDbIdentity

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models.IMongoCluster

## NOTES

An absent automatic-failover mode must not be interpreted as `Disabled`; the October
Preview service API declares no default for that setting. A configured mode is not
confirmation that a failover occurred or that a replica is ready.

Automatic regional failover is separate from high availability and manual `Planned` or
`Forced` promotion. Writes not yet replicated to the cross-region replica can be lost
during automatic failover.

## RELATED LINKS
