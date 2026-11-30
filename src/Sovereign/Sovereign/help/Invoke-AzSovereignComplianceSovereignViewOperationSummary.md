---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereigncompliancesovereignviewoperationsummary
schema: 2.0.0
---

# Invoke-AzSovereignComplianceSovereignViewOperationSummary

## SYNOPSIS
Gets the compliance summary for the Sovereign View resource.

## SYNTAX

### Compliance (Default)
```
Invoke-AzSovereignComplianceSovereignViewOperationSummary -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ComplianceViaIdentity
```
Invoke-AzSovereignComplianceSovereignViewOperationSummary -InputObject <ISovereignIdentity>
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Gets the compliance summary for the Sovereign View resource.

## EXAMPLES

### Example 1: Get a Sovereign View compliance summary
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationSummary -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves the aggregated compliance summary for the specified Sovereign View.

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

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignIdentity
Parameter Sets: ComplianceViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -ResourceGroupName
The name of the resource group.
The name is case insensitive.

```yaml
Type: System.String
Parameter Sets: Compliance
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
Parameter Sets: Compliance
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
Parameter Sets: Compliance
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

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewComplianceSummaryResult

## NOTES

## RELATED LINKS
