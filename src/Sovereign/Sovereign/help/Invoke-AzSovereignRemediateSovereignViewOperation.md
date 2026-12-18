---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/invoke-azsovereignremediatesovereignviewoperation
schema: 2.0.0
---

# Invoke-AzSovereignRemediateSovereignViewOperation

## SYNOPSIS
Remediates the Sovereign View resource for the given Azure Resource Manager resource IDs.

## SYNTAX

### RemediateViaIdentity (Default)
```
Invoke-AzSovereignRemediateSovereignViewOperation -InputObject <ISovereignIdentity>
 -Body <ISovereignViewRemediateContent> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### RemediateViaJsonString
```
Invoke-AzSovereignRemediateSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -JsonString <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### RemediateViaJsonFilePath
```
Invoke-AzSovereignRemediateSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -JsonFilePath <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### RemediateExpanded
```
Invoke-AzSovereignRemediateSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -ConfigurationTargetRegion <String> -DimensionType <String>
 -ResidencyRemediationRequestResource <ISovereignViewResidencyRemediationResource[]>
 [-ConfigurationTargetResourceGroupName <String>] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### Remediate
```
Invoke-AzSovereignRemediateSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String>
 [-SubscriptionId <String>] -Body <ISovereignViewRemediateContent> [-DefaultProfile <PSObject>] [-AsJob]
 [-NoWait] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### RemediateViaIdentityExpanded
```
Invoke-AzSovereignRemediateSovereignViewOperation -InputObject <ISovereignIdentity>
 -ConfigurationTargetRegion <String> -DimensionType <String>
 -ResidencyRemediationRequestResource <ISovereignViewResidencyRemediationResource[]>
 [-ConfigurationTargetResourceGroupName <String>] [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Remediates the Sovereign View resource for the given Azure Resource Manager resource IDs.

## EXAMPLES

### Example 1: Start data residency remediation
```powershell
$resource = @{
    Id = '/subscriptions/22b62f96-c8d5-4131-97f8-f820a5a3c55f/resourceGroups/ExampleResourceGroup/providers/Microsoft.Storage/storageAccounts/examplestorage'
    ConfigurationSourceRegion = 'northeurope'
    ConfigurationTargetResourceGroupName = 'RemediatedStorageResourceGroup'
}
Invoke-AzSovereignRemediateSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -ConfigurationTargetRegion 'swedencentral' -DimensionType 'DataResidency' -ResidencyRemediationRequestResource $resource -ConfigurationTargetResourceGroupName 'RemediatedResourceGroup' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Starts data residency remediation for the storage account, targeting Sweden Central and the specified resource groups.
This operation changes Azure resources.

## PARAMETERS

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
The request for the sovereign view remediate action.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewRemediateContent
Parameter Sets: RemediateViaIdentity, Remediate
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -ConfigurationTargetRegion
The target region resources should be remediated into.

```yaml
Type: System.String
Parameter Sets: RemediateExpanded, RemediateViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ConfigurationTargetResourceGroupName
The default resource group the remediated resources should be created in, if different from their source resource group.
Can be overridden per-resource.

```yaml
Type: System.String
Parameter Sets: RemediateExpanded, RemediateViaIdentityExpanded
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

### -DimensionType
The remediation dimension being addressed.
Only "DataResidency" is currently supported for remediation.

```yaml
Type: System.String
Parameter Sets: RemediateExpanded, RemediateViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -InputObject
Identity Parameter

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignIdentity
Parameter Sets: RemediateViaIdentity, RemediateViaIdentityExpanded
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: True (ByValue)
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Remediate operation

```yaml
Type: System.String
Parameter Sets: RemediateViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Remediate operation

```yaml
Type: System.String
Parameter Sets: RemediateViaJsonString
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

### -ResidencyRemediationRequestResource
The resources to remediate.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewResidencyRemediationResource[]
Parameter Sets: RemediateExpanded, RemediateViaIdentityExpanded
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
Parameter Sets: RemediateViaJsonString, RemediateViaJsonFilePath, RemediateExpanded, Remediate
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
Parameter Sets: RemediateViaJsonString, RemediateViaJsonFilePath, RemediateExpanded, Remediate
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
Parameter Sets: RemediateViaJsonString, RemediateViaJsonFilePath, RemediateExpanded, Remediate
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

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewRemediateContent

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewRemediateResult

## NOTES

## RELATED LINKS
