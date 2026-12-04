---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereigncompliancesovereignviewoperationdetail
schema: 2.0.0
---

# Invoke-AzSovereignComplianceSovereignViewOperationDetail

## SYNOPSIS
Gets compliance details for the Sovereign View resource.

## SYNTAX

### ComplianceExpanded (Default)
```
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -Top <Int32>
 [-ComplianceDimension <ISovereignViewComplianceDetailsDimensionFilter[]>]
 [-Filter <ISovereignViewComplianceDetailsFilters[]>] [-SearchField <String>] [-SearchValue <String>]
 [-Skip <Int32>] [-Sort <ISovereignViewComplianceDetailsSort[]>] [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaJsonString
```
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaJsonFilePath
```
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### Compliance
```
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -Body <ISovereignViewComplianceDetailsContent>
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaIdentityExpanded
```
Invoke-AzSovereignComplianceSovereignViewOperationDetail -InputObject <ISovereignIdentity> -Top <Int32>
 [-ComplianceDimension <ISovereignViewComplianceDetailsDimensionFilter[]>]
 [-Filter <ISovereignViewComplianceDetailsFilters[]>] [-SearchField <String>] [-SearchValue <String>]
 [-Skip <Int32>] [-Sort <ISovereignViewComplianceDetailsSort[]>] [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaIdentity
```
Invoke-AzSovereignComplianceSovereignViewOperationDetail -InputObject <ISovereignIdentity>
 -Body <ISovereignViewComplianceDetailsContent> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Gets compliance details for the Sovereign View resource.

## EXAMPLES

### Example 1: Query paginated compliance details
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Top 50 -SearchField 'ResourceName' -SearchValue 'example-vm' -Skip 25 -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves up to 50 compliance records matching the resource ID search, skipping the first 25 records.

## PARAMETERS

### -Body
The request for the sovereign view compliance details action.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsContent
Parameter Sets: Compliance, ComplianceViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -ComplianceDimension
The filters for compliance dimensions and their states to apply when querying for compliance details.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsDimensionFilter[]
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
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

### -Filter
The filters to apply when querying for compliance details.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsFilters[]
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

### -SearchField
The field to search on.

```yaml
Type: System.String
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SearchValue
The value to search for in the specified field.

```yaml
Type: System.String
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Sort
The sorting to apply when querying for compliance details.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsSort[]
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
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

### -Top
The maximum number of resources to return.
Used for pagination.

```yaml
Type: System.Int32
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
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

### -Skip
The resources to skip when the results are returned.
Used for pagination.

```yaml
Type: System.Int32
Parameter Sets: ComplianceExpanded, ComplianceViaIdentityExpanded
Aliases:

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

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsContent

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceDetailsResult

## NOTES

## RELATED LINKS
