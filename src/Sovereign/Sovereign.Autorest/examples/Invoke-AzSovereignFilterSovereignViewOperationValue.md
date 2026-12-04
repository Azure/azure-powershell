### Example 1: Find resource type filter values
```powershell
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -RequestedFilter 'ResourceType' -SearchTerm 'Microsoft.Compute' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves resource type filter values matching Microsoft.Compute for the specified Sovereign View.
