### Example 1: Start a conversion to zone redundancy
```powershell
Start-AzFileShareRedundancyConversion -ResourceGroupName "myresourcegroup" -ResourceName "myfileshare" -TargetRedundancy Zone
```

This command starts an asynchronous conversion to zone redundancy. The file share must support the requested conversion. For NFS (Network File System) file shares, the service requires private-endpoint-only access. Use `Get-AzFileShareRedundancyConversionStatus` to monitor progress.

### Example 2: Start a conversion using a file share identity
```powershell
$share = Get-AzFileShare -ResourceGroupName "myresourcegroup" -ResourceName "myfileshare"
Start-AzFileShareRedundancyConversion -InputObject $share -TargetRedundancy Local
```

This command starts a conversion to local redundancy using an existing file share object. The conversion is asynchronous; use `Get-AzFileShareRedundancyConversionStatus` to check whether it completed.
