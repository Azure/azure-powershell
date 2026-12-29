---
external help file: Az.PostgreSqlFlexibleServer-help.xml
Module Name: Az.PostgreSqlFlexibleServer
online version: https://learn.microsoft.com/powershell/module/az.postgresqlflexibleserver/get-azpostgresqlflexibleservermaintenanceevent
schema: 2.0.0
---

# Get-AzPostgreSqlFlexibleServerMaintenanceEvent

## SYNOPSIS
Gets information about a maintenance event for a flexible server.

## SYNTAX

### List (Default)
```
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String[]>] [-MaintenanceStatus <String>] [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### GetViaIdentityFlexibleServer
```
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -Id <String>
 -FlexibleServerInputObject <IPostgreSqlFlexibleServerIdentity> [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### Get
```
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -Id <String> -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String[]>] [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### GetViaIdentity
```
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -InputObject <IPostgreSqlFlexibleServerIdentity>
 [-DefaultProfile <PSObject>] [<CommonParameters>]
```

## DESCRIPTION
Gets information about a maintenance event for a flexible server.

## EXAMPLES

### Example 1: List maintenance events for a flexible server
```powershell
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName exampleresourcegroup -ServerName exampleserver
```

```output
Name     SystemDataCreatedAt SystemDataCreatedBy SystemDataCreatedByType SystemDataLastModifiedAt SystemDataLastModifiedBy SystemDataLastModifiedByType ResourceGroupName
----     ------------------- ------------------- ----------------------- ------------------------ ------------------------ ---------------------------- -----------------
XXXX-111                                                                                                                                                exampleresourcegroup
```

Lists the maintenance events for the Azure Database for PostgreSQL flexible server 'exampleserver'.
Use the `-MaintenanceStatus` parameter to filter the events by status.

### Example 2: Get a specific maintenance event for a flexible server
```powershell
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName exampleresourcegroup -ServerName exampleserver -Id XXXX-111 | Format-List MaintenanceEventId, MaintenanceType, Status, OriginalStartTime, StartTime, EndTime, EstimatedDowntime, Deferrable, DeferralDeadline, LastUpdatedTime
```

```output
MaintenanceEventId : XXXX-111
MaintenanceType    : PlannedMaintenance
Status             : InProgress
OriginalStartTime  : 4/2/2026 7:23:00 AM
StartTime          : 4/2/2026 7:23:00 AM
EndTime            : 4/2/2026 8:23:00 AM
EstimatedDowntime  : PT3600S
Deferrable         : True
DeferralDeadline   : 4/16/2026 7:23:00 AM
LastUpdatedTime    : 4/1/2026 7:23:15 AM
```

Gets the maintenance event 'XXXX-111' for the Azure Database for PostgreSQL flexible server 'exampleserver' and shows its schedule and status.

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

### -FlexibleServerInputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity
Parameter Sets: GetViaIdentityFlexibleServer
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -Id
The name of the MaintenanceEventResource

```yaml
Type: System.String
Parameter Sets: GetViaIdentityFlexibleServer, Get
Aliases: MaintenanceEventId

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity
Parameter Sets: GetViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -MaintenanceStatus
Filter maintenance events by status.

```yaml
Type: System.String
Parameter Sets: List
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
Parameter Sets: List, Get
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ServerName
The name of the server.

```yaml
Type: System.String
Parameter Sets: List, Get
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
Parameter Sets: List, Get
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

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResource

## NOTES

## RELATED LINKS
