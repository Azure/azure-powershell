### Example 1: Update the tags of a mongo cluster
```powershell
Update-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup -Tag @{ env = 'test'; owner = 'cli' }
```

```output
Name        Location ProvisioningState
----        -------- -----------------
myCluster   eastus2  Succeeded
```

Update a mongo cluster to apply resource tags. Because `-ServiceManagedFailoverMode`
is omitted, the automatic-failover mode returned by the update's initial read is
retained; the command does not explicitly enable or disable automatic failover.

### Example 2: Enable the Mongo data API on a mongo cluster
```powershell
Update-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup -DataApiMode Enabled
```

```output
Name        Location ProvisioningState
----        -------- -----------------
myCluster   eastus2  Succeeded
```

Enable the Mongo data API. The data API can only be toggled once the cluster is
provisioned and while public network access is enabled.

### Example 3: Add a user-assigned managed identity
```powershell
$identityId = '/subscriptions/<subscription-id>/resourceGroups/<resource-group-name>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/<identity-name>'
$cluster = Get-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup
$identityIds = @()
$identityProperty = $cluster.PSObject.Properties['IdentityUserAssignedIdentity']
if (($null -ne $identityProperty) -and ($null -ne $identityProperty.Value)) {
    $identityIds += @($identityProperty.Value.Keys)
}
if ($identityId -notin $identityIds) {
    $identityIds += $identityId
}
$cluster | Update-AzDocumentDBMongoCluster -UserAssignedIdentity $identityIds
```

```output
Name        Location ProvisioningState
----        -------- -----------------
myCluster   eastus2  Succeeded
```

Get the existing identities, add the identity if it is not already assigned, and apply
the updated collection to the cluster. This also works when the cluster has no existing
user-assigned identities.

### Example 4: Enable automatic failover
```powershell
Update-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup `
    -ServiceManagedFailoverMode Enabled
```

Enable service-managed automatic failover to a cross-region replica during a regional
outage. This changes configuration; it is not a request for immediate manual promotion.
Writes not yet replicated to the replica cluster can be lost during automatic failover.

### Example 5: Disable automatic failover explicitly
```powershell
Update-AzDocumentDBMongoCluster -Name myCluster -ResourceGroupName myResourceGroup `
    -ServiceManagedFailoverMode Disabled
```

Explicitly disable service-managed automatic promotion of a cross-region replica during
a regional outage. Omitting this parameter from an update instead retains the mode
returned by the update's initial read; omission is not a disable request.
