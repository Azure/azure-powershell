### Example 1: Update MySql server by resource group and server name
```powershell
Update-AzMySqlFlexibleServer -ResourceGroupName PowershellMySqlTest -Name mysql-test -Sku Standard_D4ds_v4
```

```output
Name                 Location  SkuName          SkuTier        AdministratorLogin Version StorageSizeGb
----                 --------  -------          -------        ------------------ ------- -------------
mysql-test   West US 2 Standard_D2ds_v4 GeneralPurpose admin              5.7     32
```

This cmdlet updates MySql server by resource group and server name.

### Example 2: Update MySql server by identity.
```powershell
Get-AzMySqlFlexibleServer -ResourceGroupName PowershellMySqlTest -ServerName mysql-test | Update-AzMySqlFlexibleServer -BackupRetentionDay 23 -StorageInMb 10240
```

```output
Name                 Location  SkuName          SkuTier        AdministratorLogin Version StorageSizeGb
----                 --------  -------          -------        ------------------ ------- -------------
mysql-test   West US 2 Standard_D2ds_v4 GeneralPurpose admin              5.7     32
```

This cmdlet updates MySql server by identity.

### Example 3: Set the private outbound subnet
```powershell
$outboundSubnet = '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/network-rg/providers/Microsoft.Network/virtualNetworks/mysql-vnet/subnets/outbound'
Update-AzMySqlFlexibleServer -Name mysql-test -ResourceGroupName PowershellMySqlTest -PrivateOutboundSubnetResourceId $outboundSubnet
```

Sets the separate outbound subnet to an existing subnet delegated to Microsoft.DBforMySQL/flexibleServers. VNet-integrated servers are not supported. Update MaintenanceWindow in a separate command. Omitting PrivateOutboundSubnetResourceId preserves the current setting; an empty value is not a removal operation.