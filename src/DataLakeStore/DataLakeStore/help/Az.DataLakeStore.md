---
Module Name: Az.DataLakeStore
Module Guid: 90dfd814-abce-4e1f-99b6-fe16760c079a
Download Help Link: https://learn.microsoft.com/powershell/module/az.datalakestore
Help Version: 1.0.0.0
Locale: en-US
ms.date: 12/01/2026
---

# Az.DataLakeStore Module
## Description
The topics in this section document the Azure PowerShell cmdlets for Azure Data Lake Store in the Azure Resource Manager (ARM) framework. The cmdlets exist in the Microsoft.Azure.Commands.DataLakeStore namespace. These cmdlets work only with Azure Data Lake Storage Gen1 accounts.

## Az.DataLakeStore Cmdlets
### [Add-AzDataLakeStoreFirewallRule](Add-AzDataLakeStoreFirewallRule.md)
Adds a firewall rule to the specified Data Lake Store account.

### [Add-AzDataLakeStoreItemContent](Add-AzDataLakeStoreItemContent.md)
Adds content to an item in a Data Lake Store.

### [Add-AzDataLakeStoreTrustedIdProvider](Add-AzDataLakeStoreTrustedIdProvider.md)
Adds a trusted identity provider to the specified Data Lake Store account.

### [Add-AzDataLakeStoreVirtualNetworkRule](Add-AzDataLakeStoreVirtualNetworkRule.md)
Adds a virtual network rule to the specified Data Lake Store account.

### [Enable-AzDataLakeStoreKeyVault](Enable-AzDataLakeStoreKeyVault.md)
Attempts to enable a user managed Key Vault for encryption of the specified Data Lake Store account.

### [Export-AzDataLakeStoreChildItemProperty](Export-AzDataLakeStoreChildItemProperty.md)
Exports the properties (Disk usage and Acl) for the entire tree from the specified path to a output path

### [Export-AzDataLakeStoreItem](Export-AzDataLakeStoreItem.md)
Downloads a file from Data Lake Store.

### [Get-AzDataLakeStoreAccount](Get-AzDataLakeStoreAccount.md)
Gets details of a Data Lake Store account.

### [Get-AzDataLakeStoreChildItem](Get-AzDataLakeStoreChildItem.md)
Gets the list of items in a folder in Data Lake Store.

### [Get-AzDataLakeStoreChildItemSummary](Get-AzDataLakeStoreChildItemSummary.md)
Gets the summary of total size, files and directories contained in the path specified

### [Get-AzDataLakeStoreDeletedItem](Get-AzDataLakeStoreDeletedItem.md)
Searches for deleted entries in trash which match the filter.

### [Get-AzDataLakeStoreDeletedItemsWithToken](Get-AzDataLakeStoreDeletedItemsWithToken.md)
Searches for deleted entries in the Data Lake Store trash using pagination support.

### [Get-AzDataLakeStoreFirewallRule](Get-AzDataLakeStoreFirewallRule.md)
Gets the specified firewall rules in the specified Data Lake Store. If no firewall rule is specified, then lists all firewall rules for the account.

### [Get-AzDataLakeStoreItem](Get-AzDataLakeStoreItem.md)
Gets the details of a file or folder in Data Lake Store.

### [Get-AzDataLakeStoreItemAclEntry](Get-AzDataLakeStoreItemAclEntry.md)
Gets an entry in the ACL of a file or folder in Data Lake Store.

### [Get-AzDataLakeStoreItemContent](Get-AzDataLakeStoreItemContent.md)
Gets the contents of a file in Data Lake Store.

### [Get-AzDataLakeStoreItemOwner](Get-AzDataLakeStoreItemOwner.md)
Gets the owner of a file or folder in Data Lake Store.

### [Get-AzDataLakeStoreItemPermission](Get-AzDataLakeStoreItemPermission.md)
Gets the permission octal of a file or folder in Data Lake Store.

### [Get-AzDataLakeStoreTrustedIdProvider](Get-AzDataLakeStoreTrustedIdProvider.md)
Gets the specified trusted identity provider in the specified Data Lake Store. If no provider is specified, then lists all providers for the account.

