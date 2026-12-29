### Example 1: List maintenance events for a flexible server
```powershell
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName exampleresourcegroup -ServerName exampleserver
```

```output
Name     SystemDataCreatedAt SystemDataCreatedBy SystemDataCreatedByType SystemDataLastModifiedAt SystemDataLastModifiedBy SystemDataLastModifiedByType ResourceGroupName
----     ------------------- ------------------- ----------------------- ------------------------ ------------------------ ---------------------------- -----------------
XXXX-111                                                                                                                                                exampleresourcegroup
```

Lists the maintenance events for the Azure Database for PostgreSQL flexible server 'exampleserver'. Use the `-MaintenanceStatus` parameter to filter the events by status.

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
