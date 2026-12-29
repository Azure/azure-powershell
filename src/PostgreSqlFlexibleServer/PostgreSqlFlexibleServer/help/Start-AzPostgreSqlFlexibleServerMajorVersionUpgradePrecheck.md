---
external help file: Az.PostgreSqlFlexibleServer-help.xml
Module Name: Az.PostgreSqlFlexibleServer
online version: https://learn.microsoft.com/powershell/module/az.postgresqlflexibleserver/start-azpostgresqlflexibleservermajorversionupgradeprecheck
schema: 2.0.0
---

# Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck

## SYNOPSIS
Start Major Version Upgrade Prechecks.

## SYNTAX

### StartExpanded (Default)
```
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String>] -TargetVersion <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

### StartViaJsonString
```
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

### StartViaJsonFilePath
```
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

### Start
```
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String>] -Body <IStartMajorVersionUpgradePrecheckRequest> [-DefaultProfile <PSObject>]
 [-AsJob] [-NoWait] [-WhatIf] [-Confirm] [-AcquirePolicyToken]
 [-ChangeReference <String>] [<CommonParameters>]
```

### StartViaIdentityExpanded
```
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -InputObject <IPostgreSqlFlexibleServerIdentity>
 -TargetVersion <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>] [<CommonParameters>]
```

### StartViaIdentity
```
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -InputObject <IPostgreSqlFlexibleServerIdentity>
 -Body <IStartMajorVersionUpgradePrecheckRequest> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [-AcquirePolicyToken] [-ChangeReference <String>]
 [<CommonParameters>]
```

## DESCRIPTION
Start Major Version Upgrade Prechecks.

## EXAMPLES

### Example 1: Start a major version upgrade precheck for a flexible server
```powershell
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName exampleresourcegroup -ServerName exampleserver -TargetVersion 17
```

```output
CreateTime            Name                                 Status    XmsRequestId
----------            ----                                 ------    ------------
4/10/2026 12:55:46 AM pppppppp-pppp-pppp-pppp-pppppppppppp Succeeded aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa
```

Validates whether the Azure Database for PostgreSQL flexible server 'exampleserver' can be upgraded to PostgreSQL major version 17, without performing the upgrade.
Use `Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck` with the returned name to review the detailed results.

### Example 2: Start a major version upgrade precheck without waiting for it to complete
```powershell
Start-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName exampleresourcegroup -ServerName exampleserver -TargetVersion 17 -NoWait
```

Starts the major version upgrade precheck to PostgreSQL version 17 for the Azure Database for PostgreSQL flexible server 'exampleserver' and returns immediately, without waiting for the validation to complete.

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
Request model for starting a major version upgrade precheck.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IStartMajorVersionUpgradePrecheckRequest
Parameter Sets: Start, StartViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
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
Type: Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity
Parameter Sets: StartViaIdentityExpanded, StartViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Start operation

```yaml
Type: System.String
Parameter Sets: StartViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Start operation

```yaml
Type: System.String
Parameter Sets: StartViaJsonString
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

### -ResourceGroupName
The name of the resource group.
The name is case insensitive.

```yaml
Type: System.String
Parameter Sets: StartExpanded, StartViaJsonString, StartViaJsonFilePath, Start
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
Parameter Sets: StartExpanded, StartViaJsonString, StartViaJsonFilePath, Start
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
Parameter Sets: StartExpanded, StartViaJsonString, StartViaJsonFilePath, Start
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
Accept pipeline input: False
Accept wildcard characters: False
```

### -TargetVersion
The target major version to upgrade to.

```yaml
Type: System.String
Parameter Sets: StartExpanded, StartViaIdentityExpanded
Aliases:

Required: True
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

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPostgreSqlFlexibleServerIdentity

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IStartMajorVersionUpgradePrecheckRequest

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IStartMajorVersionUpgradePrecheckResponse

## NOTES

## RELATED LINKS
