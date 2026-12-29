---
external help file: Az.PostgreSqlFlexibleServer-help.xml
Module Name: Az.PostgreSqlFlexibleServer
online version: https://learn.microsoft.com/powershell/module/az.postgresqlflexibleserver/get-azpostgresqlflexibleservermajorversionupgradeprecheck
schema: 2.0.0
---

# Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck

## SYNOPSIS
Gets information about a major version upgrade precheck for a flexible server.

## SYNTAX

### List (Default)
```
Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -ResourceGroupName <String> -ServerName <String>
 [-SubscriptionId <String[]>] [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### GetViaIdentityFlexibleServer
```
Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -PrecheckValidationId <String>
 -FlexibleServerInputObject <IPostgreSqlFlexibleServerIdentity> [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### Get
```
Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -PrecheckValidationId <String>
 -ResourceGroupName <String> -ServerName <String> [-SubscriptionId <String[]>] [-DefaultProfile <PSObject>]
 [<CommonParameters>]
```

### GetViaIdentity
```
Get-AzPostgreSqlFlexibleServerMajorVersionUpgradePrecheck -InputObject <IPostgreSqlFlexibleServerIdentity>
 [-DefaultProfile <PSObject>] [<CommonParameters>]
```

## DESCRIPTION
Gets information about a major version upgrade precheck for a flexible server.

## EXAMPLES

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

### -PrecheckValidationId
The name of the MajorVersionUpgradePrecheckResource

```yaml
Type: System.String
Parameter Sets: GetViaIdentityFlexibleServer, Get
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

### Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMajorVersionUpgradePrecheckResource

## NOTES

## RELATED LINKS
