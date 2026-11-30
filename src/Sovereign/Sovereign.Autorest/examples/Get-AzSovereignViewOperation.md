### Example 1: Get a Sovereign View
```powershell
Get-AzSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Gets the specified Sovereign View in a resource group.

### Example 2: List Sovereign Views in a subscription
```powershell
Get-AzSovereignViewOperation -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f'
```

Lists the Sovereign Views in the specified subscription.
