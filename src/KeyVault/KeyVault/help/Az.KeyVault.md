---
Module Name: Az.KeyVault
Module Guid: D48CF693-4125-4D2D-8790-1514F44CE325
Download Help Link: https://learn.microsoft.com/powershell/module/az.keyvault
Help Version: 4.0.0.0
Locale: en-US
ms.date: 12/01/2026
---

# Az.KeyVault Module
## Description
This topic displays help topics for the Azure Key Vault Cmdlets.

All Key Vault control plane API versions before 2026-02-01 retire on February 27, 2027. This retirement is separate from access-control migration. For the API-version update checklist, see [Plan for Azure RBAC as the default access control model in Key Vault](https://learn.microsoft.com/azure/key-vault/general/access-control-default).

Upgrade to Azure PowerShell 16.3.0 or later, or Az.KeyVault 6.6.1 or later; these versions use control plane API version 2026-02-01. Use of API versions earlier than 2026-02-01 will be suspended after February 27, 2027.

## Az.KeyVault Cmdlets
### [Add-AzKeyVaultCertificate](Add-AzKeyVaultCertificate.md)
Adds a certificate to a key vault.

### [Add-AzKeyVaultCertificateContact](Add-AzKeyVaultCertificateContact.md)
Adds a contact for certificate notifications.

### [Add-AzKeyVaultKey](Add-AzKeyVaultKey.md)
Creates or imports a key, or registers an external key on a Managed HSM.

### [Add-AzKeyVaultManagedHsmNetworkRule](Add-AzKeyVaultManagedHsmNetworkRule.md)
Adds IP network rules to an Azure Key Vault Managed HSM firewall.

### [Add-AzKeyVaultManagedHsmRegion](Add-AzKeyVaultManagedHsmRegion.md)
The List operation gets information about the regions associated with the managed HSM Pool.

### [Add-AzKeyVaultManagedStorageAccount](Add-AzKeyVaultManagedStorageAccount.md)
Adds an existing Azure Storage Account to the specified key vault for its keys to be managed by the Key Vault service.

### [Add-AzKeyVaultNetworkRule](Add-AzKeyVaultNetworkRule.md)
Adds a rule meant to restrict access to a key vault based on the client's internet address.

### [Backup-AzKeyVault](Backup-AzKeyVault.md)
Fully backup a managed HSM.

### [Backup-AzKeyVaultCertificate](Backup-AzKeyVaultCertificate.md)
Backs up a certificate in a key vault.

### [Backup-AzKeyVaultKey](Backup-AzKeyVaultKey.md)
Backs up a key in a key vault.

### [Backup-AzKeyVaultManagedStorageAccount](Backup-AzKeyVaultManagedStorageAccount.md)
Backs up a KeyVault-managed storage account.

### [Backup-AzKeyVaultSecret](Backup-AzKeyVaultSecret.md)
Backs up a secret in a key vault.

### [Export-AzKeyVaultSecurityDomain](Export-AzKeyVaultSecurityDomain.md)
Exports the security domain data of a managed HSM.

### [Get-AzKeyVault](Get-AzKeyVault.md)
Gets key vaults.

### [Get-AzKeyVaultCertificate](Get-AzKeyVaultCertificate.md)
Gets a certificate from a key vault.

### [Get-AzKeyVaultCertificateContact](Get-AzKeyVaultCertificateContact.md)
Gets contacts that are registered for certificate notifications for a key vault.

### [Get-AzKeyVaultCertificateIssuer](Get-AzKeyVaultCertificateIssuer.md)
Gets a certificate issuer for a key vault.

### [Get-AzKeyVaultCertificateOperation](Get-AzKeyVaultCertificateOperation.md)
Gets the status of a certificate operation.

### [Get-AzKeyVaultCertificatePolicy](Get-AzKeyVaultCertificatePolicy.md)
Gets the policy for a certificate in a key vault.

### [Get-AzKeyVaultKey](Get-AzKeyVaultKey.md)
Gets Key Vault keys. Please notes that detailed information about a key, like key type or key size, only available when querying a specific key version.

### [Get-AzKeyVaultKeyRotationPolicy](Get-AzKeyVaultKeyRotationPolicy.md)
Gets the key rotation policy for the specified key in Key Vault.

### [Get-AzKeyVaultManagedHsm](Get-AzKeyVaultManagedHsm.md)
Get managed HSMs.

### [Get-AzKeyVaultManagedHsmEkmConnection](Get-AzKeyVaultManagedHsmEkmConnection.md)
Gets the External Key Manager (EKM) connection configured on a Managed HSM.

### [Get-AzKeyVaultManagedHsmEkmConnectionCertificate](Get-AzKeyVaultManagedHsmEkmConnectionCertificate.md)
Gets the EKM proxy client certificate information from a Managed HSM.

### [Get-AzKeyVaultManagedHsmEkmPrivateEndpoint](Get-AzKeyVaultManagedHsmEkmPrivateEndpoint.md)
Gets one or all outbound EKM private endpoints on a Managed HSM (preview).

### [Get-AzKeyVaultManagedHsmEkmPrivateEndpointOperation](Get-AzKeyVaultManagedHsmEkmPrivateEndpointOperation.md)
Gets the status of an EKM private endpoint operation by job ID (preview).

### [Get-AzKeyVaultManagedHsmRegion](Get-AzKeyVaultManagedHsmRegion.md)
The List operation gets information about the regions associated with the managed HSM Pool.

### [Get-AzKeyVaultManagedStorageAccount](Get-AzKeyVaultManagedStorageAccount.md)
Gets Key Vault managed Azure Storage Accounts.

### [Get-AzKeyVaultManagedStorageSasDefinition](Get-AzKeyVaultManagedStorageSasDefinition.md)
Gets Key Vault managed Storage SAS Definitions.

### [Get-AzKeyVaultRandomNumber](Get-AzKeyVaultRandomNumber.md)
Get the requested number of bytes containing random values from a managed HSM.

### [Get-AzKeyVaultRoleAssignment](Get-AzKeyVaultRoleAssignment.md)
Get or list role assignments of a managed HSM. Use respective parameters to list assignments to a specific user or a role definition.

### [Get-AzKeyVaultRoleDefinition](Get-AzKeyVaultRoleDefinition.md)
List role definitions of a given managed HSM at a given scope.

### [Get-AzKeyVaultSecret](Get-AzKeyVaultSecret.md)
Gets the secrets in a key vault.

### [Get-AzKeyVaultSetting](Get-AzKeyVaultSetting.md)
Retrieves a specified key vault account setting or all available key vault account settings that can be configured. 

### [Import-AzKeyVaultCertificate](Import-AzKeyVaultCertificate.md)
Imports a certificate to a key vault.

### [Import-AzKeyVaultSecurityDomain](Import-AzKeyVaultSecurityDomain.md)
Imports previously exported security domain data to a managed HSM.

### [Invoke-AzKeyVaultKeyOperation](Invoke-AzKeyVaultKeyOperation.md)
Performs operation like "Encrypt", "Decrypt", "Wrap" or "Unwrap" using a specified key stored in a key vault or managed hsm.

### [Invoke-AzKeyVaultKeyRotation](Invoke-AzKeyVaultKeyRotation.md)
Creates a new key version in Key Vault, stores it, then returns the new key.

### [New-AzKeyVault](New-AzKeyVault.md)
Creates a key vault.

### [New-AzKeyVaultCertificateAdministratorDetail](New-AzKeyVaultCertificateAdministratorDetail.md)
Creates an in-memory certificate administrator details object.

### [New-AzKeyVaultCertificateOrganizationDetail](New-AzKeyVaultCertificateOrganizationDetail.md)
Creates an in-memory certificate organization details object.

### [New-AzKeyVaultCertificatePolicy](New-AzKeyVaultCertificatePolicy.md)
Creates an in-memory certificate policy object.

### [New-AzKeyVaultManagedHsm](New-AzKeyVaultManagedHsm.md)
Creates a managed HSM.

### [New-AzKeyVaultManagedHsmEkmConnection](New-AzKeyVaultManagedHsmEkmConnection.md)
Connects a Managed HSM to an EKM proxy.

### [New-AzKeyVaultManagedHsmEkmPrivateEndpoint](New-AzKeyVaultManagedHsmEkmPrivateEndpoint.md)
Creates an outbound private endpoint from a Managed HSM to an EKM proxy's Private Link Service (preview).

### [New-AzKeyVaultManagedHsmNetworkRuleSetObject](New-AzKeyVaultManagedHsmNetworkRuleSetObject.md)
Creates an in-memory network rule set for Azure Key Vault Managed HSM.

### [New-AzKeyVaultNetworkRuleSetObject](New-AzKeyVaultNetworkRuleSetObject.md)
Create an object representing the network rule settings.

### [New-AzKeyVaultRoleAssignment](New-AzKeyVaultRoleAssignment.md)
Assigns the specified RBAC role to the specified principal, at the specified scope.

### [New-AzKeyVaultRoleDefinition](New-AzKeyVaultRoleDefinition.md)
Creates a custom role definition on an HSM.

### [Remove-AzKeyVault](Remove-AzKeyVault.md)
Deletes a key vault.

### [Remove-AzKeyVaultAccessPolicy](Remove-AzKeyVaultAccessPolicy.md)
Removes all permissions for a user or application from a key vault.

### [Remove-AzKeyVaultCertificate](Remove-AzKeyVaultCertificate.md)
Removes a certificate from a key vault.

### [Remove-AzKeyVaultCertificateContact](Remove-AzKeyVaultCertificateContact.md)
Deletes a contact that is registered for certificate notifications from a key vault.

### [Remove-AzKeyVaultCertificateIssuer](Remove-AzKeyVaultCertificateIssuer.md)
Deletes a certificate issuer from a key vault.

### [Remove-AzKeyVaultCertificateOperation](Remove-AzKeyVaultCertificateOperation.md)
Deletes a certificate operation from a key vault.

### [Remove-AzKeyVaultKey](Remove-AzKeyVaultKey.md)
Deletes a key in a key vault.

### [Remove-AzKeyVaultManagedHsm](Remove-AzKeyVaultManagedHsm.md)
Deletes/Purges a managed HSM.

### [Remove-AzKeyVaultManagedHsmEkmConnection](Remove-AzKeyVaultManagedHsmEkmConnection.md)
Removes the EKM connection from a Managed HSM.

### [Remove-AzKeyVaultManagedHsmEkmPrivateEndpoint](Remove-AzKeyVaultManagedHsmEkmPrivateEndpoint.md)
Deletes an unused outbound EKM private endpoint from a Managed HSM (preview).

### [Remove-AzKeyVaultManagedHsmNetworkRule](Remove-AzKeyVaultManagedHsmNetworkRule.md)
Removes IP network rules from an Azure Key Vault Managed HSM firewall.

### [Remove-AzKeyVaultManagedHsmRegion](Remove-AzKeyVaultManagedHsmRegion.md)
The List operation gets information about the regions associated with the managed HSM Pool.

### [Remove-AzKeyVaultManagedStorageAccount](Remove-AzKeyVaultManagedStorageAccount.md)
Removes a Key Vault managed Azure Storage Account and all associated SAS definitions.

### [Remove-AzKeyVaultManagedStorageSasDefinition](Remove-AzKeyVaultManagedStorageSasDefinition.md)
Removes a Key Vault managed Azure Storage SAS definitions.

### [Remove-AzKeyVaultNetworkRule](Remove-AzKeyVaultNetworkRule.md)
Removes a network rule from a key vault.

### [Remove-AzKeyVaultRoleAssignment](Remove-AzKeyVaultRoleAssignment.md)
Removes a role assignment to the specified principal who is assigned to a particular role at a particular scope.

### [Remove-AzKeyVaultRoleDefinition](Remove-AzKeyVaultRoleDefinition.md)
Removes a custom role definition from an HSM.

### [Remove-AzKeyVaultSecret](Remove-AzKeyVaultSecret.md)
Deletes a secret in a key vault.

### [Restore-AzKeyVault](Restore-AzKeyVault.md)
Fully restores a managed HSM from backup.

### [Restore-AzKeyVaultCertificate](Restore-AzKeyVaultCertificate.md)
Restores a certificate in a key vault from a backup file.

### [Restore-AzKeyVaultKey](Restore-AzKeyVaultKey.md)
Creates a key in a key vault from a backed-up key.

### [Restore-AzKeyVaultManagedStorageAccount](Restore-AzKeyVaultManagedStorageAccount.md)
Restores a managed storage account in a key vault from a backup file.

### [Restore-AzKeyVaultSecret](Restore-AzKeyVaultSecret.md)
Creates a secret in a key vault from a backed-up secret.

### [Set-AzKeyVaultAccessPolicy](Set-AzKeyVaultAccessPolicy.md)
Grants or modifies existing permissions for a user, application, or security group to perform operations with a key vault.

### [Set-AzKeyVaultCertificateIssuer](Set-AzKeyVaultCertificateIssuer.md)
Sets a certificate issuer in a key vault.

### [Set-AzKeyVaultCertificatePolicy](Set-AzKeyVaultCertificatePolicy.md)
Creates or updates the policy for a certificate in a key vault.

### [Set-AzKeyVaultKeyRotationPolicy](Set-AzKeyVaultKeyRotationPolicy.md)
Sets the key rotation policy for the specified key in Key Vault.

### [Set-AzKeyVaultManagedStorageSasDefinition](Set-AzKeyVaultManagedStorageSasDefinition.md)
Sets a Shared Access Signature (SAS) definition with Key Vault for a given Key Vault managed Azure Storage Account.

### [Set-AzKeyVaultSecret](Set-AzKeyVaultSecret.md)
Creates or updates a secret in a key vault.

### [Stop-AzKeyVaultCertificateOperation](Stop-AzKeyVaultCertificateOperation.md)
Cancels a certificate operation in key vault.

### [Test-AzKeyVaultManagedHsmEkmConnection](Test-AzKeyVaultManagedHsmEkmConnection.md)
Checks connectivity and authentication between a Managed HSM and its EKM proxy.

### [Test-AzKeyVaultManagedHsmNameAvailability](Test-AzKeyVaultManagedHsmNameAvailability.md)
Checks that the managed hsm name is valid and is not already in use.

### [Test-AzKeyVaultNameAvailability](Test-AzKeyVaultNameAvailability.md)
Checks that the vault name is valid and is not already in use.

### [Undo-AzKeyVaultCertificateRemoval](Undo-AzKeyVaultCertificateRemoval.md)
Recovers a deleted certificate in a key vault into an active state.

### [Undo-AzKeyVaultKeyRemoval](Undo-AzKeyVaultKeyRemoval.md)
Recovers a deleted key in a key vault into an active state.

### [Undo-AzKeyVaultManagedHsmRemoval](Undo-AzKeyVaultManagedHsmRemoval.md)
Recover a managed HSM.

### [Undo-AzKeyVaultManagedStorageAccountRemoval](Undo-AzKeyVaultManagedStorageAccountRemoval.md)
Recovers a previously deleted KeyVault-managed storage account.

### [Undo-AzKeyVaultManagedStorageSasDefinitionRemoval](Undo-AzKeyVaultManagedStorageSasDefinitionRemoval.md)
Recovers a previously deleted KeyVault-managed storage SAS definition.

### [Undo-AzKeyVaultRemoval](Undo-AzKeyVaultRemoval.md)
Recovers a deleted key vault into an active state.

### [Undo-AzKeyVaultSecretRemoval](Undo-AzKeyVaultSecretRemoval.md)
Recovers a deleted secret in a key vault into an active state.

### [Update-AzKeyVault](Update-AzKeyVault.md)
Update the state of an Azure key vault.

### [Update-AzKeyVaultCertificate](Update-AzKeyVaultCertificate.md)
Modifies editable attributes of a certificate.

### [Update-AzKeyVaultKey](Update-AzKeyVaultKey.md)
Updates the attributes of a key in a key vault.

### [Update-AzKeyVaultManagedHsm](Update-AzKeyVaultManagedHsm.md)
Update the state of an Azure managed HSM.

### [Update-AzKeyVaultManagedHsmEkmConnection](Update-AzKeyVaultManagedHsmEkmConnection.md)
Updates the EKM connection on a Managed HSM without changing unspecified settings.

### [Update-AzKeyVaultManagedHsmNetworkRuleSet](Update-AzKeyVaultManagedHsmNetworkRuleSet.md)
Replaces or updates the network rule set for Azure Key Vault Managed HSM.

### [Update-AzKeyVaultManagedStorageAccount](Update-AzKeyVaultManagedStorageAccount.md)
Update editable attributes of a Key Vault managed Azure Storage Account.

### [Update-AzKeyVaultManagedStorageAccountKey](Update-AzKeyVaultManagedStorageAccountKey.md)
Regenerates the specified key of Key Vault managed Azure Storage Account.

### [Update-AzKeyVaultNetworkRuleSet](Update-AzKeyVaultNetworkRuleSet.md)
Updates the network rule set on a key vault.

### [Update-AzKeyVaultSecret](Update-AzKeyVaultSecret.md)
Updates attributes of a secret in a key vault.

### [Update-AzKeyVaultSetting](Update-AzKeyVaultSetting.md)
Update specific setting associated with the managed HSM.

### [Wait-AzKeyVaultManagedHsmEkmPrivateEndpoint](Wait-AzKeyVaultManagedHsmEkmPrivateEndpoint.md)
Waits for an EKM private endpoint to meet a condition such as provisioning, approval, or deletion (preview).

