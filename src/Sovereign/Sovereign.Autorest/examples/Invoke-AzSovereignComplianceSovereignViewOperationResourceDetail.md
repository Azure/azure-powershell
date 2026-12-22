### Example 1: Query data residency compliance for a storage account
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationResourceDetail -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Dimension 'DataResidency' -ResourceId '/subscriptions/22b62f96-c8d5-4131-97f8-f820a5a3c55f/resourceGroups/ExampleResourceGroup/providers/Microsoft.Storage/storageAccounts/examplestorage' -EvaluatedAt ([datetime]'2026-10-15T10:00:00Z') -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table Dimension, State
```

```output
Dimension     State
---------     -----
DataResidency Compliant
```

Retrieves the storage account's data residency compliance details at the specified evaluation time. The sample shows an illustrative compliance result.
