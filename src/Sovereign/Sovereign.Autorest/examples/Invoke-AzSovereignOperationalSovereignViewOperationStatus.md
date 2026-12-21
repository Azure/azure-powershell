### Example 1: Check detailed operational status
```powershell
Invoke-AzSovereignOperationalSovereignViewOperationStatus -ResourceGroupName 'ExampleResourceGroup' -SovereignViewName 'ExampleSV' -EvaluationParameter 'PermissionsEvaluation', 'PolicyAssignmentEvaluation' -Mode 'Detailed' -SubscriptionId '22b62f96-c8d5-4131-97f8-f820a5a3c55f' |
    Format-Table Status
```

```output
Status
------
Healthy
```

Retrieves detailed operational status, including permissions and policy assignment evaluations.
