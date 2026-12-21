### Example 1: Find resource type filter values
```powershell
Invoke-AzSovereignFilterSovereignViewOperationValue -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -RequestedFilter 'ResourceType' -SearchTerm 'Microsoft.Compute' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table DataState, RequestedFilter, TotalCount
```

```output
DataState RequestedFilter TotalCount
--------- --------------- ----------
Processed ResourceType             0
```

Searches for resource type filter values matching Microsoft.Compute. In this example, the search completed and found no matches.
