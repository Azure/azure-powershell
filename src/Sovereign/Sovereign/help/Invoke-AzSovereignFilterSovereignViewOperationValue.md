---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereignfiltersovereignviewoperationvalue
schema: 2.0.0
---

# Invoke-AzSovereignFilterSovereignViewOperationValue

## SYNOPSIS
Gets filter values for the Sovereign View resource.

## SYNTAX

### FilterExpanded (Default)
```
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -RequestedFilter <String> [-Filter <ISovereignViewComplianceDetailsFilters[]>]
 [-SearchTerm <String>] [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm]
 [<CommonParameters>]
```

### FilterViaJsonString
```
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### FilterViaJsonFilePath
```
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### Filter
```
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -Body <ISovereignViewFilterValuesContent> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### FilterViaIdentityExpanded
```
Invoke-AzSovereignFilterSovereignViewOperationValue -InputObject <ISovereignIdentity> -RequestedFilter <String>
 [-Filter <ISovereignViewComplianceDetailsFilters[]>] [-SearchTerm <String>] [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### FilterViaIdentity
```
Invoke-AzSovereignFilterSovereignViewOperationValue -InputObject <ISovereignIdentity>
 -Body <ISovereignViewFilterValuesContent> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Gets filter values for the Sovereign View resource.

## EXAMPLES

### Example 1: Find resource type filter values
```powershell
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -RequestedFilter 'ResourceType' -SearchTerm 'Microsoft.Compute' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves resource type filter values matching Microsoft.Compute for the specified Sovereign View.

## PARAMETERS

### -Body
The request for the sovereign view filter values action.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewFilterValuesContent
Parameter Sets: Filter, FilterViaIdentity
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

### -Filter
Optional filters to apply before returning filter values.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsFilters[]
Parameter Sets: FilterExpanded, FilterViaIdentityExpanded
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
Parameter Sets: FilterViaIdentityExpanded, FilterViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Filter operation

```yaml
Type: System.String
Parameter Sets: FilterViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Filter operation

```yaml
Type: System.String
Parameter Sets: FilterViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -RequestedFilter
The filter field for which values are requested.

```yaml
Type: System.String
Parameter Sets: FilterExpanded, FilterViaIdentityExpanded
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
Parameter Sets: FilterExpanded, FilterViaJsonString, FilterViaJsonFilePath, Filter
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SearchTerm
Optional search term applied to the requested filter field.

```yaml
Type: System.String
Parameter Sets: FilterExpanded, FilterViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SovereignViewName
The name of the Sovereign View resource.

```yaml
Type: System.String
Parameter Sets: FilterExpanded, FilterViaJsonString, FilterViaJsonFilePath, Filter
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
Parameter Sets: FilterExpanded, FilterViaJsonString, FilterViaJsonFilePath, Filter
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

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewFilterValuesContent

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewFilterValuesResult

## NOTES

## RELATED LINKS
