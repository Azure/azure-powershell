### Example 1: Update tags and enable a system-assigned identity
```powershell
Update-AzSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -EnableSystemAssignedIdentity $true -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' -Tag @{ tag1 = 'MCFS'; tag2 = 'updated' } |
    Format-Table Name, IdentityType, @{ Label = 'tag2'; Expression = { $_.Tag['tag2'] } }
```

```output
Name      IdentityType   tag2
----      ------------   ----
ExampleSV SystemAssigned updated
```

Updates the Sovereign View's tags and enables its system-assigned identity. The sample shows an illustrative result.
