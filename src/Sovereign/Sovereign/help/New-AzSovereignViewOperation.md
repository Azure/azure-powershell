---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/new-azsovereignviewoperation
schema: 2.0.0
---

# New-AzSovereignViewOperation

## SYNOPSIS
Create the Sovereign View resource.

## SYNTAX

### CreateExpanded (Default)
```
New-AzSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String> [-SubscriptionId <String>]
 -Location <String> [-DataResidencyResourceEvaluationScope <String>] [-EnableSystemAssignedIdentity]
 [-IsWorkload] [-ParameterAllowedLocation <String[]>]
 [-PolicyInitiative <ISovereignViewPolicyInitiativeDetail[]>] [-RegulatoryDocumentName <String>]
 [-ScopeManagementGroup <ISovereignViewManagementGroupScope[]>]
 [-ScopeSubscription <ISovereignViewSubscriptionScope[]>] [-Tag <Hashtable>] [-DefaultProfile <PSObject>]
 [-AsJob] [-NoWait] [-WhatIf] [-Confirm] [<CommonParameters>]
```

### CreateViaJsonFilePath
```
New-AzSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String> [-SubscriptionId <String>]
 -JsonFilePath <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

### CreateViaJsonString
```
New-AzSovereignViewOperation -ResourceGroupName <String> -SovereignViewName <String> [-SubscriptionId <String>]
 -JsonString <String> [-DefaultProfile <PSObject>] [-AsJob] [-NoWait]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Create the Sovereign View resource.

## EXAMPLES

### Example 1: Create a Sovereign View for a subscription
Create the policy assignments before calling this generated operation; it references existing assignments and does not create them. For `Residency360`, provide both the baseline Data Residency and R360 initiatives. Each assignment ID must belong to the matching initiative and scope. Replace the example assignment names and R360 version below with existing resources and an available version in your subscription.

```powershell
$subscriptionId = '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
$scope = @{
    Id = $subscriptionId
    Name = 'ExampleSubscription1'
}
$policyInitiatives = @(
    @{
        PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02'
        Dimension = 'DataResidency'
        PolicyVersion = '1.1.0-preview'
        PolicyAssignmentId = @("/subscriptions/$subscriptionId/providers/Microsoft.Authorization/policyAssignments/ExampleBaselineAssignment")
    },
    @{
        PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/35877bcb-9bd2-49fc-8a00-4614b3a0e73a'
        Dimension = 'DataResidency'
        PolicyVersion = '<available-R360-version>'
        PolicyAssignmentId = @("/subscriptions/$subscriptionId/providers/Microsoft.Authorization/policyAssignments/ExampleR360Assignment")
    }
)
New-AzSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Location 'northeurope' -DataResidencyResourceEvaluationScope 'Residency360' -EnableSystemAssignedIdentity -IsWorkload -ParameterAllowedLocation 'northeurope', 'swedencentral' -PolicyInitiative $policyInitiatives -RegulatoryDocumentName 'SovereignControlBaseline' -ScopeSubscription $scope -SubscriptionId $subscriptionId -Tag @{ tag1 = 'MCFS' }
```

Creates a workload Sovereign View with a system-assigned identity, subscription scope, and allowed data residency locations. For multiple evaluation scopes, include the existing assignment ID for each initiative at each scope.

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

### -DataResidencyResourceEvaluationScope
The resource scope evaluated for the Data Residency dimension.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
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

### -EnableSystemAssignedIdentity
Determines whether to enable a system-assigned identity for the resource.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -IsWorkload
Indicates whether the Sovereign View is considered a workload.

```yaml
Type: System.Management.Automation.SwitchParameter
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonFilePath
Path of Json file supplied to the Create operation

```yaml
Type: System.String
Parameter Sets: CreateViaJsonFilePath
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -JsonString
Json string supplied to the Create operation

```yaml
Type: System.String
Parameter Sets: CreateViaJsonString
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Location
The geo-location where the resource lives

```yaml
Type: System.String
Parameter Sets: CreateExpanded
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

### -ParameterAllowedLocation
Azure regions in which the resource and its linked resources are allowed to reside.

```yaml
Type: System.String[]
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -PolicyInitiative
The policy initiatives selected for the sovereign view.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewPolicyInitiativeDetail[]
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -RegulatoryDocumentName
Stable regulatory-document key selected when this Sovereign View was created.

```yaml
Type: System.String
Parameter Sets: CreateExpanded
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
Parameter Sets: (All)
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ScopeManagementGroup
The management groups in scope.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewManagementGroupScope[]
Parameter Sets: CreateExpanded
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ScopeSubscription
The subscriptions in scope.

```yaml
Type: Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewSubscriptionScope[]
Parameter Sets: CreateExpanded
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
Parameter Sets: (All)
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
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: (Get-AzContext).Subscription.Id
Accept pipeline input: False
Accept wildcard characters: False
```

### -Tag
Resource tags.

```yaml
Type: System.Collections.Hashtable
Parameter Sets: CreateExpanded
Aliases:

Required: False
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

## OUTPUTS

### Microsoft.Azure.PowerShell.Cmdlets.Sovereign.Models.ISovereignViewResource

## NOTES

## RELATED LINKS
