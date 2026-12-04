### Example 1: Query paginated compliance details
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationDetail -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -Top 50 -SearchField 'ResourceName' -SearchValue 'example-vm' -Skip 25 -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Retrieves up to 50 compliance records matching the resource ID search, skipping the first 25 records.
