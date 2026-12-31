<!--
    Please leave this section at the top of the change log.

    Changes for the upcoming release should go under the section titled "Upcoming Release", and should adhere to the following format:

    ## Upcoming Release
    * Overview of change #1
        - Additional information about change #1
    * Overview of change #2
        - Additional information about change #2
        - Additional information about change #2
    * Overview of change #3
    * Overview of change #4
        - Additional information about change #4

    ## YYYY.MM.DD - Version X.Y.Z (Previous Release)
    * Overview of change #1
        - Additional information about change #1
-->
## Upcoming Release

## Version 6.7.0
* Added a warning to secret cmdlets when the URI in `-Id` does not use HTTPS or its host does not match the Key Vault DNS suffix of the active Azure environment. These URIs will be blocked in a future release.
* Added External Key Management (EKM) connection management and external key creation for Managed HSM (Hardware Security Module). Related work [#29775].
* Added preview commands for outbound EKM Private Link endpoints, operation status, and waiting for provisioning or approval.
* Added the preview `ConnectivityMode` parameter to EKM connection creation and updates.
* Updated `Azure.Security.KeyVault.Keys` to `4.11.0` and `Azure.Security.KeyVault.Administration` to `4.9.0-beta.4` to support EKM and preview outbound Private Link.
    - Requires Az.Accounts 5.5.5 or later. When using Az.CosmosDB in the same session, update it to the release with the matching Keys SDK.
* Added Change Safety support for additional cmdlets.

## Version 6.6.2
* Upgraded the Key Vault control plane API version to `2026-05-15`.
    - Added Managed HSM SKU values to `New-AzKeyVaultManagedHsm`.
* Fixed name availability and managed hardware security module region cmdlets with API 2026-02-01.

## Version 6.6.1
* Upgraded the Key Vault control plane API version to '2026-02-01'.
    - Earlier API versions retire on 27 February 2027; this upgrade keeps `Az.KeyVault` working afterward.
    - No action or cmdlet behavior change is required. `New-AzKeyVault` has created vaults with RBAC (Role-Based Access Control) enabled by default since Az.KeyVault 6.0.0 and sends this setting explicitly, so the new service default does not affect it. Use `DisableRbacAuthorization` for access policies.

## Version 6.6.0
* Populated 'KeySize' in 'Get-AzKeyVaultKey' output for additional key types when available; previously only RSA keys had a size populated.
* Upgraded `Azure.Security.KeyVault.Keys` dependency from `4.6.0-beta.1` to `4.10.0`.

## Version 6.5.1
* Updated `System.Security.Cryptography.Cng` dependency from `4.5.0` to `5.0.0`.

## Version 6.5.0
* Added ChangeSafety Support
* Added support for creating AES `oct-HSM` keys via `Add-AzKeyVaultKey -KeyType oct -Destination HSM`.
* Fixed `New-AzKeyVault` `RequestDisallowedByPolicy` error.
* Removed certificate-backed items from `Get-AzKeyVaultKey`/`Get-AzKeyVaultSecret`; use `Get-AzKeyVaultCertificate` instead [#26217].

## Version 6.4.3
* Added upcoming breaking change warning messages to `Get-AzKeyVaultKey` and `Get-AzKeyVaultSecret` for filtering certificate-backed keys and secrets.

## Version 6.4.2
* Updated Azure.Core from 1.47.3 to 1.50.0

## Version 6.4.1
* Updated Azure.Core from 1.45.0 to 1.47.3

## Version 6.4.0
* Added Managed HSM network rule cmdlets mirroring existing Key Vault network rule management: `New-AzKeyVaultManagedHsmNetworkRuleSetObject`, `Add-AzKeyVaultManagedHsmNetworkRule`, `Remove-AzKeyVaultManagedHsmNetworkRule`, `Update-AzKeyVaultManagedHsmNetworkRuleSet`
* New-AzKeyVaultManagedHsm now supports -NetworkRuleSet parameter to specify Managed HSM network rules (default action, bypass, IP ranges, virtual network resource IDs) at creation.
* Managed HSM network rule enforcement: when any IP or Virtual Network rules are present the client now automatically coerces DefaultAction to Deny (service requirement) and adds a final safeguard at request dispatch. Subscriptions must be allow-listed by the service to use IP/Service Tag ACL features.

## Version 6.3.2
* Upgraded API version to 2024-11-01 [#27067]

## Version 6.3.1
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.

## Version 6.3.0
* Added Secret URI Parameter to Key Vault Secret Cmdlets [#23053]

## Version 6.2.0
* Fixed a parameter validation issue in Set-AzureKeyVaultCertificatePolicy. [#25649]

## Version 6.1.0
* Fixed secrets exposure in example documentation.
* Upgraded Get-AzKeyVaultKey for key vault key to track 2 SDK.

## Version 6.0.1
* Fixed an issue during merging certificate process. [#24323]

## Version 6.0.0
* [Breaking change] Removed the offline fallback policy if specify parameter `UseDefaultCVMPolicy` in `Add-AzKeyVaultKey`. Key creation will fail if unable to get regional default CVM SKR policy from MAA Service Discovery API.
* [Breaking change] Removed parameter `Value` from `Invoke-AzKeyVaultKeyOperation`.
* [Breaking change] Removed property `Result` from the output type `PSKeyOperationResult` of `Invoke-AzKeyVaultKeyOperation`.
* [Breaking Change] Replaced parameter `EnableRbacAuthorization` by `DisableRbacAuthorization` in `New-AzKeyVault` and `Update-AzKeyVault`.
    - RBAC will be enabled by default during the process of key vault creation.

## Version 5.3.0
* Introduced secrets detection feature to safeguard sensitive data.
* [Upcoming Breaking Change] Added breaking change warning message for parameter `UseDefaultCVMPolicy` of `Add-AzKeyVaultKey`.
    - The offline fallback policy will be removed. Key creation will fail if unable to get regional default CVM SKR policy from MAA Service Discovery API.
* Added parameter `PolicyPath` in `Add-AzKeyVaultCertificate` to support custom policy in the process of certificate enrollment.
* Upgraded the API version of merging certificate to 7.5. [#24323]

## Version 5.2.2
* Introduced secrets detection feature to safeguard sensitive data.
* Formatted the output of Azure Key Vault certificate in removed state. [#24333]
* [Upcoming Breaking Change] Added breaking change warning message for parameter `EnableRbacAuthorization` of `New-AzKeyVault` and `Update-AzKeyVault`.
    - RBAC will be enabled by default during the process of key vault creation. To disable RBAC authorization, please use parameter 'DisableRbacAuthorization'.
    - Parameter `EnableRbacAuthorization` is expected to be removed in Az.KeyVault 6.0.0 and Az 12.0.0.
    - Parameter `EnableRbacAuthorization` is expected to be replaced by `DisableRbacAuthorization`.
* Upgraded Azure.Core to 1.37.0.

## Version 5.2.1
* Supported `HsmPlatform` in `KeyAttributes`.

## Version 5.2.0
* Supported authentication via User Managed Identity by adding parameter `UseUserManagedIdentity` and making `SasToken` optional.

## Version 5.1.0
* Added parameter `ByteArrayValue` in `Invoke-AzKeyVaultKeyOperation` to support operating byte array without conversion to secure string.
* Added Property `RawResult` in the output type `PSKeyOperationResult` of `Invoke-AzKeyVaultKeyOperation`.
* [Upcoming Breaking Change] Added breaking change warning message for parameter `Value` in `Invoke-AzKeyVaultKeyOperation`.
    - Parameter `Value` is expected to be removed in Az.KeyVault 6.0.0
    - `ByteArrayValue` is the alternative of parameter `Value` in byte array format
* [Upcoming Breaking Change] Added breaking change warning message for the output type `PSKeyOperationResult` of `Invoke-AzKeyVaultKeyOperation`.
    - Property `Result` is expected to be removed in Az.KeyVault 6.0.0
    - Property `RawResult` is the alternative of parameter `Result` in byte array format

## Version 5.0.1
* Removed redundant Microsoft Graph API calls for access policy in `Get-AzKeyVault`.

## Version 5.0.0
* Removed non-core types creation in PowerShell scripts to be compatible in constrained language mode.
* Supported user assigned identity for Managed HSM in `New/Update-AzKeyVaultManagedHsm`
* [Breaking Change] Changed parameter `SoftDeleteRetentionInDays` in `New-AzKeyVaultManagedHsm` to mandatory.
* Upgraded Azure.Core to 1.35.0.

## Version 4.12.0
* Supported splitting `Import-AzKeyVaultSecurityDomain` process into three steps to allow keys to be hidden offline.
    - Added `DownloadExchangeKey`, `RestoreBlob` and `ImportRestoredBlob` in `Import-AzKeyVaultSecurityDomain`.

## Version 4.11.0
* Fixed certificate policy bugs if DnsName is null. [#22642]
* Supported multi-regions for Managed Hsm: Added `Add/Get/Remove-AzAzKeyVaultManagedHsmRegion`.
* Added `Test-AzKeyVaultNameAvailability` and `Test-AzKeyVaultManagedHsmNameAvailability`.
* Formatted the table view of `*-AzKeyVault`, `*-AzKeyVaultKey` and `*-AzKeyVaultSecret`
* Added `SecurityDomain` and `Regions` properties into the output of `New/Update/Get-AzKeyVaultManagedHsm` (`PSManagedHsm`).
* Supported Setting for Managed HSM: Added `Get-AzKeyVaultSetting` and `Update-AzKeyVaultSetting`.
* Updated Azure.Core to 1.34.0.

## Version 4.10.2
* Bug Fix: Removed duplicated IpRules from `NetworkRuleSet` and `MhsmNetworkRuleSet`. [#22472]

## Version 4.10.1
* Removed maximum number for `IpAddressRange` and `VirtualNetworkResourceId` in `*-AzKeyVaultNetworkRuleSet*` from client side. [#22137]
* Updated Azure.Core to 1.33.0.

## Version 4.10.0
* Added breaking change announcement for parameter `SoftDeleteRetentionInDays` in `New-AzKeyVaultManagedHsm`. The parameter `SoftDeleteRetentionInDays` is becoming mandatory
    - This change will take effect on version 5.0.0
* Changed the encoding way from a string into byte array in `Invoke-AzKeyVaultKeyOperation` from ASCII to UTF8. UTF8 is backward-compatible with ASCII. [#21269]
* Bug fix: Changed the decoding way from byte array into a string from system default encoding to UTF8 to match encoding way. [#21269]
* Added parameter `PolicyPath` and `PolicyObject` in `Import-AzKeyVaultCertificate` to support custom policy [#20780]

## Version 4.9.3
* Added breaking change announcement for `Invoke-AzKeyVaultKeyOperation`. The encoded/decoded way between string and bytes in `Invoke-AzKeyVaultKeyOperation` will change to UTF8.
    - This change will take effect on 5/23/2023
    - The change is expected to take effect from the version 5.0.0
* Updated Azure.Core to 1.31.0.

## Version 4.9.2
* Updated Azure.Core to 1.28.0.

## Version 4.9.1
* Fixed certificate export parameter issue in `Add-AzKeyVaultKey` [#19623]
* Fixed CertificateString decoding issue in `Import-AzKeyVaultCertificate`
* Shifted the location of key CVM release policy to GitHub [#19984]
* Added fallback logic (reading default CVM policy from a local copy) if fetching default CVM Policy from GitHub failed.

## Version 4.9.0
* Bumped API version to 2022-07-01
* Added `Undo-AzKeyVaultManagedHsm` to recover deleted managed HSM

## Version 4.8.0
* Fixed the exception content swallowed issue when exception.Response is null [#19531]
* Added the existing parameters `Exportable`, `Immutable`, `UseDefaultCVMPolicy`, and `ReleasePolicyPath`
  to the parameter sets `InteractiveCreate`, `InputObjectCreate`, and `ResourceIdCreate`.

## Version 4.7.0
* Fixed parameter validation logic of `-UseDefaultCVMPolicy`
* Added parameter `ContentType` in `Import-AzKeyVaultCertificate` to support importing pem via certificate string
* Allowed `DnsName` in `New-AzKeyVaultCertificatePolicy` to accept an empty list [#18954]

## Version 4.6.1
* Removed the warning messages for MSGraph migration [#18856]

## Version 4.6.0
* Supported importing pem certificate by `Import-AzKeyVaultCertificate` [#18494]
* Supported accepting rotation policy in a JSON file
* [Breaking Change] Changed parameter `ExpiresIn` in `Set-AzKeyVaultKeyRotationPolicy` from TimeSpan? to string. It must be an ISO 8601 duration like "P30D" for 30 days.
* [Breaking Change] Changed output properties `ExpiresIn`, `TimeAfterCreate` and `TimeBeforeExpiry` of `Set-AzKeyVaultKeyRotationPolicy` and `Get-AzKeyVaultKeyRotationPolicy` from TimeSpan? to string.
* Supported creating/updating key with release policy in a Managed HSM
* Removed default value for `EnabledForDeployment`, `EnabledForTemplateDeployment`, `EnabledForDiskEncryption` and `EnableRbacAuthorization` during the process of key vault creation
* Changed default access policies for Key Vault secret, certificate and storage as `All`

## Version 4.5.0
* Added `Rotate` into the list of permissions to keys [#17970]

## Version 4.4.0
* Supported getting random number from managed HSM by `Get-AzKeyVaultRandomNumber`
* Skipped subscription connection status validation for Az.KeyVault.Extension [#17712]
* Enabled public network access setting

## Version 4.3.1
* Fixed a bug to continue visiting `NextPageLink` when listing key vaults from ARM API

## Version 4.3.0
* `New-AzKeyVaultManagedHsm`: supported specifying how long a deleted managed hsm is retained by `SoftDeleteRetentionInDays` and enabling purge protection by `EnablePurgeProtection`
* `Update-AzKeyVaultManagedHsm`: supported enabling purge protection by `EnablePurgeProtection`
* `Get-AzKeyVaultManagedHsm`: Supported getting or listing deleted managed HSM(s)
* `Remove-AzKeyVaultManagedHsm`: Supported purging a specified deleted managed HSM

## Version 4.2.1
* Improved the error message of Az.KeyVault.Extension [#16798]
* Added default access policies for Key Vault key as "All but purge"
* Absorbed KeyOps from parameter when importing key from certificate on managed HSM [#16773]
* Fixed a bug when updating key operations on managed HSM [#16774]
* Fixed the issue when importing no-password certificate [#16742]

## Version 4.2.0
* Added cmdlets: `Invoke-AzKeyVaultKeyRotation`, `Get-AzKeyVaultKeyRotationPolicy` and `Set-AzKeyVaultKeyRotationPolicy`

## Version 4.1.0
* [Breaking Change] Renamed properties of `PSKeyVaultPermission` type to follow the pattern of Azure RBAC.
* Migrated AAD Graph API to MSGraph API.
* Added a message to `Set-AzKeyVaultAccessPolicy` stating that for the Permissions parameters, using the 'All' option will not include the 'Purge' permission.

## Version 3.6.1
* Added warning message of upcoming breaking change to `New-AzKeyVaultRoleDefinition` and `Get-AzKeyVaultRoleDefinition`.
    - To comply with the syntax of `New-AzRoleDefinition` and `Get-AzRoleDefinition` we are going to rename some of the properties of `PSKeyVaultPermission` model, which might affect these two cmdlets.
* Added warnings of upcoming breaking change of migrating to Microsoft Graph.

## Version 3.6.0
* Supported custom role definitions on managed HSM:
    - Create via `New-AzKeyVaultRoleDefinition`,
    - Delete via `Remove-AzKeyVaultRoleDefinition`,
    - Filter all custom roles via `Get-AzKeyVaultRoleDefinition -Custom`.
* Supported Encrypt/Decrypt/Wrap/Unwrap using keys [#15679]
* Enabled managing resources in other subscriptions without switching the context by adding `-Subscription <String>`.

## Version 3.5.0
* Supported adding EC keys in key vault [#15699]

## Version 3.4.5
* Removed duplicate list item in `Get-AzKeyVault` [#15164]
* Added `SecretManagement` tag to `Az.KeyVault` module [#15173]

## Version 3.4.4
* Provided key size for RSA key [#14819]

## Version 3.4.3
* Fixed a bug for `Get-AzKeyVaultSecret -IncludeVersions` when current version is disabled [#14740]
* Displayed error code and message when updating purged secret [#14800]

## Version 3.4.2
* Fixed a bug for `Get-AzKeyVaultSecret -AsPlainText` if the secret is not found [#14645]

## Version 3.4.1
* Supported upcoming new API design for `Export-AzKeyVaultSecurityDomain`
* Fixed several typos in cmdlet messages [#14341]

## Version 3.4.0
* Supported specifying key type and curve name when importing keys via a BYOK file

## Version 3.3.1
* Fixed an issue in Secret Management module

## Version 3.3.0
* Added a new parameter `-AsPlainText` to `Get-AzKeyVaultSecret` to directly return the secret in plain text [#13630]
* Supported selective restore a key from a managed HSM full backup [#13526]
* Fixed some minor issues [#13583] [#13584]
* Added missing return objects of `Get-Secret` in SecretManagement module
* Fixed an issue that may cause vault to be created without default access policy [#13687]

## Version 3.2.0
* Supported "all" as an option when setting key vault access policies
* Supported new version of SecretManagement module [#13366]
* Supported ByteArray, String, PSCredential and Hashtable for `SecretValue` in SecretManagementModule [#12190]
* [Breaking change] redesigned the API surface of cmdlets related to managed HSM.

## Version 3.1.0
* Supported updating key vault tag

## Version 3.0.0
* [Breaking Change] Deprecated parameter DisableSoftDelete in `New-AzKeyVault` and EnableSoftDelete in `Update-AzKeyVault`
* [Breaking Change] Removed attribute SecretValueText to avoid displaying SecretValue directly [#12266]
* Supported new resource type: managed HSM
    - CRUD of managed HSM and cmdlets to operate keys on managed HSM
    - Full HSM backup/restore, AES key creation, security domain backup/restore, RBAC

## Version 2.2.1
* Provided the detailed date of removing property SecretValueText

## Version 2.2.0
* Added support for RBAC authorization [#10557]
* Enhanced error handling in `Set-AzKeyVaultAccessPolicy` [#4007]

## Version 2.1.0
* Added warning messages for planning to disable soft delete
* Added warning messages for planning to remove attribute SecretValueText

## Version 2.0.0
* Removed two aliases: `New-AzKeyVaultCertificateAdministratorDetails` and `New-AzKeyVaultCertificateOrganizationDetails`
* Enabled soft delete by default when creating a key vault
* Network rules can be set to govern the accessibility from specific network locations when creating a key vault
* Added support to bring your own key (BYOK)
    - `Add-AzKeyVaultKey` supports generating a key exchange key
    - `Get-AzKeyVaultKey` supports downloading a public key in PEM format
* Updated the "KeyOps" part of the help document of `Add-AzKeyVaultKey`

## Version 1.6.0
* Added a new cmdlet `Update-AzKeyVault` that can enable soft delete and purge protection on a vault
* Added support to Microsoft.PowerShell.SecretManagement [#11178]
* Fixed error in the examples of `Remove-AzKeyVaultManagedStorageSasDefinition` [#11479]
* Added support to private endpoint

## Version 1.5.2
* Added breaking change attributes to `New-AzKeyVault`

## Version 1.5.1
* Fixed duplicated text for Add-AzKeyVaultKey.md

## Version 1.5.0
* Add Name alias to VaultName attribute to make Remove-AzureKeyVault consistent with New-AzureKeyVault.

## Version 1.4.0
* Update references in .psd1 to use relative path
* Fixed error accessing value that is potentially not set
* Elliptic Curve Cryptography Certificate Management
    - Added support to specify the Curve for Certificate Policies

## Version 1.3.1
* Fixed miscellaneous typos across module

## Version 1.3.0
* Added support to specify the KeySize for Certificate Policies

## Version 1.2.0
* Updated cmdlets with plural nouns to singular, and deprecated plural names.
* Fix documentation for wildcards

## Version 1.1.0
* Added wildcard support to KeyVault cmdlets

## Version 1.0.2
* Fix tagging on Set-AzKeyVaultSecret

## Version 1.0.1
* Update incorrect online help URLs

## Version 1.0.0
* General availability of `Az.KeyVault` module
* Remove deprecated PurgeDisabled property from PS models
