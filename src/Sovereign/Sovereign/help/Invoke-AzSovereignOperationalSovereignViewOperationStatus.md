---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereignoperationalsovereignviewoperationstatus
schema: 2.0.0
---

# Invoke-AzSovereignOperationalSovereignViewOperationStatus

## SYNOPSIS
Gets the operational status for the Sovereign View resource.

## SYNTAX

### OperationalExpanded (Default)
```
Invoke-AzSovereignOperationalSovereignViewOperationStatus -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] [-EvaluationParameter <String[]>] [-Mode <String>]
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### OperationalViaJsonString
```
Invoke-AzSovereignOperationalSovereignViewOperationStatus -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### OperationalViaJsonFilePath
```
Invoke-AzSovereignOperationalSovereignViewOperationStatus -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### Operational
```
Invoke-AzSovereignOperationalSovereignViewOperationStatus -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -Body <ISovereignViewOperationalStatusContent>
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### OperationalViaIdentityExpanded
```
Invoke-AzSovereignOperationalSovereignViewOperationStatus -InputObject <ISovereignIdentity>
 [-EvaluationParameter <String[]>] [-Mode <String>] [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### OperationalViaIdentity
```
Invoke-AzSovereignOperationalSovereignViewOperationStatus -InputObject <ISovereignIdentity>
 -Body <ISovereignViewOperationalStatusContent> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Gets the operational status for the Sovereign View resource.

## EXAMPLES

### Example 1: Check detailed operational status
```powershell
Invoke-AzSovereignOperationalSovereignViewOperationStatus -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -EvaluationParameter 'PermissionsEvaluation', 'PolicyAssignmentEvaluation' -Mode 'Detailed' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves detailed operational status, including permissions and policy assignment evaluations.

## PARAMETERS

### -Body
The request for the sovereign view operational status action.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewOperationalStatusContent
Parameter Sets: Operational, OperationalViaIdentity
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

### -EvaluationParameter
The evaluation parameters that control which checks are performed when determining operational status.

```yaml
Type: System.String[]
Parameter Sets: OperationalExpanded, OperationalViaIdentityExpanded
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
Parameter Sets: OperationalViaIdentityExpanded, OperationalViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Operational operation

```yaml
Type: System.String
Parameter Sets: OperationalViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Operational operation

```yaml
Type: System.String
Parameter Sets: OperationalViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Mode
The level of detail to return in the operational status response.
Defaults to Detailed.

```yaml
Type: System.String
Parameter Sets: OperationalExpanded, OperationalViaIdentityExpanded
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
Parameter Sets: OperationalExpanded, OperationalViaJsonString, OperationalViaJsonFilePath, Operational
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
Parameter Sets: OperationalExpanded, OperationalViaJsonString, OperationalViaJsonFilePath, Operational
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
Parameter Sets: OperationalExpanded, OperationalViaJsonString, OperationalViaJsonFilePath, Operational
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

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewOperationalStatusContent

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewOperationalStatusResult

## NOTES

## RELATED LINKS
