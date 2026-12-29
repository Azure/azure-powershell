### Example 1: Start a major version upgrade precheck for a flexible server
```powershell
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName exampleresourcegroup -ServerName exampleserver -TargetVersion 17
```

```output
CreateTime            Name                                 Status    XmsRequestId
----------            ----                                 ------    ------------
4/10/2026 12:55:46 AM pppppppp-pppp-pppp-pppp-pppppppppppp Succeeded aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa
```

Validates whether the Azure Database for PostgreSQL flexible server 'exampleserver' can be upgraded to PostgreSQL major version 17, without performing the upgrade. Use `Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck` with the returned name to review the detailed results.

### Example 2: Start a major version upgrade precheck without waiting for it to complete
```powershell
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName exampleresourcegroup -ServerName exampleserver -TargetVersion 17 -NoWait
```

Starts the major version upgrade precheck to PostgreSQL version 17 for the Azure Database for PostgreSQL flexible server 'exampleserver' and returns immediately, without waiting for the validation to complete.
