---
external help file:
Module Name: Az.PostgreSqlFlexibleServer
online version: https://learn.microsoft.com/powershell/module/az.postgresqlflexibleserver/invoke-azpostgresqlflexibleserverreschedulemaintenanceevent
schema: 2.0.0
---

# Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent

## SYNOPSIS
Reschedules a maintenance event to a new date and time.

## SYNTAX

### RescheduleExpanded (Default)
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -MaintenanceEventId <String>
 -ResourceGroupName <String> -ServerName <String> -PostponeToDateTime <DateTime> [-SubscriptionId <String>]
 [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### Reschedule
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -MaintenanceEventId <String>
 -ResourceGroupName <String> -ServerName <String> -Body <IMaintenanceEventRescheduleRequest>
 [-SubscriptionId <String>] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### RescheduleViaIdentity
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -InputObject <IPostgreSqlFlexibleServerIdentity>
 -Body <IMaintenanceEventRescheduleRequest> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm]
 [-WhatIf] [<CommonParameters>]
```

### RescheduleViaIdentityExpanded
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -InputObject <IPostgreSqlFlexibleServerIdentity>
 -PostponeToDateTime <DateTime> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### RescheduleViaIdentityFlexibleServer
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent
 -FlexibleServerInputObject <IPostgreSqlFlexibleServerIdentity> -MaintenanceEventId <String>
 -Body <IMaintenanceEventRescheduleRequest> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm]
 [-WhatIf] [<CommonParameters>]
```

### RescheduleViaIdentityFlexibleServerExpanded
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent
 -FlexibleServerInputObject <IPostgreSqlFlexibleServerIdentity> -MaintenanceEventId <String>
 -PostponeToDateTime <DateTime> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf]
 [<CommonParameters>]
```

### RescheduleViaJsonFilePath
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -MaintenanceEventId <String>
 -ResourceGroupName <String> -ServerName <String> -JsonFilePath <String> [-SubscriptionId <String>]
 [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf] [<CommonParameters>]
```

### RescheduleViaJsonString
```
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -MaintenanceEventId <String>
 -ResourceGroupName <String> -ServerName <String> -JsonString <String> [-SubscriptionId <String>]
 [-DefaultProfile <PSObject>] [-AsJob] [-NoWait] [-Confirm] [-WhatIf] [<CommonParameters>]
```

## DESCRIPTION
Reschedules a maintenance event to a new date and time.

## EXAMPLES

### Example 1: Reschedule a maintenance event to a new date and time
```powershell
Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -ResourceGroupName exampleresourcegroup -ServerName exampleserver -MaintenanceEventId XXXX-111 -PostponeToDateTime "2026-04-10T10:00:00Z"
```

```output
AppliedNow LastUpdatedTime      MaintenanceEventId PlannedEndTime        PlannedStartTime      ServerId                                                                                                                                         Status
---------- ---------------      ------------------ --------------        ----------------      --------                                                                                                                                         ------
False      4/7/2026 12:00:00 PM XXXX-111           4/10/2026 10:05:00 AM 4/10/2026 10:00:00 AM /subscriptions/ffffffff-ffff-ffff-ffff-ffffffffffff/resourceGroups/exampleresourcegroup/providers/Microsoft.DBforPostgreSQL/flexibleServers/exampleserver Accepted
```

Postpones the maintenance event 'XXXX-111' on the Azure Database for PostgreSQL flexible server 'exampleserver' so that it starts on April 10, 2026 at 10:00 UTC.

### Example 2: Reschedule a maintenance event using pipeline input
```powershell
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName exampleresourcegroup -ServerName exampleserver -Id XXXX-111 | Invoke-AzPostgreSqlFlexibleServerRescheduleMaintenanceEvent -PostponeToDateTime "2026-04-10T10:00:00Z"
```

```output
AppliedNow LastUpdatedTime      MaintenanceEventId PlannedEndTime        PlannedStartTime      ServerId                                                                                                                                         Status
---------- ---------------      ------------------ --------------        ----------------      --------                                                                                                                                         ------
False      4/7/2026 12:00:00 PM XXXX-111           4/10/2026 10:05:00 AM 4/10/2026 10:00:00 AM /subscriptions/ffffffff-ffff-ffff-ffff-ffffffffffff/resourceGroups/exampleresourcegroup/providers/Microsoft.DBforPostgreSQL/flexibleServers/exampleserver Accepted
```

Gets the maintenance event 'XXXX-111' and pipes it to the cmdlet to postpone it to April 10, 2026 at 10:00 UTC.

## PARAMETERS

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

### -Body
Parameters to reschedule a maintenance event.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventRescheduleRequest
Parameter Sets: Reschedule, RescheduleViaIdentity, RescheduleViaIdentityFlexibleServer
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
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

### -FlexibleServerInputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity
Parameter Sets: RescheduleViaIdentityFlexibleServer, RescheduleViaIdentityFlexibleServerExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity
Parameter Sets: RescheduleViaIdentity, RescheduleViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Reschedule operation

```yaml
Type: System.String
Parameter Sets: RescheduleViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Reschedule operation

```yaml
Type: System.String
Parameter Sets: RescheduleViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -MaintenanceEventId
The name of the MaintenanceEventResource

```yaml
Type: System.String
Parameter Sets: Reschedule, RescheduleExpanded, RescheduleViaIdentityFlexibleServer, RescheduleViaIdentityFlexibleServerExpanded, RescheduleViaJsonFilePath, RescheduleViaJsonString
Aliases:

Required: True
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

### -PostponeToDateTime
New start time in RFC3339 format.

```yaml
Type: System.DateTime
Parameter Sets: RescheduleExpanded, RescheduleViaIdentityExpanded, RescheduleViaIdentityFlexibleServerExpanded
Aliases:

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
Parameter Sets: Reschedule, RescheduleExpanded, RescheduleViaJsonFilePath, RescheduleViaJsonString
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
Parameter Sets: Reschedule, RescheduleExpanded, RescheduleViaJsonFilePath, RescheduleViaJsonString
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
Type: System.String
Parameter Sets: Reschedule, RescheduleExpanded, RescheduleViaJsonFilePath, RescheduleViaJsonString
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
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

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventRescheduleRequest

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventActionResponse

## NOTES

## RELATED LINKS