### [Get-AzDataLakeStoreVirtualNetworkRule](Get-AzDataLakeStoreVirtualNetworkRule.md)
Gets the specified virtual network rules in the specified Data Lake Store. If no virtual network rule is specified, then lists all virtual network rules for the account.

### [Import-AzDataLakeStoreItem](Import-AzDataLakeStoreItem.md)
Uploads a local file or directory to a Data Lake Store.

### [Join-AzDataLakeStoreItem](Join-AzDataLakeStoreItem.md)
Joins one or more files to create one file in Data Lake Store.

### [Move-AzDataLakeStoreItem](Move-AzDataLakeStoreItem.md)
Moves or renames a file or folder in Data Lake Store.

### [New-AzDataLakeStoreAccount](New-AzDataLakeStoreAccount.md)
Creates a new Data Lake Store account.

### [New-AzDataLakeStoreItem](New-AzDataLakeStoreItem.md)
Creates a new file or folder in Data Lake Store.

### [Remove-AzDataLakeStoreAccount](Remove-AzDataLakeStoreAccount.md)
Deletes a Data Lake Store account permanently.

### [Remove-AzDataLakeStoreFirewallRule](Remove-AzDataLakeStoreFirewallRule.md)
Removes the specified firewall rule in the specified Data Lake Store.

### [Remove-AzDataLakeStoreItem](Remove-AzDataLakeStoreItem.md)
Deletes a file or folder in Data Lake Store.

### [Remove-AzDataLakeStoreItemAcl](Remove-AzDataLakeStoreItemAcl.md)
Clears the ACL of a file or folder in Data Lake Store.

### [Remove-AzDataLakeStoreItemAclEntry](Remove-AzDataLakeStoreItemAclEntry.md)
Removes an entry from the ACL of a file or folder in Data Lake Store.

### [Remove-AzDataLakeStoreTrustedIdProvider](Remove-AzDataLakeStoreTrustedIdProvider.md)
Removes the specified trusted identity provider in the specified Data Lake Store.

### [Remove-AzDataLakeStoreVirtualNetworkRule](Remove-AzDataLakeStoreVirtualNetworkRule.md)
Removes the specified virtual network rule in the specified Data Lake Store.

### [Restore-AzDataLakeStoreDeletedItem](Restore-AzDataLakeStoreDeletedItem.md)
Restore a deleted file or folder in Azure Data Lake.

### [Set-AzDataLakeStoreAccount](Set-AzDataLakeStoreAccount.md)
Modifies a Data Lake Store account.

### [Set-AzDataLakeStoreFirewallRule](Set-AzDataLakeStoreFirewallRule.md)
Modifies the specified firewall rule in the specified Data Lake Store.

### [Set-AzDataLakeStoreItemAcl](Set-AzDataLakeStoreItemAcl.md)
Modifies the ACL of a file or folder in Data Lake Store.

### [Set-AzDataLakeStoreItemAclEntry](Set-AzDataLakeStoreItemAclEntry.md)
Modifies an entry in the ACL of a file or folder in Data Lake Store.

### [Set-AzDataLakeStoreItemExpiry](Set-AzDataLakeStoreItemExpiry.md)
Sets or removes the expire time for a file in an Azure Data Lake Store account.

### [Set-AzDataLakeStoreItemOwner](Set-AzDataLakeStoreItemOwner.md)
Modifies the owner of a file or folder in Data Lake Store.

### [Set-AzDataLakeStoreItemPermission](Set-AzDataLakeStoreItemPermission.md)
Modifies the permission octal of a file or folder in Data Lake Store.

### [Set-AzDataLakeStoreTrustedIdProvider](Set-AzDataLakeStoreTrustedIdProvider.md)
Modifies the specified trusted identity provider in the specified Data Lake Store.

### [Set-AzDataLakeStoreVirtualNetworkRule](Set-AzDataLakeStoreVirtualNetworkRule.md)
Modifies the specified virtual network rule in the specified Data Lake Store.

### [Test-AzDataLakeStoreAccount](Test-AzDataLakeStoreAccount.md)
Tests the existence of a Data Lake Store account.

### [Test-AzDataLakeStoreItem](Test-AzDataLakeStoreItem.md)
Tests the existence of a file or folder in Data Lake Store.

