---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereignresultsovereignviewoperationremediation
schema: 2.0.0
---

# Invoke-AzSovereignResultSovereignViewOperationRemediation

## SYNOPSIS
Fetches the result of a previously triggered remediation.

## SYNTAX

### ResultExpanded (Default)
```
Invoke-AzSovereignResultSovereignViewOperationRemediation -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -RemediationId <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ResultViaJsonString
```
Invoke-AzSovereignResultSovereignViewOperationRemediation -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ResultViaJsonFilePath
```
Invoke-AzSovereignResultSovereignViewOperationRemediation -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### Result
```
Invoke-AzSovereignResultSovereignViewOperationRemediation -ResourceGroupName <String>
 -SovereignViewName <String> [-SubscriptionId <String>] -Body <ISovereignViewRemediationResultContent>
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### ResultViaIdentityExpanded
```
Invoke-AzSovereignResultSovereignViewOperationRemediation -InputObject <ISovereignIdentity>
 -RemediationId <String> [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm]
 [<CommonParameters>]
```

### ResultViaIdentity
```
Invoke-AzSovereignResultSovereignViewOperationRemediation -InputObject <ISovereignIdentity>
 -Body <ISovereignViewRemediationResultContent> [-DefaultProfile <PSObject>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Fetches the result of a previously triggered remediation.

## EXAMPLES

### Example 1: Retrieve a remediation result
```powershell
Invoke-AzSovereignResultSovereignViewOperationRemediation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -RemediationId '2f30c9e8-1b4d-4b4f-a17d-54db32e132f4' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves the result of the specified Sovereign View remediation operation.

## PARAMETERS

### -Body
The request for the sovereign view remediationResult action.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewRemediationResultContent
Parameter Sets: Result, ResultViaIdentity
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

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignIdentity
Parameter Sets: ResultViaIdentityExpanded, ResultViaIdentity
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Result operation

```yaml
Type: System.String
Parameter Sets: ResultViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Result operation

```yaml
Type: System.String
Parameter Sets: ResultViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -RemediationId
The remediation identifier returned by the remediate action.

```yaml
Type: System.String
Parameter Sets: ResultExpanded, ResultViaIdentityExpanded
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
Parameter Sets: ResultExpanded, ResultViaJsonString, ResultViaJsonFilePath, Result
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
Parameter Sets: ResultExpanded, ResultViaJsonString, ResultViaJsonFilePath, Result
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
Parameter Sets: ResultExpanded, ResultViaJsonString, ResultViaJsonFilePath, Result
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

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewRemediationResultContent

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewRemediationResult

## NOTES

## RELATED LINKS
