### Example 1: Get a Sovereign View compliance summary
```powershell
Invoke-AzSovereignComplianceSovereignViewOperationSummary -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table OverallSummaryTotalResource, OverallSummaryCompliantCount, OverallSummaryNonCompliantCount
```

```output
OverallSummaryTotalResource OverallSummaryCompliantCount OverallSummaryNonCompliantCount
--------------------------- ---------------------------- -------------------------------
                         59                           40                              19
```

Retrieves the aggregated compliance summary for the specified Sovereign View.
