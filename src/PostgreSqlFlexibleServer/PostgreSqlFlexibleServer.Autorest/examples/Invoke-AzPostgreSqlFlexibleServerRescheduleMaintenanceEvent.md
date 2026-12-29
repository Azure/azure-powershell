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
