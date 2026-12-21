### Example 1: Start data residency remediation
```powershell
$resource = @{
    Id = '/subscriptions/22b62f96-c8d5-4131-97f8-f820a5a3c55f/resourceGroups/ExampleResourceGroup/providers/Microsoft.Storage/storageAccounts/examplestorage'
    ConfigurationSourceRegion = 'northeurope'
    ConfigurationTargetResourceGroupName = 'RemediatedStorageResourceGroup'
}
Invoke-AzSovereignRemediateSovereignViewOperation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -ConfigurationTargetRegion 'swedencentral' -DimensionType 'DataResidency' -ResidencyRemediationRequestResource $resource -ConfigurationTargetResourceGroupName 'RemediatedResourceGroup' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table RemediationId
```

```output
RemediationId
-------------
2f30c9e8-1b4d-4b4f-a17d-54db32e132f4
```

Starts data residency remediation for the storage account, targeting Sweden Central and the specified resource groups. This operation changes Azure resources.
The sample ID is illustrative. Use the returned ID to retrieve the result.
