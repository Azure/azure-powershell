### Example 1: Create a Sovereign View for a subscription
```powershell
$scope = @{
    Id = '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
    Name = 'ExampleSubscription1'
}
New-AzSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Location 'northeurope' -DataResidencyResourceEvaluationScope 'Residency360' -EnableSystemAssignedIdentity -IsWorkload -ParameterAllowedLocation 'northeurope', 'swedencentral' -RegulatoryDocumentName 'SovereignControlBaseline' -ScopeSubscription $scope -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' -Tag @{ tag1 = 'MCFS' }
```

Creates a workload Sovereign View with a system-assigned identity, subscription scope, and allowed data residency locations.
