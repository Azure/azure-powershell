### Example 1: Get the status of a redundancy conversion
```powershell
Get-AzFileShareRedundancyConversionStatus -ResourceGroupName "myresourcegroup" -ResourceName "myfileshare"
```

This command returns the target redundancy and conversion status for the file share. It reports the current conversion or the most recent conversion if none is in progress.

### Example 2: Get conversion status using a file share identity
```powershell
$share = Get-AzFileShare -ResourceGroupName "myresourcegroup" -ResourceName "myfileshare"
Get-AzFileShareRedundancyConversionStatus -InputObject $share
```

This command uses an existing file share object to retrieve the same conversion status. If a conversion failed, the result includes the failure reason and detailed reason when available.
