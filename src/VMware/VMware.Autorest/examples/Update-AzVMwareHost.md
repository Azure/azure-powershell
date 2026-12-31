### Example 1: Assign a Windows Server Azure Hybrid Benefit license to a host
```powershell
$license = New-AzVMwareWindowsServerLicenseObject
Update-AzVMwareHost -ClusterName azps_test_cluster -Id esx03-r52.1111111111111111111.westcentralus.prod.azure.com -PrivateCloudName azps_test_cloud -ResourceGroupName azps_test_group -License $license
```

```output
Name                                                       Type                                       ResourceGroupName SkuName Kind
----                                                       ----                                       ----------------- ------- ----
esx03-r52.1111111111111111111.westcentralus.prod.azure.com Microsoft.AVS/privateClouds/clusters/hosts azps_test_group   av64    General
```

Marks the host to be used with Azure Hybrid Benefit for Windows Server.

### Example 2: Remove all licenses from a host
```powershell
Update-AzVMwareHost -ClusterName azps_test_cluster -Id esx03-r52.1111111111111111111.westcentralus.prod.azure.com -PrivateCloudName azps_test_cloud -ResourceGroupName azps_test_group -License @()
```

```output
Name                                                       Type                                       ResourceGroupName SkuName Kind
----                                                       ----                                       ----------------- ------- ----
esx03-r52.1111111111111111111.westcentralus.prod.azure.com Microsoft.AVS/privateClouds/clusters/hosts azps_test_group   av64    General
```

Clears the licenses assigned to the host by sending an empty license list.
