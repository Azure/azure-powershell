### Example 1: Retrieve a remediation result
```powershell
Invoke-AzSovereignResultSovereignViewOperationRemediation -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -RemediationId '2f30c9e8-1b4d-4b4f-a17d-54db32e132f4' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table RemediationId, DimensionType, Status
```

```output
RemediationId                        DimensionType Status
-------------                        ------------- ------
2f30c9e8-1b4d-4b4f-a17d-54db32e132f4 DataResidency Succeeded
```

Retrieves the result of the specified Sovereign View remediation operation. The sample shows an illustrative successful result.
