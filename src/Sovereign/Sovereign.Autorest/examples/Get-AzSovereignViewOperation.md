### Example 1: Get a Sovereign View
```powershell
Get-AzSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table Name, Location, ProvisioningState
```

```output
Name      Location      ProvisioningState
----      --------      -----------------
ExampleSV swedencentral Succeeded
```

Gets the specified Sovereign View in a resource group.

### Example 2: List Sovereign Views in a subscription
```powershell
Get-AzSovereignViewOperation -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table Name, Location, ProvisioningState
```

```output
Name       Location      ProvisioningState
----       --------      -----------------
ExampleSV  swedencentral Succeeded
ExampleSV2 swedencentral Succeeded
```

Lists the Sovereign Views in the specified subscription.
