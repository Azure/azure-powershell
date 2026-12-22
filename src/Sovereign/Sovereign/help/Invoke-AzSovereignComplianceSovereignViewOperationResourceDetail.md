---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereigncompliancesovereignviewoperationresourcedetail
schema: 2.0.0
---

# Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail

## SYNOPSIS
Gets the compliance reasoning for given resource and dimension, including the reasoning for its linked and replica resources.

## SYNTAX

### ComplianceExpanded (Default)
```
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -Dimension <String> -ResourceId <String>
 [-EvaluatedAt <DateTime>] [-DefaultProfile <PSObject>] [-WhatIf]
 [-Confirm] [<CommonParameters>]
```

### ComplianceViaJsonString
```
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaJsonFilePath
```
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### Compliance
```
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -Body <ISovereignViewComplianceResourceDetailsContent>
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaIdentityExpanded
```
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -InputObject <ISovereignIdentity>
 -Dimension <String> -ResourceId <String> [-EvaluatedAt <DateTime>] [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaIdentity
```
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -InputObject <ISovereignIdentity>
 -Body <ISovereignViewComplianceResourceDetailsContent> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Gets the compliance reasoning for given resource and dimension, including the reasoning for its linked and replica resources.

## EXAMPLES

### Example 1: Query data residency compliance for a storage account
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Dimension 'DataResidency' -ResourceId '/subscriptions/22b62f96-c8d5-4131-97f8-f820a5a3c55f/resourceGroups/ExampleResourceGroup/providers/Microsoft.Storage/storageAccounts/examplestorage' -EvaluatedAt ([datetime]'2026-10-15T10:00:00Z') -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves the storage account's data residency compliance details at the specified evaluation time.

## PARAMETERS

### -Body
The request for the compliance reasoning of one resource and dimension.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceResourceDetailsContent
Parameter Sets: Compliance, ComplianceViaIdentity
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

### -Dimension
The compliance dimension for which reasoning is requested.

```yaml
Type: System.String
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -EvaluatedAt
The snapshot timestamp from the compliance-details response.
When omitted, the latest completed snapshot is returned.

```yaml
Type: System.DateTime
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignIdentity
Parameter Sets: ComplianceViaIdentityExpanded, ComplianceViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Compliance operation

```yaml
Type: System.String
Parameter Sets: ComplianceViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Compliance operation

```yaml
Type: System.String
Parameter Sets: ComplianceViaJsonString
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
Parameter Sets: ComplianceExpanded, ComplianceViaJsonString, ComplianceViaJsonFilePath, Compliance
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ResourceId
The full Azure Resource Manager resource identifier of the resource for which compliance reasoning is requested.

```yaml
Type: System.String
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SovereignViewName
The name of the Sovereign View resource.

```yaml
Type: System.String
Parameter Sets: ComplianceExpanded, ComplianceViaJsonString, ComplianceViaJsonFilePath, Compliance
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
Parameter Sets: ComplianceExpanded, ComplianceViaJsonString, ComplianceViaJsonFilePath, Compliance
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

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignIdentity

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceResourceDetailsContent

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceResourceDetailsResult

## NOTES

## RELATED LINKS
