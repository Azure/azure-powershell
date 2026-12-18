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
