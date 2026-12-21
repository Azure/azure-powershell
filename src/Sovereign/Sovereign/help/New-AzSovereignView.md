---
external help file: Az.Sovereign-help.xml
Module Name: Az.Sovereign
online version: https://learn.microsoft.com/powershell/module/az.sovereign/new-azsovereignview
schema: 2.0.0
---

# New-AzSovereignView

## SYNOPSIS
Creates a Sovereign View using existing or newly created dedicated policy assignments.

## SYNTAX

```
New-AzSovereignView -Name <String> -ResourceGroupName <String> -Location <String> -SubscriptionId <Guid>
 -PolicyInitiative <Hashtable[]> [-CreatePolicyAssignment] -ParameterAllowedLocation <String[]>
 [-ScopeSubscriptionId <Guid[]>] [-ScopeManagementGroupId <String[]>]
 [-DataResidencyResourceEvaluationScope <String>] [-EnableSystemAssignedIdentity] [-IsWorkload]
 [-RegulatoryDocumentName <String>] [-Tag <Hashtable>] [-RegistrationTimeout <Int32>] [-NoWait]
 [-DefaultProfile <PSObject>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Performs read-only planning before a single ShouldProcess confirmation.
Checks name availability in the target Azure region, including under `-WhatIf`, and stops before provider registration or policy assignment creation if the name is unavailable.
The check does not reserve the name.
Registers explicitly selected
management groups and the deployment/evaluation subscriptions, waits for subscription registration,
uses supplied dedicated assignments or creates them with `-CreatePolicyAssignment`, and calls the generated create
operation.
The active context must use the deployment subscription.
No context changes are made.
The service may remove all referenced assignments, including supplied assignments, on terminal create failure or view deletion.
The wrapper does not perform client-side role assignment or roll back registrations or assignments.
Service validation remains authoritative for supported initiatives and regions.
Assignment version references follow the service's major.*.* convention, preserving -preview when present.
The view retains the caller's concrete PolicyVersion; assignment references allow minor and patch updates.

## EXAMPLES

### Example 1: Preview subscription onboarding with dedicated policy assignments
```powershell
$subscriptionId = (Get-AzContext).Subscription.Id
$initiative = @{
    PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02'
    Dimension = 'DataResidency'
    PolicyVersion = '1.1.0-preview'
    AssignmentParameters = @{
        listOfAllowedLocations = @{ value = @('swedencentral') }
    }
}
New-AzSovereignView -Name 'example-view' -ResourceGroupName 'example-rg' -Location 'swedencentral' -SubscriptionId $subscriptionId -ScopeSubscriptionId $subscriptionId -PolicyInitiative $initiative -ParameterAllowedLocation 'swedencentral' -CreatePolicyAssignment -WhatIf
```

Requires an existing resource group, access to the selected initiative version, and read access to the selected scopes.
This preview performs reads only.
Remove `-WhatIf` to confirm registration, dedicated non-enforcing assignment creation,
and view creation.
The service may delete those assignments on terminal create failure or view deletion.
The baseline initiative uses `ResourceOnly`; `Residency360` additionally requires the R360 initiative.

### Example 2: Include an explicit management group
```powershell
New-AzSovereignView -Name 'example-mg-view' -ResourceGroupName 'example-rg' -Location 'swedencentral' -SubscriptionId $subscriptionId -ScopeManagementGroupId 'example-mg' -PolicyInitiative $initiative -ParameterAllowedLocation 'swedencentral' -CreatePolicyAssignment -WhatIf
```

Registers the explicitly selected management group using the management-group registration REST API.
The deployment subscription is also registered.
Descendant subscriptions are not discovered or implicitly registered;
list additional subscriptions with `-ScopeSubscriptionId` when required by the deployment contract.

### Example 3: Preview using an existing dedicated assignment
```powershell
$subscriptionId = (Get-AzContext).Subscription.Id
$initiative = @{
    PolicyInitiativeId = '/providers/Microsoft.Authorization/policySetDefinitions/bebfcba2-e789-4da6-9043-726ef3a00d02'
    Dimension = 'DataResidency'
    PolicyVersion = '1.1.0-preview'
    PolicyAssignmentIds = @("/subscriptions/$subscriptionId/providers/Microsoft.Authorization/policyAssignments/example-baseline")
}
New-AzSovereignView -Name 'example-view' -ResourceGroupName 'example-rg' -Location 'swedencentral' -SubscriptionId $subscriptionId -ScopeSubscriptionId $subscriptionId -PolicyInitiative $initiative -ParameterAllowedLocation 'swedencentral' -WhatIf
```

Replace `example-baseline` with an existing assignment dedicated to this view. The cmdlet validates the assignment without creating or changing it.

## PARAMETERS

### -CreatePolicyAssignment
Creates dedicated, non-enforcing assignments at every selected scope for initiatives without `PolicyAssignmentIds`.
Without this switch, every initiative must supply existing assignment IDs.
Referenced assignments may be deleted by the service with the view or on terminal create failure.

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
ResourceOnly evaluates primary resources.
Residency360 also requires the R360 initiative.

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
Profile matching the active account, tenant, environment, and deployment subscription.
Other profiles
are rejected because the generated create cmdlet uses the active context.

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
Enable the view's system-assigned identity.
Enabled by default; identity role assignment is backend-owned.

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

### -IsWorkload
Identify the view as a workload.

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

### -Location
Azure region for the view and any policy-assignment managed identities.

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

### -Name
Name of the new Sovereign View.
An existing view is never updated by this wrapper.

```yaml
Type: System.String
Parameter Sets: (All)
Aliases: SovereignViewName

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -NoWait
Return without waiting for view creation.
All prerequisites still complete synchronously.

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
Allowed data-residency regions.
Must match the supplied residency assignment parameters.

```yaml
Type: System.String[]
Parameter Sets: (All)
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -PolicyInitiative
Hashtables containing `PolicyInitiativeId`, `Dimension`, and a concrete `PolicyVersion`.
Supply `PolicyAssignmentIds` with one existing dedicated assignment resource ID per selected scope, or use `-CreatePolicyAssignment`.
`AssignmentParameters` is only for new assignments and uses ARM parameter value objects, for example `listOfAllowedLocations = @{ value = @('swedencentral') }`.
Baseline DataResidency is required.
Residency360 additionally requires the R360 initiative.

```yaml
Type: System.Collections.Hashtable[]
Parameter Sets: (All)
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -RegistrationTimeout
Maximum wait, in seconds, for each subscription registration and each policy-assignment visibility check. The default is 600.

```yaml
Type: System.Int32
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -RegulatoryDocumentName
Regulatory document name forwarded to the service.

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

### -ResourceGroupName
Existing resource group in the deployment subscription.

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

### -ScopeManagementGroupId
Management group IDs in the active tenant. Use the value in the Azure portal's **ID** column
(for example, `example-mg`), not the display name or full ARM resource ID.
Descendant subscriptions are not discovered or registered unless separately supplied in `-ScopeSubscriptionId`.

```yaml
Type: System.String[]
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -ScopeSubscriptionId
Explicit evaluation subscription IDs in the active tenant.

```yaml
Type: System.Guid[]
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -SubscriptionId
Deployment subscription ID.
Must match the active Azure PowerShell context.

```yaml
Type: System.Guid
Parameter Sets: (All)
Aliases:

Required: True
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Tag
Tags applied to the Sovereign View.

```yaml
Type: System.Collections.Hashtable
Parameter Sets: (All)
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
