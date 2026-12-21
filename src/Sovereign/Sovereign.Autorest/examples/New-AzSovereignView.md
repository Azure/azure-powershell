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
This preview performs reads only. Remove `-WhatIf` to confirm registration, dedicated non-enforcing assignment creation,
and view creation. The service may delete those assignments on terminal create failure or view deletion.
The baseline initiative uses `ResourceOnly`; `Residency360` additionally requires the R360 initiative.

### Example 2: Include an explicit management group

```powershell
New-AzSovereignView -Name 'example-mg-view' -ResourceGroupName 'example-rg' -Location 'swedencentral' -SubscriptionId $subscriptionId -ScopeManagementGroupId 'example-mg' -PolicyInitiative $initiative -ParameterAllowedLocation 'swedencentral' -CreatePolicyAssignment -WhatIf
```

Registers the explicitly selected management group using the management-group registration REST API.
The deployment subscription is also registered. Descendant subscriptions are not discovered or implicitly registered;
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
