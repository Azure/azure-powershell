### Example 1: List major version upgrade prechecks for a flexible server
```powershell
Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName exampleresourcegroup -ServerName exampleserver
```

```output
Name                                 SystemDataCreatedAt SystemDataCreatedBy SystemDataCreatedByType SystemDataLastModifiedAt SystemDataLastModifiedBy SystemDataLastModifiedByType ResourceGroupName
----                                 ------------------- ------------------- ----------------------- ------------------------ ------------------------ ---------------------------- -----------------
pppppppp-pppp-pppp-pppp-pppppppppppp                                                                                                                                            exampleresourcegroup
```

Lists the major version upgrade precheck validations run for the Azure Database for PostgreSQL flexible server 'exampleserver'.

### Example 2: Get the result of a specific major version upgrade precheck
```powershell
$precheck = Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName exampleresourcegroup -ServerName exampleserver -PrecheckValidationId pppppppp-pppp-pppp-pppp-pppppppppppp
$precheck | Format-List Name, Status, CreateTime, TargetVersion, UpgradeSequenceSourceVersion, UpgradeSequenceTargetVersion
$precheck.PolicyDetail | Where-Object { -not $_.Passed } | Format-List PolicyName, ErrorCode, ErrorMessage
```

```output
Name                         : pppppppp-pppp-pppp-pppp-pppppppppppp
Status                       : Failed
CreateTime                   : 4/10/2026 12:55:46 AM
TargetVersion                : 11
UpgradeSequenceSourceVersion : 14
UpgradeSequenceTargetVersion : 11

PolicyName   : NoViewDependentObjectsPrecheckPolicy
ErrorCode    : 1020
ErrorMessage : Upgrading with views dependent upon test_activity_view is not allowed. Found dependent object public in database postgres. Please drop this view prior to reattempting the upgrade. Refer documentation - https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/concepts-major-version-upgrade#unsupported-server-configurations
```

Gets the precheck validation 'pppppppp-pppp-pppp-pppp-pppppppppppp' for the Azure Database for PostgreSQL flexible server 'exampleserver', then lists the policies that failed so they can be fixed before the major version upgrade is attempted.
