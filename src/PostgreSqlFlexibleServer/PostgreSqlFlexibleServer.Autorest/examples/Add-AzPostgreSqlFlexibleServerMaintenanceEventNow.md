### Example 1: Apply a maintenance event immediately
```powershell
Add-AzPostgreSqlFlexibleServerMaintenanceEventNow -ResourceGroupName exampleresourcegroup -ServerName exampleserver -MaintenanceEventId XXXX-111
```

```output
AppliedNow LastUpdatedTime       MaintenanceEventId PlannedEndTime        PlannedStartTime      ServerId                                                                                                                                         Status
---------- ---------------       ------------------ --------------        ----------------      --------                                                                                                                                         ------
True       4/15/2026 10:05:00 AM XXXX-111           4/15/2026 10:05:00 AM 4/15/2026 10:00:00 AM /subscriptions/ffffffff-ffff-ffff-ffff-ffffffffffff/resourceGroups/exampleresourcegroup/providers/Microsoft.DBforPostgreSQL/flexibleServers/exampleserver Rescheduled
```

Applies the maintenance event 'XXXX-111' on the Azure Database for PostgreSQL flexible server 'exampleserver' immediately, instead of waiting for its scheduled time.

### Example 2: Apply a maintenance event immediately using pipeline input
```powershell
Get-AzPostgreSqlFlexibleServerMaintenanceEvent -ResourceGroupName exampleresourcegroup -ServerName exampleserver -Id XXXX-111 | Add-AzPostgreSqlFlexibleServerMaintenanceEventNow
```

```output
AppliedNow LastUpdatedTime       MaintenanceEventId PlannedEndTime        PlannedStartTime      ServerId                                                                                                                                         Status
---------- ---------------       ------------------ --------------        ----------------      --------                                                                                                                                         ------
True       4/15/2026 10:05:00 AM XXXX-111           4/15/2026 10:05:00 AM 4/15/2026 10:00:00 AM /subscriptions/ffffffff-ffff-ffff-ffff-ffffffffffff/resourceGroups/exampleresourcegroup/providers/Microsoft.DBforPostgreSQL/flexibleServers/exampleserver Rescheduled
```

Gets the maintenance event 'XXXX-111' and pipes it to the cmdlet to apply it immediately.
