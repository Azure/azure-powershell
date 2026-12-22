### Example 1: Query paginated compliance details
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Top 50 -Skip 25 -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table LastEvaluated, TotalResource
```

```output
LastEvaluated       TotalResource
-------------       -------------
21-12-2026 13:51:43            59
```

Retrieves up to 50 compliance records after skipping the first 25. `TotalResource` is the overall count, not the number of records on this page.
