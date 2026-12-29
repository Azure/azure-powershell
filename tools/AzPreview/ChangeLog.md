## 18.0.0 - January 2027
#### Az.Accounts 5.5.6
* Fixed 'Clear-AzContext' and other token cache operations ignoring 'DisableInstanceDiscovery' for private clouds.
* Upgraded common library to '1.3.115-preview'.

#### Az.Aks 7.3.0
* Added Change Safety support for additional cmdlets.

#### Az.ApplicationInsights 3.1.0
* Added Change Safety support for Application Insights write cmdlets.

#### Az.Batch 4.1.4
* Upgraded API version from 2024-07-01 to 2025-06-01.

#### Az.CloudService 3.1.0
* Added Change Safety support, including the custom cloud service VIP swap command.

#### Az.Compute 11.13.0
* Added Change Safety support.

#### Az.CosmosDB 1.23.0
* Updated the Key Vault Keys dependency to '4.11.0' to support loading alongside the updated Az.KeyVault module.
* Isolated role-definition permissions and account offer types from generated SDK model changes.
    - SQL and Table role definitions return PSPermission objects that can be passed back to the role-definition cmdlets without losing allowed or denied actions.
    - Account offer types are returned as strings, retaining values such as Standard.
    - The CLR property types for Permissions and DatabaseAccountOfferType now use PowerShell-facing types. Direct generated SDK constructor compatibility is unchanged.

#### Az.DataProtection 3.2.0
* Upgraded the DataProtection API version to '2026-07-01'
* Added '-BackupSolutionType' parameter to 'New-AzDataProtectionBackupConfigurationClientObject' for 'AzureDatabaseForPGFlexServer' datasource type
    - Use '-BackupSolutionType PhysicalBackup' with 'Initialize-AzDataProtectionBackupInstance -BackupConfiguration' to configure physical backup for PostgreSQL flexible servers

#### Az.DesktopVirtualization 6.0.2
* Fixed HTTP timeout errors being silently ignored on .NET 5+.

#### Az.Dns 2.3.0
* Added Change Safety support for additional cmdlets.

#### Az.DnsResolver 2.1.0
* Added Change Safety support.

#### Az.DocumentDB 0.1.1
* Clarified cluster creation and update help.
    - Use 'Update-AzDocumentDBMongoCluster' to change selected cluster settings.
    - Cluster updates read the current resource and send the modified typed resource using PUT.
    - Distinguished automatic regional failover from high availability and manual promotion.
* Updated DocumentDB cmdlets from service API '2026-06-01' to Preview service API
  '2026-10-15-preview' using TypeSpec.
    - The service API selection does not change the module package version or release channel.
* Added optional automatic regional failover configuration to
  'New-AzDocumentDBMongoCluster' and 'Update-AzDocumentDBMongoCluster'.
    - Use 'ServiceManagedFailoverMode' with 'Enabled' or 'Disabled'; no default is declared.
    - Unrelated updates retain the mode returned by their initial read of the cluster.
    - 'Get-AzDocumentDBMongoCluster' exposes the configured mode when returned by the service.
    - Automatic regional failover can lose writes that have not yet replicated.
    - High availability and manual Planned or Forced promotion remain separate features.
* Added 'Planned' promotion support to 'Switch-AzDocumentDBMongoCluster'.
    - Planned promotion waits for the replica to catch up with the primary before switching roles.
    - Forced promotion remains available for disaster recovery and can result in data loss.
* Corrected output metadata and help for 'Switch-AzDocumentDBMongoCluster'.
    - No output is returned by default; 'PassThru' returns Boolean true on success.
    - Aligned promotion examples and safety guidance for Planned and Forced.
* Clarified that 'New-AzDocumentDBUser' requires a Microsoft Entra principal object ID,
  not an application (client) ID.

#### Az.EdgeAction 0.1.0
* First preview release for module Az.EdgeAction

#### Az.Fleet 0.3.0
* Added Change Safety support.

#### Az.FrontDoor 2.4.0
* Added Change Safety support for Front Door write cmdlets.

#### Az.Functions 5.1.0
* Added Change Safety support for function app writes, including auxiliary resource creation and cleanup.

#### Az.HorizonDB 0.1.0
* First preview release for module Az.HorizonDB

#### Az.KeyVault 6.7.0
* Added a warning to secret cmdlets when the URI in '-Id' does not use HTTPS or its host does not match the Key Vault DNS suffix of the active Azure environment. These URIs will be blocked in a future release.
* Added External Key Management (EKM) connection management and external key creation for Managed HSM (Hardware Security Module). Related work [#29775].
* Added preview commands for outbound EKM Private Link endpoints, operation status, and waiting for provisioning or approval.
* Added the preview 'ConnectivityMode' parameter to EKM connection creation and updates.
* Updated 'Azure.Security.KeyVault.Keys' to '4.11.0' and 'Azure.Security.KeyVault.Administration' to '4.9.0-beta.4' to support EKM and preview outbound Private Link.
    - Requires Az.Accounts 5.5.5 or later. When using Az.CosmosDB in the same session, update it to the release with the matching Keys SDK.
* Added Change Safety support for additional cmdlets.

#### Az.Monitor 8.1.1
* Fixed 'Update-AzAutoscaleSetting' not applying changes to existing autoscale settings.

#### Az.NetAppFiles 2.1.0
* Corrected the 'New-AzNetAppFilesVolume' help example to pass an export policy object instead of an individual rule.
* Enabled existing regression tests for account, backup-status, volume, volume-group and cache operations in continuous integration.
* Updated to API version 2026-09-01.
* Updated 'Get-AzNetAppFilesVolumeBackupStatus' to use the current backup-status API while preserving its output properties.
* Added '-LdapServerType' to 'New-AzNetAppFilesVolume' and 'New-AzNetAppFilesVolumeGroup', and included 'LdapServerType' in volume output.
* Fixed 'New-AzNetAppFilesVolumeGroup' to enable LDAP when '-LdapServerType' was supplied for NFS (Network File System) members and apply SMB (Server Message Block) opportunistic locking only to CIFS (Common Internet File System) members.
* Added '-SmbOplock' for SMB (Server Message Block) opportunistic locking to 'New-AzNetAppFilesVolume', 'Update-AzNetAppFilesVolume', 'New-AzNetAppFilesVolumeGroup', 'New-AzNetAppFilesCache' and 'Update-AzNetAppFilesCache', and included 'SmbOplocks' in output.
* Breaking change: removed deprecated subvolume operations, types, and 'EnableSubvolumes' properties from the management SDK (Software Development Kit), and changed generated model constructor signatures.
* Changed the LDAP server-type value from 'OpenLDAP' to 'OpenLdap' to match API version 2026-09-01.

#### Az.Network 8.7.0
* Added 'NetworkAdapterIndex' support to create, retrieve, and update network interfaces with 'New-AzNetworkInterface', 'Get-AzNetworkInterface', and 'Set-AzNetworkInterface'.
* Upgraded Network SDK to API version '2026-07-01'.
    - Added '-CreateMode' and '-RemotePerimeterId' to 'New-AzNetworkSecurityPerimeter' for geo-linked perimeters.
    - Added '-AsJob' and '-NoWait' to 'New-AzNetworkSecurityPerimeter' for asynchronous creation.
* Added SNI (Server Name Indication) and certificate validation relaxation properties for Application Gateway Layer 4 (TCP/TLS) proxy
    - Added properties 'PickServerNameIndicationFromBackendAddress', 'ValidateCertChainAndExpiry' and 'ValidateSNI' to Application Gateway Backend Settings, as well as support for them in the following cmdlets:
        - 'New-AzApplicationGatewayBackendSetting'
        - 'Add-AzApplicationGatewayBackendSetting'
        - 'Set-AzApplicationGatewayBackendSetting'
    - Added properties 'ServerNameIndication' and 'PickServerNameIndicationFromBackendSettings' to Application Gateway Probes, as well as support for them in the following cmdlets:
        - 'New-AzApplicationGatewayProbeConfig'
        - 'Add-AzApplicationGatewayProbeConfig'
        - 'Set-AzApplicationGatewayProbeConfig'
    - Requires Network API version 2026-07-01 [Azure/azure-rest-api-specs#48804](https://github.com/Azure/azure-rest-api-specs/pull/48804)

#### Az.NetworkSecurity 0.1.2
* Fixed missing spaces in parameter help for creating NeuroShields and registering protected resources.

#### Az.PostgreSqlFlexibleServer 0.2.0
* Updated Az.PostgreSqlFlexibleServer cmdlets to use the 2026-10-01 Azure Database for PostgreSQL Flexible Server API.

#### Az.RecoveryServices 7.17.1
* Removed the outdated warning from 'New-AzRecoveryServicesAsrReplicationProtectedItem' that Azure Site Recovery does not support Trusted Launch VMs; Azure-to-Azure replication of Trusted Launch VMs is supported
* Fixed 'Set-AzRecoveryServicesAsrVaultContext' failing with 'Object reference not set to an instance of an object' for vaults without extended info
    - The cmdlet now creates the vault extended info when the service reports it does not exist, as it did before version 7.10.0

#### Az.RedisEnterpriseCache 2.2.0
* Added Change Safety support.

#### Az.Resources 10.3.0
* Fixed 'New-AzResourceGroupDeployment', 'New-AzDeployment', 'New-AzManagementGroupDeployment' and 'New-AzTenantDeployment' ignoring '-ValidationLevel' for the deployment. [#30566]
* Fixed Az.Resources to invoke the Bicep CLI using the full path resolved from PATH.
* Added Change Safety support for Authorization and Data Boundary cmdlets.
* Fixed deployment cmdlets failing to bind a prompted 'secureString' template parameter that defines 'minLength' and 'maxLength' [#8770]
* Fixed deployment and deployment stack cmdlets using a wrong URI to download the template when '-QueryString' was set and '-TemplateUri' already had a query string [#30568]

#### Az.Sftp 1.0.0
* General availability for module Az.Sftp

#### Az.Sovereign 0.1.0
* First preview release for module Az.Sovereign

#### Az.Storage 9.9.0
* Added Change Safety support for additional cmdlets.

#### Az.Websites 4.4.0
* Added Change Safety support for additional cmdlets.

## 17.1.0 - December 2026
#### Az.Aks 7.2.2
* Fixed 'Get-AzAksCluster -Id' ignoring the subscription embedded in the resource ID and using the current context subscription instead
    - The cmdlet now correctly uses the subscription from the provided resource ID
    - Fixed issue [#29928]

#### Az.Batch 4.1.3
* Changed 'New-AzBatchApplicationPackage' to attempt cleanup after a failed upload only if the version was not found before the create or update request and the later read shows it 'Pending' with the same non-blank ETag. Another upload of the same version can still race with the delete.
* Fixed 'New-AzBatchComputeNodeUser' and 'Set-AzBatchComputeNodeUser' sending the expiry time 0001-01-01 when '-ExpiryTime' isn't specified. They now omit 'expiryTime' when it isn't specified, so the service default applies.
* Fixed 'Get-AzBatchSupportedVirtualMachineSku -MaxResultCount' returning every VM size. It now returns at most that many.
* Fixed 'New-AzBatchPool', 'Set-AzBatchPool', 'New-AzBatchTask' and other cmdlets failing with 'Object reference not set to an instance of an object' when an environment setting has no value.
* Fixed 'Set-AzBatchPool', 'New-AzBatchTask' and other cmdlets dropping the identity reference of resource files, which nodes use to download the files from Azure Storage.
* Fixed 'New-AzBatchPool', 'New-AzBatchTask', 'New-AzBatchJob' and other cmdlets sending an empty bind mount list, which mounts no folders into the container, when 'ContainerHostBatchBindMounts' of a 'PSTaskContainerSettings' object was set or changed after the object was created.
* Started moving Az.Batch from 'Microsoft.Azure.Batch' (Track 1) to 'Azure.Compute.Batch' (Track 2). No cmdlet uses the new SDK yet.
    - Added 'Azure.Compute.Batch' 1.0.0 as a dependency.
    - Added a conversion that shows 'Azure.Compute.Batch' errors the same way as today's errors.
    - Added helpers that keep '-MaxCount', '-Select' and '-Expand' working the same way with 'Azure.Compute.Batch'.
    - Added workarounds for three 'Azure.Compute.Batch' 1.0.0 issues until a newer version fixes them: counts and sizes the service sends as numbers, registry server addresses, and VM extension settings that aren't text.
    - Added the mapping between 'Azure.Compute.Batch' and the PS objects that several cmdlets share (start task, resource files, user identity, container settings, application packages, metadata).
    - Added reading statistics in full precision: 'Azure.Compute.Batch' 1.0.0 keeps only about 7 digits of 16 statistics values.

#### Az.Network 8.5.0
* Added load balancer configuration for managed NVAs in hubs and VNets and individual Permanent Internet Ingress rules.
    - Added 'New-AzNetworkVirtualApplianceLoadBalancerConfiguration' and '-LoadBalancerConfiguration' on NVA creation/update and ingress rule builders.
    - Supports Default, SourceIP, and SourceIPProtocol distribution with idle timeouts from 4 to 100 minutes.
    - Omitting configuration on NVA update resets existing settings to Default distribution and a 5-minute timeout, matching REST PUT semantics.
* Upgraded Network SDK to API version '2026-05-01'.

#### Az.NetworkSecurity 0.1.1
* Fixed module help metadata so the Az.NetworkSecurity reference documentation can be published.

#### Az.RecoveryServices 7.17.0
* Updated Az.RecoveryServices.SiteRecovery to use API version 2026-11-01.
* Added Confidential VM (CVM) support for Azure-to-Azure replication, including per-disk encryption settings and failover identity configuration.

#### Az.Search 0.13.0
* Added support for the 2026-11-01 Resource Provider API.
* Added support for the Serverless SKU.
* Added 'KnowledgeRetrievalMode' to 'New-AzSearchService' and 'Set-AzSearchService' to configure the agentic retrieval billing plan.
* Added knowledge retrieval billing-plan information to search service output.

#### Az.Websites 4.3.1
* CodeQL scan rules ignored.

## 17.0.0 - November 2026
#### Az.Accounts 5.5.5
* Fixed 'Method not found' errors on PowerShell 7.6 when a module uses an Azure SDK whose models implement 'IJsonModel'.
    - Az.Accounts now uses the runtime copy of a shared .NET assembly, such as 'System.Text.Json', when it is the same version or newer than the copy Az.Accounts ships, so only one copy is loaded.
* Upgraded 'Azure.Core' dependency from 1.57.0 to 1.64.0.
* Upgraded 'System.ClientModel' dependency from 1.13.0 to 1.16.0.
* Upgraded MSAL dependencies ('Microsoft.Identity.Client', 'Microsoft.Identity.Client.Extensions.Msal', 'Microsoft.Identity.Client.Broker') from 4.84.0 to 4.90.0.
* Upgraded 'Microsoft.Identity.Client.NativeInterop' from 0.20.4 to 0.20.6.
* Upgraded 'System.Text.Json', 'System.Memory.Data', 'Microsoft.Bcl.AsyncInterfaces' and related .NET dependencies from 10.0.3 to 10.0.10.
* Added 'System.Net.ServerSentEvents' 10.0.10 as a dependency of 'System.ClientModel'.

#### Az.AIInfraOptimization 0.1.0
* First preview release for module Az.AIInfraOptimization

#### Az.ApiManagement 4.2.2
* Fixed 'Get-AzApiManagementBackend' credential mapping for backend query and header values that include redacted null entries such as 'sig: null'.
    - The cmdlet now preserves the existing redaction behavior while avoiding exceptions when null values are present in backend credentials.

#### Az.Automation 1.13.0
* Added cmdlets for Runtime Environment management
  * 'Get-AzAutomationRuntimeEnvironment'
  * 'New-AzAutomationRuntimeEnvironment'
  * 'Set-AzAutomationRuntimeEnvironment'
  * 'Remove-AzAutomationRuntimeEnvironment'
* Added cmdlets for Runtime Environment Package management
  * 'Get-AzAutomationRuntimeEnvironmentPackage'
  * 'New-AzAutomationRuntimeEnvironmentPackage'
  * 'Set-AzAutomationRuntimeEnvironmentPackage'
  * 'Remove-AzAutomationRuntimeEnvironmentPackage'

#### Az.Batch 4.1.2
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229
* Fixed 'Set-AzBatchAccount' resetting account settings it doesn't change, such as public network access, allowed authentication modes and the auto-storage account. It now uses the update operation.

#### Az.Cdn 7.0.0
* Upgraded classic CDN to API version 2026-10-01, shared with Azure Front Door.
* Removed standalone EdgeAction resource cmdlets, including attachment, execution filter, version and version-code operations. EdgeAction delivery-rule associations remain supported.
* Removed 'New-AzFrontDoorCdnSecretUrlSigningKeyParametersObject' and the legacy 'UrlSigningKey' secret and 'AfdUrlSigning' rule action models. Other URL signing actions remain available.

#### Az.Commvault 0.1.0
* First preview release for module Az.Commvault

#### Az.Compute 11.12.0
* Removed unused MD5 calculations from disk and blob uploads and switched disk and blob upload lock names and deterministic Azure Enhanced Monitoring test IDs to SHA-256.
* Added 'Set-AzSnapshotImmutabilityPolicy' and 'Remove-AzSnapshotImmutabilityPolicy', and exposed typed immutability policy details consistently in snapshot results. [Azure/azure-powershell-cmdlet-review-pr#1579]
* Added a preview message to 'New-AzCapacityReservationGroup' indicating that the Open Capacity Reservation feature is in preview.

#### Az.ContainerRegistry 5.2.1
* Validated registry names and login-server labels before container registry data-plane requests.
    - Accepted a single hyphen followed by a variable-length ASCII alphanumeric suffix, up to 63 characters in total.
    - Used explicit hyphenated labels, including Domain Name Label (DNL) and legacy labels, directly without Azure Resource Manager discovery.
* Updated 'Connect-AzContainerRegistry' credential handling.
    - Passed credentials as data rather than executable PowerShell.
* Updated container registry login-server discovery.
    - Used Azure Resource Manager when available; otherwise warned and used the input with the environment suffix.
    - Reused successful discovery results for the same registry and context within the client.
* Updated 'Connect-AzContainerRegistry -ExposeToken'.
    - Returned the same login server used for authentication.

#### Az.IotHub 2.9.3
* Updated 'Microsoft.Extensions.DependencyInjection.Abstractions' dependency from '10.0.3' to '10.0.10'.

#### Az.NetAppFiles 2.0.0
* Removed deprecated subvolume cmdlets and aliases, the 'EnableSubvolume' volume parameter, and 'EnableSubvolumes' output properties.
* Updated to API version 2026-08-01.
* Added Lightweight Directory Access Protocol (LDAP) configuration support to 'New-AzNetAppFilesAccount', 'Set-AzNetAppFilesAccount', and 'Update-AzNetAppFilesAccount', and added 'LdapConfiguration' to account output.
* Added 'Update-AzNetAppFilesAccountLdapBindPassword' to refresh the LDAP bind password from Azure Key Vault.

#### Az.Network 8.4.1
* Fixed VirtualNetworkGateway command lets to fetch radius secrets before calling PUT on gateway.

#### Az.NetworkSecurity 0.1.0
* First preview release for module Az.NetworkSecurity

#### Az.RedisEnterpriseCache 2.1.0
* Upgraded code generator. See [here](https://go.microsoft.com/fwlink/?linkid=2340249).
* Added support for API version 2026-09-01
* Added 'Get-AzRedisEnterpriseCacheMigration' cmdlet to get information about a migration from an Azure Cache for Redis Basic, Standard, or Premium cache to Azure Managed Redis
* Added 'Start-AzRedisEnterpriseCacheMigration' cmdlet to start a migration from an Azure Cache for Redis Basic, Standard, or Premium cache to Azure Managed Redis
* Added 'Undo-AzRedisEnterpriseCacheMigration' cmdlet to cancel or rollback a migration from an Azure Cache for Redis Basic, Standard, or Premium cache to Azure Managed Redis
* Added 'Test-AzRedisEnterpriseCacheMigration' cmdlet to validate whether an Azure Cache for Redis Basic, Standard, or Premium cache can be migrated to Azure Managed Redis
* Added 'Invoke-AzRedisEnterpriseCacheClusterUnlinkMigratedEndpoint' and 'Invoke-AzRedisEnterpriseCacheMigrationUnlinkMigratedEndpoint' cmdlets to unlink endpoints after migrations from Azure Cache for Redis Enterprise and Azure Cache for Redis Basic, Standard, or Premium, respectively
* Added 'MaintenanceConfigurationMaintenanceWindow' parameter to 'New-AzRedisEnterpriseCache' and 'Update-AzRedisEnterpriseCache' for configuring maintenance windows
* Added 'NotifyKeyspaceEvents' parameter to 'New-AzRedisEnterpriseCache', 'New-AzRedisEnterpriseCacheDatabase', and 'Update-AzRedisEnterpriseCacheDatabase' for configuring keyspace notifications

#### Az.Resiliency 0.1.0
* First preview release for module Az.Resiliency

#### Az.Resources 10.2.3
* Updated 'Microsoft.Extensions.DependencyInjection.Abstractions' dependency from '10.0.3' to '10.0.10'.

#### Az.StackHCI 3.0.1
* Fixed node-local Remote Support, virtual machine (VM) attestation, attestation, and logs-directory cmdlets to work without an Azure login.
    - Avoided unnecessary local remoting sessions in Remote Support checks, 'Enable-AzStackHCIAttestation', 'Disable-AzStackHCIAttestation', and 'Get-AzStackHCILogsDirectory'.

#### Az.Storage 9.8.0
* Updated Storage management operations to API version 2026-09-01.
* Added 'PublishIpv6Endpoint' to 'New-AzStorageAccount' and 'Set-AzStorageAccount' to enable or disable IPv6 storage endpoint publishing.
    - Exposed 'DualStackEndpointPreference' on Storage account output, including 'Get-AzStorageAccount' results.
* Added per-service Shared Key controls, cross-tenant delegation SAS (shared access signature) controls, user-bound delegation SAS enforcement, Blob Access Point enablement, and Turbo Tier settings to 'New-AzStorageAccount' and 'Set-AzStorageAccount'.
    - Disabling Turbo Tier omits an existing target percentage to avoid a service validation error.
* Added commands to manage context caches, their managed identities and containers, and advanced platform metrics rules.
    - Made 'Get-AzStorageAdvancedPlatformMetricsRule' list rules by default and retrieve a specific rule through its resource identity.
    - Aligned command discovery metadata with listing metrics rules and deleting the container-level capacity metrics rule.
    - Made 'Update-AzStorageContextCacheContainer' return the updated container after an asynchronous update.
* Added commands to manage Blob Access Point configurations and test proposed or existing connections.
    - Made 'Update-AzStorageBlobAccessPointConfiguration' return the updated configuration after an asynchronous update.
* Added Blob Access Point attachment parameters to 'New-AzRmStorageContainer' and attachment details to container output.
* Added file share guardrail limits and network security perimeter service tags to management output.

#### Az.StorageSync 2.7.2
* Updated the 'Set-AzStorageSyncServer' help description to explain that the cmdlet patches a server's managed identity and re-establishes the trust relationship between the server and its storage sync service, and updated the example to use a placeholder for 'ServerId'

## 16.5.0 - November 2026
#### Az.Accounts 5.5.4
* Fixed 'Get-AzAccessToken -ResourceUrl' help; replaced Azure AD Graph with Microsoft Graph.
* Clarified 'Add-AzEnvironment'/'Set-AzEnvironment -AzureKeyVaultDnsSuffix' format.
* Fixed login terminology.

#### Az.AksArc 0.2.0
* Restored the 'ExtendedLocationName' parameter name.
* Removed 'InputObject' from 'Get-AzAksArcNodepool' and 'New-AzAksArcNodepool'.
* Restricted 'New-AzAksArcCluster' parameters 'VnetId' and 'EnableAzureHybridBenefit' to 'CreateExpanded'; delegated network validation to the webhook.
* Fixed JSON parameter sets in 'New-AzAksArcVirtualNetwork'.
* Added 'ClusterName', 'ResourceGroupName' and 'SubscriptionId' to 'Remove-AzAksArcNodepool' parameter set 'Delete'; fixed 'InputObject' handling.
* Made 'Update-AzAksArcCluster -SubscriptionId' mandatory, enabled autoscaling parameters in all sets, and fixed early exit after nodepool updates.
* Updated 'Update-AzAksArcNodepool':
    - Added 'ClusterName', 'ResourceGroupName', 'SubscriptionId' and 'Name' to 'UpdateExpanded'.
    - Removed 'AutoScaling'; renamed 'CreateViaIdentityExpanded' to 'UpdateViaIdentityExpanded'.
    - Added 'MaxPod', 'OSSku' and 'OSType'; fixed 'InputObject' handling.

#### Az.ApiManagement 4.2.1
* Removed non-public endpoints from the 'Get-AzApiManagementNetworkStatus' example.

#### Az.Cdn 6.3.0
* Updated Front Door to API 2026-10-01; added server TLS (Transport Layer Security) groups, post-quantum key exchange, origin certificate name validation and EdgeAction 'ClientResponse'. Preserved existing features/URL signing compatibility.
* Kept classic CDN on API 2026-04-01-preview and standalone EdgeAction on 2024-07-22-preview. Use Az.EdgeAction for the stable API.
* Fixed Change Safety parameter forwarding.
* Announced standalone EdgeAction removal in Az.Cdn 7.0.0/Az 17.0.0 on November 15, 2026; no behavior changes/warnings yet. Delivery-rule actions and URL signing are unaffected.
* Added classic Front Door/Microsoft CDN migration cutover guidance.

#### Az.Chaos 0.2.0
* Migrated to Chaos Studio V2 API 2026-05-01-preview.
    - Removed V1 experiment, execution, capability, target and model helper cmdlets.
    - Added workspace, recommendation, scenario, configuration, validation, permission, run, discovery, evaluation and model helper cmdlets.
* Added 'Start-AzChaosScenarioRun' with configuration validation and guards for unevaluated catalog scenarios.
* Added 'Invoke-AzChaosWorkspaceScenarioEvaluation' for discovery and evaluation, and 'Initialize-AzChaosWorkspace' for identity-safe setup.
* Added 'Repair-AzChaosScenarioConfigurationResourcePermission -WhatIfMode' for service-side simulation, distinct from '-WhatIf'.
* Corrected scenario action and managed identity examples.
* Raised the minimum Az.Accounts version from 5.0.2 to 5.5.1.

#### Az.CloudHealth 0.1.1
* Updated to API 2026-11-01.

#### Az.CloudHsm 0.1.1
* Updated to API 2025-12-01-preview.
* Added 'New-AzCloudHsm -Sku' completions: 'Standard_B1v2', 'Standard_B5v2', 'Standard_B10v2', 'Standard_B15v2', 'Standard_B20v2'.
* Changed 'ICloudHsmCluster.IdentityUserAssignedIdentity' from 'IUserAssignedIdentities' to 'IManagedServiceIdentityUserAssignedIdentities'.

#### Az.Compute 11.11.0
* Added preview FlexProfile support with 'PreferredVMSize' for virtual machine creation and updates, and FlexProfile details in 'Get-AzVM' model output. Requires feature registration and regional availability.
* Added soft delete policy controls to Azure Compute Gallery cmdlets, along with recycle-bin discovery and image version restore cmdlets. Permanent deletion can be requested with '-BypassSoftDelete'.
* Updated Azure Compute Gallery cmdlets to use API version 2026-03-03.
* Updated Azure Compute cmdlets with two new features from API version 2026-04-01.
* Added Compute Gallery soft delete policies, recycle-bin discovery and image version restore; '-BypassSoftDelete' permanently deletes.
* Updated Gallery to API 2026-03-03 and added two Compute features from API 2026-04-01.

#### Az.ComputeFleet 0.3.0
* Upgraded from API 2026-04-01-preview to stable 2026-08-01.
* [Breaking change] Removed 'ZoneAllocationPolicyDistributionStrategy' and 'ZoneAllocationPolicyZonePreference' from 'New-AzComputeFleet', 'Set-AzComputeFleet' and 'Update-AzComputeFleet'. Update scripts before upgrading; 'Zone' remains but is not a replacement.
* Fixed newer TypeSpec support without changing the generation toolchain.
* Updated Launch mode, identity and partial-update examples.

#### Az.ConnectedMachine 1.2.0
* Updated to API 2026-06-16-preview.
* Added 'Get-AzConnectedExtensionPublisher', 'Get-AzConnectedExtensionType' and 'Get-AzConnectedExtensionMetadataV2'.
* Changed run command 'RunAsPassword' from 'String' to 'SecureString'.
* Removed identity properties 'OSType' and 'MetadataName', and private link scope properties 'SystemData*'.

#### Az.DataProtection 3.1.1
* Added Cosmos DB item-level restore to 'New-AzDataProtectionRestoreConfigurationClientObject' and 'Initialize-AzDataProtectionRestoreRequest'; select databases or database/container pairs with '-ResourceIdentifier'.
* Fixed 'Initialize-AzDataProtectionRestoreRequest' with '-UseSystemAssignedIdentity' or '-UserAssignedIdentityArmId'.

#### Az.DocumentDB 0.1.0
* First preview release for module Az.DocumentDB

#### Az.EdgeAction 1.0.0
* General availability for module Az.EdgeAction
* Updated parameters; documented tag replacement, JSON-based clearing and immutable properties.
* Tag updates preserve the default version; switch with 'Switch-AzEdgeActionVersionDefault'.
* Clarified subscriptions for code retrieval/default-version switching.

#### Az.EventHub 5.8.0
* Updated default API to 2026-07-01-preview.
* Added Fabric shortcuts: 'Get-AzEventHubFabricShortcut', 'New-AzEventHubFabricShortcut', 'Remove-AzEventHubFabricShortcut', 'Approve-AzEventHubFabricShortcut' and 'Invoke-AzEventHubRejectFabricShortcut'.
* Added 'Get-AzEventHubUpgradePreferencesOperation' and 'New-AzEventHubUpgradePreferencesOperation'.

#### Az.KeyVault 6.6.2
* Upgraded the Key Vault control plane API version to '2026-05-15'.
    - Added Managed HSM SKU values to 'New-AzKeyVaultManagedHsm'.
* Fixed name availability and managed hardware security module region cmdlets with API 2026-02-01.

#### Az.Marketplace 1.0.0
* Made Az.Marketplace generally available.

#### Az.Migrate 3.2.0
* Added 'TargetVMSecurityOption' (Standard/TrustedLaunch) and 'EnableSecureBoot' to 'New-AzMigrateLocalServerReplication' and 'Set-AzMigrateLocalServerReplication'. Trusted Launch enables Secure Boot and virtual Trusted Platform Module (vTPM). Trusted Launch/Secure Boot require Generation 2 targets.
* Blocked disabling source-enabled Secure Boot; skipped checks if source state is unknown.
* Changed 'Initialize-AzMigrateLocalReplicationInfrastructure' cache grants to Storage Account Contributor (was Contributor) for the vault identity/source/target appliance applications.

#### Az.Network 8.4.0
* Updated replication vault Private Link to API 2026-05-01 and Network SDK to 2026-03-01/2026-01-01.
* Added 'CapacityProviderId' to 'New-AzVirtualNetworkAppliance' and 'Update-AzVirtualNetworkAppliance'.
* Added ExpressRoute link aggregation group (LAG) authorization/key cmdlets.
* Added managed Network Virtual Appliance IPv6/dual-stack via 'AddressFamily' (IPv4 default on creation; unchanged if omitted on update). Added read-only family, IPv6 prefix/private address output and interface public/private IPv6 addresses.
* Added DDoS (Distributed Denial of Service) custom policy TCP/UDP mitigation rule management, IP prefix/geographic Deny/Permit matches and policy integration [Azure/azure-rest-api-specs#46716](https://github.com/Azure/azure-rest-api-specs/pull/46716).
* Added 'New-AzVirtualNetworkApplianceCapability', 'Get-AzVirtualNetworkApplianceCapability' and 'Remove-AzVirtualNetworkApplianceCapability'.
* Added 'Get-AzDdosCustomPolicyDetectionRule' and 'Set-AzDdosCustomPolicyDetectionRule' for API 2025-07-01 [#29387].
* Expanded Change Safety support and fixed parameter forwarding.
* Added provider-led ExpressRoute cross-connection migration and circuits on 'ExpressRouteLag'.
* Added First Party Service Tag associations to 'New-AzPublicIpPrefix'.
* Added 'MigrateGatewayForPointToSiteProfile'; fixed 'New-AzVirtualNetworkGatewayMigrationParameter -MigrationType'.
* Added Application Gateway advanced routing/rule type 'AdvancedRouting'.
* Added mutual TLS (Transport Layer Security) 'VerifyClientAuthMode' to 'New-AzApplicationGatewayClientAuthConfiguration' and 'Set-AzApplicationGatewayClientAuthConfiguration'.
* Fixed 'New-AzVirtualHubVnetConnection -EnableOnlyIpv6Peering' boolean conversion.
* Added IPAM (IP Address Management) pool size bounds to creation/updates/output.
* Added 'Get-AzExpressRouteCircuitAuthorizationKey' and 'Get-AzExpressRoutePortAuthorizationKey'.
* Added Application Gateway WAF (Web Application Firewall) rule set display name/paranoia level output and CAPTCHA.
* Added 'SourceGeoLocation' and 'DestinationGeoLocation' to 'New-AzFirewallPolicyNetworkRule'.
* Removed 'FormatVersion' validation from 'New-AzNetworkWatcherFlowLog' and 'Set-AzNetworkWatcherFlowLog'.

#### Az.RecoveryServices 7.16.0
* Supported SQL instance snapshot backup features.
* Stopped Backup cmdlets overriding session-wide HTTPS certificate validation.

#### Az.RedHatOpenShiftHcp 0.1.0
* First preview release for module Az.RedHatOpenShiftHcp

#### Az.Relationships 0.1.1
* Updated to API 2026-08-01.
* Added relationship listing, service group dependency management and subscription/resource group contains relationship listing.
* Updated member relationship commands to accept the source service group ID and derive the target from the scoped resource.

#### Az.Relay 3.1.0
* Updated to API 2026-07-01-preview.
* Added dedicated clusters: 'Get-AzRelayCluster', 'New-AzRelayCluster', 'Set-AzRelayCluster', 'Remove-AzRelayCluster', 'Get-AzRelayClusterNamespace', 'Get-AzRelayClusterSku' and 'Get-AzRelayClusterAvailableClusterRegion'.
* Allowed 'Set-AzRelayCluster' tag/capacity updates without 'Location'/'SkuCapacity'.
* Added 'ClusterArmId'/'MinimumTlsVersion' to 'New-AzRelayNamespace'/'Update-AzRelayNamespace'.
* Fixed 'Update-AzRelayNamespace' async Accepted responses.

#### Az.Resources 10.2.2
* Expanded deployment stack What-If create/delete details, including potential changes; removed redundant headers and aligned JSON formatting with Azure CLI [Azure/azure-cli#34156](https://github.com/Azure/azure-cli/pull/34156).
* Updated 'Microsoft.Extensions.Caching.Memory' from 2.2.0 to 10.0.3.

#### Az.ServiceBus 4.4.1
* Updated default API to 2026-07-01-preview.

#### Az.ServiceGroups 0.1.1
* Updated to API 2026-08-01.
* Added 'AttributeCriticality' to 'New-AzServiceGroup' and 'Update-AzServiceGroup'.
* Removed unsupported 'Get-AzServiceGroupAncestor'.

#### Az.Sql 7.3.0
* Added 'LockImmutability'/'ImmutabilityStatus' to 'Set-AzSqlDatabaseBackupShortTermRetentionPolicy' and 'Set-AzSqlInstanceDatabaseBackupShortTermRetentionPolicy'. Locking requires live Managed Instance databases and irreversible-action confirmation ('-Force' skips).
* Added Managed Instance long-term immutability to 'Set-AzSqlInstanceDatabaseBackupLongTermRetentionPolicy' and policy/backup output.
* Added 'Lock-AzSqlInstanceDatabaseLongTermRetentionBackupImmutability' and 'Remove-AzSqlInstanceDatabaseLongTermRetentionBackupImmutability' for time-based immutability.
* Added legal holds via 'Set-AzSqlInstanceDatabaseLongTermRetentionBackupLegalHold' and 'Remove-AzSqlInstanceDatabaseLongTermRetentionBackupLegalHold'.

#### Az.StorageMover 2.2.0
* Updated to API 2026-05-01.
* Added 'Invoke-AzStorageMoverReconcileJobDefinition' for active runs.
* Added cross-tenant transfers: 'EnableCrossTenantTransfer'/'AllowedStorageAccount' on blob/SMB (Server Message Block) endpoints; 'IsCrossTenantJob', 'CrossTenantEndpointTenantId'/'CrossTenantEndpointResourceId' on 'New-AzStorageMoverJobDefinition'.
* Added endpoint 'EndpointKind', NFS (Network File System) 'NFSv4_1', and 'SourceType' FSX-EFS (NFS)/FSX-SMB (SMB).
* Added hourly 'ScheduleRepeatInterval', 'SyncMode'/'MoverSyncedUntil' to job creation/updates and job type 'OnPremToCloudAgentLess'.

#### Az.StorageSync 2.7.1
* Preserved 'Set-AzStorageSyncServer' identity token errors and added server-specific guidance.
* Added 'ServerId' to the help example and documented elevated sessions for Azure Arc-enabled servers.

#### Az.TrafficManager 1.6.0
* Added 'New-AzTrafficManagerProfile -RecordType' (A, AAAA or CNAME), returned by profile get/create/set cmdlets [#29711].
* Updated to API 2026-09-01.

#### Az.Websites 4.3.0
* Added 'AsyncScalingEnabled' to 'New-AzAppServicePlan' and 'Set-AzAppServicePlan' to enable or disable asynchronous scaling for dedicated App Service plans
* Added Managed Instance identities, scripts, mounts, registry adapters, networking and Remote Desktop Protocol (RDP) to 'New-AzAppServicePlan'/'Set-AzAppServicePlan'.
* Added 'Get-AzAppServicePlanManagedInstance' (worker IPs/status), 'Restart-AzAppServicePlanManagedInstance' (recycling) and 'Get-AzAppServicePlanRdpCredential' (secure RDP credentials).
* Removed unsupported 'New-AzStaticWebApp' identity/JSON sets.

## 16.4.0 - October 2026
#### Az.ArtifactSigning 0.2.2
* Fixed token audience mismatch causing '401 Unauthorized' on Artifact Signing endpoints by removing the trailing slash in the authentication resource URL. [#30138]

#### Az.CloudHealth 0.1.0
* First preview release for module Az.CloudHealth

#### Az.Compute 11.10.0
* Added '-ScheduleProfileStart' and '-MinimumCommitmentDayCount' parameters to 'New-AzCapacityReservation' to create Future Capacity Reservations, and surfaced the read-only 'ScheduleProfile' (including 'ModifiableUntil') and instance view 'ReservationStateInfo' on 'Get-AzCapacityReservation' output.
* Added 'SpotPlus' as a supported value for the '-Priority' parameter of 'New-AzVM', 'New-AzVMConfig', 'New-AzVmss', and 'New-AzVmssConfig'.
    - 'SpotPlus' is the next generation of Azure Spot for VM (Virtual Machine) and VMSS (Virtual Machine Scale Set) deployments, and offers higher reliability and longer running time than 'Spot'.
    - '-EvictionPolicy' and '-MaxPrice' behave the same way as they do for 'Spot'.
    - Requires the 'Microsoft.Compute/SpotPlus' subscription feature to be registered, and a region where the feature is enabled.
* For 'New-AzVM': If the extension-version catalogue lookup fails, the cmdlet uses the default BGInfo (Background Information) extension version, and installation failures now emit a warning rather than terminating the cmdlet.
* Added cmdlets and parameters to configure first-party service tags for implicit public IP addresses on VMs (Virtual Machines) and VMSS (Virtual Machine Scale Sets).
* Added extension release metadata support to 'Get-AzVMExtensionImage'.
    - Use '-Expand Properties' when listing extension versions to include release category, urgency level, and run profile metadata. [Azure/azure-powershell-cmdlet-review-pr#1571](https://github.com/Azure/azure-powershell-cmdlet-review-pr/issues/1571)

#### Az.ContainerInstance 5.1.0
* Added Change Safety support.

#### Az.ContainerRegistry 5.2.0
* Added Change Safety support for additional cmdlets.

#### Az.DataFactory 1.20.2
* Updated the 'Update-AzDataFactoryV2IntegrationRuntime' example output to use a public service URL.

#### Az.DataProtection 3.1.0
* Upgraded the DataProtection API version to '2026-06-01' (general availability), which natively models the Azure Elastic SAN (Storage Area Network) backup and restore types
* Added 'AzureElasticSAN' datasource support for backup and restore
    - Added '-ResourceSelector' parameter to 'New-AzDataProtectionBackupConfigurationClientObject' for selecting the volume to back up (the service currently supports one volume per backup instance)
    - Added '-ResourceIdentifier' and '-ResourceNameOverride' parameters to 'New-AzDataProtectionRestoreConfigurationClientObject' for selecting and optionally renaming the volume to restore
    - Enabled 'AzureElasticSAN' in 'Initialize-AzDataProtectionRestoreRequest' and 'Set-AzDataProtectionMSIPermission'
* Added cost management granularity support to backup vault creation and update cmdlets
    - Added '-CostManagementGranularity' parameter to 'New-AzDataProtectionBackupVault' and 'Update-AzDataProtectionBackupVault'
    - Allowed values are 'VaultLevel', 'ProtectedItemLevel', 'ProtectedItemWithParentTag'

#### Az.Discovery 1.0.0
* General availability for module Az.Discovery

#### Az.EventGrid 2.3.0
* Added Change Safety support.

#### Az.EventHub 5.7.0
* Added Change Safety support for additional cmdlets.
* Fixed Change Safety parameter forwarding in custom read-before-write and GeoDR cmdlets.

#### Az.Kusto 3.1.0
* Added Change Safety support.

#### Az.Maintenance 1.7.1
* Changed scheduled event approval failures to terminating PowerShell errors displaying the HTTP status and service error JSON. HTTP 200 and list HTTP 207 responses remain normal output.
* Updated 'Approve-AzScheduledEventList' to return multi-status results through 'Error.Details' with target IDs supplied by the service.

#### Az.ManagedServiceIdentity 2.1.0
* Added Change Safety support.

#### Az.Migrate 3.1.0
* Updated Azure Data Replication API version from 2024-09-01 to 2026-05-01
* Added 'MigrateAsArcVM' parameter to 'New-AzMigrateLocalServerReplication' to support migrating VMs as Azure Arc-enabled VMs

#### Az.Mission 1.0.0
* General availability release for module Az.Mission targeting the stable Microsoft.Mission API version 2026-04-01

#### Az.Monitor 8.1.0
* Added Change Safety support for data collection rule cmdlets.

#### Az.Network 8.3.0
* Fixed Change Safety parameter forwarding in custom read-before-write cmdlets.
* Added provider-led ExpressRoute cross-connection migration commands.
* Added First Party Service Tag association support to IP tags used by 'New-AzPublicIpPrefix'.
* Added support for provisioning an ExpressRoute circuit on an 'ExpressRouteLag' resource (Microsoft.Network 2026-01-01 API).
* Added 'MigrateGatewayForPointToSiteProfile' as a supported value for the '-MigrationType' parameter of 'New-AzVirtualNetworkGatewayMigrationParameter', and fixed the cmdlet to honor the user-provided '-MigrationType' value.
* Added Application Gateway advanced routing support.
* Added 'AdvancedRouting' as a supported value for '-RuleType' on 'New-AzApplicationGatewayRequestRoutingRule', 'Add-AzApplicationGatewayRequestRoutingRule', and 'Set-AzApplicationGatewayRequestRoutingRule'.
* Added '-VerifyClientAuthMode' to 'New-AzApplicationGatewayClientAuthConfiguration' and 'Set-AzApplicationGatewayClientAuthConfiguration' to select the frontend mutual TLS (mTLS) client certificate verification mode.
* Upgraded Network SDK to API version '2026-01-01'.
* Fixed '-EnableOnlyIpv6Peering' on 'New-AzVirtualHubVnetConnection' so that the 'Enabled' and 'Disabled' values are correctly translated to the boolean 'enableOnlyIPv6Peering' property expected by the service.
* Added minimum and maximum allocation size bounds to IPAM pool creation, update, and output.
* Added 'Get-AzExpressRouteCircuitAuthorizationKey' and 'Get-AzExpressRoutePortAuthorizationKey' to retrieve the authorization key for an ExpressRoute circuit or port authorization (Microsoft.Network 2026-01-01 API).
* Added WAF (Web Application Firewall) managed rule set display name and managed rule paranoia level to Application Gateway WAF cmdlet output.
* Added 'SourceGeoLocation' and 'DestinationGeoLocation' filters to 'New-AzFirewallPolicyNetworkRule'.
* Removed client-side validation of the '-FormatVersion' parameter for 'New-AzNetworkWatcherFlowLog' and 'Set-AzNetworkWatcherFlowLog'.
* Added Change Safety support for additional cmdlets.
* Added the 'CAPTCHA' action to Application Gateway WAF policies.

#### Az.NewRelic 0.3.1
* Corrected the 'Invoke-AzNewRelicResubscribeMonitor' command description wording ('underline' corrected to 'underlying').

#### Az.PostgreSqlFlexibleServer 0.1.1
* Added Change Safety support.

#### Az.RecoveryServices 7.15.0
* Moved Instant Item Recovery (ILR) mount script retrieval to the dedicated 'listInstantItemRecoveryOperationResult' action (api-version '2026-08-01'); 'Get-AzRecoveryServicesBackupRPMountScript' no longer reads iSCSI CHAP connection details from the broad ILR operation-status response (MSRC-114273).
* Added Managed Identity (MI) based authentication support for Azure File Share backup:
    - Supports identity-based registration and restore for Azure File Share backup, including Cross Subscription Restore.
* Fixed 'New-AzRecoveryServicesVault' and 'Update-AzRecoveryServicesVault' to use the AsPerPolicy configuration by default when enabling vault immutability.
* Fixed cross-subscription Azure VM protection for virtual machines with user-assigned managed identities.
* Added Microsoft Defender for Cloud Source Scan configuration for Recovery Services vaults and Azure Virtual Machine backup items.
    - Supports vault and protected-item configuration and exposes Source Scan and threat details in backup output.

#### Az.Resources 10.2.1
* Aligned deployment stack WhatIfResult tag preservation with deployment stack cmdlets when '-Tag' is omitted or explicitly given a null value.

#### Az.ServiceBus 4.4.0
* Added Change Safety support for additional cmdlets.
* Fixed Change Safety parameter forwarding in custom read-before-write and GeoDR cmdlets.

#### Az.Sql 7.2.0
* Exposed the backup storage redundancy type in the output of 'Get-AzSqlInstanceDatabaseLongTermRetentionBackup'.
* Fixed 'Restore-AzSqlDatabase' to omit the high availability (HA) replica count when the parameter is not specified.
* Added selective-fields support to Azure SQL auditing
    - Added the optional 'RequiredFields' parameter to 'Set-AzSqlServerAudit' and 'Set-AzSqlDatabaseAudit'
    - Added 'RequiredFields' to the output of 'Get-AzSqlServerAudit' and 'Get-AzSqlDatabaseAudit'
    - Updated blob auditing operations to API version '2026-08-01-preview'

#### Az.StorageSync 2.7.0
* Improved help for the 'ChangeEnumerationIntervalDay' parameter
* Fixed 'Set-AzStorageSyncServer' to retrieve the registered server using the validated server ID
* Added 'ChangeEnumerationIntervalDay' parameter to 'New-AzStorageSyncCloudEndpoint' cmdlet
    - Allows customers to configure the interval in days between change enumeration operations for cloud endpoints
    - Optional parameter that provides control over change detection frequency
    - Valid range: 1 to 20 days
* Added 'Set-AzStorageSyncCloudEndpoint' cmdlet
    - Allows customers to update the 'ChangeEnumerationIntervalDay' property of an existing cloud endpoint
    - Valid range: 1 to 20 days

#### Az.Websites 4.2.0
* Upgraded the Microsoft.Web API version from 2021-01-15 to 2025-05-01. Microsoft.CertificateRegistration and Microsoft.DomainRegistration remain on 2021-01-15.

## 16.3.0 - September 2026
#### Az.Accounts 5.5.3
* Fixed 'Get-AzSubscription' to throw a clear error instead of returning nothing when '-TenantId' does not match the current Managed Service Identity (MSI) context. [#25710]

#### Az.Cdn 6.2.0
* Added ChangeSafety Support

#### Az.Compute 11.9.0
* Added '-WireServerUseLocalFileRules' and '-ImdsUseLocalFileRules' to 'Set-AzVMProxyAgentSetting' and 'Set-AzVmssProxyAgentSetting' to configure local file rules for Virtual Machine (VM) and Virtual Machine Scale Set (VMSS) host endpoints. [#30055]
* Updated ComputeRP, DiskRP, and GalleryRP cmdlets to API versions 2026-04-01, 2026-03-02, and 2025-12-03, respectively.
* Added '-ProcessorMode' to VM and VMSS create and update cmdlets: 'New-AzVMConfig', 'New-AzVM', 'Update-AzVM', 'New-AzVmssConfig', 'New-AzVmss', and 'Update-AzVmss'. [#30012]
* Added '-ForceDeallocate' to 'Stop-AzVM' to force deallocate a VM during stop; it cannot be used with '-Hibernate', '-StayProvisioned', or '-SkipShutdown'.
* Added '-ReservationType' to 'New-AzCapacityReservationGroup' and 'Update-AzCapacityReservationGroup' for 'Open' capacity reservation groups, and exposed 'ReservationType' in output.
* Added '-DisableCapacityReservationAssignment' to 'New-AzVM', 'New-AzVMConfig', and 'Update-AzVM' to opt a VM out of capacity reservation.
* Added 'CapacityReservationType' to 'Get-AzVM -Status' instance views.
* Added '-DisableCapacityReservationAssignment' to 'New-AzVmss', 'New-AzVmssConfig', and 'Update-AzVmss' to opt VMSS instances out of capacity reservation.
* Added 'CapacityReservation' property to 'Get-AzVmssVM' output and 'CapacityReservationType' property to its '-InstanceView' output.

#### Az.CosmosDB 1.22.0
* Regenerated the Cosmos DB management SDK with stable API version 2026-03-15.

#### Az.Dell 0.1.0
* First preview release for module Az.Dell

#### Az.IotHub 2.9.2
* Fixed 'New-AzIotHubKey' to generate secure shared access keys during primary or secondary key rotation.

#### Az.KeyVault 6.6.1
* Upgraded the Key Vault control plane API version to '2026-02-01'.
    - Earlier API versions retire on 27 February 2027; this upgrade keeps 'Az.KeyVault' working afterward.
    - No action or cmdlet behavior change is required. 'New-AzKeyVault' has created vaults with RBAC (Role-Based Access Control) enabled by default since Az.KeyVault 6.0.0 and sends this setting explicitly, so the new service default does not affect it. Use 'DisableRbacAuthorization' for access policies.

#### Az.NetAppFiles 1.4.1
* Added deprecation notices to Azure NetApp Files subvolume cmdlets
* Added breaking change notices for removing 'EnableSubvolume' and the 'EnableSubvolumes' volume output property
* Fixed the output type of 'Get-AzNetAppFilesVolumeQuotaRule' from 'PSNetAppFilesVolume' to 'PSNetAppFilesVolumeQuotaRule'

#### Az.Network 8.2.0
* Added 'Get-AzExpressRouteLag', 'New-AzExpressRouteLag', 'Set-AzExpressRouteLag', 'Remove-AzExpressRouteLag', 'New-AzExpressRouteLagLOA', 'Get-AzExpressRouteLagLink', and 'Get-AzExpressRouteLagMember' for 'ExpressRouteLag' resources (Microsoft.Network 2025-09-01 API).
    - The cmdlets support CRUD operations, letter of authorization generation, and link and member retrieval.
    - Added 'New-AzExpressRouteLagIdentity', 'Get-AzExpressRouteLagIdentity', 'Set-AzExpressRouteLagIdentity', and 'Remove-AzExpressRouteLagIdentity' for the user-assigned managed identity on an 'ExpressRouteLag'.
* Added 'Get-AzAddressPrefixSet', 'New-AzAddressPrefixSet', 'Set-AzAddressPrefixSet', and 'Remove-AzAddressPrefixSet' to manage IPv4 and IPv6 CIDR (Classless Inter-Domain Routing) prefixes for application security groups.
* Added 'Move-AzVirtualNetworkIpConfiguration' to move secondary private IP configurations between network interfaces in a virtual network, and 'New-AzMoveIpConfigurationItem' to create source and target pairs. Supports '-AsJob'.
* Added '-AddressPrefixV6' to 'New-AzVirtualHub' and 'Update-AzVirtualHub', and '-EnableOnlyIpv6Peering' to 'New-AzVirtualHubVnetConnection'.
* Added support for managing Kube Selector Groups on a firewall policy.
    - 'Get-AzFirewallPolicyKubeSelectorGroup', 'New-AzFirewallPolicyKubeSelectorGroup', 'Set-AzFirewallPolicyKubeSelectorGroup', 'Remove-AzFirewallPolicyKubeSelectorGroup'.
    - Added 'New-AzFirewallPolicyKubeLabelSelector' and 'New-AzFirewallPolicyLabelSelectorExpression' for pod and namespace label selectors.
* Exposed read-only AFC (Azure Firewall for Containers) properties: 'AfcManaged' on 'Get-AzFirewallPolicy' and the 'AfcConfiguration.ServiceEndpoint' control-plane endpoint on 'Get-AzFirewall'. The endpoint cannot be set through 'New-AzFirewall' or 'Set-AzFirewall'.
* Upgraded Network SDK to API version '2025-09-01'; added 'DisableDefaultServerHeaderInResponse' to 'Get-AzApplicationGateway' output and '-DisableDefaultServerHeaderInResponse' to 'New-AzApplicationGateway'.
* Added read-only 'UpgradedToV2' output to 'Get-AzPublicIpAddress' and 'Get-AzPublicIpPrefix' for Standard-to-StandardV2 SKU upgrades.
* Added 'Get-AzInterconnectGroup' to retrieve one or more InterconnectGroups, and 'New-AzInterconnectGroup', 'Set-AzInterconnectGroup', and 'Remove-AzInterconnectGroup' to create, update, and delete them.
    - Added 'Get-AzInterconnectGroupSubgroup' to retrieve one or all subgroups and 'Get-AzInterconnectGroupNodeAvailability' to retrieve node availability.
* Added '-DdosCustomPolicyId' and '-RemoveDdosCustomPolicy' to 'Set-AzPublicIpAddress' to add or remove DDoS custom policy (DCP) associations on supported Public IP address attachments, without requiring a specific DDoS protection mode.
* Added 'New-AzFirstPartyServiceTag', 'Get-AzFirstPartyServiceTag', 'Set-AzFirstPartyServiceTag', and 'Remove-AzFirstPartyServiceTag' to create, retrieve, update, and remove First Party Service Tags, and association support to 'New-AzPublicIpTag'.
* Added 'Get-AzVirtualNetworkGatewayEffectiveRoute' for Virtual Network Gateway effective routes.
* Added '-Mode' and '-Scope' to 'New-AzLoadBalancer'. Use '-Mode Advanced' with '-Scope Public' or '-Scope Private' to create an advanced (Banksy-based) Standard SKU load balancer; the mode cannot be changed afterward.
* Added the '-EnableConnectionTracking' switch to 'New-AzLoadBalancerFrontendIpConfig', 'Add-AzLoadBalancerFrontendIpConfig', and 'Set-AzLoadBalancerFrontendIpConfig'.
    - Enables UDP (User Datagram Protocol) flow tracking for the frontend IP configuration so packets in the same flow consistently reach the same backend instance, taking precedence over rule-level settings. Requires a load balancer created with '-Mode Advanced' and '-Scope'.
* Added multi-cloud ExpressRoute circuit support with the 'MultiCloud' value for '-SkuTier', and '-PartnerAccountId' and '-ActivationKey' on 'New-AzExpressRouteCircuit'.
    - Exposed 'PartnerAccountId', 'ActivationKey', and 'ResiliencyLevel' on 'PSExpressRouteCircuit'.
* Added 'RoutingConfiguration', 'VirtualHubVnetConnection', and 'VirtualHubVnetConnectionId' parameters to 'Add-AzRouteServerPeer' and 'Update-AzRouteServerPeer'.
    - Supports inbound and outbound route maps and a hub virtual network connection by object or resource ID.
* Added 'RoutingConfiguration' parameter to 'New-AzVirtualNetworkGatewayConnection' and 'Set-AzVirtualNetworkGatewayConnection'.
    - Supports inbound and outbound route maps.

#### Az.RecoveryServices 7.14.1
* Added Cross Region Restore for Azure File Share backups through 'Get-AzRecoveryServicesBackupItem -UseSecondaryRegion', 'Get-AzRecoveryServicesBackupRecoveryPoint -UseSecondaryRegion', and 'Restore-AzRecoveryServicesBackupItem -RestoreToSecondaryRegion'.
* Refined soft delete behavior for Azure File Share backup items
    - 'Undo-AzRecoveryServicesBackupItemDeletion' now errors unless the item is soft-deleted ('ToBeDeleted'), avoiding an invalid undelete request.
    - Corrected 'DateOfPurge' to use the remaining deferred-delete window returned by the service instead of a fixed 14 days.

#### Az.Resources 10.2.0
* Updated Policy cmdlets to use '2026-01-01' API
* Added 'Get-AzPolicyEnrollment', 'New-AzPolicyEnrollment', 'Remove-AzPolicyEnrollment', and 'Update-AzPolicyEnrollment' for Policy Enrollments.
* Added a template deployment what-if notice for generally available Deployment Stacks What-If to reduce result noise.
* Renamed 'DenySettingsApplyToChildScope' to 'DenySettingsApplyToChildScopes' for deployment stack WhatIfResult cmdlets, retaining an alias.
* Added 'ResourcesWithoutDeleteSupport' and tag support to deployment stack WhatIfResult cmdlets and output.

#### Az.Security 1.10.0
* Added SQL Vulnerability Assessment cmdlets for the 2026-04-01-preview API:
    - 'Get-AzSecuritySqlVulnerabilityAssessmentSetting', 'New-AzSecuritySqlVulnerabilityAssessmentSetting', 'Update-AzSecuritySqlVulnerabilityAssessmentSetting', and 'Remove-AzSecuritySqlVulnerabilityAssessmentSetting'.
    - 'Get-AzSecuritySqlVulnerabilityAssessmentBaselineRule', 'New-AzSecuritySqlVulnerabilityAssessmentBaselineRule', 'Add-AzSecuritySqlVulnerabilityAssessmentBaselineRule', and 'Remove-AzSecuritySqlVulnerabilityAssessmentBaselineRule'.
    - 'Get-AzSecuritySqlVulnerabilityAssessmentScan', 'Get-AzSecuritySqlVulnerabilityAssessmentScanRuleResult', and 'Invoke-AzSecurityInitiateSqlVulnerabilityAssessmentScan'. The per-rule name avoids a collision with legacy 'Get-AzSecuritySqlVulnerabilityAssessmentScanResult'.

#### Az.Sql 7.1.0
* Added multi-database Managed Instance links through 'LinkMode' on 'New-AzSqlInstanceLink' and database membership updates on 'Update-AzSqlInstanceLink'.
* Enhanced 'Get-AzSqlDeletedServer' subscription-level queries by making location optional and adding 'ScheduledPurgeTime' and 'Location' output.

#### Az.VMware 0.10.0
* Fixed missing 'New-AzVMwareVcf5LicenseObject' and '-VcfLicense' on 'New-AzVMwarePrivateCloud' in package '0.9.1'; both are now generated and exported.

#### Az.Websites 4.1.0
* Added App Service Environment plan create and update support for Isolated v4 and memory-optimized Isolated v4 SKUs.

## 16.2.0 - August 2026
#### Az.Accounts 5.5.2
* Upgraded 'Azure.Core' dependency from 1.56.0 to 1.57.0.
* Upgraded 'System.ClientModel' dependency from 1.12.0 to 1.13.0.

#### Az.Blueprint 0.5.1
* Updated the deprecation message for Blueprint cmdlets.

#### Az.Cdn 6.1.0
* Upgraded API version to 2026-04-01-preview.
* Fixed CDN long-running operations that returned completed resource responses without a Location header.

#### Az.ChangeSafety 0.1.0
* First preview release for module Az.ChangeSafety

#### Az.Compute 11.8.0
* Deprecated installing the legacy Azure Enhanced Monitoring (AEM) extension for SAP on Virtual Machines (VMs); 'Set-AzVMAEMExtension' now installs the new extension by default.
* Added 'New-AzInterconnectBlock', 'Get-AzInterconnectBlock', 'Update-AzInterconnectBlock', and 'Remove-AzInterconnectBlock' cmdlets to manage Microsoft.Compute/interconnectBlocks resources for high-performance artificial intelligence (AI) and machine learning (ML) workloads.
* Marked the '-EnableWAD', '-SkipStorage', and '-InstallNewExtension' parameters of 'Set-AzVMAEMExtension' as deprecated using breaking-change attributes. They will be removed in a future major release.
* Preserved CMD-special characters in 'Invoke-AzVMRunCommand' and 'Invoke-AzVmssVMRunCommand' parameter values for Windows PowerShell RunCommand execution. [#29880]

#### Az.CosmosDB 1.21.1
* Upgraded 'Azure.Security.KeyVault.Keys' to '4.10.0' to align with other modules.

#### Az.Datadog 0.4.0
* Upgraded the module to support the Microsoft.Datadog 2025-12-26-preview API version, adding new cmdlets:
    - 'Get-AzDatadogMonitorDefaultApplicationKey' to get the default Datadog application key for a monitor.
    - 'Invoke-AzDatadogLatestDatadogMonitorResourceLinkedSaaS' to return the latest SaaS (Software as a Service) resource linked to the Datadog organization of a monitor.
    - 'Invoke-AzDatadogLinkDatadogMonitorResourceSaaS' to link a new SaaS (Software as a Service) resource to the Datadog organization of a monitor.
    - 'Invoke-AzDatadogManageMonitorSreAgentConnector' to manage connectors for the SRE (Site Reliability Engineering) Agent.
    - 'Initialize-AzDatadogSaaSOperationGroupResource' to resolve a token and activate a Datadog SaaS (Software as a Service) resource.

#### Az.Discovery 0.1.0
* First preview release for module Az.Discovery

#### Az.EventHub 5.6.0
* Added parameter 'IPAddressType' to cmdlets 'New-AzEventHubNamespace' and 'Set-AzEventHubNamespace'

#### Az.FrontDoor 2.3.0
* Added support for Front Door WAF managed rule exceptions.
    - Added 'ExceptionListException' to 'New-AzFrontDoorWafPolicy' and 'Update-AzFrontDoorWafPolicy'.
    - Added helper cmdlets for WAF managed rule exception scopes.

#### Az.Functions 5.0.1
* Updated the Function App stacks parser to handle a runtime definition that does not include a 'FUNCTIONS_WORKER_RUNTIME' app setting. [#29630]
* Added support in 'New-AzFunctionApp' to create Go function apps hosted in Flex Consumption plans.

#### Az.KeyVault 6.6.0
* Populated 'KeySize' in 'Get-AzKeyVaultKey' output for additional key types when available; previously only RSA keys had a size populated.
* Upgraded 'Azure.Security.KeyVault.Keys' dependency from '4.6.0-beta.1' to '4.10.0'.

#### Az.ManagedNetworkFabric 0.2.0
* Upgrading API version to 2025-07-15 GA

#### Az.Mission 0.1.0
* First preview release for module Az.Mission

#### Az.MongoDB 0.2.0
* Added cmdlets for MongoDB Atlas Project management: 'Get-AzMongoDBProject', 'New-AzMongoDBProject', 'Remove-AzMongoDBProject'
* Added cmdlets for MongoDB Atlas Cluster management: 'Get-AzMongoDBCluster', 'New-AzMongoDBCluster', 'Remove-AzMongoDBCluster'
* Added cmdlet 'Get-AzMongoDBProjectClusterTierRegion' to list available cluster tiers and regions for a project
* Added cmdlet 'Limit-AzMongoDBProject' to retrieve project resource limits

#### Az.NetAppFiles 1.4.0
 * Added FileAccessLogs to 'Get-AzNetAppFilesCache' output.
 * Added Breakthrough Mode support for Azure NetApp Files volumes:
     - Added '-BreakthroughMode' to 'New-AzNetAppFilesVolume' and 'New-AzNetAppFilesVolumeGroup'.
     - Added 'BreakthroughMode' to volume output in 'Get-AzNetAppFilesVolume' and 'Get-AzNetAppFilesVolumeGroup'

#### Az.Network 8.1.0
* Added new cmdlets for ConnectionPolicy management under VirtualHub
    - 'Get-AzConnectionPolicy': Retrieve one or all ConnectionPolicy resources under a VirtualHub
    - 'New-AzConnectionPolicy': Create a new ConnectionPolicy under a VirtualHub
    - 'Set-AzConnectionPolicy': Update an existing ConnectionPolicy under a VirtualHub
    - 'Remove-AzConnectionPolicy': Delete a ConnectionPolicy from a VirtualHub
* Added Managed HSM support to Application Gateway SSL certificate cmdlets ('New-AzApplicationGatewaySslCertificate', 'Set-AzApplicationGatewaySslCertificate', 'Add-AzApplicationGatewaySslCertificate') with '-HsmKeyId' and '-HsmPublicCertData' parameters.
* Updated Virtual Network and Virtual Network Appliance cmdlets to use new properties.
    - 'New-AzVirtualNetwork': Added '-SummarizedGatewayPrefix' parameter to specify summarized gateway prefixes advertised for the virtual network, and exposed 'SummarizedGatewayPrefixes' on the returned object.
    - 'New-AzVirtualNetworkAppliance': Added '-PrivateIPAddressVersion' parameter (IPv4, DualStack) to support dual-stack Virtual Network Appliances, and exposed 'PrivateIPAddressVersion' on the returned object.
* Added support for equal-cost multi-path (ECMP) routing in route tables
    - Added the 'VirtualApplianceEcmp' next hop type to 'New-AzRouteConfig', 'Add-AzRouteConfig', and 'Set-AzRouteConfig'
    - Extended the '-NextHopIpAddress' parameter to accept a list of next hop IP addresses (2 to 64) for ECMP routes when the next hop type is 'VirtualApplianceEcmp'
    - Added the 'NextHop' property to the route output returned by 'Get-AzRouteTable'
* Added DisablePeeringRoute support for Route Table
    - Added '-DisablePeeringRoute' parameter to 'New-AzRouteTable' cmdlet
    - Supported values are 'None' and 'All'
* Added property 'Nat64' to NatGateway and support for it in the following cmdlets:
    - 'New-AzNatGateway'
    - 'Set-AzNatGateway'
* Fixed 'Get-AzPrivateDnsZoneGroup' list mode passing the resource group and private endpoint names to the SDK in the wrong order, which caused a 'ResourceGroupNotFound' error when listing private DNS zone groups without the '-Name' parameter.
* Added properties 'ServiceTag', 'ReadinessState', 'Description', and 'OutboundSupported' to 'Get-AzNetworkSecurityPerimeterAssociableResourceType' response.
* Removed validations to allow newly added AuxiliarySkus in New-AzNetworkInterface command without needing to add them in ValidateSet.
* Added new cmdlets for DDoS Custom Policy management
    - 'New-AzDdosCustomPolicy': Create a new DDoS custom policy with detection rules
    - 'New-AzDdosCustomPolicy' requires at least one detection rule at creation time
    - 'New-AzDdosCustomPolicyDetectionRule': Create a DDoS custom policy detection rule
    - 'Add-AzDdosCustomPolicyDetectionRule': Add a detection rule to an in-memory DDoS custom policy before persisting it with 'Set-AzDdosCustomPolicy'
    - 'Get-AzDdosCustomPolicy': Retrieve a DDoS custom policy by resource group and name
    - 'Remove-AzDdosCustomPolicy': Remove a DDoS custom policy
    - 'Remove-AzDdosCustomPolicyDetectionRule' and 'Set-AzDdosCustomPolicy': Support the load balancer style workflow to mutate a local policy object and then persist it
    - Supports multiple detection rules with configurable traffic type (Tcp, Udp, TcpSyn) and packets per second thresholds
* Updated the API version of 'Microsoft.HardwareSecurityModules/cloudHsmClusters' to '2025-03-31' for Private Link Common Cmdlets
* Onboarded 'Microsoft.HardwareSecurityModules/paymentHsmClusters' to Private Link Common Cmdlets
* Fixed an issue where 'VerifyClientAuthMode' was not preserved during PowerShell and SDK model conversions for Application Gateway client authentication configuration
* Added cmdlets for cloud service public IP address operations:
    - 'Invoke-AzPublicIpAddressCloudServiceReservation': reserve a cloud service public IP or roll back to dynamic allocation ('-IsRollback').
    - 'Invoke-AzPublicIpAddressDisassociateCloudServiceReservedIp': disassociate a standalone reserved public IP from a cloud service public IP. Use '-PublicIpArmId' for the Azure Resource Manager (ARM) resource ID of the standalone public IP.

#### Az.Qumulo 0.2.0
* Aligned Qumulo documentation and UX metadata with the shipped 2022-10-12-preview API surface
    - Updated reference help to match the parameters and output types exposed by shipped cmdlets
    - Pinned the swagger tag to package-2022-10-12-preview to keep future regenerations on the shipped API version

#### Az.RecoveryServices 7.14.0
* Added Cross Subscription Backup (CSB) support for Azure VM:
    - Added optional '-ContainerSubscriptionId' parameter in 'Enable-AzRecoveryServicesBackupProtection' to configure backup for a VM residing in a different subscription than the vault.
    - Added Original Location Recovery (OLR) support for cross-subscription protected items in 'Restore-AzRecoveryServicesBackupItem' (the container subscription is derived from the recovery point, no additional input required).
    - Added 'ContainerSubscriptionId' property to the backup item response of 'Get-AzRecoveryServicesBackupItem'.
    - Added 'ContainerSubscriptionId' property to the detailed job response of 'Get-AzRecoveryServicesBackupJobDetail'.
    - Added client-side validation when '-ContainerSubscriptionId' is supplied so a non-existent VM/resource group/subscription or a VM in a different region than the vault fails with a clear, VM-specific error message.
* Fixed Private Disk Access parameters being silently dropped when adding disks to, reprotecting, or cluster-reprotecting an Azure-to-Azure managed-disk replication
    - 'Add-AzRecoveryServicesAsrReplicationProtectedItemDisk' now honors '-RecoveryNetworkAccessPolicy', '-RecoveryDiskAccessId' and '-RecoveryPublicNetworkAccess' supplied on the disk replication configuration
    - 'Update-AzRecoveryServicesAsrProtectionDirection' (reprotect) forwards the same three fields on the switch-protection call
    - 'Update-AzRecoveryServicesAsrClusterProtectionDirection' (cluster reprotect) forwards the same three fields on the cluster switch-protection call
* Added support for configuring Cost Management Settings (granularity level) on Recovery Services vaults via 'New-AzRecoveryServicesVault' and 'Update-AzRecoveryServicesVault'.

#### Az.Resources 10.1.0
* Added deployment stack WhatIfResult cmdlets for resource group, subscription, and management group scopes.
    - Added help content and aligned new parameter names with Azure PowerShell naming conventions.
    - Exported all deployment stack WhatIfResult cmdlets from the module manifest.

#### Az.ServiceBus 4.3.0
* Added parameters 'GeoDataReplicationMaxReplicationLagDurationInSecond', 'GeoDataReplicationLocation', and 'IPAddressType' to cmdlets 'New-AzServiceBusNamespace' and 'Set-AzServiceBusNamespace'
* Added new cmdlets for doing namespace failover - 'Start-AzServiceBusNamespaceFailOver'
* Added new cmdlets for generating replication object for Replication parameter - 'New-AzServiceBusLocationsNameObject'
* Added new cmdlets 'Get-AzServiceBusNetworkSecurityPerimeterConfiguration', 'Get-AzServiceBusNetworkSecurityPerimeterConfigurationsForAssociation'

#### Az.Storage 9.7.2
* Fixed a path traversal issue in 'Get-AzStorageBlobContent' and 'Get-AzDataLakeGen2ItemContent' where a source blob/file name containing directory traversal segments (e.g. '../') could write content outside the specified destination directory.

## 16.1.0 - July 2026
#### Az.Accounts 5.5.1
* Upgraded 'Azure.Core' dependency from 1.50.0 to 1.56.0.
* Upgraded 'Azure.Identity' dependency to 1.21.0.
* Upgraded 'Azure.Identity.Broker' dependency from 1.1.0 to 1.6.0.
* Upgraded 'System.ClientModel' dependency from 1.8.0 to 1.12.0.
* Upgraded 'System.Text.Json' dependency from 8.0.6 to 10.0.3.
* Upgraded MSAL dependencies ('Microsoft.Identity.Client', 'Microsoft.Identity.Client.Extensions.Msal', 'Microsoft.Identity.Client.Broker') from 4.83.1 to 4.84.0.
* Upgraded 'Microsoft.Identity.Client.NativeInterop' from 0.20.2 to 0.20.4.
* Fixed 'MicrosoftGraphUrl' not being populated when ARM (Azure Resource Manager) metadata returns endpoint without trailing slash

#### Az.Aks 7.2.1
* Added support for 'AzureContainerLinux' OS SKU in 'New-AzAksCluster' ('-NodeOsSKU') and 'New-AzAksNodePool' ('-OsSKU')
    - Azure Container Linux is a container-optimized, immutable Linux OS for AKS node images. See https://aka.ms/azurecontainerlinux
* Bumped API version to 2026-03-01

#### Az.AppConfiguration 2.2.0
* Upgraded API version from 2024-06-01 to 2026-04-01
    - Added support for Description field for Key Values and Snapshots

#### Az.ArtifactSigning 0.2.1
* Updated 'System.Formats.Asn1' dependency from '6.0.1' to '8.0.1'.

#### Az.Automation 1.12.1
* Updated Automation account identity handling to explicitly use the Automation SDK 'Identity' model in create/update flows.

#### Az.Batch 4.1.1
* Fixed module load conflict by aligning 'Microsoft.ApplicationInsights' to the common 2.18.0 dependency version, resolving 'Assembly with same name is already loaded' error.

#### Az.CognitiveServices 1.17.1
* Updated Cognitive Services account identity handling to explicitly use the Cognitive Services SDK 'Identity' model in create/update flows.

#### Az.Compute 11.7.0
* ComputeRP related cmdlets will now use 2026-03-01 version of the ComputeRP API.
* Added support for configuring ScheduledEventsPolicy on Virtual Machines, Virtual Machine Scale Sets, and Availability Sets.
    - Added '-ScheduledEventsApiVersion' and '-EnableAllInstancesDown' parameters to 'Update-AzAvailabilitySet', 'Update-AzVM', 'New-AzVM' (SimpleParameterSet), and 'New-AzVmss' cmdlets.
    - Added '-ScheduledEventsApiVersion' and '-EnableAllInstancesDown' parameters to 'Update-AzVmss'. These parameters are only supported when updating via the '-VirtualMachineScaleSet' object parameter (e.g. piping the output of 'Get-AzVmss'); using them with the PATCH parameter sets will throw an error.
* Added VMSS (Virtual Machine Scale Set) Lifecycle Hooks support (public preview)
    - Added 'New-AzVmssLifecycleHookConfig' cmdlet to create an in-memory lifecycle hook configuration object
    - Added 'Set-AzVmssLifecycleHooksProfile' cmdlet to attach lifecycle hooks to a VMSS configuration or live VMSS object
    - Added 'Remove-AzVmssLifecycleHook' cmdlet to remove one hook by '-Type' or all hooks with '-All' from a live VMSS
    - Added 'Get-AzVmssLifecycleHookEvent' cmdlet to list or retrieve lifecycle hook events for a VMSS
    - Added 'Update-AzVmssLifecycleHookEvent' cmdlet to respond to a lifecycle hook event (approve, reject, or delay) with optional per-VM instance filtering via '-InstanceId'
    - Added '-LifecycleHooksProfile' parameter to 'New-AzVmssConfig' to support inline lifecycle hooks profile construction

#### Az.ComputeFleet 0.2.0
* Added support for 'Launch' mode in ComputeFleet.
    - New parameter, 'Mode' to specify 'Managed'/'Launch'.
    - New parameter, 'VMNamePrefix' to specify prefix for the virtual machines in Launch mode.
    - New cmdlet 'Get-AzCompouteFleetVirtualMachine' to list the virtual machines in Launch mode.
* Upgraded API version from 2024-11-01 to 2026-04-01-preview.

#### Az.DataFactory 1.20.1
* Updated 'System.IO.FileSystem.AccessControl' dependency from '4.5.0' to '5.0.0'.

#### Az.DataMigration 1.1.1
* Removed the authentication key from console output.

#### Az.DataProtection 3.0.1
* Deprecated the '-OverwriteLifeCycle' parameter on 'Edit-AzDataProtectionPolicyRetentionRuleClientObject'
    - The parameter will be removed in an upcoming release; existing retention rule lifecycles are replaced in place by default
* Updated the retention rule '-Name' help messages in 'Edit-AzDataProtectionPolicyRetentionRuleClientObject' for clarity

#### Az.Dns 2.2.0
* Added support for linking a DNS record set to an Azure Traffic Manager profile (Traffic Manager link, also known as TMLink)
    - Added '-TrafficManagerProfileId' to 'New-AzDnsRecordSet'
    - 'Get-AzDnsRecordSet' and 'Set-AzDnsRecordSet' now expose 'TrafficManagerProfileId' for round-trip updates

#### Az.EdgeAction 0.1.2
* Updated 'Get-AzEdgeActionVersionCode' to decode the base64-encoded version code and save it as a zip file when '-OutputPath' is specified
* Clarified the behavior and help of 'Switch-AzEdgeActionVersionDefault' for swapping the default version of an Edge Action

#### Az.IotHub 2.9.1
* Updated 'Microsoft.Extensions.DependencyInjection.Abstractions' dependency from '8.0.2' to '10.0.3'.

#### Az.KeyVault 6.5.1
* Updated 'System.Security.Cryptography.Cng' dependency from '4.5.0' to '5.0.0'.

#### Az.Napster 0.1.0
* First preview release for module Az.Napster

#### Az.Network 8.0.1
* Onboarded 'Microsoft.HorizonDB/clusters' to Private Link Common Cmdlets

#### Az.OperationalInsights 3.4.1
* Updated 'PSIdentity' conversions to explicitly use the Operational Insights SDK 'Identity' model.

#### Az.RecoveryServices 7.13.0
* Updated 'System.Security.Cryptography.Cng' dependency from '4.4.0' to '5.0.0'.
* Added Cross region restore support for Delos cloud regions
* Updated Az.RecoveryServices.SiteRecovery to use API version 2026-02-01.
* Added Private Disk Access support for Azure-to-Azure managed disk replication: new '-RecoveryNetworkAccessPolicy', '-RecoveryDiskAccessId' and '-RecoveryPublicNetworkAccess' parameters on 'New-AzRecoveryServicesAsrAzureToAzureDiskReplicationConfig'; values are honored by 'New-AzRecoveryServicesAsrReplicationProtectedItem' and surfaced on 'ASRAzureToAzureProtectedDiskDetails'.

#### Az.Resources 10.0.1
* Updated 'Microsoft.Extensions.DependencyInjection.Abstractions' dependency from '8.0.2' to '10.0.3'.

#### Az.Search 0.12.1
* Updated Search service identity casts to explicitly use the Search SDK 'Identity' model.

#### Az.Sftp 0.3.0
* Added Service Principal support for SFTP with Entra ID (AAD) login

#### Az.Ssh 0.3.1
* Added Service Principal support for SSH with Entra ID (AAD) login

#### Az.Storage 9.7.1
* Updated storage account identity handling to explicitly use the Storage SDK 'Identity' model in 'New-AzStorageAccount' and 'Set-AzStorageAccount'.

#### Az.VMware 0.9.1
* Added '-VcfLicense' parameter to 'New-AzVMwarePrivateCloud' to support setting a VMware Cloud Foundation (VCF) license during private cloud provisioning
    - Added 'New-AzVMwareVcf5LicenseObject' helper cmdlet to construct a VCF 5.0 license object for use with '-VcfLicense'

## 16.0.0 - June 2026
#### Az.Accounts 5.5.0
* Added ChangeSafety Support
* Upgraded 'Azure.Identity' to 1.17.2.

#### Az.Aks 7.2.0
* Added ChangeSafety Support

#### Az.AlertsManagement 0.8.0
* Added ChangeSafety Support

#### Az.AnalysisServices 1.3.0
* Added ChangeSafety Support

#### Az.ApiManagement 4.2.0
* Added ChangeSafety Support

#### Az.ArtifactSigning 0.2.0
* Added ChangeSafety Support

#### Az.Attestation 3.1.0
* Added ChangeSafety Support

#### Az.Automation 1.12.0
* Added ChangeSafety Support

#### Az.Batch 4.1.0
* Added ChangeSafety Support

#### Az.Billing 2.3.0
* Added ChangeSafety Support

#### Az.Blueprint 0.5.0
* Added ChangeSafety Support

#### Az.CloudService 3.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.CognitiveServices 1.17.0
* Added ChangeSafety Support

#### Az.Compute 11.6.0
* Added ChangeSafety Support
* Added '-ZonalPlatformFaultDomainAlignMode' to 'New-AzVmssConfig', 'New-AzVmss' (SimpleParameterSet), and 'Update-AzVmss' cmdlets.
* Added '-OsDiskStorageFaultDomainAlignment' parameter to 'Set-AzVmssStorageProfile' cmdlet.
* Added '-StorageFaultDomainAlignment' parameter to 'Add-AzVmssDataDisk', 'Set-AzVMOSDisk', and 'Add-AzVMDataDisk' cmdlets.
* Fixed 'Set-AzVMRunCommand' and 'Set-AzVmssVMRunCommand' to skip blank lines when processing local script files via '-ScriptLocalPath', preventing invalid ';;' syntax errors in shell scripts.
* Added '-InstantAccess' parameter to 'New-AzRestorePointCollection' and 'Update-AzRestorePointCollection' cmdlets.
* Added '-InstantAccessDurationInMinutes' parameter to 'New-AzRestorePoint' cmdlet.

#### Az.ContainerInstance 5.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.ContainerRegistry 5.1.0
* Added ChangeSafety Support

#### Az.CosmosDB 1.21.0
* Added ChangeSafety Support

#### Az.DataBoxEdge 1.3.0
* Added ChangeSafety Support

#### Az.Databricks 2.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.DataFactory 1.20.0
* Added ChangeSafety Support

#### Az.DataLakeAnalytics 1.2.0
* Added ChangeSafety Support

#### Az.DataLakeStore 1.6.0
* Added ChangeSafety Support

#### Az.DataMigration 1.1.0
* Added ChangeSafety Support
* [Preannounced breaking changes](https://go.microsoft.com/fwlink/?linkid=2333229)

#### Az.DataProtection 3.0.0
* Changed retention rule to require '-Name Default_OperationalStore'
* Added 'RenameTo' to restore request
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)
* Added Cosmos DB protection support

#### Az.DataShare 1.2.0
* Added ChangeSafety Support

#### Az.DesktopVirtualization 6.0.0
* Upgraded API version to 2025-10-10
* Added MultiplePersistent enum value to HostPool property loadBalancerType.
* Fixed 'New-AzWvdRegistrationInfo', 'Remove-AzWvdRegistrationInfo'.

#### Az.DeviceProvisioningServices 0.11.0
* Added ChangeSafety Support

#### Az.DevTestLabs 1.2.0
* Added ChangeSafety Support

#### Az.Dns 2.1.0
* Added ChangeSafety Support

#### Az.DnsResolver 2.0.0
* Added 'Invoke-AzDnsResolverBulkDnsResolverDomainList'
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)
* Removed 'ActionBlockResponseCode' from DNS security rule cmdlets
* Made 'DnsResolverDomainList', 'Domain' parameters optional

#### Az.EventHub 5.5.0
* Added ChangeSafety Support

#### Az.FileShare 1.0.0
* General availability for module Az.FileShare

#### Az.FrontDoor 2.2.0
* Upgraded API version to 2025-11-01
* Hid Network Experiment cmdlets
* Fixed 'New/Remove-AzFrontDoorWafPolicy' 'UriFormatException'

#### Az.Functions 5.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)
* Validated SKU in 'Update-AzFunctionApp'
* Fixed cloud portability using dynamic 'StorageEndpointSuffix' [#29034]
* Fixed 'Update-AzFunctionApp'

#### Az.HDInsight 6.5.0
* Added ChangeSafety Support

#### Az.HPCCache 0.2.0
* Added ChangeSafety Support

#### Az.IotCentral 0.11.0
* Added ChangeSafety Support

#### Az.IotHub 2.9.0
* Added ChangeSafety Support

#### Az.KeyVault 6.5.0
* Added ChangeSafety Support
* Added support for creating AES 'oct-HSM' keys via 'Add-AzKeyVaultKey -KeyType oct -Destination HSM'.
* Fixed 'New-AzKeyVault' 'RequestDisallowedByPolicy' error.
* Removed certificate-backed items from 'Get-AzKeyVaultKey'/'Get-AzKeyVaultSecret'; use 'Get-AzKeyVaultCertificate' instead [#26217].

#### Az.Kusto 3.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.LoadTesting 2.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.LogicApp 1.7.0
* Added ChangeSafety Support

#### Az.MachineLearning 1.3.0
* Added ChangeSafety Support

#### Az.MachineLearningServices 2.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.Maintenance 1.6.0
* Added ChangeSafety Support

#### Az.ManagedServices 4.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.ManagementPartner 0.8.0
* Added ChangeSafety Support

#### Az.Marketplace 0.6.0
* Added ChangeSafety Support

#### Az.Migrate 3.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.Monitor 8.0.0
* Added ChangeSafety Support
* Updated MonitorWorkspace module to API 2025-10-03 with CRUD cmdlets for issues, alerts, resources, investigation, visualization, metrics containers, 'Set-AzMonitorWorkspace'
* Upgraded Pipelines API to GA 2026-04-01: added '-DistributionMaxInstancesPerHost', '-ExecutionPlacementConstraint', '-TlsConfiguration'; removed '-NetworkingConfiguration', UDP receiver, 'TcpUrl', 'JsonArrayMapperKey', 'SourceFieldName', 'SyslogProtocol', 'DestinationField*'; expanded parameter sets

#### Az.MySql 2.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.NetAppFiles 1.3.0
* Added ChangeSafety Support

#### Az.Network 8.0.0
* Added ChangeSafety Support
* Changed 'UserAssignedIdentityId' type to string[]

#### Az.NetworkCloud 3.0.0
* Upgraded API version to 2025-09-01
* Preannounced breaking changes.

#### Az.NotificationHubs 1.3.0
* Added ChangeSafety Support

#### Az.OperationalInsights 3.4.0
* Added ChangeSafety Support

#### Az.PolicyInsights 2.0.0
* Changed output types: 'PSAttestation'/'PSPolicyMetadata'/'PSRemediation' renamed; flattened 'SystemData'
* Renamed 'ResourceTags'/'ManagementGroupIds' to singular forms
* Flattened 'Get-AzPolicyStateSummary', remediation output properties
* Changed 'Start/Stop-AzPolicyRemediation' default behavior (added '-NoWait')

#### Az.PostgreSqlFlexibleServer 0.1.0
* First preview release for module Az.PostgreSqlFlexibleServer

#### Az.PowerBIEmbedded 2.2.0
* Added ChangeSafety Support

#### Az.PrivateDns 1.3.0
* Added ChangeSafety Support

#### Az.RecoveryServices 7.12.0
* Added ChangeSafety Support
* Added soft delete support for Azure File share backup items ('Undo-AzRecoveryServicesBackupItemDeletion' 'Get-AzRecoveryServicesBackupItem -DeleteState SoftDeleted')

#### Az.RedisCache 1.12.0
* Added ChangeSafety Support

#### Az.RedisEnterpriseCache 2.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.ResourceGraph 1.3.0
* Added ChangeSafety Support

#### Az.ResourceMover 2.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.Resources 10.0.0
* Added ChangeSafety Support
* Updated deployment stack cmdlets to '2025-07-01' API; added '-ResourcesWithoutDeleteSupport', '-ValidationLevel'
* Fixed 'Set-AzRoleAssignment' unable to delete conditions
* Updated Policy.Autorest to 2025-03-01: added '-Expand', '-EnforcementMode', '-Version'; removed '-BackwardCompatible'
* Fixed 'Get-AzRoleDefinition' null ABAC 'Condition' [#29058] [#25940]
* [Breaking Change] Role definition cmdlets use 'Permissions' array with per-permission conditions

#### Az.Search 0.12.0
* Added ChangeSafety Support

#### Az.Security 1.9.0
* Added ChangeSafety Support

#### Az.SecurityInsights 4.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.ServiceBus 4.2.0
* Added ChangeSafety Support

#### Az.ServiceFabric 5.2.0
* Added ChangeSafety Support
* Added 'Enable-AzServiceFabricManagedClusterMaintenanceWindow', 'Get-AzServiceFabricManagedClusterMaintenanceWindowStatus'

#### Az.SignalR 3.0.0
* Added ChangeSafety Support
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.Sql 7.0.0
* Added ChangeSafety Support
* Removed 'EnableSoftDelete' from 'New-AzSqlServer', 'Set-AzSqlServer'. Used 'SoftDeleteRetentionDays' instead: setting 'SoftDeleteRetentionDays'.
* Reverted 'the support for UAMI authentication in Data Sync cmdlets'

#### Az.SqlVirtualMachine 3.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.Ssh 0.3.0
* Added ChangeSafety Support

#### Az.StackHCI 3.0.0
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

#### Az.StackHCIVM 2.0.0
* Fixed missing export of 'Save-AzStackHCIVMVirtualMachine', 'Suspend-AzStackHCIVMVirtualMachine'

#### Az.Storage 9.7.0
* Added ChangeSafety Support
* Updated prompt in 'Start-AzStorageAccountMigration'
* Added MockRun TriggerType in 'New/Update-AzStorageTaskAssignment'
* Added Smart access tier, AllowedCopyScope in 'New/Set-AzStorageAccount'
* Added static website config in 'Update-AzStorageBlobServiceProperty'
* Added tags replication in 'Set-AzStorageObjectReplicationPolicy'

#### Az.StorageAction 2.0.0
* Internal code generation updated.

#### Az.StorageCache 0.4.0
* Added Expansion Jobs CRUD cmdlets ('New/Get/Update/Remove-AzStorageCacheExpansionJob') for AML file systems
* Upgraded API version to 2026-01-01

#### Az.StorageMover 2.1.0
* Upgraded API version to 2025-12-01

#### Az.StorageSync 2.6.0
* Added ChangeSafety Support

#### Az.Synapse 3.3.0
* Added ChangeSafety Support

#### Az.TrafficManager 1.4.0
* Added ChangeSafety Support

#### Az.Websites 4.0.0
* Added ChangeSafety Support
* [Upgraded code generator](https://go.microsoft.com/fwlink/?linkid=2340249)

## 15.6.1 - May 2026
#### Az.DataProtection 2.10.1
* Fixed non-ASCII U+2013 characters failed module import in WindowsPowerShell

#### Az.Kusto 2.4.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

## 15.6.0 - May 2026
#### Az.Accounts 5.4.0
* Updated the 'System.Memory' dependency to v4.6.3 to support the Storage SDK update.
* Added 'AzureAppConfigurationEndpointSuffix' and 'AzureAppConfigurationEndpointResourceId' to 'Add-AzEnvironment' and 'Set-AzEnvironment'
    - Users can now configure Azure App Configuration endpoints when adding or updating custom environments

#### Az.Aks 7.1.2
* Set 'useAADAuth' to 'true' by default in the omsagent addon profile when enabling the Monitoring addon via 'Enable-AzAksAddOn' and 'New-AzAksCluster'
    - This ensures compatibility with the latest Azure Monitor agent which requires AAD authentication

#### Az.AppConfiguration 2.1.0
* Upgraded API version from 2022-05-01 to 2024-06-01
* Added support for App Configuration store replicas
    - Added 'New-AzAppConfigurationReplica'
    - Added 'Get-AzAppConfigurationReplica'
    - Added 'Remove-AzAppConfigurationReplica'
* Added 'DataPlaneProxyAuthenticationMode', 'DataPlaneProxyPrivateLinkDelegation', and 'DefaultKeyValueRevisionRetentionPeriodInSecond' to 'New-AzAppConfigurationStore' and 'Update-AzAppConfigurationStore'
* Removed 'SoftDeleteRetentionInDay' from 'Update-AzAppConfigurationStore' as it is a create-only property
* Added data plane snapshot cmdlets for Azure App Configuration
    - Added 'New-AzAppConfigurationSnapshot'
    - Added 'Get-AzAppConfigurationSnapshot'
    - Added 'Update-AzAppConfigurationSnapshot'
    - Added 'Test-AzAppConfigurationSnapshot'
* Added 'Snapshot' to 'Get-AzAppConfigurationKeyValue' to support retrieving key-values by snapshot name
* Added 'Get-AzAppConfigurationOperationDetail' to retrieve data plane operation details

#### Az.Cdn 6.0.2
* Announced upcoming breaking changes for all 'Az*CdnEdgeAction*' cmdlets and the 'SubjectAlternativeName' parameter of 'New-AzCdnSecretCustomerCertificateParametersObject', which will be removed in a future release.

#### Az.Compute 11.5.0
* Added '-Feature' parameter to 'Update-AzGalleryImageDefinition' to allow updating existing gallery image features (such as DiskControllerTypes, SecurityType, IsAcceleratedNetwork, and IsHibernate). Each feature supports a 'StartsAtVersion' property to specify the minimum gallery image version that supports the updated feature.
* Added '-AllowUpdateImage' parameter to 'Update-AzGalleryImageDefinition'. Must be set to true when using the '-Feature' parameter to update gallery image features.
* Added managed identity support for Azure Compute Galleries
    - 'New-AzGallery': Added '-EnableSystemAssignedIdentity' and '-UserAssignedIdentity' to assign managed identities at creation time
    - 'Update-AzGallery': Added '-EnableSystemAssignedIdentity' and '-UserAssignedIdentity' to add managed identities to an existing gallery. '-UserAssignedIdentity' appends to existing identities
    - 'Update-AzGallery': Added '-DisableSystemAssignedIdentity' to remove system-assigned managed identity
    - 'Update-AzGallery': Added '-RemoveUserAssignedIdentity' accepting a list of identity resource IDs to remove specific user-assigned identities, or 'All' to remove all user-assigned identities
    - 'Get-AzGallery': Now returns managed identity details in the 'Identity' property
* Compute ComputeRP related cmdlets will now use 2025-11-01 version of the ComputeRP API.

#### Az.Databricks 1.11.1
* Added breaking change announcement for 'Update-AzDatabricksVNetPeering': parameters 'AllowForwardedTraffic', 'AllowGatewayTransit', 'AllowVirtualNetworkAccess' and 'UseRemoteGateway' will change from Boolean to SwitchParameter

#### Az.DataProtection 2.10.0
* Added auto-protection support for Blob and ADLS (Azure Data Lake Storage) backup in 'New-AzDataProtectionBackupConfigurationClientObject'
    - Added '-AutoProtection' switch parameter to enable auto-protection
    - Added '-AutoProtectionExclusionRule' parameter to specify exclusion rules for auto-protection
* Updated API version from 2025-09-01 to 2026-03-01

#### Az.DesktopVirtualization 5.4.7
* Added preannouncement for breaking changes in Az.DesktopVirtualization 6.0.0
    - Parameter 'Tag' will be removed from the Update cmdlet of Application and Desktop.

#### Az.DnsResolver 1.2.4
* Fixed misleading breaking change warning on 'New-AzDnsResolverDomainList' that incorrectly stated the cmdlet was being deprecated
    - The cmdlet displayed 'The cmdlet is being deprecated. There will be no replacement for it.' when the intent was only to announce that the 'Domain' parameter is no longer mandatory
    - 'New-AzDnsResolverDomainList' are now able to create domain lists without domains.

#### Az.Migrate 2.12.1
* Fixed bugs in 'Initialize-AzMigrateLocalReplicationInfrastructure'
  - Added early Azure login validation with a clear error message when user is not logged in
  - Removed unnecessary caller identity resolution
  - Added cache storage account validations to reject unsupported SKU tiers and disabled public network access
* Updated 'New-AzMigrateLocalServerReplication'
  - Added storage path health validation before initiating replication

#### Az.NetAppFiles 1.2.0
* Updated to API version 2026-01-01
* Added new cmdlets for the Buckets resource (alias 'Anf*' for Azure NetApp Files):
    - 'Get-AzNetAppFilesBucket'
    - 'New-AzNetAppFilesBucket'
    - 'Update-AzNetAppFilesBucket'
    - 'Remove-AzNetAppFilesBucket'
    - 'New-AzNetAppFilesBucketCredential'
    - 'Set-AzNetAppFilesBucketAkvCredential'
    - 'Update-AzNetAppFilesBucketCertificate'
* Added new cmdlets for the Caches resource (alias 'Anf*' for Azure NetApp Files):
    - 'Get-AzNetAppFilesCache'
    - 'New-AzNetAppFilesCache'
    - 'Update-AzNetAppFilesCache'
    - 'Remove-AzNetAppFilesCache'
    - 'Get-AzNetAppFilesCachePeeringPassphrase'
    - 'Set-AzNetAppFilesCachePool'
    - 'Reset-AzNetAppFilesCacheSmbPassword'
* 'Start-AzNetAppFilesPeerExternalCluster' now returns the cluster peering command and passphrase as a 'PSClusterPeerCommandResponse' (was previously discarded)
* Surfaced new replication properties on 'PSNetAppFilesReplicationObject' ('(Get-AzNetAppFilesVolume).DataProtection.Replication'):
    - 'ExternalReplicationSetupStatus', 'ExternalReplicationSetupInfo' - external replication setup state machine + next-step guidance
    - 'MirrorState', 'RelationshipStatus' - current mirror state and transfer status

#### Az.Network 7.27.0
* Added support to associate a DDoS custom policy with a Load Balancer frontend IP configuration.
    - Added the '-DdosCustomPolicyId' parameter to 'New-AzLoadBalancerFrontendIpConfig', 'Add-AzLoadBalancerFrontendIpConfig', and 'Set-AzLoadBalancerFrontendIpConfig'.
    - Added the '-RemoveDdosCustomPolicy' switch to 'Set-AzLoadBalancerFrontendIpConfig'.

#### Az.PlanetaryComputer 0.1.0
* First preview release for module Az.PlanetaryComputer

#### Az.PolicyInsights 1.7.4
* Added Breaking Change notifications to many of the cmdlets in Az.PolicyInsights.

#### Az.PostgreSql 1.4.1
* 'Az.PostgreSql' will be retired in an upcoming release.
    - To continue managing Azure Database for PostgreSQL resources, move to 'Az.PostgreSqlFlexibleServer'.
    - When the replacement module is released, it will be available to install from https://www.powershellgallery.com/packages/Az.PostgreSqlFlexibleServer

#### Az.Relationships 0.1.0
* First preview release for module Az.Relationships

#### Az.ResourceMover 1.3.2
* Updated preannouncement breaking changes date to May 2026.

#### Az.Resources 9.1.0
* Made 'Remove-AzDenyAssignment' honor '-Confirm:False' and idempotent when no matching deny assignment exists. The redundant '-Force' switch was removed (the cmdlet relies on the standard 'SupportsShouldProcess'/'ConfirmImpact' pattern).
* Improved error messages for role assignment and role definition operations to include the underlying service error code and message instead of just the HTTP status code. [#19605] [#19374]
* Added '-PrincipalId' and '-PrincipalType' to 'New-AzDenyAssignment' to support per-principal deny assignments targeting a specific User or ServicePrincipal, in addition to the existing Everyone mode.
* Added 'New-AzDenyAssignment' for creating user-assigned deny assignments using the '2024-07-01-preview' API. Deny assignments allow denying specific write, delete, and action operations to all principals at a given scope while excluding specified principals.
* Added 'Remove-AzDenyAssignment' for removing user-assigned deny assignments by ID, name and scope, or pipeline input.
* Regenerated Authorization Management SDK from '2024-07-01-preview' swagger specification to include deny assignment create and delete operations.
* Fixed 'New-AzDeployment' not reporting nested ARM (Azure Resource Manager) error details (e.g. 'KeyVaultParameterReferenceSecretRetrieveFailed') when a 'MultipleErrorsOccurred' validation failure is returned. Previously, the inner errors were silently dropped and only the generic top-level error was shown. [#28308]

#### Az.SecurityInsights 3.2.2
* Updated preannouncement breaking changes date to May 2026.

#### Az.Sftp 0.2.0
* Added confirmation prompt when an SSH key pair already exists at the target location
    - Both 'New-AzSftpCertificate' and 'Connect-AzSftp' now detect existing key pairs before generating new ones
    - Users are prompted to choose whether to overwrite existing keys or reuse them
    - Added '-Force' parameter to bypass the confirmation prompt
* Improved verbose and debug logging across all cmdlets
    - Added timing information for key pair generation, certificate requests, and SFTP session duration
    - Enhanced SSH client validation logging with resolved executable paths
    - Added structured log prefixes (KeyPair, CertGen, SSH, SFTP, Auth, Cleanup) for easier filtering
    - Improved credential cleanup logging with operation-level status messages
* Fixed command injection vulnerability in file permission handling [Security]
    - Replaced 'powershell.exe' and 'icacls.exe' subprocess calls with direct .NET ACL APIs on Windows
    - Replaced 'chmod' subprocess call with native P/Invoke on Unix
    - Canonicalized file paths in SSH key generation methods to prevent path traversal

#### Az.Sql 6.4.2
* Fixed error handling in Az.Sql cmdlets that inherit from 'AzureSqlCmdletBase' to surface descriptive error messages instead of generic 'Operation returned an invalid status code' when API calls fail. This restores meaningful error details such as Azure Policy violation messages.

#### Az.StackHCI 2.7.1
* Fixed single node registration scenario.

#### Az.Storage 9.6.1
* Removed breaking change warnings for TLS 1.0 and TLS 1.1 deprecation
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Updated MinimumTlsVersion parameter description to note that TLS 1.3 is not yet supported
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'

#### Az.Websites 3.4.3
* Updated preannouncement breaking changes date to May 2026. 

## 15.5.0 - April 2026
#### Az.Accounts 5.3.4
* Improved SSH certificate authentication for Az SSH cmdlets across all Azure clouds.
    - SSH certificate authentication now works across all Azure clouds without configuring the '-SshAuthScope' parameter.
    - The '-SshAuthScope' parameter in 'Set-AzEnvironment' and 'Add-AzEnvironment' does not take any effect.
* Updated MSAL to 4.83.1 for bug fixes in IMDS endpoint cache.

#### Az.ArtifactSigning 0.1.6
* Updated docs and code comments to reference artifact signing accounts instead of trusted signing accounts.

#### Az.Cdn 6.0.1
* Bug fix for https://github.com/Azure/azure-powershell/issues/29231

#### Az.CloudService 2.1.2
* Update the deprecated-by-azversion and change-effective-date of breaking change announcements.

#### Az.ComputeLimit 0.1.0
* First preview release for module Az.ComputeLimit

#### Az.Confluent 0.4.0
* Fixed failing playback tests for 'Update-AzConfluentOrganization' by adding the missing HTTP recording file

#### Az.ContainerInstance 4.1.3
* Update the deprecated-by-azversion and change-effective-date of breaking change announcements.

#### Az.CosmosDB 1.20.0
* Added '-DisableLocalAuth' parameter to 'New-AzCosmosDBAccount' and 'Update-AzCosmosDBAccount' to opt out of local authentication.
* Added '-Capabilities' parameter to 'Update-AzCosmosDBAccount' to allow adding or removing account capabilities.

#### Az.DataProtection 2.9.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.DisconnectedOperations 0.1.1
* Added cmdlets for managing hardware settings in disconnected operations.
    - Get-AzDisconnectedOperationsHardwareSetting
    - Remove-AzDisconnectedOperationsHardwareSetting
    - New-AzDisconnectedOperationsHardwareSetting
    - Update-AzDisconnectedOperationsHardwareSetting
* Api version update to 2026-03-15.

#### Az.DnsResolver 1.2.3
* Added announcement for upcoming breaking changes as part of the 2025-10-01-preview API migration:
    - Removed parameter 'ActionBlockResponseCode' from 'New-AzDnsResolverPolicyDnsSecurityRule' and 'Update-AzDnsResolverPolicyDnsSecurityRule'. The block response code is no longer configurable.
    - Parameter 'DnsResolverDomainList' is no longer mandatory on 'New-AzDnsResolverPolicyDnsSecurityRule'. DNS security rules will support managed domain lists as an alternative to user-defined domain lists.
    - Parameter 'Domain' is no longer mandatory on 'New-AzDnsResolverDomainList'. Domain lists will support bulk upload via the new cmdlet 'Invoke-AzDnsResolverBulkDnsResolverDomainList', which will be introduced in the upcoming release.

#### Az.DurableTask 0.1.1
* Upgraded API version to '2026-02-01'.
    - Schedulers now support configuring 'publicNetworkAccess'
    - Scheduler details include 'privateEndpointConnection' information.

#### Az.FileShare 0.1.0
* First preview release for module Az.FileShare

#### Az.Functions 4.3.2
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229
* Fixed an issue where New-AzFunctionApp fails due to duplicate -Name parameter binding. [#29166]

#### Az.ManagedServices 3.1.3
* Update the deprecated-by-azversion and change-effective-date of breaking change announcements.

#### Az.Migrate 2.12.0
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229
* Added 'TargetSecurityType' and 'TargetVMSecureBootEnabled' parameters to 'New-AzMigrateServerReplication' to support Trusted Launch VM (TVM) security type during server replication

#### Az.MySql 1.5.2
* Updated preannouncement breaking changes date to May 2026.

#### Az.NetAppFiles 1.1.0
* Updated to api-version 2025-12-01
* Added new cmdlet 'Get-AzNetAppFilesVolumeQuotaReport' to get quota report for a volume with optional filtering by 'QuotaType', 'QuotaTarget', and 'UsageThresholdPercentage'
* Added 'DesiredRansomwareProtectionState' parameter to 'New-AzNetAppFilesVolume' and 'Update-AzNetAppFilesVolume' to enable or disable Advanced Ransomware Protection (ARP) on volumes
* Added new cmdlet 'Get-AzNetAppFilesRansomwareReport' to list or get Advanced Ransomware Protection (ARP) reports for a volume
* Added new cmdlet 'Clear-AzNetAppFilesRansomwareReportSuspect' to clear suspects on an ARP report by marking file extensions as 'PotentialThreat' or 'FalsePositive'

#### Az.Network 7.26.0
* Onboarded 'Microsoft.KubernetesConfiguration/privateLinkScopes' to Private Link Common Cmdlets
* Added EdgeZone (Extended Location) parameter support for Azure Firewall
    - Added '-EdgeZone' parameter to 'New-AzFirewall' cmdlet
    - When '-EdgeZone' is specified, availability zones are not supported for Azure Firewall resources

#### Az.Quota 0.2.0
* Removed cmdlet 'Get-AzQuotaGroupQuotaSubscriptionRequest'
    - This cmdlet is no longer supported and has been removed from the module
* API Version Upgrade: Migrated from 2023-02-01 to 2025-09-01 stable

#### Az.RecoveryServices 7.11.2
* Added Cross region restore support for upcoming regions Southeast Asia 3

#### Az.RedisEnterpriseCache 1.6.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ServiceFabric 5.1.0
* Added new OS options to 'New-AzServiceFabricCluster' '-OS' parameter: 'WindowsServer2019Datacenter', 'WindowsServer2019DatacenterGen2', 'WindowsServer2022Standard', 'WindowsServer2022Core', 'WindowsServer2022Gen2', 'WindowsServer2022Hotpatch', 'WindowsServer2025', 'WindowsServer2025AzureEdition', 'WindowsServer2025AzureEditionCore', 'WindowsServer2025Gen2', 'UbuntuServer2204', and 'UbuntuServer2404'
* Updated SFMC to latest api general version '2026-02-01'

#### Az.ServiceGroups 0.1.0
* First preview release for module Az.ServiceGroups

#### Az.Sftp 0.1.2
* Fixed argument injection vulnerability in SFTP process-launch utilities [Security]
    - Added input validation to reject control characters and double-quote characters that break argument boundaries
    - Added proper argument escaping (quoting) when building ProcessStartInfo.Arguments to preserve argument boundaries for values that contain spaces
    - Paths containing parentheses or other common filesystem characters (e.g. 'C:\Program Files (x86)') continue to work correctly

#### Az.SqlVirtualMachine 2.4.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.StackHCIVM 1.1.1
* Added breaking change announcements for upcoming SecureString parameter type changes in 'New-AzStackHCIVMImage' and 'New-AzStackHCIVMVirtualMachine'

#### Az.StandbyPool 0.4.0
* Added '-DynamicSizingEnabled' parameter to 'New-AzStandbyVMPool', 'Update-AzStandbyVMPool', 'New-AzStandbyContainerGroupPool', and 'Update-AzStandbyContainerGroupPool'
* Added '-PostProvisioningDelay' parameter to 'New-AzStandbyVMPool' and 'Update-AzStandbyVMPool'
* Removed upper limit of 2000 on '-MaxReadyCapacity' and '-MinReadyCapacity'

## 15.4.0 - March 2026
#### Az.Accounts 5.3.3
* Updated MSAL to 4.82.1 to fix an issue with ARM endpoint discovery.

#### Az.ArtifactSigning 0.1.5
* Renamed from Az.TrustedSigning

#### Az.Compute 11.4.0
* Added '-DiskIOPSReadWrite' and '-DiskMBpsReadWrite' parameters to 'Add-AzVMDataDisk' cmdlet
* Added '-Tag' and '-Location' parameters to 'New-AzSshKey' cmdlet
* Added '-Tag' parameter to 'Update-AzSshKey' cmdlet
* Added support for Disk Availability Policy
    - Added '-ActionOnDiskDelay' parameter to 'New-AzDiskConfig' cmdlet to configure disk availability behavior
    - Added '-ActionOnDiskDelay' parameter to 'New-AzDiskUpdateConfig' cmdlet to update disk availability behavior

#### Az.Databricks 1.11.0
* Upgraded API version to 2026-01-01
    - Added ComputeMode parameter to New-AzDatabricksWorkspace cmdlet supporting 'Hybrid' and 'Serverless' compute modes
    - Changed ComplianceStandard parameter type from enum to String[] for greater flexibility

#### Az.EdgeMarketplace 0.1.0
* First preview release for module Az.EdgeMarketplace

#### Az.ElasticSan 1.7.0
* Supported auto scale when creating and updating an Elastic SAN.
    - 'New-AzElasticSan'
    - 'Update-AzElasticSan'
* Supported checking whether disk snapshot backup can be taken for volumes.
    - 'Test-AzElasticSanVolumeBackup'
    - 'Test-AzElasticSanVolumeRestore'

#### Az.KeyVault 6.4.3
* Added upcoming breaking change warning messages to 'Get-AzKeyVaultKey' and 'Get-AzKeyVaultSecret' for filtering certificate-backed keys and secrets.

#### Az.Network 7.25.1
* Onboarded 'Microsoft.DataReplication/replicationVaults' to Private Link Common Cmdlets

#### Az.Resources 9.0.3
* Updated the implementation of -Metadata parameter processing for cmdlets that use it for security. No behavior change.

#### Az.Sftp 0.1.1
* Added 'BufferSizeInBytes' parameter to 'Connect-AzSftp' cmdlet
    - Allows users to specify buffer size in bytes for SFTP file transfers using the sftp -B flag
    - Default value is 262144 (256 KB)
* Added 'StorageAccountEndpoint' parameter to 'Connect-AzSftp' cmdlet
    - Allows users to specify a custom storage account endpoint suffix
    - Useful for connecting to storage accounts with custom endpoints

#### Az.Sql 6.4.1
* Add support for the versionless AKV keys.
    - The cmdlets supported are 'Add-AzSqlServerKeyVaultKey', 'Get-AzSqlServerKeyVaultKey', 'Set-AzSqlServerTransparentDataEncryptionProtector', 'Get-AzSqlServerTransparentDataEncryptionProtector', 'New-AzSqlDatabase', 'Get-AzSqlDatabase', 'Set-AzSqlDatabase', 'New-AzSqlDatabaseCopy', 'New-AzSqlDatabaseSecondary' and 'Restore-AzSqlDatabase'
* Added public preview tag for 'EnableSoftDelete' and 'SoftDeleteRetentionDays' properties in 'New-AzSqlServer' and 'Set-AzSqlServer' cmdlets
* Added public preview tag for 'Get-AzSqlDeletedServer' and 'Restore-AzSqlServer' cmdlets

#### Az.StorageAction 1.0.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

## 15.3.0 - February 2026
#### Az.Aks 7.1.1
* Fixed the default SSH key generation logic in 'New-AzAksCluster' to enforce RSA key type (instead of ed25519 that became the default in OpenSSH 9.4 and above)

#### Az.Compute 11.3.0
* Compute SDK generation updates:
    - Generation now uses autorest.powershell, replacing deprecated track 1 SDK.
    - Removed local swagger files and replaced references with remote swagger files.
* Added new cmdlets for Availability Set to Virtual Machine Scale Set (VMSS) Flex migration (Public Preview)
    - 'Convert-AzAvailabilitySet': Converts an Availability Set to a new Flexible Virtual Machine Scale Set without downtime
    - 'Test-AzAvailabilitySetMigration': Validates that VMs in an Availability Set can be migrated to a VMSS
    - 'Start-AzAvailabilitySetMigration': Starts migration of an Availability Set to an existing Flexible VMSS    
    - 'Stop-AzAvailabilitySetMigration': Cancels a migration operation on an Availability Set
    - 'Move-AzVirtualMachineToVmss': Migrates a VM from an Availability Set to a Flexible VMSS

#### Az.DataProtection 2.9.0
* Added support for Data Protection Platform vault soft delete feature

#### Az.EdgeAction 0.1.1
* Updated to API version 2025-12-01-preview
* Removed 'Add-AzEdgeActionAttachment' cmdlet (operation no longer available in API)
* Removed 'Remove-AzEdgeActionAttachment' cmdlet (operation no longer available in API)

#### Az.Functions 4.3.1
* Fixed cloud portability by using dynamic endpoints for storage [#29034]

#### Az.Network 7.25.0
* Added '-IpVersionType' parameter to 'New-AzPrivateEndpoint' cmdlet to specify the IP version type for private IPs of the private endpoint. Allowed values are IPv4, IPv6, or DualStack.
* Added new cmdlets for VirtualNetworkAppliance resource:
    - 'Get-AzVirtualNetworkAppliance': Get a Virtual Network Appliance resource by name, resource group, or list all.
    - 'New-AzVirtualNetworkAppliance': Create a new Virtual Network Appliance resource.
    - 'Remove-AzVirtualNetworkAppliance': Remove a Virtual Network Appliance resource.
    - 'Update-AzVirtualNetworkAppliance': Update tags on a Virtual Network Appliance resource.

#### Az.RecoveryServices 7.11.1
* Added Cross region restore support for upcoming regions IndiaSouthCentral

#### Az.Resources 9.0.1
* Fixed issue where the PowerShell console would close when using Resources module cmdlets without being logged in. Github Issue [link](https://github.com/Azure/azure-powershell/issues/28774).
* Fixed 'Remove-AzRoleDefinition' displaying incorrect confirmation message (unformatted placeholder) and empty GUID as target when using '-Confirm' or '-WhatIf' with the '-Name' parameter [#29075]
* Added breaking change preannouncement for 'PSRoleDefinition' type changes in Az.Resources 10.0.0 [#29058]
    - The flattened properties 'Actions', 'NotActions', 'DataActions', 'NotDataActions', 'Condition', and 'ConditionVersion' will be removed from 'PSRoleDefinition'
    - Use 'Permissions[n].Actions', 'Permissions[n].DataActions', etc. instead to access the full permission structure with per-permission conditions
    - Affects output for 'Get-AzRoleDefinition', 'New-AzRoleDefinition', 'Set-AzRoleDefinition', and 'Remove-AzRoleDefinition' (with '-PassThru')
    - Affects input format for 'New-AzRoleDefinition' and 'Set-AzRoleDefinition' cmdlets
    - Affects '-InputObject' parameter for 'Remove-AzRoleDefinition' cmdlet

#### Az.SignalR 2.3.3
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.StackHCI 2.6.6
* Improved cloud deployment detection during Azure Arc repair operations to prevent duplicate enablement attempts and ensure smoother deployment experiences.
* Added ability to register in custom Azure Environments
* Fixed issue where Arc enablement was incorrectly triggered during repair registration for cloud deployments

#### Az.Storage 9.6.0
* Supported encryption in transit in file service properties 
    - 'Update-AzStorageFileServiceProperty'
* When users input TLS 1.0 or TLS 1.1 to create or update a Storage account, automatically upgrade to TLS 1.2
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Added breaking change warnings for TLS 1.0 and TLS 1.1 deprecation when creating or updating a Storage account
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'

#### Az.VMware 0.9.0
* Updated the AVS VMware cmdlets api version to '2025-09-01'. 
* Added cmdlet:
    - 'Get-AzVMwareLicense'
    - 'Get-AzVMwareLicenseProperty'
    - 'Get-AzVMwareMaintenance'
    - 'Get-AzVMwarePrivateCloudVcfLicense'
    - 'Invoke-AzVMwareInitiateMaintenanceCheck'
    - 'Invoke-AzVMwareRescheduleMaintenance'
    - 'Invoke-AzVMwareScheduleMaintenance'
    - 'New-AzVMwareLicense'
    - 'Remove-AzVMwareLicense'
    - 'Update-AzVMwareLicense'
    - 'Test-AzVMwareServiceComponentAvailability'

## 15.2.0 - January 2026
#### Az.Accounts 5.3.2
* Updated Azure.Core from 1.47.3 to 1.50.0
* Fixed telemetry to capture client request ID instead of server response ID for AutoRest-generated cmdlets [#23555]

#### Az.Aks 7.1.0
* Bumped API version to 2025-08-01
* Added cmdlets 'Get-AzAksMachine', 'Get-AzAksManagedClusterMeshRevisionProfile', 'Get-AzAksManagedClusterMeshUpgradeProfile', 'Get-AzAksTrustedAccessRole', 'Get-AzAksTrustedAccessRoleBinding', 'New-AzAksTrustedAccessRoleBinding', 'Remove-AzAksAgentPoolMachine', 'Remove-AzAksTrustedAccessRoleBinding', 'Update-AzAksTrustedAccessRoleBinding'
* Added necessary parameters for 'New-AzAksCluster', 'Set-AzAksCluster', 'New-AzAksNodePool', 'Update-AzAksNodePool'
* Removed cmdlet 'Get-AzAksManagedClusterOSOption'

#### Az.Batch 4.0.1
* Updated Azure.Core from 1.47.3 to 1.50.0
* Updated the implementation of 'New-AzBatchApplicationPackage' cmdlet to not call 'Get-AzBatchApplicationPackage' to retrieve storage keys for security improvements. No behavior changes to the cmdlet.

#### Az.Compute 11.2.0
* Added '-HighSpeedInterconnectPlacement' parameter to 'New-AzVmssConfig' and 'New-AzVmss' cmdlets.
* Added new parameters 'ZonePlacementPolicy', 'IncludeZone', 'ExcludeZone', 'MaxZoneCount', 'EnableMaxInstancePercentPerZone' and 'MaxInstancePercentPerZoneValue' to 'New-AzVmssConfig' cmdlet.
* Added new parameters 'ZonePlacementPolicy', 'IncludeZone' and 'ExcludeZone' to 'New-AzVmss' cmdlet.
* Added new parameters 'MaxZoneCount', 'EnableMaxInstancePercentPerZone' and 'MaxInstancePercentPerZoneValue' to 'Update-AzVmss' cmdlet.
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.ContainerRegistry 5.0.1
* Fixed '-ExposeToken' with 'Connect-AzContainerRegistry'
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.CosmosDB 1.19.1
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.DataFactory 1.19.7
* Added more support for Jira V2 (Jira Version 2) and Netezza V2 (Netezza Version 2) connection properties.

#### Az.DataLakeStore 1.5.2
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.EdgeAction 0.1.0
* First preview release for module Az.EdgeAction

#### Az.FrontDoor 2.1.0
* Fixed New-AzFrontDoorWafManagedRuleOverrideObject issue.

#### Az.KeyVault 6.4.2
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.MachineLearningServices 1.3.0
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Migrate 2.11.0
* Updated DefaultCrashConsistentFrequencyInMinutes and DefaultAppConsistentFrequencyInMinutes to align with Azure Portal UX for Replication Policy
 - 'New-AzMigrateLocalServerReplication'

#### Az.NetAppFiles 1.0.0
* Updated Azure.Core from 1.47.3 to 1.50.0
* General availability for module Az.NetAppFiles

#### Az.Network 7.24.1
* Onboarded 'Microsoft.Security/privateLinks' to Private Link Common Cmdlets

#### Az.PolicyInsights 1.7.3
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.RecoveryServices 7.11.0
* Added Cross region restore support for Bleu cloud regions
* Added Availability Zone support in Update Protection
* Added Platform Fault Domain support in Enable, Update, and Switch Protection workflows

#### Az.SignalR 2.3.2
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.Sql 6.4.0
* Added 'Get-AzSqlDeletedServer' cmdlet to retrieve soft deleted Azure SQL servers
    - Supports retrieving deleted servers by location or specific deleted server by name
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229
* The EnableSoftDelete parameter is deprecated from 'New-AzSqlServer' and 'Set-AzSqlServer' cmdlets and will be removed by May 2026.

#### Az.StackHCI 2.6.5
* ARC Enablement of Nodes Before Triggering Registration in New Registration Flow.
* Resolved double hop authentication issue.

#### Az.Storage 9.5.0
* Upgraded management plane SDK and auto generated cmdlets to base on API spec generated by TSP
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.Synapse 3.2.4
* Updated Azure.Core from 1.47.3 to 1.50.0

#### Az.TrustedSigning 0.1.4
* Updated Azure.Core from 1.47.3 to 1.50.0

## 15.1.0 - December 2025
#### Az.AppConfiguration 2.0.1
* Fixed GitHub issue #23731 'Problem with Get-AzAppConfigurationKeyValue when more that 100 records are present'
    - Fixed 'NextLink' property to give absolute URI, allowing subsequent pages of results to be retrieved.

#### Az.Compute 11.1.0
* Added '-ResiliencyView' parameter to 'Get-AzVmssVM' cmdlet
    - Retrieves the resilient VM deletion status for Virtual Machine Scale Set (VMSS) VMs
    - Indicates whether automatic delete retries are in progress, failed, or not started
    - Supports monitoring the real-time status of the Resilient Delete feature

#### Az.CosmosDB 1.19.0
* Added fleet management support for Cosmos DB accounts.
* Added support for priority based execution.

#### Az.Datadog 0.3.0
* Added support of Monitored subscription and made it compatible with latest OpenAPI spec. Please see details [here](https://github.com/Azure/azure-rest-api-specs/blob/main/specification/datadog/resource-manager/Microsoft.Datadog/stable/2025-06-11/datadog.json).

#### Az.DisconnectedOperations 0.1.0
* First preview release for module Az.DisconnectedOperations

#### Az.DurableTask 0.1.0
* First preview release for module Az.DurableTask

#### Az.DynatraceObservability 0.4.0
* Added complete help examples for Dynatrace Observability cmdlets
    - Documented usage for 'Get-AzDynatraceMonitoredSubscription', 'New-AzDynatraceMonitoredSubscription', 'Remove-AzDynatraceMonitoredSubscription', 'Invoke-AzDynatraceManageMonitorAgentInstallation', and 'Update-AzDynatraceMonitorPlan' to improve discoverability of monitoring, agent lifecycle, and plan upgrade workflows per 2024-04-24 version.

#### Az.ElasticSan 1.6.0
* Reverted changes for auto scale, pre-backup, and pre-restore 
    - 'New-AzElasticSan'
    - 'Update-AzElasticSan'
    - 'Test-AzElasticSanVolumeBackup'
    - 'Test-AzElasticSanVolumeRestore'

#### Az.Functions 4.3.0
* Added FlexConsumption support to Get-AzFunctionAppAvailableLocation, which returns a list of regions that supported Flex Consumption, including locations supporting zone redundancy (currently applied only to Flex Consumption)
* Added a new cmdlet Get-AzFunctionAppFlexConsumptionRuntime to retrieve Flex Consumption runtimes for a specified location
* Added a new parameter set to New-AzFunctionApp to support Flex Consumption function apps [#24349]
* Refreshed stack definitions

#### Az.Network 7.24.0
* Added support for 'RecordType' property in 'New-AzNetworkWatcherFlowLog' and 'Set-AzNetworkWatcherFlowLog' cmdlets.
* Added property 'NvaInterfaceConfiguration' to Network Virtual Appliances, as well as support for them in following cmdlets:
    - 'New-AzNetworkVirtualAppliance'
    - 'Get-AzNetworkVirtualAppliance'
* Added cmdlet to take the NvaInterfaceConfigurations properties on the Network Virtual Appliance:
    - 'New-AzNvaInterfaceConfiguration'  to build individual interface configuration for network virtual appliance.
* Removed the None from the accepted value for the property 'Sensitivity'
    - Updated 'New-AzApplicationGatewayFirewallPolicyManagedRuleOverride' cmdlet

#### Az.PaloAltoNetworks 0.4.0
* Added support for firewall metrics
* Added new commands for supportInfo, productSerialNumer, cloudManagerTenants
* Added support for StrataCloudManager and privateSourceNatRulesDestination properties

## 15.0.0 - November 2025
#### Az.Accounts 5.3.1
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Advisor 3.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.ApplicationInsights 3.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.ArcResourceBridge 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.Attestation 3.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.Automanage 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.Batch 4.0.0
* Upgraded API version from 2022-10-01 to 2024-07-01.

#### Az.Cdn 6.0.0
* Added support for edge action
* Upgraded Api version to 2025-06-01

#### Az.Compute 11.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).
* Updated Azure.Core from 1.45.0 to 1.47.3
* Added '-EnableAutomaticUpgrade' and '-TreatFailureAsDeploymentFailure' parameters (Bool) to 'New-AzVmGalleryApplication' and 'New-AzVmssGalleryApplication' cmdlets.
* Added '-EnableAutomaticUpgrade' and '-TreatFailureAsDeploymentFailure' parameters (Switch) to 'Add-AzVmGalleryApplication' and 'Add-AzVmssGalleryApplication' cmdlets.

#### Az.ConfidentialLedger 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.ContainerRegistry 5.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.CosmosDB 1.18.3
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Dashboard 0.3.0
* Updated swagger version to 2025-08-01 to include dashboard operations.

#### Az.DataFactory 1.19.6
* Added support for clusterResourceGroupAuthType property in HDInsightOnDemand linked services properties.

#### Az.DataLakeStore 1.5.1
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.DevCenter 3.0.0
* Updated control plane to 2025-04-01-preview
* Updated data plane to 2025-04-01-preview

#### Az.Dns 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.DnsResolver 1.2.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ElasticSan 1.5.0
* Supported auto scale when creating and updating an Elastic SAN.
    - 'New-AzElasticSan'
    - 'Update-AzElasticSan'
* Supported checking whether disk snapshot backup can be taken for volumes.
    - 'Test-AzElasticSanVolumeBackup'
    - 'Test-AzElasticSanVolumeRestore'

#### Az.FrontDoor 2.0.0
* Bumped swagger version to 2025-10-01
* Added support for DDos RuleSet
* Migrated to AutoRest PowerShell V4

#### Az.HealthcareApis 3.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.IotHub 2.8.1
* Aligned dependency versions with other modules

#### Az.KeyVault 6.4.1
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Monitor 7.0.0
* Parameters EmailSendToSubscriptionAdministrator and EmailSendToSubscriptionCoAdministrator of cmdlet 'New-AzAutoscaleNotificationObject' was unavailable after April 3, 2024 due to Azure classic administrator retirement.
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.MySql 1.5.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229
* The single server cmdlets are deprecated and will be removed by May 2026.

#### Az.NetAppFiles 0.25.1
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Network 7.23.1
* Onboarded 'Microsoft.Security/privateLinks' to Private Link Common Cmdlets

#### Az.NetworkCloud 2.0.0
* Below commands to support for new Managed Identity setting.
  * Cmdlet 'New-AzNetworkCloudCluster'
  * Cmdlet 'New-AzNetworkCloudClusterManager'
  * Cmdlet 'Update-AzNetworkCloudCluster'
  * Cmdlet 'Update-AzNetworkCloudClusterManager'
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).).

#### Az.Nginx 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).
* The parameters of the 'New-AzNginxDeployment' and 'Update-AzNginxDeployment' cmdlets will be changed by new Managed Identity settings.

#### Az.Oracle 2.0.0
* New anchor resource types and their corresponding cmdlets for resource and network anchors
* Addition of DbSystem resource management cmdlets and documentation
* API version updates across all resource types from 2025-03-01 to 2025-09-01
* Parameter changes in existing cmdlets, particularly around scheduled operations handling

#### Az.PolicyInsights 1.7.2
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Relay 3.0.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Resources 9.0.0
* Removed unavailable variant Get-AzRoleEligibleChildResource cmdlet for InputObject parameter.
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Aligned dependency versions with other modules

#### Az.ServiceFabric 5.0.0
* Removed 'ReimageByName', 'ReimageById', and 'ReimageByObj' parameter sets from 'Set-AzServiceFabricManagedNodeType'.

#### Az.SignalR 2.3.1
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Storage 9.4.0
* Updated Azure.Core from 1.45.0 to 1.47.3
* Supported Storage account planned failover: 'Invoke-AzStorageAccountFailover', 'Get-AzStorageAccount'

#### Az.StorageMover 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).
* Remove parameter sets Create for cmdlet 'New-AzStorageMover', 'New-AzStorageMoverProject', 'New-AzStorageMoverJobDefinition'
* Remove parameter sets Update and UpdateViaIdentity for Cmdlet 'Update-AzStorageMover', 'Update-AzStorageMoverAgent', 'Update-AzStorageMoverJobDefinition',  'Update-AzStorageMoverProject'

#### Az.StreamAnalytics 3.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

#### Az.Synapse 3.2.3
* Updated Azure.Core from 1.45.0 to 1.47.3
* Updated Azure.Analytics.Synapse.Artifacts to 1.0.0-preview.22

#### Az.TrustedSigning 0.1.3
* Updated Azure.Core from 1.45.0 to 1.47.3

#### Az.Workloads 2.0.0
* Improved user experience and consistency. This may introduce breaking changes. Please refer to [here](https://go.microsoft.com/fwlink/?linkid=2340249).

## 14.6.0 - November 2025
#### Az.Compute 10.5.0
* Added '-Redeploy' switch parameter for 'Update-AzHost' cmdlet to enable dedicated host redeployment.
* Added '-SupportedSecurityOption' parameter to 'New-AzDiskConfig' cmdlet.
* ComputeRP related cmdlets will now use 2025-04-01 version of the ComputeRP API.
* Added '-AddProxyAgentExtension' parameter (Switch) to 'New-AzVmss' and 'New-AzVM'
* Added '-AddProxyAgentExtension' parameter (Bool) to 'Set-AzVMProxyAgentSetting' and  'Set-AzVmssProxyAgentSetting'

#### Az.DataProtection 2.8.0
* Added support for AzureDataLakeStorage workload

#### Az.DeviceRegistry 1.0.0
* General availability for module Az.DeviceRegistry
* GA stable release of API version 2025-10-01 for Az.DeviceRegistry. New updates include:
    - Schema and Schema Version asynchronous delete. No longer synchronous.
    - Namespace Asset and Namespace Discovered Asset EventGroups.
    - Namespace Device x509 certificate authentication now supports intermediate certificates and key secret names.

#### Az.FrontDoor 1.13.1
* Added breaking change messages for next version

#### Az.Migrate 2.10.1
* Fixed bugs in 'Initialize-AzMigrateLocalReplicationInfrastructure'
  - Correct AMH solution tool name of 'ServerMigration_DataReplication' is now being passed in to address replication count missing and UX experience load issues in Azure Migrate on Azure portal.
* Address Join-Path compatibility issue in older version of PowerShell environment such as PowerShell 5.1 in the following commands
 - 'Initialize-AzMigrateLocalReplicationInfrastructure'
 - 'Initialize-AzMigrateReplicationInfrastructure'
 - 'New-AzMigrateLocalServerReplication'
 - 'Get-AzMigrateLocalServerReplication'
 - 'Set-AzMigrateLocalServerReplication'
 - 'Start-AzMigrateLocalServerMigration'

#### Az.Network 7.23.0
* Added 'GeoLocationXFFHeader' and 'ClientAddrXFFHeader' as valid VariableNames in 'NewAzureApplicationGatewayFirewallCustomRuleGroupByVariable'.
* Bug fix for 'AzureFirewallPolicy' to ensure 'BasePolicy' is properly set via 'Set-AzFirewallPolicy' cmdlet either via pipe or direct value.

#### Az.NewRelic 0.3.0
* Added AutoRest-generated NewRelic PowerShell module using API version 2025-05-01-preview
    - Generated 30 cmdlets covering complete NewRelic Observability service functionality
    - Added support for all NewRelic monitor management operations
    - Implemented comprehensive test coverage with record/playback capabilities
    - Added complete help documentation and usage examples
    - Updated test configuration for live Azure resource integration
* Enhanced module capabilities:
    - Initialize-AzNewRelicSaaSResource for SaaS resource activation
    - Invoke-AzNewRelicLatestMonitorLinkedSaaS for linked SaaS operations
    - Invoke-AzNewRelicLinkMonitorSaaS for SaaS linking
    - Invoke-AzNewRelicResubscribeMonitor for subscription management
    - Update-AzNewRelicMonitorIngestionKey for key refresh operations
    - Comprehensive tag rule, billing, and monitoring functionality

#### Az.RecoveryServices 7.10.0
* Added Cross region restore support for new region - northeastus5.
* Added support for vault soft delete feature - Get soft deleted vault, Undelete softdeleted vault, Get deleted backup items in a soft deleted vault using ARG.

#### Az.RedisEnterpriseCache 1.6.0
* Added a new required property: PublicNetworkAccess for Cluster.
* Updated the default value of AccessKeysAuthentication property for Database to 'Disabled'.

#### Az.Search 0.11.0
* Added support for 2025-05-01 RP API 
* Added support for ACC compute type option
* Added support for data exfiltration protection option
* Added support for network bypass option
* Added support for NSP configuration GET LIST commands

#### Az.SignalR 2.3.0
* Added cmdlets for managing replicas:
    - Get-AzSignalRReplica: get replica(s) for SignalR
    - New-AzSignalRReplica: create a new replica for SignalR
    - Remove-AzSignalRReplica: remove a replica from SignalR
    - Restart-AzSignalRReplica: restart a SignalR replica
    - Start-AzSignalRReplica: start a SignalR replica
    - Stop-AzSignalRReplica: stop a SignalR replica
    - Update-AzSignalRReplica: update a SignalR replica
* Added cmdlets for managing network IP rules
    - New-AzSignalRNetworkIpRuleObject: create a new network IP rule object for SignalR
    - Add-AzSignalRNetworkIpRule: add network IP rule(s) to SignalR
    - Remove-AzSignalRNetworkIpRule: remove network IP rule(s) from SignalR

#### Az.Site 0.1.0
* First preview release for module Az.Site

#### Az.Sql 6.3.0
* Updated with support for Immutable Long-Term Retention Backups
    - Updated 'Set-AzSqlDatabaseBackupLongTermRetentionPolicy' cmdlet to expose 'TimeBasedImmutability' and 'TimeBasedImmutabilityMode' parameters.
    - Updated 'AzureSqlDatabaseBackupLongTermRetentionPolicyModel' to add 'TimeBasedImmutability' and 'TimeBasedImmutabilityMode' properties.
    - Updated 'AzureSqlDatabaseLongTermRetentionBackupModel' to add 'TimeBasedImmutability', 'TimeBasedImmutabilityMode', and 'LegalHoldImmutability' properties.
    - Added new cmdlets 'Lock-AzSqlDatabaseLongTermRetentionBackupImmutability' and 'Remove-AzSqlDatabaseLongTermRetentionBackupImmutability' for managing time-based immutability on LTR backups.
    - Added new cmdlets 'Set-AzSqlDatabaseLongTermRetentionBackupLegalHold' and 'Remove-AzSqlDatabaseLongTermRetentionBackupLegalHold' for managing legal hold immutability on LTR backups.

#### Az.StackHCI 2.6.4
* Fixed bug: Buse boolean in comparision

#### Az.Storage 9.3.0
* Supported Blob Geo Replication SLA on Storage accounts
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Supported enable Priority Replication when set object replication policy
    - 'Set-AzStorageObjectReplicationPolicy'
* Supported get and reconcile NSP Configuration on a Storage account: 
    - 'Get-AzStorageNetworkSecurityPerimeterConfiguration'
    - 'Invoke-AzStorageReconcileNetworkSecurityPerimeterConfiguration'

## 14.5.0 - October 2025
#### Az.Automation 1.11.2
* Fixed runbook_type: 'PowerShell72' [#24779][#23967]

#### Az.CloudService 2.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Compute 10.4.0
* Added '-InstantAccessDurationMinutes' parameter to New-AzSnapshotConfig.
* Added 'SecureVMGuestStateSAS' parameter to 'Grant-AzSnapshotAccess'.
* Updated SDK to use 2025-04-01 version of the ComputeRP API for Compute related cmdlets.

#### Az.Databricks 1.10.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.DataFactory 1.19.5
* Added support for Salesforce V2 partitionOption feature.
* Added support MI In Lakehouse And Warehouse connection.

#### Az.DataMigration 1.0.0
* General availability for module Az.DataMigration
* Upgraded Data Migration API to stable version '2025-06-30'.
* Added support for retrying database migrations and for deleting SQL VM and SQL MI Database Migration Services.
* Added cmdlets: 'Invoke-AzDataMigrationRetryToSqlDb', 'Remove-AzDataMigrationToSqlManagedInstance', 'Remove-AzDataMigrationToSqlVM'

#### Az.FirmwareAnalysis 1.0.0
* General availability for module Az.FirmwareAnalysis
* Upgraded API support to include 2025-08-02
* Added usage metric support via the Get-AzFirmwareAnalysisUsageMetric cmdlet

#### Az.HDInsight 6.4.0
* Supported create cluster with entra user as gateway credential to replace use username and password.
  - Added parameter '-EntraUserIdentity' to cmdlet 'New-AzHDInsightCluster' to support creating Entra user clusters using one or more ObjectId or Upn.
  - Added parameter '-EntraUserFullInfo' to cmdlet 'New-AzHDInsightCluster' to support creating Entra user clusters using an array of hashtables that include ObjectId, Upn, and DisplayName.
* Supported update Entra user information for an existing Entra user cluster.
  - Added parameter '-EntraUserIdentity' to cmdlet 'Set-AzHDInsightGatewayCredential' to support update Entra user clusters using one or more ObjectId or Upn.
  - Added parameter '-EntraUserFullInfo' to cmdlet 'Set-AzHDInsightGatewayCredential' to support update Entra user clusters using an array of hashtables that include ObjectId, Upn, and DisplayName.
* Added support for using WASB storage with Managed Identity (MSI) in the 'New-AzHDInsightCluster' cmdlet.
  -Users can specify the 'StorageAccountManagedIdentity' parameter to use MSI as a wasb storage credential when creating a cluster, as an alternative to using 'StorageAccountKey'.

#### Az.KeyVault 6.4.0
* Added Managed HSM network rule cmdlets mirroring existing Key Vault network rule management: 'New-AzKeyVaultManagedHsmNetworkRuleSetObject', 'Add-AzKeyVaultManagedHsmNetworkRule', 'Remove-AzKeyVaultManagedHsmNetworkRule', 'Update-AzKeyVaultManagedHsmNetworkRuleSet'
* New-AzKeyVaultManagedHsm now supports -NetworkRuleSet parameter to specify Managed HSM network rules (default action, bypass, IP ranges, virtual network resource IDs) at creation.
* Managed HSM network rule enforcement: when any IP or Virtual Network rules are present the client now automatically coerces DefaultAction to Deny (service requirement) and adds a final safeguard at request dispatch. Subscriptions must be allow-listed by the service to use IP/Service Tag ACL features.

#### Az.LoadTesting 1.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Migrate 2.10.0
* Fixed bugs in 'New-AzMigrateLocalDiskMappingObject': Only validate for non-512 physical sector size of VHD when '-PhysicalSectorSize' parameter is given
* Fixed bugs in 'New-AzMigrateLocalServerReplication': Only validate for non-512 physical sector size of VHD when '-PhysicalSectorSize' parameter is given. Removed reserved words validation for source disk names as it is no longer required. Added ARM id validation for input parameters
* Fixed bugs in 'Set-AzMigrateLocalServerReplication': Added ARM id validation for input parameters
* Fixed bugs in 'Get-AzMigrateLocalServerReplication': Added ARM id validation for input parameters
* Enhanced Get-AzMigrateServerMigrationStatus to add support for the -Expedite parameter.

#### Az.Network 7.21.0
- Added deprecation warning for cmdlet 'Invoke-AzFirewallPacketCapture'
* Added new cmdlet for Invoke PacketCaptureOperation on Azure Firewall
    - 'Invoke-AzFirewallPacketCaptureOperation'
* Updated cmdlet to add the mandatory property of 'Operation' and made all other properties not mandatory for Azure Firewall Packet Capture Parameters. Updated corresponding cmdlets.
    - 'New-AzFirewallPacketCaptureParameter'
* Added new cmdlet for List NetworkSecurityPerimeter ServiceTags
    - 'Get-AzNetworkSecurityPerimeterServiceTag'
* Added properties 'DedicatedBackendConnection', 'ValidateCertChainAndExpiry', 'ValidateSNI', and 'SniName' to Application Gateway Backend HTTP Settings, as well as support for them in the following cmdlets:
    - 'New-AzApplicationGatewayBackendHttpSetting'
    - 'Add-AzApplicationGatewayBackendHttpSetting'
    - 'Set-AzApplicationGatewayBackendHttpSetting'
* Added cmdlet 'Get-AzAllVirtualNetworkGatewayRadiusServerSecret' to fetch list of VirtualNetworkGateway VpnClientConfiguration Radius servers and corresponding radius secrets.
* Added cmdlet 'Get-AzAllVpnServerConfigurationRadiusServerSecret ' to fetch list of VirtualWan VpnServerConfiguration Radius servers and corresponding radius secrets.

#### Az.RecoveryServices 7.9.0
* Added Cross region restore support for new region - eastus3.
* Added support for reregistration of a backup item to another vault.

#### Az.ResourceMover 1.3.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Resources 8.1.1
* Fixed issue where RoleAssignment cmdlets did not properly handle insufficient MSGraph permissions [#28583]

#### Az.ScVmm 0.1.1
* Suppressed expected MachineResourceNotFound exceptions from being printed on the console.

#### Az.SecurityInsights 3.2.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ServiceFabric 3.8.0
* Changed from 'Basic' to 'Standard' SKUs for loadbalancers and public IP addresses for 'New-AzServiceFabricCluster' and 'Add-AzServiceFabricNodeType' as 'Basic' SKUs are being deprecated.
* Added parameters '-EnableAutoOsUpgrade' and '-AllowRdpAccess' to 'New-AzServiceFabricManagedCluster' and 'Set-AzServiceFabricManagedCluster'.
* Added parameters '-ZoneBalance', '-AllowOverProvisioning', and '-Zone' to 'New-AzServiceFabricManagedNodeType' and 'Set-AzServiceFabricManagedNodeType'.
* Added preannoucement for removing Reimage parameters from 'Set-AzServiceFabricManagedNodeType'.
* Added new cmdlets for managed node types: 'Invoke-AzServiceFabricDeallocateManagedNodeType', 'Invoke-AzServiceFabricRedeployManagedNodeType', 'Invoke-AzServiceFabricReimageManagedNodeType', 'Start-AzServiceFabricManagedNodeType'
* Marked 'NodeName' as non-required and added parameter '-UpdateType' in 'Restart-AzServiceFabricManagedNodeType' to allow UD by UD restarts of all nodes in node type.
* Renamed Remove-AzServiceFabricManagedNodeType parameter sets to use 'Remove' instead of 'Delete' for consistency with cmdlet name.

#### Az.Sftp 0.1.0
* First preview release for module Az.Sftp

#### Az.SignalR 2.2.0
* Added cmdlets for managing custom domains: 'New-AzSignalRCustomDomain', 'Get-AzSignalRCustomDomain', 'Remove-AzSignalRCustomDomain', 'Update-AzSignalRCustomDomain'
* Added cmdlets for managing custom certificates: 'New-AzSignalRCustomCertificate', 'Get-AzSignalRCustomCertificate', 'Remove-AzSignalRCustomCertificate', 'Update-AzSignalRCustomCertificate'
* Added '-EnableSystemAssignedIdentity' and 'UserAssignedIdentity' for managed identity to 'New-AzSignalR' and 'Update-AzSignalR'

#### Az.Sql 6.2.0
* Improved parameter validation for the EnableSoftDelete and SoftDeleteRetentionDays parameters.
* Added 'EnableSoftDelete' and 'SoftDeleteRetentionDays' to 'New-AzSqlServer' to support soft-delete retention
* Added 'EnableSoftDelete' and 'SoftDeleteRetentionDays' to 'Set-AzSqlServer' to support soft-delete retention
* Added 'Restore-AzSqlServer' cmdlet to restore a deleted Azure SQL server within the retention period

#### Az.StackHCI 2.6.3
* Modified the Cluster Registration to use Managed Service Identity instead of AAD App based registration for new OS versions.

#### Az.Storage 9.2.0
* Supported Zone and ZonePlacementPolicy on Storage accounts: 'New-AzStorageAccount', 'Set-AzStorageAccount'
* Supported listing Storage SKU: 'Get-AzStorageSku'
* Supported enabling SMB Oauth on Storage accounts: 'New-AzStorageAccount', 'Set-AzStorageAccount'
* Supported Enable Metrics when set object replication policy: 'Set-AzStorageObjectReplicationPolicy'
* Supported create and get symbolic link in NFS File Share: 'New-AzStorageFileSymbolicLink', 'Get-AzStorageFileSymbolicLink'

#### Az.StorageCache 0.3.0
* Added support for Import, AutoExport and AutoImport HSM Jobs

#### Az.StorageDiscovery 1.0.0
* General availability for module Az.StorageDiscovery

#### Az.StorageMover 1.6.0
* Added  support for new api version 2025-07-01
* Included new endpoint types supported in the api version: 'MultiCloudConnector', 'NFSFileShare'
* Enhanced help documentation for New-AzStorageMoverAzStorageContainerEndpoint and New-AzStorageMoverMultiCloudConnectorEndpoint with identity details.
* Corrected online version link for Update-AzStorageMoverAzNfsFileShareEndpoint help documentation.
* Added identity information to the output properties in help documentation for storage container and multi-cloud connector endpoints.

#### Az.Websites 3.4.2
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Workloads 1.0.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

## 14.4.0 - September 2025
#### Az.Accounts 5.3.0
* Updated 'AuthenticationAssemblyLoadContext' project to deprecate .NET 6.0 and build on .NET 8.0.
* Added Server-Side Pagination Support for 'Invoke-AzRestMethod' command via '-Paginate' parameter.

#### Az.Advisor 2.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ApplicationInsights 2.3.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ArcResourceBridge 1.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Attestation 2.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Automanage 1.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Batch 3.7.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.Cdn 5.0.1
* Fixed content types comtent bug with null content
* Added breaking change message for 2025-06-01

#### Az.Compute 10.3.0
* Fixed typo 'DeyAll' to 'DenyAll' in NetworkAccessPolicy description. 
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229
* Updated New-AzDiskConfig to include 'SecurityMetadataUri' and 'SecurityDataUri' parameters.
* Updated Grant-AzDisk to return 'SecurityMetadataAccessSAS' property.

#### Az.ConfidentialLedger 1.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ContainerInstance 4.1.2
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ContainerRegistry 4.3.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.DataTransfer 1.0.0
* General availability for module Az.DataTransfer
* Added commands for flow management

#### Az.DeviceRegistry 0.2.0
* Public preview release of API version 2025-07-01-preview for Az.DeviceRegistry. New resources included:
    - Schema Registry
    - Schema 
    - Schema Version
    - Namespaces
    - Namespace Asset
    - Namespace Device
    - Namespace Discovered Asset
    - Namespace Discovered Device
* Support for Move-AzDeviceRegistryNamespace to migrate Asset and AssetEndpointProfile resources under a specified Namespace as Namespace Assets and Namespace Devices.

#### Az.Dns 1.3.2
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.HealthcareApis 2.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.KeyVault 6.3.2
* Upgraded API version to 2024-11-01 [#27067]

#### Az.NetAppFiles 0.25.0
* Updated to api-version 2025-06-01
* Added 'Flexible' to 'ServiceLevel' for 'New-AzNetAppFilesPool'
* Added 'CustomThroughput' to 'New-AzNetAppFilesPool' and 'Update-AzNetAppFilesPool'
* Added 'AcceptGrowCapacityPoolForShortTermCloneSplit' to 'New-AzNetAppFilesVolume'
* Added 'Split-AZNetAppFilesCloneFromParent' cmdlet to split a clone from its parent volume

#### Az.Network 7.19.1
* Added a read-only property 'ComputedDisabledRules' to 'ApplicationGatewayFirewallPolicyManagedRuleSet'. This property shows which rules are effectively disabled, based on both user-defined WAF policy overrides and the default state of the rules in the managed ruleset.
    * Primary affected Cmdlet (returns the modified object directly):
        - 'New-AzApplicationGatewayFirewallPolicyManagedRuleSet'
    * Secondary affected Cmdlets (object is nested within their returned result):
        - 'New-AzApplicationGatewayFirewallPolicyManagedRules'
        - 'Get-AzApplicationGatewayFirewallPolicy'
        - 'Set-AzApplicationGatewayFirewallPolicy'
        - 'New-AzApplicationGatewayFirewallPolicy'

#### Az.NetworkCloud 1.2.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.ServiceFabric 3.7.0
* Updated SF to latest api preview version '2023-11-01-preview'
* Fixed 'Set-AzServiceFabricManagedClusterApplication' to correctly overwrite existing application upgrade policy when '-RecreateApplication' parameter is specified and no other upgrade policy parameters are bound.
* Added parameter 'AutoGeneratedDomainNameLabelScope' to allow customers to initiate migration to public CA cluster certificates in cmdlet 'New-AzServiceFabricManagedCluster' and 'Set-AzServiceFabricManagedCluster'.

#### Az.Sql 6.1.0
* Fixed 'New-AzSqlDatabaseExport' and 'New-AzSqlDatabaseImport' to use SQL Authentication with ManagedIdentity without any mandatory password
* Added 'MemorySizeInGB' parameter to 'New-AzSqlInstance', 'Set-AzSqlInstance' to enable the creation of instances with flexible memory
* Added 'MemorySizeInGB' field to the model of the managed instance so that it displays information about flexible memory instances that are returned by 'Get-AzSqlInstance'.

#### Az.StackHCI 2.6.2
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.StorageMover 1.5.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

#### Az.StorageSync 2.5.2
* Fixed security bug in checking tenant id for MI server registration

#### Az.StreamAnalytics 2.1.1
* Preannounced breaking changes. Please refer to https://go.microsoft.com/fwlink/?linkid=2333229

## 14.3.0 - August 2025
#### Az.Accounts 5.2.0
* Fixed an issue where 'Clear-AzContext' does not clear the token cache when broker is enabled.
* Added new parameter '-ClaimsChallenge' to 'Connect-AzAccount' to support claims challenge authentication for MFA.
* Refined the error message when a cmdlet fails because of policy violations about Multi-Factor Authentication (MFA) to provide more actionable guidance.

#### Az.ArizeAI 1.0.0
* General availability for module Az.ArizeAI
* Upgraded the API version to 2024-10-01

#### Az.Compute 10.2.0
* Compute DiskRP related cmdlets will now use 2025-01-02 version of the DiskRP API.
* Upgraded SpotPlacementScore cmdlets to api version 2025-06-05

#### Az.CosmosDB 1.18.2
* Fixed issue where the restore command failed to detect the source account, even when it existed.

#### Az.DataLakeStore 1.5.0
* Added a new cmdlet GetAzureDataLakeStoreDeletedItemWithtoken to support pagination in  GetAzureDataLakeStoreDeletedItem

#### Az.DevCenter 2.0.2
* Added preannouncement breaking change messages.

#### Az.EventHub 5.4.0
* Added new cmdlets for Eventhubnetworksecurityperimeterconfiguration - 'Get-AzEventHubNetworkSecurityPerimeterConfigurationsForAssociation', 'Get-AzEventHubNetworkSecurityPerimeterConfiguration'

#### Az.Fabric 1.0.0
* General availability for module Az.Fabric

#### Az.LabServices 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Added breaking change message: Azure Lab Services will be retired on June 28, 2027, please see details on https://azure.microsoft.com/en-us/updates?id=azure-lab-services-is-being-retired.
* Removed 'AdditionalUsageQuota' parameter of 'Publish-AzLabServicesLab' cmdlet.

#### Az.LambdaTest 1.0.0
* General availability for module Az.LambdaTest
* Upgraded the API version to 2024-02-01

#### Az.ManagedServices 3.1.2
* Update the outputs of breaking change announcements.

#### Az.Migrate 2.9.0
* Added '-OsType' as an optional parameter to command 'Set-AzMigrateLocalServerReplication' to allow user-specified OS type.
* Fixed bugs in 'New-AzMigrateServerReplication' caused by deprecation of 'Get-AzVmSize -location'
* Removed '-TargetStoragePathId' parameter from command 'New-AzMigrateLocalDiskMappingObject' until the feature to associate each disk to their own storage container path is supported.
* Added '-SourceApplianceName' and '-TargetApplianceName' as required parameters to command 'New-AzMigrateLocalServerReplication' to allow users to specify appliance pairs of their choosing.
* Enhanced resource validations in 'Initialize-AzMigrateLocalReplicationInfrastructure' and 'New-AzMigrateLocalServerReplication'.

#### Az.MongoDB 0.1.1
* Upgraded to the stable api version

#### Az.Monitor 6.0.3
* Added breaking change announcement for below cmdlets from single object or fixed array to list.
  - 'Get-AzActivityLogAlert'
  - 'New-AzActivityLogAlert'
  - 'Update-AzActivityLogAlert'
  - 'New-AzActivityLogAlertAlertRuleAnyOfOrLeafConditionObject'
  - 'New-AzActivityLogAlertAlertRuleLeafConditionObject'
  - 'Get-AzAutoscalePredictiveMetric'
  - 'Get-AzAutoscaleSetting'
  - 'New-AzAutoscaleNotificationObject'
  - 'New-AzAutoscaleProfileObject'
  - 'New-AzAutoscaleScaleRuleMetricDimensionObject'
  - 'New-AzAutoscaleScaleRuleObject'
  - 'New-AzAutoscaleSetting'
  - 'Update-AzAutoscaleSetting'
  - 'Get-AzMonitorWorkspace'
  - 'New-AzMonitorWorkspace'
  - 'Update-AzMonitorWorkspace'
  - 'New-AzDiagnosticSetting'
  - 'New-AzSubscriptionDiagnosticSetting'
  - 'Get-AzDiagnosticSetting'
  - 'Get-AzDiagnosticSettingCategory'
  - 'Get-AzSubscriptionDiagnosticSetting'
  - 'Get-AzScheduledQueryRule'
  - 'New-AzScheduledQueryRule'
  - 'New-AzScheduledQueryRuleConditionObject'
  - 'New-AzScheduledQueryRuleDimensionObject'
  - 'Update-AzScheduledQueryRule'

#### Az.MySql 1.5.0
- Aligned with SimplySql, use a PSCredential object instead of UserName/Password parameters when calling Open-MySQLConnection
- Introduced a Timeout value when running Test-AzMySqlFlexibleServerConnect with long running query

#### Az.NetAppFiles 0.24.1
* Updated to api-version 2025-03-01

#### Az.Network 7.19.0
* Returned appgw and agc in waf policy
* Updated cmdlet 'New-AzFirewallPolicyApplicationRule' to use HTTPS as the default protocol when creating a new FQDN Tag application rule.
* Added 'EnableDnstapLogging' parameter to 'New-AzFirewall'

#### Az.NetworkCloud 1.2.0
* Upgraded API version to 2025-02-01

#### Az.Nginx 1.2.1
* Added breaking change announcement for below cmdlets from fixed array to list.
  - 'Get-AzNginxConfiguration'
  - 'New-AzNginxConfiguration'
  - 'Get-AzNginxDeployment'
  - 'New-AzNginxDeployment'
  - 'Update-AzNginxDeployment'
  - 'Invoke-AzNginxAnalysisConfiguration'
  - 'New-AzNginxNetworkProfileObject'
* Added breaking change announcement for 'New-AzNginxDeployment' and 'Update-AzNginxDeployment' cmdlets.
    - Removed '-IdentityType' parameter to support new Managed Identity settings.
    - Removed '-IdentityUserAssignedIdentity'.
* The parameters of the 'New-AzNginxDeployment' and 'Update-AzNginxDeployment' cmdlets will be changed by new Managed Identity settings.
    - Added '-UserAssignedIdentity' parameter. The type of 'UserAssignedIdentity' is simplified to a list of strings that is used to specify the user's assigned identity.
    - Added 'EnableSystemAssignedIdentity' to enable/disable system-assigned identities.

#### Az.Oracle 1.2.0
* Upgraded to the stable version 2025-03-01

#### Az.PostgreSql 1.4.0
- Aligned with SimplySql, use a PSCredential object instead of UserName/Password parameters when calling Open-PostGreConnection
- Introduced a Timeout value when running Test-AzPostgreSqlFlexibleServerConnect with long running query

#### Az.RecoveryServices 7.8.0
* Added new optional parameter CVMOsDiskEncryptionSetId in Restore-AzRecoveryServicesBackupItem.

#### Az.Relay 2.1.2
* Update the outputs of breaking change announcements.

#### Az.Resources 8.1.0
* Added functionality for cmdlet 'GetAzureResourceGroup'[#27865]
* Added breaking change announcement for below cmdlets from array to list.
  - 'Get-AzRoleManagementPolicy'
  - 'Update-AzRoleManagementPolicy'
* Added support for exporting resource group templates as Bicep files
    - Added 'OutputFormat' parameter to 'Export-AzResourceGroup' cmdlet
    - Supported values: 'Json' (default), 'Bicep'

#### Az.ServiceFabric 3.6.0
* Added parameter 'Location' to allow users to specify a different node type location than the resource group location in cmdlet 'Add-AzServiceFabricNodeType'.
* Added parameter 'VmSize' to allow for in-place sku swap for cmdlet 'Set-AzServiceFabricManagedNodeType'.
* Updated SFMC to latest api preview version '2025-03-01-preview'

#### Az.Sql 6.0.5
* Updated 'DatabaseOperations' Api to version '2024-11-01-preview' for .Net Sdk

#### Az.StackHCI 2.6.1
* Used fully qualified computer name and added warning for user to upgrade to solution.

#### Az.StorageDiscovery 0.1.0
* First preview release for module Az.StorageDiscovery

#### Az.StorageSync 2.5.1
* Fixed security bug in token acquisition for MI server registration

#### Az.Synapse 3.2.2
* Fixed an error when remove artifact throw 'ArgumentNullException'

#### Az.TrustedSigning 0.1.2
* Updated InvokeCIPolicySigning to support signing files with the .cip extension

## 14.2.0 - July 2025
#### Az.Accounts 5.1.1
* Updated the date in the message about multi-factor authentication (MFA). For more details, see https://go.microsoft.com/fwlink/?linkid=2276971

#### Az.CloudHsm 0.1.0
* First preview release for module Az.CloudHsm

#### Az.CosmosDB 1.18.1
* Fixed incorrect help documents for MongoDB cmdlets.

#### Az.DataFactory 1.19.4
* Added support for Databricks Job Activity.
* Added more support for QuickBooks connection properties.

#### Az.DataTransfer 0.1.0
* First preview release for module Az.DataTransfer

#### Az.DependencyMap 0.1.0
* First preview release for module Az.DependencyMap

#### Az.DigitalTwins 0.3.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ElasticSan 1.4.1
* Added warning message for data integrity checking when create/update a volume group.
    - 'New-AzElasticSanVolumeGroup'
    - 'Update-AzElasticSanVolumeGroup'

#### Az.ManagedServices 3.1.1
* Added breaking change announcement for below commands from array or single object to list.
    - 'Get-AzManagedServicesAssignment'
    - 'Get-AzManagedServicesDefinition'
    - 'Get-AzManagedServicesMarketplaceDefinition'
    - 'New-AzManagedServicesAssignment'
    - 'New-AzManagedServicesAuthorizationObject'
    - 'New-AzManagedServicesDefinition'
    - 'New-AzManagedServicesEligibleApproverObject'
    - 'New-AzManagedServicesEligibleAuthorizationObject' 

#### Az.NeonPostgres 0.2.0
* Support to Manage Neon Projects
        - List Neon Projects in a given Neon Postgres Organizations
        - Get Neon Project details
        - Validates and Create a Neon Project
        - Validates and Delete a Neon Project
* Support to Manage Neon Branches
        - List Neon Branches in a given Neon Postgres Project
        - Get Neon Branch details
        - Validates and Create a Neon Branch
        - Validates and Delete a Neon Branch
* List Neon Postgres Databases in a Branch
* List Neon Postgres Endpoints in a Branch
* Support to Get Neon Database Connection Uri

#### Az.Network 7.18.0
* Added a new command which creates an object for CaptureSetting, and added properties 'FileCount', 'FileSizeInBytes', and 'SessionTimeLimitInSeconds', which helps to configure the capture setting for packet capture as well as support for it for the following cmdlets:
	- 'New-AzPacketCaptureSettingsConfig'
* Added properties 'ContinuousCapture', 'LocalPath', and 'CaptureSetting' reference in Packet capture V2 command, as well as support for it for the following cmdlets:
    - 'New-AzNetworkWatcherPacketCaptureV2'
* Onboarded Application Gateway WAF Exceptions cmdlet.
    - 'New-AzApplicationGatewayFirewallPolicyException' 

#### Az.ProviderHub 0.4.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Added cmdlets: Update-AzProviderHubCustomRollout, Update-AzProviderHubDefaultRollout, Update-AzProviderHubNotificationRegistration, Update-AzProviderHubProviderRegistration, Update-AzProviderHubResourceTypeRegistration
* Changed 'CanaryRegion' parameters in New/Update CustomRollout cmdlet to 'SpecificationCanaryRegion', 'CanarySkipRegion' parameters in New/Update DefaultRollout cmdlet to 'SpecificationCanarySkipRegion'

#### Az.Purview 0.3.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Relay 2.1.1
* Added breaking change announcement for below commands.
  - 'Get-AzRelayNamespace'
  - 'Get-AzRelayNamespaceNetworkRuleSet'
  - 'Set-AzRelayNamespaceNetworkRuleSet'

#### Az.Reservations 0.14.1
* Fixed purchase request missing update x-ms-mutability for location property.

#### Az.Resources 8.0.1
* Fixed empty warning output issue for cmdlet 'Test-AzResourceGroupDeployment' [#27888]

#### Az.Storage 9.1.0
* Supported set SasExpirationAction as Log or Block, together with SasExpirationPeriod
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Supported Storage task assignment
    - 'New-AzStorageTaskAssignment'
    - 'Update-AzStorageTaskAssignment'
    - 'Get-AzStorageTaskAssignment'
    - 'Remove-AzStorageTaskAssignment'
    - 'Get-AzStorageTaskAssignmentinstancesReport'

#### Az.StorageAction 1.0.0
* General availability for module Az.StorageAction

#### Az.VMware 0.8.0
* Updated the AVS VMware cmdlets api version to '2024-09-01'. 
* Added cmdlet:
    - 'Get-AzVMwareHost'
    - 'Get-AzVMwareSku'
    - 'Get-AzVMwareProvisionedNetwork'
    - 'Get-AzVMwarePureStoragePolicy'
    - 'New-AzVMwarePureStoragePolicy'
    - 'Update-AzVMwarePureStoragePolicy'
    - 'Remove-AzVMwarePureStoragePolicy'

## 14.1.0 - June 2025
#### Az.Accounts 5.0.2
* Upgrade Azure.Core to 1.45.0

#### Az.AksArc 0.1.4
* Fixed module name in module metadata

#### Az.AppComplianceAutomation 0.1.4
* Fixed module name in module metadata

#### Az.ArcGateway 0.1.2
* Fixed module name in module metadata

#### Az.Astro 0.1.3
* Fixed module name in module metadata

#### Az.BillingBenefits 0.2.1
* Fixed module name in module metadata

#### Az.Chaos 0.1.2
* Fixed module name in module metadata

#### Az.Compute 10.0.1
* Added breaking change message for 'New-AzVM' and 'New-AzVmss' cmdlets.

#### Az.ComputeFleet 0.1.1
* Fixed module name in module metadata

#### Az.ComputeSchedule 0.1.1
* Fixed module name in module metadata

#### Az.CostManagement 0.4.2
* Fixed module name in module metadata

#### Az.DataFactory 1.19.3
* Added more support for SparkV2 and HiveV2 connection properties.

#### Az.DeviceRegistry 0.1.1
* Fixed module name in module metadata

#### Az.Fabric 0.1.2
* Fixed module name in module metadata

#### Az.Informatica 0.1.2
* Fixed module name in module metadata

#### Az.KubernetesRuntime 0.2.0
* Fixed module name in module metadata

#### Az.Mdp 0.1.2
* Fixed module name in module metadata

#### Az.Migrate 2.8.0
* Implemented the Get-AzMigrateServerMigrationStatus cmdlet to retrieve the replication status of servers in Azure Migrate.
* Fixed bugs in 'New-AzMigrateLocalServerReplication' that caused HyperVSite or VMwareSite not found.

#### Az.MobileNetwork 0.5.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* The parameters of the 'New-AzMobileNetworkPacketCoreControlPlane', 'New-AzMobileNetworkSimGroup', 'Update-AzMobileNetworkPacketCoreControlPlane' and 'Update-AzMobileNetworkSimGroup' commands have changed.
  * 'IdentityType' has been removed. 'EnableSystemAssignedIdentity' is used to enable/disable system-assigned identities.
  * The type of 'UserAssignedIdentity' is simplified to an array of strings that is used to specify the user's assigned identity.
* Added deprecation announcement for Azure Private 5G Core retirement.

#### Az.MongoDB 0.1.0
* First preview release for module Az.MongoDB

#### Az.MySql 1.4.0
- Enhanced 'Restore-AzMySqlFlexibleServer' functionality with GeoRestore support

#### Az.NetAppFiles 0.24.0
* Added 'NfsV4IdDomain' to 'New-AzNetAppFilesAccount' and 'Update-AzNetAppFilesAccount'
* Added added support CRR data recovery options for VolumeGroups with 'DataReplicationSourceId', DataReplicationSchedule to 'New-AzNetAppFilesVolumeGroup'
* Added 'OracleDatabaseSize', 'NumberOfDataVolumes', 'OracleDatabaseThroughput' for Oracle Volume groups support in 'New-AzNetAppFilesVolumeGroup'
* Added 'KeyVaultPrivateEndpointResourceId', 'Zone' to 'New-AzNetAppFilesVolumeGroup'  

#### Az.Network 7.17.0
* Added properties 'PublicIpAddressesV6', 'PublicIpPrefixesV6', and 'SourceVirtualNetwork' to NatGateway, as well as support for it for the following cmdlets:
	- 'New-AzNatGateway'
	- 'Set-AzNatGateway'
* Added property 'DefaultPublicNatGateway' to VirtualNetwork.
* Onboarded 'Microsoft.FluidRelay/fluidRelayServers' to private link cmdlets
* Added cmdlet 'Get-AzLoadBalancerRuleHealth' for Load Balancer Rule Health.
* Added property 'EnableConnectionTracking' to Load Balancing Rule, as well as support for it for the following cmdlets:
    - 'Add-AzLoadBalancerRuleConfig'
    - 'New-AzLoadBalancerRuleConfig'
    - 'Set-AzLoadBalancerRuleConfig'
* Added cmdlet for migration of basic IP based deployment to Standard IP based VMSS deployments for VirtualNetworkGateways
    - 'New-AzVirtualNetworkGatewayMigrationParameter'
    - 'Invoke-AzVirtualNetworkGatewayPrepareMigration'
    - 'Invoke-AzVirtualNetworkGatewayExecuteMigration'
    - 'Invoke-AzVirtualNetworkGatewayCommitMigration'
    - 'Invoke-AzVirtualNetworkGatewayAbortMigration'
* Added cmdlets for CRUD operations of NetworkSecurityPerimeter service
    - Cmdlets for NetworkSecurityPerimeter operations
        - 'New-AzNetworkSecurityPerimeter'
        - 'Get-AzNetworkSecurityPerimeter'
        - 'Update-AzNetworkSecurityPerimeter'
        - 'Remove-AzNetworkSecurityPerimeter'
    - Cmdlets for NetworkSecurityPerimeter profile operations
        - 'New-AzNetworkSecurityPerimeterProfile'
        - 'Get-AzNetworkSecurityPerimeterProfile'
        - 'Remove-AzNetworkSecurityPerimeterProfile'
    - Cmdlets for NetworkSecurityPerimeter association operations
        - 'New-AzNetworkSecurityPerimeterAssociation'
        - 'Get-AzNetworkSecurityPerimeterAssociation'
        - 'Update-AzNetworkSecurityPerimeterAssociation'
        - 'Remove-AzNetworkSecurityPerimeterAssociation'
    - Cmdlets for NetworkSecurityPerimeter access rule operations
        - 'New-AzNetworkSecurityPerimeterAccessRule'
        - 'Get-AzNetworkSecurityPerimeterAccessRule'
        - 'Update-AzNetworkSecurityPerimeterAccessRule'
        - 'Remove-AzNetworkSecurityPerimeterAccessRule'
    - Cmdlets for NetworkSecurityPerimeter link operations
        - 'New-AzNetworkSecurityPerimeterLink'
        - 'Get-AzNetworkSecurityPerimeterLink'
        - 'Update-AzNetworkSecurityPerimeterLink'
        - 'Remove-AzNetworkSecurityPerimeterLink'
    - Cmdlets for NetworkSecurityPerimeter link reference operations
        - 'Get-AzNetworkSecurityPerimeterLinkReference'
        - 'Remove-AzNetworkSecurityPerimeterLinkReference'
    - Cmdlets for NetworkSecurityPerimeter logging configuration operations
        - 'New-AzNetworkSecurityPerimeterLoggingConfiguration'
        - 'Get-AzNetworkSecurityPerimeterLoggingConfiguration'
        - 'Update-AzNetworkSecurityPerimeterLoggingConfiguration'
        - 'Remove-AzNetworkSecurityPerimeterLoggingConfiguration'
    - Cmdlet to get NetworkSecurityPerimeter associable resource types
        - 'Get-AzNetworkSecurityPerimeterAssociableResourceType'
* Updated cmdlet to add the property of 'PartnerManagedResource', and updated corresponding cmdlets.
    - 'Get-AzNetworkVirtualAppliance'
* Added cmdlet to retrieve boot diagnostic logs for a given NetworkVirtualAppliance VM instance:
    - 'Get-AzNetworkVirtualApplianceBootDiagnostics'
* Added etag property to Azure Virtual Network Manager -> IpamPool, VerifierWorkspace data models
* Onboarded ExpressRoute cmdlets to manage Microsoft Peering Advertised prefix validation:
    - 'Get-AzExpressRouteCircuitMicrosoftPeeringPrefixConfig'
    - 'Add-AzExpressRouteCircuitMicrosoftPeeringPrefixConfig'
    - 'Set-AzExpressRouteCircuitMicrosoftPeeringPrefixConfig'
    - 'Remove-AzExpressRouteCircuitMicrosoftPeeringPrefixConfig'
* Updated cmdlets to support Advanced Connectivity feature for Azure VPN gateway.
    - 'New-AzVirtualNetworkGateway'
    - 'Get-AzVirtualNetworkGateway'
    - 'Get-AzVirtualNetworkGatewayConnection'
* Deleted NetworkWatcher cmdlets for 'Classic' Connection Monitor
    - 'Start-AzNetworkWatcherConnectionMonitor'
    - 'Get-AzNetworkWatcherConnectionMonitorReport'
* Updated cmdlets to support topology-specific connectivity capabilities:
    - 'New-AzNetworkManagerConnectivityConfiguration'
    - 'Set-AzNetworkManagerConnectivityConfiguration'
    - 'Get-AzNetworkManagerConnectivityConfiguration'

#### Az.NetworkFunction 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Oracle 1.1.1
* Fixed module name in module metadata

#### Az.PostgreSql 1.3.0
* Added support for Geo-restore in 'Restore-AzPostgreSqlFlexibleServer' cmdlets.
    - Automatically determined the paired region for the source server during geo-restore.
    - Enhanced validation for private access and DNS zone configurations during restore operations.

#### Az.RecoveryServices 7.7.2
* Added fix for resume protection with AzureFileshare.
* Added fix for Get backup item for MSSQL soft deleted items.
* Added check to compare the VM resource group in the list of VMs returned for registration.
* Added RetainRecoveryPointsAsPerPolicy as MUA protected operation in Disable-AzRecoveryServicesBackupProtection cmdlet.

#### Az.SelfHelp 0.3.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ServiceLinker 0.3.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.StorageAction 0.1.2
* Fixed module name in module metadata

#### Az.StorageCache 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Removed all cmdlets related to the retired 'Storage Caches' resource.
* Updated 'New-AzStorageCacheAmlFileSystem':
    - Removed '-IdentityType' parameter to support new Managed Identity settings.
    - Renamed '-IdentityUserAssignedIdentity' to '-UserAssignedIdentity'.
    - Added 'EnableSystemAssignedIdentity' to enable/disable system-assigned identities.

## 14.0.0 - May 2025
#### Az.Accounts 5.0.0
* Changed the default output access token of 'Get-AzAccessToken' from plain text to 'SecureString'.
* Removed the warning message about failing to initialize PSStyle in automation runbooks. [#26155]
* Increased the timeout for tab-completion of location, resource group, etc. to 10 seconds.

#### Az.Aks 7.0.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Updated the default value of '-NodeVmSize' parameter in 'New-AzAksCluster' and '-VmSize' parameter in 'New-AzAksNodePool' from 'Standard_D2_V2' to being dynamically selected by the AKS resource provider based on quota and capacity in the next major release.

#### Az.AppConfiguration 2.0.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Carbon 0.1.0
* First preview release for module Az.Carbon

#### Az.Cdn 5.0.0
* Upgraded Api version to 2025-04-15
* Added support for cipher
* Added support for migration from classic cdn to afdx

#### Az.Communication 0.6.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Compute 10.0.0
* Added new properties 'Architecture', 'HyperVGeneration', and 'ImageDeprecationStatus' to be returned in 'Get-AzVMImage' ListVMImage parameter set.
* Deprecated 'Get-AzVMSize' 'List Virtual Machine Size' parameter set. 
* Added new parameters 'EnableAutomaticZoneRebalance', 'AutomaticZoneRebalanceStrategy' and 'AutomaticZoneRebalanceBehavior' to 'New-AzVmssConfig' and 'Update-AzVmss' cmdlets for VMSS Automatic Zone Rebalancing. 

#### Az.ConnectedNetwork 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.CostManagement 0.4.1
* Removed extra empty lines in the output of 'Invoke-AzCostManagementQuery'. [#27640]

#### Az.DataMigration 0.15.0
* Bumped up data migration API to 2025-03-15-preview
* Added support for migrations from Azure Blob to Sql MI using managed identity.
    - Added new optional params in commandlet New-AzDataMigrationToSqlManagedInstance

#### Az.EventHub 5.3.0
* Added parameters 'MaxReplicationLagDurationInSeconds' and 'Replicalocation' in cmdlets 'New-AzEventHubNamespace' & 'Set-AzEventHubNamespace'
* Added new cmdlets for doing namespace failover - 'Start-AzEventHubNamespaceFailOver'
* Added new cmdlets for generating replication object for Replication parameter - 'New-AzEventHubLocationsNameObject'

#### Az.Functions 4.2.1
* Updated API client to latest commit for version 2023-12-01
* Refreshed stack definitions
* Enforced runtime EOL policy for function app creation: block expired, warn if within 6 months

#### Az.ImageBuilder 0.5.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Set parameter 'JsonFilePath' for cmdlet 'New-AzImageBuilderTemplate' alias 'JsonTemplatePath'.
* Removed cmdlet 'Update-AzImageBuilderTemplate'. Please see the details [here](https://learn.microsoft.com/en-us/azure/virtual-machines/linux/image-builder-troubleshoot#update-or-upgrade-of-image-templates-is-currently-not-supported).
* Updated 'New-AzImageBuilderTemplate' to support for new Managed Identity setting.
  * Keep alias 'UserAssignedIdentityId' for parameter 'UserAssignedIdentity'. The type of 'UserAssignedIdentity' is simplified to an array of strings that is used to specify the user's assigned identity.

#### Az.KubernetesConfiguration 0.8.0
* Update parameter for command 'New-AzKubernetesExtension' to support for new Managed Identity setting.
  * 'IdentityType' has been removed. 'EnableSystemAssignedIdentity' is used to enable/disable system-assigned identities.
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ManagedServiceIdentity 2.0.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Migrate 2.7.1
* Added validation for Data.Replication
  - Added validation to protect virtual machines in 'New-AzMigrateLocalServerReplication'

#### Az.NetAppFiles 0.23.0
* Added 'NfsV4IdDomain' to 'New-AzNetAppFilesAccount' and 'Update-AzNetAppFilesAccount'

#### Az.Network 7.16.2
* Onboarded 'Microsoft.FluidRelay/fluidRelayServers' to private link cmdlets

#### Az.RecoveryServices 7.7.1
* Updated 'GetAzureRmRecoveryServicesBackupSchedulePolicyObject' to default the 'PolicySubType' to 'Enhanced' for AzureVM.
* Updated Azure Backup SDK version to support protecting TVM with standard policy.

#### Az.RedisEnterpriseCache 1.5.0
* Added support for listing all SKUs a cluster can scale to.
* Added a new enum: NoCluster for Clustering policy.

#### Az.Resources 8.0.0
* [Breaking Change] Updated API version of resource types from latest to DefaultApiVersion for cmdlets '*-AzResource' and 'Invoke-AzResourceAction'.

#### Az.Sql 6.0.4
* Added server level action groups in enum of action groups to be able to be configured via auditing.

#### Az.StackHCI 2.6.0
* Added EOL Message for 22H2

#### Az.Storage 9.0.0
* Removed MD5 from blob and file upload in some scenarios
    - 'Set-AzStorageFileContent'
    - 'Set-AzStorageBlobContent'
* Added prompt for customer confirmation for long running account migration operation .
    - 'Start-AzStorageAccountMigration'

#### Az.Subscription 0.12.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

## 13.5.0 - May 2025
#### Az.Accounts 4.2.0
* Updated warning message about MFA. For more details, see https://go.microsoft.com/fwlink/?linkid=2276314
* Fixed token in auxiliary authentication header.
* Collected authentication method for telemetry in end process of cmdlet.

#### Az.ADDomainServices 0.3.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.AlertsManagement 0.7.0
* Bugfix of default pageCount from 0 to 25.
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.BareMetal 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.BillingBenefits 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.BotService 0.6.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ChangeAnalysis 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Communication 0.5.0
* First preview release for module Az.CommunicationServiceSmtpUsername

#### Az.Compute 9.3.0
* Added new cmdlets 'Add-AzVmssSkuProfileVMSize' and 'Remove-AzVmssSkuProfileVMSize' to add and remove VM sizes to and from the VMSS SkuProfile.
* Added new parameters 'ZonePlacementPolicy', 'IncludeZone', 'ExcludeZone', and 'AlignRegionalDisksToVMZone' to cmdlets 'New-AzVM' and 'New-AzVmConfig'
* Added new parameter 'AlignRegionalDisksToVMZone' to cmdlet 'Update-AzVM'.
* VM/VMSS related cmdlets will now use 2024-11-01 ComputeRP API calls.

#### Az.Confluent 0.3.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ConnectedKubernetes 0.15.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.CostManagement 0.4.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.CustomProviders 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Dashboard 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.DataBox 0.5.0
* Added new optiona parameter -SkuModel to New-AzDataBoxJob cmdlet.
    - This parameter is required only at the time of order creation for the new 120TB and 525TB SKUs.
* All cmdlets will now use 2025-02-01 DataBoxRP API calls.

#### Az.Datadog 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.DataFactory 1.19.2
* Added more support for M365 connection properties.
* Added more support for SnowfalkeV2 connection properties.
* Added more support for AzureDatabricks connection properties.

#### Az.DataProtection 2.7.0
* Added new cmdlet for validate for Modify backup - Test-AzDataProtectionBackupInstanceUpdate.
* Added new parameters for UAMI based restore in Initialize-AzDataProtectionRestoreRequest cmdlet.

#### Az.DedicatedHsm 0.4.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.DeviceUpdate 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.DiskPool 0.4.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.DynatraceObservability 0.3.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.EdgeOrder 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Elastic 0.3.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ElasticSan 1.4.0
* Changed parameters 'BaseSizeTiB' and 'ExtendedCapacitySizeTiB' in cmdlet 'New-AzElasticSan' to be optional.
    - 'New-AzElasticSan'

#### Az.FluidRelay 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.FrontDoor 1.13.0
* Added support for Captcha

#### Az.GraphServices 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.GuestConfiguration 0.12.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.HanaOnAzure 0.4.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Added cmdlet 'Update-AzSapMonitorProviderInstance'.

#### Az.HealthBot 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.ImportExport 0.3.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.LambdaTest 0.1.0
* First preview release for module Az.LambdaTest

#### Az.Maps 0.9.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Added deprecated announcement for the retirement of creator.
    * New-AzMapsCreator will be retired on 05/19/2025
    * Get-AzMapsCreator will be retired after 09/30/2025
    * Update-AzMapsCreator will be retired after 09/30/2025

#### Az.MarketplaceOrdering 2.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.MixedReality 0.3.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Added deprecated announcement.

#### Az.MonitoringSolutions 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.NetAppFiles 0.22.0
* Added 'FederatedClientId' to 'New-AzNetAppFilesAccount' and 'Update-AzNetAppFilesAccount'
* Added 'Get-AzNetAppFilesUsage'

#### Az.Network 7.16.1
* Onboarded 'Microsoft.DocumentDB/mongoClusters' to private link cmdlets

#### Az.Orbital 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Peering 0.5.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Portal 0.4.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Quantum 0.2.0
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.RecoveryServices 7.7.0
* Fix for reprotect cmdlet in Azure Site Recovery for Azure to Azure provider.
* Deprecated the 'Token' parameter for cross-tenant authentication in MUA scenarios for handling breaking change in Get-AzAccessToken cmdlet, use parameter 'SecureToken' going forward.

#### Az.Reservations 0.14.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Removed unexpanded variant for some cmdlets
    * Get-AzReservationAvailableScope
    * Get-AzReservationQuote
    * Invoke-AzReservationCalculateExchange
    * Invoke-AzReservationCalculateRefund
    * Invoke-AzReservationExchange
    * Invoke-AzReservationReturn
    * Move-AzReservationDirectory
    * New-AzReservation
    * Update-AzReservation

#### Az.ResourceGraph 1.2.1
* Introduced various new features by upgrading code generator. Please see detail [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Resources 7.11.0
* Added SuppressDiagnostics Parameter to Test-Deployment cmdlets.
* Added PotentialChanges to WhatIf result.

#### Az.SpringCloud 0.4.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Added retirement message. Please see details [here](https://aka.ms/asaretirement).

#### Az.Sql 6.0.3
* Added Information message to 'Set-AzSqlInstance' for migrating Azure Sql database with GeoDr links to Azure Sql Hyperscale Edition

#### Az.StandbyPool 0.3.0
* Updated existing Cmdlets
  - Get-AzStandbyVMPoolStatus added StandbyPool Health and StandbyPool Prediction information in the response.
  - Get-AzStandbyContainerGroupPoolStatus added StandbyPool Health and StandbyPool Prediction information in the response.
  - New-AzStandbyContainerGroupPool added the new parameter -Zone.

#### Az.Storage 8.4.0
* When create Storage context, allowed user input StorageAccountName
    - 'New-AzStorageContext'
* Reported error when user create user delegation SAS with a storage context not contains StorageAccountName.
    - 'New-AzStorageBlobSASToken'
    - 'New-AzStorageContainerSASToken'
    - 'New-AzDataLakeGen2SasToken'

#### Az.Synapse 3.2.1
* Fixed an error of not correctly setting the cmdlet context

#### Az.TrustedSigning 0.1.1
* Modified InvokeCiPolicySigning to include ShouldProcess command confirmation

#### Az.VoiceServices 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).

#### Az.Websites 3.4.1
* Added AppServicePlan management support for Pv4 and Pmv4 tiers.

#### Az.WindowsIotServices 0.2.0
* Introduced various new features by upgrading code generator. Please see details [here](https://github.com/Azure/azure-powershell/blob/main/documentation/Autorest-powershell-v4-new-features.md).
* Removed parameter Location from command Update-AzWindowsIotServicesDevice.

## 13.4.0 - April 2025
#### Az.Accounts 4.1.0
* Added AppConfiguration ResourceId and Suffix endpoints for Mooncake and USGov clouds to fix issue [#24219]

#### Az.Aks 6.1.1
* Preannounced breaking change: The default value of '-NodeVmSize' parameter of 'New-AzAksCluster' will be changing from 'Standard_DS2_V2 (Linux), Standard_DS2_V3 (Windows)' to being dynamically selected by the AKS resource provider based on quota and capacity in the next major release.
* The code base is going to be refactored, the following cmdlet adds a BreakingChange announcement:
  * 'Get-AzAksMaintenanceConfiguration'
  * 'Get-AzAksManagedClusterOSOption'
  * 'Get-AzAksManagedClusterOutboundNetworkDependencyEndpoint'
  * 'Get-AzAksNodePoolUpgradeProfile'
  * 'Get-AzAksUpgradeProfile'
  * 'Get-AzAksVersion'
  * 'New-AzAksMaintenanceConfiguration'

#### Az.AppConfiguration 1.4.1
* The code base is going to be refactored, the following cmdlet adds a BreakingChange announcement:
  * 'Get-AzAppConfigurationStore'
  * 'New-AzAppConfigurationStore'
  * 'Update-AzAppConfigurationStore'

#### Az.ArizeAI 0.1.0
* First preview release for module Az.ArizeAI

#### Az.Cdn 3.3.1
* This upgrade contains no changes in cdn powershell commandline tool, it only notifies user that we are going to upgrade the version of autorest, and will bring some breaking changes.

#### Az.CognitiveServices 1.16.0
* Updated SDK via autorest.powershell.
* Added Get, New, Remove cmdlets for AzCognitiveServicesAccountRaiPolicy, AzCognitiveServicesAccountRaiBlocklist, AzCognitiveServicesAccountRaiBlocklistItem.
* Added Get cmdlets for AzCognitiveServicesRaiContentFilters, AzCognitiveServicesAccountDeploymentSku, AzCognitiveServicesModelCapacity.
* Added Get, New cmdlets for AzCognitiveServicesAccountDefenderForAISetting.

#### Az.Compute 9.2.0
* Added new parameter '-ReplicationMode' to 'New-AzGalleryImageVersion' cmdlet.
* Added new parameter 'BlockDeletionBeforeEndOfLife' parameter to 'New-AzGalleryImageVersion' and 'Update-AzGalleryImageVersion' cmdlets.
* Updated 'New-AzVM', 'New-AzVmss', 'Update-AzVM', and 'Update-AzVmss' to pass 'Standard' as an input of '-SecurityType' parameter.
* Added breaking change message for 'Get-AzVMSize'.

#### Az.CosmosDB 1.18.0
* Added support for creating containers with Vector Embedding Policy.
* GAd Per Partition Automatic Failover GA
* GAd Per Region Per Partition Autoscale GA

#### Az.DynatraceObservability 0.2.0
* Updated the api version to '2023-04-27' (Stable Version)

#### Az.IoTOperationsService 0.1.0
* First preview release for module Az.IoTOperationsService

#### Az.ManagedServiceIdentity 1.3.1
* Added breaking change announcement for the following cmdlets due to migrating autorest from v3 to v4.
  * 'Get-AzFederatedIdentityCredential'
  * 'New-AzFederatedIdentityCredential'
  * 'Update-AzFederatedIdentityCredential'

#### Az.Monitor 6.0.2
* Pipeline Group upgraded API version to 2024-10-01-preview

#### Az.Network 7.15.1
* Updated VirtualNetworkGatewayConnection cmdlets to pass AuxilaryAuthHeader for referenced resourceIds i.e. LocalNetworkGateway2, VirtualNetworkGateway2. This is needed in case referenced resourceIds are in different AAD Tenant.
    - 'New-AzVirtualNetworkGatewayConnection'
    - 'Set-AzVirtualNetworkGatewayConnection'

#### Az.Pinecone 0.1.0
* First preview release for module Az.Pinecone

#### Az.RecoveryServices 7.6.0
* Azure Site Recovery support for shared disk scenario for Azure to Azure provider.
* Removed warning about ensuring Enhanced Policy for Trusted Launch VMs when configuring protection for Azure VMs.
* Added warning 'Starting in May 2025, Trusted Launch virtual machines can be protected with both standard and enhanced policies via PS and CLI' in Enable-AzRecoveryServicesBackupProtection.
* Added breaking change announcement for Get-AzRecoveryServicesBackupSchedulePolicyObject that this command will return a Enhanced policy object by default for IaaSVM workload.
* Added support for PremiumV2_LRS and UltraSSD_LRS target disk types for Azure to Azure replication.
* Added logs to enable better debugging for Modify protection with MSSQL workload.
* Added Cross region restore support for new regions - israelnorthwest, southwestus, southcentralus2, southeastus3, southeastus5.

#### Az.Resources 7.10.0
* Fixed the issue that Get-AzReource not working with '-ExpandProperties'. [#11248]
* Updated Resources SDK to 2024-11-01.
* Added breaking change announcement for the following cmdlets due to API version for resource type may change.
    - 'Get-AzResource'
    - 'New-AzResource'
    - 'Set-AzResource'
    - 'Remove-AzResource'
    - 'Invoke-AzResourceAction'
* Added ValidationLevel Parameter to WhatIf and Validate cmdlets for deployments.

#### Az.ScVmm 0.1.0
* First preview release for module Az.ScVmm

#### Az.Ssh 0.2.3
* Implemented code refactoring, no behavior changes expected.

#### Az.Storage 8.3.0
* Supported NFS File Share and NFS file and directory properties
    - 'Get-AzStorageFile'
    - 'Get-AzStorageFileContent'
    - 'New-AzStorageDirectory'
    - 'Remove-AzStorageFile'
    - 'Set-AzStorageFileContent'
    - 'Start-AzStorageFileCopy'
* Supported File share properties: Protocol, EnableSnapshotVirtualDirectoryAccess.
    - 'New-AzStorageShare'
    - 'Get-AzStorageShare'
* Supported create hard link in NFS File Share 
    - 'New-AzStorageFileHardLink'
* Added warning message for upcoming breaking change on upload Azure file
    - 'Set-AzStorageFileContent'
* Added warning messages for an upcoming breaking change when converting the account's redundancy configuration
    - 'Start-AzStorageAccountMigration'

#### Az.StorageSync 2.5.0
* Fixed the bug in server registration
* Improved the error message for Set-AzStorageSyncServiceIdentity cmdlet
* Added RoleAssignmentExists check
* Added AssignIdentity to Set-AzStorageSyncServer
* Added a default behavior of system assigned identity to StorageSyncService provisioning

#### Az.Synapse 3.2.0
* Supported copyComputeScale and pipelineExternalComputeScale in 'Set-AzSynapseIntegrationRuntime' Command

#### Az.TrustedSigning 0.1.0
* First preview release for module Az.TrustedSigning

#### Az.Websites 3.4.0
* Add support for pull based deployments from a URL with MSI authentication in 'Publish-AzWebApp'

#### Az.WeightsAndBiases 0.1.0
* First preview release for module Az.WeightsAndBiases

## 13.3.0 - March 2025
#### Az.CosmosDB 1.17.0
* Added support for Cosmos DB Table role definition and role assignment related cmdlets.

#### Az.DataBoxEdge 1.2.1
* Removed 'Microsoft.Azure.Management.DataBoxEdge' Version '1.0.0' PackageReference

#### Az.DataFactory 1.19.1
* Added more support for Oracle connection properties.
* Added more support for Teradata connection properties.
* Added more support for AzurePostgreSql connection properties.

#### Az.DataMigration 0.14.10
* Updated Sql schema migration and version package to new url. 

#### Az.DataShare 1.1.1
* Removed 'Microsoft.Azure.Management.DataShare' Version '1.0.1' PackageReference

#### Az.Maintenance 1.5.1
* Migrated SDK generation from autorest csharp to autorest powershell.

#### Az.Migrate 2.7.0
  * Updated Data.Replication to newer API version
    - Updated Data.Replication to point to stable API version 2024-09-01
  * Rebranded Data.Replication cmdlets
    - Rebranded Data.Replication cmdlets from Azure Stack HCI to Azure Local

#### Az.PolicyInsights 1.7.1
* Removed 'Microsoft.Azure.Management.PolicyInsights' Version '1.0.0' PackageReference

#### Az.RecoveryServices 7.5.1
* Updated Restore-AzRecoveryServicesBackupItem to support 0 as a TargetZoneNumber to restore to NoZone.
* Updated Restore-AzRecoveryServicesBackupItem to block cross zonal restore from snapshot RP.

#### Az.ResourceGraph 1.2.0
* Upgraded API version to 2024-04-01.

#### Az.Resources 7.9.0
* Added '-ApplicationId' as an alias of '-ServicePrincipalName'.
* Supported getting role assignments at the exact scope via '-AtScope' for 'Get-AzRoleAssignment'. 

#### Az.ServiceBus 4.1.1
* Fixed a bug when invoke 'Set-AzServiceBusNamespace' with parameter 'NoWait' [#26998]

#### Az.Sql 6.0.2
* Fixed GitHub issue #12417 'Get-AzSqlElasticPoolDatabase doesn't enumerate output.'
    - fixed the output to enumerate the results.

#### Az.Storage 8.2.0
* Supported new SkuName when create/update Storage account for Files Provisioned v2 account type:  'StandardV2_LRS', 'StandardV2_GRS', 'StandardV2_ZRS', 'StandardV2_GZRS', 'PremiumV2_LRS', 'PremiumV2_ZRS'
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Supported Get File Service Usage on Files Provisioned v2 account type.
    - 'Get-AzStorageFileServiceUsage'
* Supported create/update file share on new parameters on Files Provisioned v2 account type with new parameter: '-ProvisionedBandwidthMibps', '-ProvisionedIops''
    - 'New-AzRmStorageShare'
    - 'Update-AzRmStorageShare'
* Supported create/update/Get file share on new parameters on Files Provisioned v1 account type with new parameter: '-PaidBurstingEnabled', '-PaidBurstingMaxBandwidthMibps', '-PaidBurstingMaxIops'
    - 'New-AzRmStorageShare'
    - 'Update-AzRmStorageShare'
    - 'Get-AzStorageFileServiceUsage'
* Supported get file share new properties for Files Provisioned v1/v2 account type
    - 'Get-AzStorageFileServiceUsage'

#### Az.Synapse 3.1.2
* Updated Azure.Analytics.Synapse.Artifacts to 1.0.0-preview.21.

#### Az.Websites 3.3.1
* Migrated Websites.Helper generation from autorest csharp to autorest powershell.

#### Az.Workloads 1.0.0
* General availability for module Az.Workloads
* Upgraded API version to 2024-09-01

## 13.2.0 - February 2025
#### Az.Accounts 4.0.2
* Fixed unsigned dll:
    - 'System.Buffers.dll'
    - 'System.Memory.dll'

#### Az.Automation 1.11.1
* Fixed Bug: Start-AzAutomationRunbook throws object reference error when the automation account is not available in the subscription 

#### Az.Blueprint 0.4.6
* Deprecation of Blueprint cmdlets.

#### Az.Compute 9.1.0
* Added new parameter 'EncryptionIdentity' to cmdlet 'Set-AzVmssDiskEncryptionExtension'
* Added new parameter 'EncryptionIdentity' to cmdlet 'New-VmssConfig'
* Added new parameter 'EncryptionIdentity' to cmdlet 'Set-AzVMDiskEncryptionExtension'
* Added new parameter 'EncryptionIdentity' to cmdlet 'New-AzVMConfig'

#### Az.DataProtection 2.6.1
* Updated Help Doc of Get-AzAccessToken Usage in DataProtection

#### Az.EventHub 5.2.0
*  Added parameter 'MinCompactionLagInMin', 'TimestampType' and 'UserMetadata' to cmdlets 'New-AzEventHub' and 'Set-AzEventHub'
*  Supported 'DelectorCompact' policy in parameter 'Cleanup-policy' of cmdlet 'new-AzEventhub'

#### Az.Network 7.14.0
* Updated 'New-AzRouteServer', 'Get-AzRouteServer', and 'Update-AzRouteServer' to include VirtualRouterAutoScaleConfiguration.

#### Az.Portal 0.3.0
* Updated Api Version to 2022-12-01-preview.

#### Az.RecoveryServices 7.5.0
* Added support for updating SoftDeleteRetentionPeriodInDays in Set-AzRecoveryServicesVaultProperty cmdlet.
* Added new cmdlet Undo-AzRecoveryServicesBackupContainerDeletion for undeleting soft deleted backup container.
* Resolved bug in Restore-AzRecoveryServicesBackupItem cmdlet.
* Updated cmdlet Set-AzRecoveryServicesBackupProperty to use vault PATCH API while setting CRR, Redundancy settings.
* Updated cmdlets Get-AzRecoveryServicesBackupItem and Get-AzRecoveryServicesVaultProperty to expose more properties in the output.
* Updated the configure backup per policy protection limit for VMs from 100 to 1000.

#### Az.Resources 7.8.1
* Updated to use bicep parameter --documentation-uri instead of the deprecated --documentationUri

#### Az.StorageSync 2.4.1
* Removed 'Microsoft.Azure.Management.Authorization' Version '2.13.0-preview' package reference

#### Az.Synapse 3.1.1
* Removed 'Microsoft.Azure.Management.Synapse' Version '2.6.0-preview' package reference 

## 13.1.0 - January 2025
#### Az.Accounts 4.0.1
* Upgraded nuget package to signed package.
* Fixed the Managed Identity parameter set description of 'AccountId' in 'Connect-AzAccount'.
* Made the breaking change warnings about 'Get-AzAccessToken' not appear when '-AsSecureString' is used.
* Fixed an issue that cmdlets may report warnings of 'KeyNotFoundException'. #26624
* Fixed an issue that the '-AppliesTo' parameter of 'Update-AzConfig' does not work as expected.
* Upgraded Azure.Core to 1.44.1 and Azure.Identity to 1.13.0.
* Updated Azure PowerShell intercept survey prompt.

#### Az.ADDomainServices 0.2.3
* Upgraded nuget package to signed package.

#### Az.Advisor 2.1.0
* Upgraded nuget package to signed package.

#### Az.Aks 6.1.0
* Upgraded nuget package to signed package.
* Fixed the issue that HTTP request body contains empty userAssignedIdentities object when identity type is 'SystemAssigned'.

#### Az.AksArc 0.1.3
* Upgraded nuget package to signed package.

#### Az.Alb 0.1.4
* Upgraded nuget package to signed package.

#### Az.AlertsManagement 0.6.3
* Upgraded nuget package to signed package.

#### Az.AnalysisServices 1.2.0
* Upgraded nuget package to signed package.

#### Az.ApiManagement 4.1.0
* Upgraded nuget package to signed package.
* Fixed model creation parameters of ApiCreateOrUpdateParameter, ProductContract, SubscriptionCreateParameters, GroupCreateParameters, OpenidConnectProviderContract, IdentityProviderCreateContract, BackendContract, CacheContract and DiagnosticContract with [#26672].

#### Az.App 2.0.1
* Upgraded nuget package to signed package.

#### Az.AppComplianceAutomation 0.1.3
* Upgraded nuget package to signed package.

#### Az.AppConfiguration 1.4.0
* Upgraded nuget package to signed package.

#### Az.ApplicationInsights 2.3.0
* Upgraded nuget package to signed package.

#### Az.ArcGateway 0.1.1
* Upgraded nuget package to signed package.

#### Az.ArcResourceBridge 1.1.0
* Upgraded nuget package to signed package.

#### Az.Astro 0.1.2
* Upgraded nuget package to signed package.

#### Az.Attestation 2.1.0
* Upgraded nuget package to signed package.

#### Az.Automanage 1.1.0
* Upgraded nuget package to signed package.

#### Az.Automation 1.11.0
* Upgraded nuget package to signed package.

#### Az.BareMetal 0.1.2
* Upgraded nuget package to signed package.

#### Az.Batch 3.7.0
* Upgraded nuget package to signed package.
* Fixed 'Object reference not set to an instance of an object' error when setting null values inside job 'CommonEnvironmentSettings' property. 

#### Az.Billing 2.2.0
* Upgraded nuget package to signed package.

#### Az.BillingBenefits 0.1.2
* Upgraded nuget package to signed package.

#### Az.Blueprint 0.4.5
* Upgraded nuget package to signed package.

#### Az.BotService 0.5.2
* Upgraded nuget package to signed package.

#### Az.Cdn 3.3.0
* Upgraded nuget package to signed package.

#### Az.ChangeAnalysis 0.1.2
* Upgraded nuget package to signed package.

#### Az.Chaos 0.1.1
* Upgraded nuget package to signed package.

#### Az.CloudService 2.1.0
* Upgraded nuget package to signed package.

#### Az.CodeSigning 0.2.1
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.
* Upgraded to rebranded package Azure.Developer.TrustedSigning.CryptoProvider.
* Upgraded to updated Azure.Codesigning.Sdk.

#### Az.CognitiveServices 1.15.0
* Upgraded nuget package to signed package.

#### Az.Communication 0.4.2
* Upgraded nuget package to signed package.

#### Az.Compute 9.0.1
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.
* Compute gallery related cmdlets will now use 2024-03-03 GalleryRP API calls. 

#### Az.ComputeFleet 0.1.0
* First preview release for module Az.ComputeFleet

#### Az.ComputeSchedule 0.1.0
* First preview release for module Az.ComputeSchedule

#### Az.ConfidentialLedger 1.1.0
* Upgraded nuget package to signed package.

#### Az.Confluent 0.2.2
* Upgraded nuget package to signed package.

#### Az.ConnectedKubernetes 0.14.0
* Upgraded nuget package to signed package.

#### Az.ConnectedMachine 1.1.1
* Upgraded nuget package to signed package.

#### Az.ConnectedNetwork 0.1.2
* Upgraded nuget package to signed package.

#### Az.ConnectedVMware 0.1.3
* Upgraded nuget package to signed package.

#### Az.ContainerInstance 4.1.1
* Upgraded nuget package to signed package.
* Added breaking change warning for removing default value for OsType 'New-AzContainerGroup'

#### Az.ContainerRegistry 4.3.0
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.

#### Az.CosmosDB 1.16.0
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.

#### Az.CostManagement 0.3.4
* Upgraded nuget package to signed package.
* Fixed bug tags in query filter cannot be properly serialized [#22326]

#### Az.CustomLocation 0.2.1
* Upgraded nuget package to signed package.

#### Az.CustomProviders 0.1.2
* Upgraded nuget package to signed package.

#### Az.Dashboard 0.1.3
* Upgraded nuget package to signed package.

#### Az.DataBox 0.3.3
* Upgraded nuget package to signed package.

#### Az.DataBoxEdge 1.2.0
* Upgraded nuget package to signed package.

#### Az.Databricks 1.10.0
* Upgraded nuget package to signed package.
* Updated Az.Databricks to use more intuitive parameter names for the ESC feature.

#### Az.Datadog 0.1.2
* Upgraded nuget package to signed package.

#### Az.DataFactory 1.19.0
* Upgraded nuget package to signed package.
* Added support for additional MySQL connection properties.
* Added support for Azure PostgreSQL v2, updated connection strings, and corrected Linked JSON configurations.

#### Az.DataLakeAnalytics 1.1.0
* Upgraded nuget package to signed package.

#### Az.DataLakeStore 1.4.0
* Upgraded nuget package to signed package.

#### Az.DataMigration 0.14.9
* Upgraded nuget package to signed package.
* Updated the URL to download the SQL Assessment Zip to 'https://aka.ms/sqlassessmentpackage'

#### Az.DataProtection 2.6.0
* Upgraded nuget package to signed package.
* Added support for UAMI in Backup Instance

#### Az.DataShare 1.1.0
* Upgraded nuget package to signed package.

#### Az.DedicatedHsm 0.3.2
* Upgraded nuget package to signed package.

#### Az.DesktopVirtualization 5.4.1
* Upgraded nuget package to signed package.

#### Az.DevCenter 2.0.1
* Upgraded nuget package to signed package.

#### Az.DeviceProvisioningServices 0.10.4
* Upgraded nuget package to signed package.

#### Az.DeviceRegistry 0.1.0
* First preview release for module Az.DeviceRegistry

#### Az.DeviceUpdate 0.1.2
* Upgraded nuget package to signed package.

#### Az.DevTestLabs 1.1.0
* Upgraded nuget package to signed package.
* Removed 'Microsoft.Azure.Management.DevTestLabs' Version '1.0.0' PackageReference

#### Az.DigitalTwins 0.2.2
* Upgraded nuget package to signed package.

#### Az.DiskPool 0.3.2
* Upgraded nuget package to signed package.

#### Az.Dns 1.3.1
* Upgraded nuget package to signed package.

#### Az.DnsResolver 1.1.1
* Upgraded nuget package to signed package.

#### Az.DynatraceObservability 0.1.2
* Upgraded nuget package to signed package.

#### Az.EdgeOrder 0.1.2
* Upgraded nuget package to signed package.

#### Az.EdgeZones 0.1.2
* Upgraded nuget package to signed package.

#### Az.Elastic 0.2.1
* Upgraded nuget package to signed package.

#### Az.ElasticSan 1.2.1
* Upgraded nuget package to signed package.

#### Az.EventGrid 2.2.0
* Upgraded nuget package to signed package.

#### Az.EventHub 5.1.0
* Upgraded nuget package to signed package.

#### Az.Fabric 0.1.1
* Upgraded nuget package to signed package.

#### Az.FirmwareAnalysis 0.1.4
* Upgraded nuget package to signed package.

#### Az.Fleet 0.2.2
* Upgraded nuget package to signed package.

#### Az.FluidRelay 0.1.2
* Upgraded nuget package to signed package.

#### Az.FrontDoor 1.12.0
* Upgraded nuget package to signed package.

#### Az.Functions 4.2.0
* Upgraded nuget package to signed package.

#### Az.GraphServices 0.1.2
* Upgraded nuget package to signed package.

#### Az.GuestConfiguration 0.11.2
* Upgraded nuget package to signed package.

#### Az.HanaOnAzure 0.3.3
* Upgraded nuget package to signed package.

#### Az.HDInsight 6.3.1
* Upgraded nuget package to signed package.

#### Az.HdInsightOnAks 0.2.1
* Upgraded nuget package to signed package.

#### Az.HealthBot 0.1.2
* Upgraded nuget package to signed package.

#### Az.HealthcareApis 2.1.0
* Upgraded nuget package to signed package.

#### Az.HealthDataAIServices 1.0.0
* General availability for module Az.HealthDataAIServices
* Upgraded nuget package to signed package.
* Upgraded API version to 2024-09-20

#### Az.HPCCache 0.1.3
* Upgraded nuget package to signed package.

#### Az.ImageBuilder 0.4.2
* Upgraded nuget package to signed package.

#### Az.ImportExport 0.2.2
* Upgraded nuget package to signed package.

#### Az.Informatica 0.1.1
* Upgraded nuget package to signed package.

#### Az.IotCentral 0.10.3
* Upgraded nuget package to signed package.

#### Az.IotHub 2.8.0
* Upgraded nuget package to signed package.
* Removed 'Microsoft.Azure.Management.IotHub' Version '4.2.0' PackageReference

#### Az.KeyVault 6.3.1
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.

#### Az.KubernetesConfiguration 0.7.3
* Upgraded nuget package to signed package.

#### Az.KubernetesRuntime 0.1.1
* Upgraded nuget package to signed package.

#### Az.Kusto 2.4.0
* Upgraded nuget package to signed package.
* Added new cmdlets
    - 'Add-AzKustoClusterCalloutPolicy'
    - 'Get-AzKustoClusterCalloutPolicy'
    - 'Remove-AzKustoClusterCalloutPolicy'
    - 'Get-AzKustoClusterFollowerDatabaseGet'

#### Az.LabServices 0.1.2
* Upgraded nuget package to signed package.

#### Az.LoadTesting 1.1.0
* Upgraded nuget package to signed package.

#### Az.LogicApp 1.6.0
* Upgraded nuget package to signed package.
* Removed 'Microsoft.Azure.Management.Logic' Version '4.1.0' PackageReference

#### Az.Logz 0.1.2
* Upgraded nuget package to signed package.

#### Az.MachineLearning 1.2.0
* Upgraded nuget package to signed package.

#### Az.MachineLearningServices 1.2.0
* Upgraded nuget package to signed package.

#### Az.Maintenance 1.5.0
* Upgraded nuget package to signed package.
* Added list of allowed classifications in description for Maintenance Configuration
* Fixed incorrect parameter mapping in Get-AzApplyUpdate

#### Az.ManagedNetworkFabric 0.1.3
* Upgraded nuget package to signed package.

#### Az.ManagedServiceIdentity 1.3.0
* Upgraded nuget package to signed package.

#### Az.ManagedServices 3.1.0
* Upgraded nuget package to signed package.

#### Az.ManagementPartner 0.7.5
* Upgraded nuget package to signed package.

#### Az.Maps 0.8.2
* Upgraded nuget package to signed package.

#### Az.MariaDb 0.2.3
* Upgraded nuget package to signed package.

#### Az.Marketplace 0.5.2
* Upgraded nuget package to signed package.

#### Az.MarketplaceOrdering 2.1.0
* Upgraded nuget package to signed package.

#### Az.Mdp 0.1.1
* Upgraded nuget package to signed package.

#### Az.Media 1.2.0
* Upgraded nuget package to signed package.

#### Az.Migrate 2.6.0
* Upgraded nuget package to signed package.
* Added support for PremiumV2 disk type.
* Added SBM support.

#### Az.MixedReality 0.2.2
* Upgraded nuget package to signed package.

#### Az.MobileNetwork 0.4.2
* Upgraded nuget package to signed package.

#### Az.Monitor 6.0.1
* Upgraded nuget package to signed package.

#### Az.MonitoringSolutions 0.1.2
* Upgraded nuget package to signed package.

#### Az.MySql 1.3.0
* Upgraded nuget package to signed package.

#### Az.NeonPostgres 0.1.1
* Upgraded nuget package to signed package.

#### Az.NetAppFiles 0.20.1
* Upgraded nuget package to signed package.

#### Az.Network 7.12.0
* Onboarded 'Microsoft.HeathDataAIServices/deidServices' to private link cmdlets
* Upgraded nuget package to signed package.
* Updated 'Remove-AzNetworkWatcherFlowLog' command to return boolean value
* Updated vnv and ipam cmdlets
* Allowed TA interval to be set as 0 incase TA is disabled
* Onboarded Azure Virtual Network Manager Cmdlets for IpamPool
    - 'Get-AzNetworkManagerAssociatedResourcesList'
    - 'Get-AzNetworkManagerIpamPool'
    - 'Get-AzNetworkManagerIpamPoolStaticCidr'
    - 'Get-AzNetworkManagerIpamPoolUsage'
    - 'New-AzNetworkManagerIpamPool'
    - 'New-AzNetworkManagerIpamPoolStaticCidr'
    - 'Remove-AzNetworkManagerIpamPool'
    - 'Remove-AzNetworkManagerIpamPoolStaticCidr'
    - 'Set-AzNetworkManagerIpamPool'
* Onboarded Azure Virtual Network Manager Cmdlets for VnetVerifier
    - 'New-AzNetworkManagerSecurityGroupItem'
    - 'New-AzNetworkManagerVerifierWorkspace'
    - 'Get-AzNetworkManagerVerifierWorkspace'
    - 'Set-AzNetworkManagerVerifierWorkspace'
    - 'Remove-AzNetworkManagerVerifierWorkspace'
    - 'New-AzNetworkManagerVerifierWorkspaceReachabilityAnalysisIntent'
    - 'Get-AzNetworkManagerVerifierWorkspaceReachabilityAnalysisIntent'
    - 'Remove-AzNetworkManagerVerifierWorkspaceReachabilityAnalysisIntent'
    - 'New-AzNetworkManagerVerifierWorkspaceReachabilityAnalysisRun'
    - 'Get-AzNetworkManagerVerifierWorkspaceReachabilityAnalysisRun'
    - 'Remove-AzNetworkManagerVerifierWorkspaceReachabilityAnalysisRun'
* Updated cmdlet to add the property of 'NetworkGroupAddressSpaceAggregationOption', and updated corresponding cmdlets.
    - 'New-AzNetworkManagerSecurityAdminConfiguration'
    - 'New-AzNetworkManagerAddressPrefixItemCommand'
* Added 'DefaultOutboundConnectivityEnabled' property in PSNetworkInterface
* Added support for 'AutoscaleConfiguration' property in 'AzureFirewall' model for 'New-AzFirewall' and 'Set-AzFirewall' commands
* Added support for 'ResiliencyModel' property in 'New-AzVirtualNetworkGateway' and 'Set-AzVirtualNetworkGateway' command for ExpressRoute

#### Az.NetworkAnalytics 0.1.2
* Upgraded nuget package to signed package.

#### Az.NetworkCloud 1.1.0
* Upgraded nuget package to signed package.
* Upgraded API version to 2024-07-01

#### Az.NetworkFunction 0.1.5
* Upgraded nuget package to signed package.

#### Az.NewRelic 0.2.1
* Upgraded nuget package to signed package.

#### Az.Nginx 1.2.0
* Upgraded nuget package to signed package.

#### Az.NotificationHubs 1.2.0
* Upgraded nuget package to signed package.

#### Az.OperationalInsights 3.3.0
* Upgraded nuget package to signed package.

#### Az.Oracle 1.1.0
* Upgraded nuget package to signed package.

#### Az.Orbital 0.1.3
* Upgraded nuget package to signed package.

#### Az.PaloAltoNetworks 0.3.1
* Upgraded nuget package to signed package.

#### Az.Peering 0.4.2
* Upgraded nuget package to signed package.

#### Az.PolicyInsights 1.7.0
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.

#### Az.Portal 0.2.1
* Upgraded nuget package to signed package.

#### Az.PostgreSql 1.2.0
* Upgraded nuget package to signed package.

#### Az.PowerBIEmbedded 2.1.0
* Upgraded nuget package to signed package.
* Removed 'Microsoft.Azure.Management.PowerBIEmbedded' Version '1.1.1-preview' PackageReference
* Removed 'Microsoft.Azure.Management.PowerBIDedicated' Version '0.11.0-preview' PackageReference

#### Az.PrivateDns 1.2.0
* Upgraded nuget package to signed package.

#### Az.ProviderHub 0.3.1
* Upgraded nuget package to signed package.

#### Az.Purview 0.2.2
* Upgraded nuget package to signed package.

#### Az.Quantum 0.1.2
* Upgraded nuget package to signed package.

#### Az.Qumulo 0.1.3
* Upgraded nuget package to signed package.

#### Az.Quota 0.1.3
* Upgraded nuget package to signed package.

#### Az.RecoveryServices 7.4.0
* Upgraded nuget package to signed package.
* Updated the policy, protection commands to support AFS Vault Tier.

#### Az.RedisCache 1.11.0
* Upgraded nuget package to signed package.
* Added support for choosing Zonal Allocation Policy

#### Az.RedisEnterpriseCache 1.4.1
* Upgraded nuget package to signed package.

#### Az.Relay 2.1.0
* Upgraded nuget package to signed package.

#### Az.Reservations 0.13.1
* Upgraded nuget package to signed package.

#### Az.ResourceGraph 1.1.0
* Upgraded nuget package to signed package.

#### Az.ResourceMover 1.3.0
* Upgraded nuget package to signed package.

#### Az.Resources 7.8.0
* Upgraded nuget package to signed package.
* Added DefaultApiVersion to the returned properties of the 'Get-AzResourceProvider' cmdlet's Resource Type array
* Added Diagnostics/Warnings to WhatIf/Validate results for deployments.
* Fixed bug unexpected type issue: [#26752]
* Added parameter 'RequestedAccessTokenVersion' for 'New-AzADApplication' and 'Update-AzADApplication'

#### Az.Search 0.10.1
* Upgraded nuget package to signed package.

#### Az.Security 1.8.0
* Upgraded nuget package to signed package.

#### Az.SecurityInsights 3.2.0
* Upgraded nuget package to signed package.

#### Az.SelfHelp 0.2.1
* Upgraded nuget package to signed package.

#### Az.ServiceBus 4.1.0
* Upgraded nuget package to signed package.

#### Az.ServiceFabric 3.5.0
* Upgraded nuget package to signed package.

#### Az.ServiceLinker 0.2.3
* Upgraded nuget package to signed package.

#### Az.SignalR 2.1.0
* Upgraded nuget package to signed package.
* Removed 'Microsoft.Azure.Management.SignalR' Version '1.1.2-preview' PackageReference

#### Az.Sphere 0.1.3
* Upgraded nuget package to signed package.

#### Az.SpringCloud 0.3.2
* Upgraded nuget package to signed package.

#### Az.Sql 6.0.1
* Upgraded nuget package to signed package.
* Updated 'New-AzSqlDatabaseExport' with support for Managed Identity
 	- Added 'ManagedIdentity' to 'StorageKeyType' auth list
   	- Added 'ManagedIdentity' to 'AuthenticationType' auth list
* Updated 'New-AzSqlDatabaseImport' with support for Managed Identity
  	- Added 'ManagedIdentity' to 'StorageKeyType' auth list
	- Added 'ManagedIdentity' to 'AuthenticationType' auth list

#### Az.SqlVirtualMachine 2.4.0
* Upgraded nuget package to signed package.

#### Az.Ssh 0.2.2
* Upgraded nuget package to signed package.

#### Az.StackHCI 2.5.0
* Upgraded nuget package to signed package.

#### Az.StackHCIVM 1.1.0
* Upgraded nuget package to signed package.

#### Az.StandbyPool 0.2.1
* Upgraded nuget package to signed package.

#### Az.Storage 8.1.0
* Upgraded nuget package to signed package.
* Added warning message for account migration cmdlet.
    - 'Start-AzStorageAccountMigration'
* Fixed error message when creating OAuth based Storage context without first login with Connect-AzAccount.
    - 'New-AzStorageContext'
* Upgraded Azure.Storage.Blobs to 12.23.0
* Upgraded Azure.Storage.Files.Shares to 12.21.0
* Upgraded Azure.Storage.Files.DataLake to 12.21.0
* Upgraded Azure.Storage.Queues to 12.21.0
* Supported ClientName property when listing file handles 
    - 'Get-AzStorageFileHandle'
* Upgraded Azure.Core to 1.44.1.

#### Az.StorageAction 0.1.1
* Upgraded nuget package to signed package.

#### Az.StorageCache 0.1.2
* Upgraded nuget package to signed package.

#### Az.StorageMover 1.5.0
* Upgraded nuget package to signed package.

#### Az.StorageSync 2.4.0
* Upgraded nuget package to signed package.

#### Az.StreamAnalytics 2.1.0
* Upgraded nuget package to signed package.

#### Az.Subscription 0.11.2
* Upgraded nuget package to signed package.

#### Az.Support 2.1.0
* Upgraded nuget package to signed package.

#### Az.Synapse 3.1.0
* Upgraded nuget package to signed package.
* Upgraded Azure.Core to 1.44.1.

#### Az.Terraform 0.1.2
* Upgraded nuget package to signed package.

#### Az.TimeSeriesInsights 0.2.3
* Upgraded nuget package to signed package.

#### Az.TrafficManager 1.3.0
* Upgraded nuget package to signed package.

#### Az.VMware 0.7.2
* Upgraded nuget package to signed package.

#### Az.VoiceServices 0.1.3
* Upgraded nuget package to signed package.

#### Az.Websites 3.3.0
* Fixd the source app retrival from Microsoft.Web RP instead of ARM cache for 'RestoreAzureWebAppSnapshot'
* Upgraded nuget package to signed package.

#### Az.WindowsIotServices 0.1.2
* Upgraded nuget package to signed package.

#### Az.Workloads 0.4.0
* Upgraded nuget package to signed package.

## 13.0.0 - November 2024
#### Az.Accounts 4.0.0
* [Breaking Change] Removed alias 'Resolve-Error' for the cmdlet 'Resolve-AzError'.
* Updated the 'Get-AzAccessToken' breaking change warning message.
* Added Long Running Operation Support for Invoke-AzRest command.

#### Az.App 2.0.0
* The parameters of the 'New-AzContainerApp', 'New-AzContainerAppJob', 'Update-AzContainerApp', 'Update-AzContainerAppJob' commands have changed.
  * 'IdentityType' has been removed. 'EnableSystemAssignedIdentity' is used to enable/disable system-assigned identities.
  * The type of 'UserAssignedIdentity' is simplified to an array of strings that is used to specify the user's assigned identity.

#### Az.Astro 0.1.1
* Fixed the failure issue when deleting or replacing UserAssignedIdentity.

#### Az.Compute 9.0.0
* Made '-PublicIpSku' parameter Standard by default in 'New-AzVM'

#### Az.ConnectedKubernetes 0.12.0
* Corrected function that only worked on Windows.
* Prevented unexpected value changes where parameters that were never set are unchanged but replayed back as part of Set-AzConnectedKubernetes processing.

#### Az.ConnectedMachine 1.1.0
* Updated preview version api of HybridCompute to 2024-07-31

#### Az.ContainerInstance 4.1.0
* Added ContainerGroupProfileId ContainerGroupProfileRevision StandbyPoolProfileFailContainerGroupCreateOnReuseFailure StandbyPoolProfileId to Container Group properties.
* Added ConfigMapKeyValuePair to Container object properties.
* Added new cmdlet to define container without using the preset default properties New-AzContainerInstanceNoDefaultObject
* Added new cmdlets for Container Group Profile - Get-AzContainerInstanceContainerGroupProfile, New-AzContainerInstanceContainerGroupProfile, Remove-AzContainerInstanceContainerGroupProfile, Update-AzContainerInstanceContainerGroupProfile, Get-AzContainerInstanceContainerGroupProfileRevision

#### Az.DesktopVirtualization 5.4.0
* Added top level arm object for app attach packages

#### Az.DevCenter 2.0.0
* Updated data plane to 2024-05-01-preview and removed deprecation warnings.

#### Az.Dns 1.3.0
* Added 'NAPTR' record type support in cmdlets.

#### Az.DnsResolver 1.1.0
* Added 4 new DNS Resolver Policy (DNS Security Policy) resources into the cmdlets
    - DNS Resolver Policy (DNS Security Policy)
    - DNS Security Rule
    - DNS Resolver Policy Link (DNS Security Policy Link)
    - DNS Resolver Domain List

#### Az.ElasticSan 1.2.0
* Removed breaking change warnings for MI best practices 
    - 'New-AzElasticSanVolumeGroup'
    - 'Update-AzElasticSanVolumeGroup'

#### Az.HDInsight 6.3.0
* Changed the type of parameter '-IdentityId' in command 'Update-AzHDInsightCluster' from 'string'  to 'string[]'.

#### Az.KeyVault 6.3.0
* Added Secret URI Parameter to Key Vault Secret Cmdlets [#23053]

#### Az.Mdp 0.1.0
* First preview release for module Az.Mdp

#### Az.Monitor 6.0.0
* The parameters of the 'New-AzDataCollectionEndpoint', 'New-AzDataCollectionRule', 'Update-AzDataCollectionEndpoint', 'Update-AzDataCollectionRule' commands have changed.
  * 'IdentityType' has been removed. 'EnableSystemAssignedIdentity' is used to enable/disable system-assigned identities.
  * The type of 'UserAssignedIdentity' is simplified to an array of strings that is used to specify the user's assigned identity.

#### Az.NeonPostgres 0.1.0
* First preview release for module Az.NeonPostgres

#### Az.NetAppFiles 0.20.0
* Removed parameters 'Location', 'PoolName', 'VolumeName' from 'Get-AzNetAppFilesBackup', 'New-AzNetAppFilesBackup', 'Update-AzNetAppFilesBackup', 'Remove-AzNetAppFilesBackup' and 'Restore-AzNetAppFilesBackupFile'

#### Az.Network 7.11.0
* Updated Device Update Private Link provider configuration
    - Updated Microsoft.DeviceUpdate/accounts API version to 2023-07-01

#### Az.RecoveryServices 7.3.0
* Added CRR support for southeastus, westus3 regions.
* Added support for enabling Disk access settings for managed VM restores.

#### Az.Resources 7.7.0
* Updated Resources SDK to 2024-07-01.

#### Az.Sql 6.0.0
* Added 'Start-AzSqlInstanceLinkFailover' cmdlet for Managed Instance Link.
* Updated 'New-AzSqlInstanceLink' with new input parameters
	- Added 'DistributedAvailabilityGroupName', 'FailoverMode', 'InstanceLinkRole', 'SeedingMode'
	- Renamed 'SecondaryAvailabilityGroupName' -> 'InstanceAvailabilityGroupName'
			  'SourceEndpoint' -> 'PartnerEndpoint'
			  'PrimaryAvailabilityGroupName' -> 'PartnerAvailabilityGroupName'
	- 'TargetDatabase' -> 'Database', parameter type is changed from string to string[].
* Updated 'AzureSqlManagedInstanceLinkModel' that is a return type of 'New-AzSqlInstanceLink', 'Get-AzSqlInstanceLink', 'Update-AzSqlInstanceLink' ,'Remove-AzSqlInstanceLink'
* Added new optional parameter for 'New-AzSqlDatabaseSecondary' to support cross-subscription geo-replication.

#### Az.Storage 8.0.0
* When downloading blob with parameter AbsoluteUri (alias Uri, BlobUri), not allow input parameter Context together.
    - 'Get-AzStorageBlobContent'
* Migrated following Azure Storage File dataplane cmdlets from 'Microsoft.Azure.Storage.File' to 'Azure.Storage.Files.Shares'
    - 'Close-AzStorageFileHandle'
    - 'Get-AzStorageFile'
    - 'Get-AzStorageFileContent'
    - 'Get-AzStorageFileCopyState'
    - 'Get-AzStorageFileHandle'
    - 'Get-AzStorageShare'
    - 'Get-AzStorageShareStoredAccessPolicy'
    - 'New-AzStorageDirectory'
    - 'New-AzStorageShare'
    - 'New-AzStorageFileSASToken'
    - 'New-AzStorageShareSASToken'
    - 'New-AzStorageShareStoredAccessPolicy'
    - 'Remove-AzStorageDirectory'
    - 'Remove-AzStorageFile'
    - 'Remove-AzStorageShare'
    - 'Remove-AzStorageShareStoredAccessPolicy'
    - 'Rename-AzStorageDirectory'
    - 'Rename-AzStorageFile'
    - 'Set-AzStorageFileContent'
    - 'Set-AzStorageShareQuota'
    - 'Set-AzStorageShareStoredAccessPolicy'
    - 'Start-AzStorageFileCopy'
    - 'Stop-AzStorageFileCopy'

## 12.5.0 - October 2024
#### Az.Accounts 3.0.5
* Fixed the issue that 'Export-AzSshConfig' and 'Enter-AzVM' from Az.Ssh are not able to use when WAM is enabled.
* Added breaking change preannouncement for the removal of alias 'Resolve-Error'. #26189
* Integrated new detection library to expand the scope of secrets.

#### Az.AksArc 0.1.2
* Fixed bug where Remove-AzAksArcCluster would take a very long time to complete.
* Fixed issue where Update-AzAksArcCluster would error out when passing AdminGroupObjectID parameter.

#### Az.AnalysisServices 1.1.6
* Migrated AnalysisServices SDK to generated SDK
    - Removed 'Microsoft.Azure.Management.Analysis' Version '2.0.4' PackageReference
    - Added AnalysisServices.Management.Sdk ProjectReference

#### Az.ApiManagement 4.0.5
* Removed Microsoft.Azure.Management.ApiManagement 8.0.0.0-preview
* Added ApiManagement.Management.Sdk

#### Az.AppComplianceAutomation 0.1.2
* Used 'Get-AzAccessToken -AsSecureString' inside the 'AppComplianceAutomation' for the plain text version is going to be deprecate in the next release.

#### Az.ArcGateway 0.1.0
* First preview release for module Az.ArcGateway

#### Az.Attestation 2.0.3
* Migrated Attestation SDK to generated SDK
    - Removed 'Microsoft.Azure.Management.Attestation' Version '0.12.0-preview' PackageReference
    - Added Attestation.Management.Sdk ProjectReference

#### Az.Batch 3.6.4
* Migrate Batch SDK to generated SDK
  - Removed 'Microsoft.Azure.Management.Batch' Version='15.0.0' PackageReference
  - Added Batch.Management.Sdk ProjectReference

#### Az.Communication 0.4.1
* Added support for inline attachments in the send mail operation.
    - This update introduced a new property in the EmailAttachment object called contentId, which serves as a unique identifier in the HTML content.
    - The contentId property should be referenced in the HTML body of the email for inline rendering.

#### Az.Compute 8.5.0
* Added optional parameters '-SecurityPostureId' and '-SecurityPostureExcludeExtension' to cmdlets 'New-AzVmss' and 'New-AzVmssConfig'.
* Updated image aliases to be up-to-date in the azure-powershell\src\Compute\Strategies\ComputeRp\Images.json file.
* Added 'NvmeDisk' argument completer to 'DiffDiskPlacement' parameter for 'Set-AzVMOSDisk' and 'Set-AzVmssStorageProfile' cmdlets, allowing options for disk placement as 'CacheDisk', 'ResourceDisk', or 'NvmeDisk'.

#### Az.ConnectedKubernetes 0.11.1
* Fixed environment variable usage
* Got rid of deprecated module and improved logging

#### Az.ConnectedMachine 1.0.0
* General availability for module Az.ConnectedMachine

#### Az.DataFactory 1.18.9
* Added pageSize support to Salesforce V2 Source.
* Added pageSize support to ServiceNow V2 Source.
* Added host property to Snowflake linked service.
* Fixed missing authenticationType in PostgreSQL V2 linked service.

#### Az.DataProtection 2.5.0
* Added support for vault tier backup and restore for AzureKubernetesService
* Added support for resource modifier reference
* Added a fix for Update-AzDataProtectionBackupInstance

#### Az.DesktopVirtualization 4.3.2
* Preannounced the breaking changes for Az.DesktopVirtualization 6.0.0

#### Az.DeviceProvisioningServices 0.10.3
* Removed Microsoft.Azure.Management.DeviceProvisioningServices 0.10.0-preview dependencies
* Added Microsoft.Azure.PowerShell.DeviceProvisioningServices.Management.Sdk

#### Az.Elastic 0.2.0
* Updated the api version to '2024-03-01' (Stable Version)

#### Az.EventGrid 2.1.0
* Fixed an issue that caused some commands ending in 'Object' to not work properly.

#### Az.EventHub 5.0.1
* Migrated EventHub SDK to generated SDK
  - Removed 'Microsoft.Azure.Management.EventHub' Version '5.0.0' PackageReference
  - Added EventHub.Management.Sdk ProjectReference

#### Az.Functions 4.1.1
* Used 'Get-AzAccessToken -AsSecureString' inside the 'Functions' for the plain text version is going to be deprecate in the next release.

#### Az.HealthDataAIServices 0.1.0
* First preview release for module Az.HealthDataAIServices

#### Az.Migrate 2.5.0
* Validated user login with Microsoft Managed System Identity (MSI) in 'Initialize-AzMigrateHCIReplicationInfrastructure'
* Passed appropriate Hyper-V Generation value based on source VMware firmware type in 'New-AzMigrateHCIServerReplication'
* Added support for LinuxLicenseType in Az.Migrate module.

#### Az.Monitor 5.3.0
* Added new cmdlet for Azure Monitor Pipeline Groups
  * 'Get-AzPipelineGroup'
  * 'New-AzPipelineGroup'
  * 'Update-AzPipelineGroup'
  * 'Remove-AzPipelineGroup'

#### Az.NetAppFiles 0.19.0
* Added new cmdLets for on-prem volume migration 'Start-AnfPeerExternalCluster', 'Start-AnfFinalizeExternalReplication', 'Start-AnfPerformExternalReplication', 'Start-AnfAuthorizeExternalReplication'
* Added new cmdLets 'Get-AzNetAppFilesQuotaAvailability', 'Get-AzNetAppFilesNameAvailability' and 'Get-AzNetAppFilesFileNameAvailability'
* Added 'RemotePath' to 'PSNetAppFilesReplicationObject'
* Added 'EffectiveNetworkFeatures' to 'PSNetAppFilesVolume'

#### Az.Network 7.10.0
* Onboarded Azure Virtual Network Manager Cmdlets for UDR and NSG Management
    - 'New/Get/Remove/Set-AzNetworkManagerRoutingConfiguration'
    - 'New/Get/Remove/Set-AzNetworkManagerRoutingRuleCollection'
    - 'New/Get/Remove/Set-AzNetworkManagerRoutingRule'
    - 'New-AzNetworkManagerRoutingGroupItem'
    - 'New-AzNetworkManagerRoutingRuleDestination'
    - 'New-AzNetworkManagerRoutingRuleNextHop'
    - 'New/Get/Remove/Set-AzNetworkManagerSecurityUserConfiguration'
    - 'New/Get/Remove/Set-AzNetworkManagerSecurityUserRuleCollection'
    - 'New/Get/Remove/Set-AzNetworkManagerSecurityUserRule'
    - 'New-AzNetworkManagerSecurityUserGroupItem'
* Added support for 'MemberType' property in 'New-AzNetworkManagerSecurityUserGroupItem' command

#### Az.PrivateDns 1.1.0
* Updated new property ResolutionPolicy to Get, New and Set virtual network link cmdlets.
* Created autorest generated sdk in PrivateDns.Management.Sdk folder

#### Az.RecoveryServices 7.2.1
* Fixed bug in 'Set-ASRReplicationProtectedItem' cmdlet of H2A for replication to MD scenario.

#### Az.RedisEnterpriseCache 1.4.0
* Added support for using Microsoft Entra token-based authentication.
* Added the new properties of Cluster: highAvailability and redundancyMode.
* Added new product SKUs.
* Added the new properties of Database: accessKeysAuthentication.
* Added Invoke-AzRedisEnterpriseCacheForceDatabaseLinkToReplicationGroup to force link geo replicated caches.
* Added Update-AzRedisEnterpriseCacheDatabaseDbRedisVersion to upgrade the redis database version directly.

#### Az.ResourceGraph 1.0.1
* Migrated ResourceGraph SDK to generated SDK
  - Removed 'Microsoft.Azure.Management.ResourceGraph' Version '2.1.0' PackageReference
  - Added ResourceGraph.Management.Sdk ProjectReference

#### Az.Resources 7.6.0
* Fixed customer-reported 'Remove-AzPolicyAssignment' behavior.
* Added new cmdlets of DataBoundary

#### Az.ServiceBus 4.0.1
* Migrated ServiceBus SDK to generated SDK
    - Removed 'Microsoft.Azure.Management.ServiceBus' Version '5.0.0' PackageReference
    - Added ServiceBus.Management.Sdk ProjectReference 

#### Az.ServiceLinker 0.2.2
* Used 'Get-AzAccessToken -AsSecureString' inside the 'ServiceLinker' for the plain text version is going to be deprecate in the next release.

#### Az.StackHCI 2.4.1
* added support for new environment

#### Az.Storage 7.5.0
* Added a warning for an upcoming breaking change for download blob will block input parameter -AbsoluteUri and -Context together.
    - 'Get-AzStorageBlobContent'
* Revised AzureStorageBlob construct logic to make it more stable.

#### Az.Terraform 0.1.1
* Fixed descrption for this module

## 12.4.0 - October 2024
#### Az.App 1.1.0
* Added breaking change messages:
  * 'New-AzContainerApp'
  * 'New-AzContainerAppJob'
  * 'Update-AzContainerApp'
  * 'Update-AzContainerAppJob'
* Fixed an issue that caused Get/New-Az* cmdlets with returned objects to incorrectly expose the parameter [-PassThru].
  * 'Get-AzContainerApp'
  * 'Get-AzContainerAppAuthToken'
  * 'Get-AzContainerAppDiagnosticRoot'
  * 'New-AzContainerAppManagedCert'

#### Az.Billing 2.1.0
* Renamed 'Get-UsageAggregates' to 'Get-AzUsageAggregate' and added 'Get-UsageAggregates' as the alias to avoid breaking change.

#### Az.Blueprint 0.4.4
* Removed Microsoft.Azure.Management.Blueprint 0.20.7-preview dependencies
* Added Microsoft.Azure.PowerShell.Blueprint.Management.Sdk

#### Az.Compute 8.4.0
* Added 'SkuProfileVmSize' and 'SkuProfileAllocationStrategy' parameters to 'New-AzVmss', 'New-AzVmssConfig', and 'Update-AzVmss' cmdlets for VMSS Instance Mix operations.
* Added a new optional parameter '-GenerateSshKey-type' to the 'New-AzVM' cmdlet, allowing users to specify the type of SSH key to generate (Ed25519 or RSA).
* Added 'EnableResilientVMCreate' and 'EnableResilientVMDelete' parameters to 'Update-AzVmss' and 'New-AzVmssConfig' cmdlets for enhanced VM resilience options.
* Added 'IsVMInStandByPool' property to 'PSVirtualMachineInstanceView' object. [#25736]

#### Az.ConnectedKubernetes 0.11.0
* Added support for Workload Identity Federation and OIDC Issuer features to the ConnectedKubernetes cmdlets.
* Added support for arc gateway feature in cmdlet New-AzConnectedKubernetes.
* Added Set-AzConnectedKubernetes cmdlet to support updateing arc gateway features on existing resource.

#### Az.ConnectedMachine 0.9.0
* Updated the API version to 2024-05-20-preview.

#### Az.CosmosDB 1.15.0
* Added new parameter 'DisableTtl' to 'Restore-AzCosmosDBAccount'.

#### Az.CostManagement 0.3.3
* Fixed an error that values in row could be null when grouping by the value of TagKey in Invoke-AzCostManagementQuery cmdlet. Fix in 0.3.1 accidentally removed from 0.3.2, added it back. [#25948]

#### Az.DataFactory 1.18.8
* Added support for Iceberg format as a sink.
* Enabled sslMode and useSystemTrustStore options for MariaDB.

#### Az.DataMigration 0.14.8
* Removed Microsoft.Azure.Management.DataMigration 0.7.0-preview dependencies
* Added Microsoft.Azure.PowerShell.DataMigration.Management.Sdk

#### Az.ElasticSan 1.1.0
* Supported 'EnforceDataIntegrityCheckForIscsi' for creating and updating volume groups

#### Az.Fabric 0.1.0
* First preview release for module Az.Fabric

#### Az.HDInsight 6.2.1
* Fixed a bug: Error occurs when setting the same assigned identity for storage and esp configurations.

#### Az.IotCentral 0.10.2
* Removed Microsoft.Azure.Management.IotCentral 4.0.0 dependencies
* Added Microsoft.Azure.PowerShell.IotCentral.Management.Sdk

#### Az.KeyVault 6.2.0
* Fixed a parameter validation issue in Set-AzureKeyVaultCertificatePolicy. [#25649]

#### Az.KubernetesRuntime 0.1.0
* First preview release for module Az.KubernetesRuntime

#### Az.ManagementPartner 0.7.4
* Removed Microsoft.Azure.Management.ManagementPartner 1.1.1-preview dependency
* Added Microsoft.Azure.PowerShell.ManagementPartner.Management.Sdk

#### Az.Marketplace 0.5.1
* Removed Microsoft.Azure.Management.Marketplace 1.1.0 dependencies
* Added Microsoft.Azure.PowerShell.Marketplace.Management.Sdk

#### Az.Monitor 5.2.2
* Added breaking change messages:
  * 'New-AzDataCollectionEndpoint'
  * 'New-AzDataCollectionRule'
  * 'Update-AzDataCollectionEndpoint'
  * 'Update-AzDataCollectionRule'
* Updated documentation for 'New-AzActionGroupLogicAppReceiverObject'

#### Az.Network 7.9.0
* Onboarded 'Microsoft.VideoIndexer/accounts' to private link cmdlets
* Added support to create, get and delete Bastion shareable links
    - 'New-AzBastionShareableLink'
    - 'Get-AzBastionShareableLink'
    - 'Remove-AzBastionShareableLink'
* Fixed a bug in cmdlet 'Invoke-AzFirewallPacketCapture' which caused the packet capture request to be stuck in a waiting for activation state. 
* Updated cmdlet to add the property of 'Sensitivity', and updated corresponding cmdlets.
    - 'New-AzApplicationGatewayFirewallPolicyManagedRuleOverride'
* Added support for 'DefaultOutboundAccess' property in 'Set-AzVirtualNetworkSubnetConfig' command
* Added support for 'EnabledFilteringCriteria' property in 'New-AzNetworkWatcherFlowLog' and 'Set-AzNetworkWatcherFlowLog' commands
* Added support of 'UserAssignedIdentityId' Property in 'New-AzNetworkWatcherFlowLog' and 'Set-AzNetworkWatcherFlowLog' commands
* Added support of 'DestinationIPAddress' property in 'New-AzPrivateLinkService' command
    - 'LoadBalancerFrontendIpConfiguration' is not a mandatory parameter anymore.
    - The user can provide either 'LoadBalancerFrontendIpConfiguration' or 'DestinationIPAddress'.

#### Az.RecoveryServices 7.2.0
* Fixed bug for making RecoveryAzureStorageAccountId parameter optional in 'New-ASRReplicationProtectedItem' cmdlet of H2A.

#### Az.Resources 7.5.0
* Added 'ResourceSelector' and 'Override' parameters to 'New/Update-AzPolicyAssignment'.
* Added 'ResourceSelector' parameter to 'New/Update-AzPolicyExemption'.
* Removed 'Experimental' notice from '-WithSource' parameter to 'Publish-AzBicepModule'.

#### Az.StackHCIVM 1.0.5
* Fixed the update issue

#### Az.StandbyPool 0.2.0
* Added new Cmdlets:
  - Get-AzStandbyContainerGroupPoolStatus
  - Get-AzStandbyVMPoolStatus
* Updated existing Cmdlets
  - New-AzStandbyVMPool by add new parameter -MinReadyCapacity to support new added properties in put call.
* Deprecated Cmdlets
  - Get-StandbyVMPoolVM

#### Az.Storage 7.4.0
* Added a warning for an upcoming breaking change for removing references to 'Microsoft.Azure.Storage.File'
    - 'Start-AzStorageFileCopy'

#### Az.Terraform 0.1.0
* First preview release for module Az.Terraform

#### Az.Websites 3.2.2
* Fix bug where parameters could not be set to false for 'Publish-AzWebApp'

#### Az.Workloads 0.3.0
* Split Az.Workloads into two sub-modules

## 12.3.0 - September 2024
#### Az.Accounts 3.0.4
* Added customized UserAgent for ARM telemetry.
* Fixed secrets exposure in example documentation.
* Updated 'Connect-AzAccount' to fix a display issue in PowerShell ISE [#24556].
* Updated the reference of Azure PowerShell Common to 1.3.100-preview.
* Used Azure.Identity and Azure.Core directly for client assertion [#22628].

#### Az.ADDomainServices 0.2.2
* Fixed secrets exposure in example documentation.

#### Az.Aks 6.0.4
* Fixed secrets exposure in example documentation.

#### Az.ApiManagement 4.0.4
* Fixed secrets exposure in example documentation.

#### Az.App 1.0.1
* Fixed secrets exposure in example documentation.

#### Az.AppComplianceAutomation 0.1.1
* Fixed secrets exposure in example documentation.

#### Az.AppConfiguration 1.3.2
* Fixed secrets exposure in example documentation.

#### Az.Astro 0.1.0
* First preview release for module Az.Astro

#### Az.Automanage 1.0.2
* Fixed secrets exposure in example documentation.

#### Az.Batch 3.6.3
* Fixed secrets exposure in example documentation.

#### Az.Cdn 3.2.2
* Added support to enable ManagedIdentity when no BYOC in the classic front door during migration

#### Az.Compute 8.3.0
* Fixed secrets exposure in example documentation.
* References are updated to use 2024-07-01 ComputeRP and 2024-03-02 DiskRP REST API calls.
* Added information on how to find VM Images when using 'New-AzVM' with '-Image' parameter.
* Added 'TimeCreated' read-only field to 'PSVirtualMachineScaleSetVMProfile' object.
* Added parameter '-ResourceIdsOnly' to 'Get-AzCapacityReservationGroup' cmdlet.
* Changed the 'Set-AzVMOperatingSystem' cmdlet when the '-VM' parameter is used without an OSProfile. Now it will not throw a null reference exception when '-Credential' is not provided.
* Added parameter '-ForceDetach' to 'Remove-AzVMDataDisk' cmdlet.

#### Az.ConnectedKubernetes 0.10.3
* Fixed secrets exposure in example documentation.

#### Az.ContainerInstance 4.0.2
* Fixed secrets exposure in example documentation.

#### Az.CosmosDB 1.14.5
* Fixed secrets exposure in example documentation.

#### Az.DataBox 0.3.2
* Fixed secrets exposure in example documentation.

#### Az.Databricks 1.9.0
* Fixed an issue that 'Update-AzDatabricksWorkspace' doesn't work.[#25743]

#### Az.DataFactory 1.18.7
* Supported managed identity for Data Factory Azure File connector.
* Supported ServicePrincipalCert Auth for Data Factory Rest connector.
* Supported ServicePrincipalCert Auth for Data Factory SharePointOnlineList connector.

#### Az.DataMigration 0.14.7
* Fixed secrets exposure in example documentation.

#### Az.DevCenter 1.2.0
* Fixed secrets exposure in example documentation.
* Updated control plane to 2024-05-01-preview and added deprecation warnings

#### Az.DeviceProvisioningServices 0.10.2
* Fixed secrets exposure in example documentation.

#### Az.ElasticSan 1.0.3
* Added warnings for upcoming breaking changes to align the MI best practices.

#### Az.HanaOnAzure 0.3.2
* Fixed secrets exposure in example documentation.

#### Az.HDInsight 6.2.0
* Added new feature: Enable adding public IP tags to clusters. 
* Added commands for manage Azure Monitor Agent
    - Command 'Get-AzHDInsightAzureMonitorAgent' to get the Azure Monitor Agent status of HDInsight cluster.
    - Command 'Enable-AzHDInsightAzureMonitorAgent' to enable the Azure Monitor Agent in HDInsight cluster.
    - Command 'Disable-AzHDInsightAzureMonitorAgent' to disable the Azure Monitor Agent in HDInsight cluster.
    - Command 'Update-AzHDInsightCluster' to update tags or identity for HDInsight cluster.

#### Az.IotHub 2.7.7
* Fixed secrets exposure in example documentation.

#### Az.KeyVault 6.1.0
* Fixed secrets exposure in example documentation.
* Upgraded Get-AzKeyVaultKey for key vault key to track 2 SDK.

#### Az.Maintenance 1.4.3
* Fixed bug where AzMaintenanceConfiguration returned a List object. [#25781]

#### Az.MySql 1.2.1
* Fixed secrets exposure in example documentation.

#### Az.NetAppFiles 0.18.0
* Fixed some minor issues
* Added 'SnapshotName' to 'New-AzNetAppFilesBackup'
* Fixed 'New-AzNetAppFilesBackup', 'Label' is not a requred parameter

#### Az.Network 7.8.1
* Fixed secrets exposure in example documentation.
* Onboarded 'Microsoft.App/managedEnvironments' to private link cmdlets

#### Az.NetworkCloud 1.0.2
* Fixed secrets exposure in example documentation.

#### Az.NotificationHubs 1.1.3
* Fixed secrets exposure in example documentation.

#### Az.Oracle 1.0.0
* General availability for module Az.Oracle

#### Az.PostgreSql 1.1.2
* Fixed secrets exposure in example documentation.

#### Az.Qumulo 0.1.2
* Fixed secrets exposure in example documentation.

#### Az.RecoveryServices 7.1.0
* Added MUA support for CMK Encryption properties of Recovery Services Vault. Updated the  VaultProperty command to use underlying Vault APIs.
* Added additional properties to the output of Get-AzRecoveryServicesVault cmdlet - MoveDetails, MoveState, RedundancySettings, SecureScore, BcdrSecurityLevel, EncryptionProperty.

#### Az.Resources 7.4.0
* Fixed secrets exposure in example documentation.
* 'Remove-AzResourceGroup' - support parameter '[-ForceDeletionType]'.
* Removed specific characters from the codebase to unblock digital signature verification.

#### Az.Security 1.7.0
* Added new cmdlets for defender for storage

#### Az.ServiceFabric 3.3.4
* Fixed secrets exposure in example documentation.

#### Az.SignalR 2.0.2
* Fixed secrets exposure in example documentation.
* Improve the doc for 'Test-AzSignalRName'.

#### Az.Sphere 0.1.2
* Fixed secrets exposure in example documentation.

#### Az.Sql 5.3.0
* Fixed secrets exposure in example documentation.
* Fixed issues regarding Active Directory Administrator in 'Set-AzSqlInstanceActiveDirectoryAdministrator' and 'Set-AzSqlInstance' cmdlets.
* Added new parameter AuthenticationMetadata to 'New-AzSqlInstance' and 'Set-AzSqlInstance'

#### Az.SqlVirtualMachine 2.3.1
* Fixed secrets exposure in example documentation.

#### Az.Storage 7.3.0
* Supported account tier Cold
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Updated Storage account cmdlet output properties Context to be based on OAuth token when the storage account has AllowSharedKeyAccess as false 
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
    - 'Get-AzStorageAccount'
* Updated list share output display format 
    - 'Get-AzStorageShare'
* Added warnings for upcoming breaking changes in File cmdlets for removing references to 'Microsoft.Azure.Storage.File'
    - 'Close-AzStorageFileHandle'
    - 'Get-AzStorageFile'
    - 'Get-AzStorageFileContent'
    - 'Get-AzStorageFileCopyState'
    - 'Get-AzStorageFileHandle'
    - 'Get-AzStorageShare'
    - 'New-AzStorageDirectory'
    - 'New-AzStorageFileSASToken'
    - 'New-AzStorageShare'
    - 'New-AzStorageShareSASToken'
    - 'Remove-AzStorageDirectory'
    - 'Remove-AzStorageFile'
    - 'Remove-AzStorageShare'
    - 'Rename-AzStorageDirectory'
    - 'Rename-AzStorageFile'
    - 'Set-AzStorageFileContent'
    - 'Set-AzStorageShareQuota'
    - 'Start-AzStorageFileCopy'
    - 'Stop-AzStorageFileCopy'

#### Az.StorageSync 2.3.1
* Fixed the bug in server registration
* Improved the error message for Set-AzStorageSyncServiceIdentity cmdlet

#### Az.Synapse 3.0.10
* Fixed secrets exposure in example documentation.

#### Az.TimeSeriesInsights 0.2.2
* Fixed secrets exposure in example documentation.

#### Az.VMware 0.7.1
* Fixed secrets exposure in example documentation.

#### Az.Workloads 0.2.1
* Fixed secrets exposure in example documentation.

## 12.2.0 - August 2024
#### Az.Accounts 3.0.3
* Reduced the frequency of displaying sign-in announcement messages.
* Upgraded Azure.Core to 1.41.0 to include the fix for 'BearerTokenAuthenticationPolicy'
* Removed the informational table about selected context to avoid duplication with output table.

#### Az.AksArc 0.1.1
* Fixed bug where 'Invoke-AzAksArcClusterUpgrade' would throw false exception when kubernetes version is passed as a parameter. 
* Fixed bug where default nodepool labels and taints parameters would not work for 'New-AzAksArcCluster' command. 

#### Az.Cdn 3.2.1
* Bypassed object id validation for KeyVault access policy during 'Start-AzFrontDoorCdnProfilePrepareMigration'

#### Az.CodeSigning 0.2.0
* Added 'Get-AzCodeSigningCertChain' cmdlet to retrieve the certificate chain for a certificate profile.
* Added System.Formats.Asn1 dependency to the module to address a security vulnerability.

#### Az.Communication 0.4.0
* Added dataplane cmdlets:
    * 'Get-AzEmailServicedataEmailSendResult'
    * 'Send-AzEmailServicedataEmail'
* Upgraded API version to 2023-06-01-preview

#### Az.Compute 8.2.0
* Renamed parameter '-VmId' to '-SourceId' and added '-VmId' as an alias to 'New-AzRestorePointCollection' cmdlet.

#### Az.Databricks 1.8.1
* Fixed Access Connector Resource update for 'Update-AzDatabricksWorkspace'

#### Az.DataFactory 1.18.6
* Added security enhancement feature snowflake support storage integration.
* Supported 'domain' Property In Dynamics Family.
* Enabled UAMI auth for Data Factory Sql Server connector.
* Supported managed identity for Data Factory Azure Table connector.

#### Az.HdInsightOnAks 0.2.0
* Added commands
  - 'New-AzHdInsightOnAksManagedIdentityObject' for create an in-memory object for ManagedIdentitySpec.
  - 'New-AzHdInsightOnAksClusterMavenLibraryObject' for create an in-memory object for Maven library properties.
  - 'New-AzHdInsightOnAksClusterPyPiLibraryObject' for create an in-memory object for PyPi library properties.
  - 'Get-AzHdInsightOnAksClusterPoolUpgradeHistory' for get a list for cluster pool upgrade history.
  - 'Get-AzHdInsightOnAksClusterUpgradeHistory' for get a list for cluster upgrade history.
  - 'Invoke-AzHdInsightOnAksManageClusterLibrary' for manage libraries on cluster.
  - 'Invoke-AzHdInsightOnAksClusterManualRollback' for manual rollback upgrade for a cluster.
* Renamed command 'New-AzHdInsightOnAksClusterPoolAKSUpgradeObject' to 'New-AzHdInsightOnAksClusterPoolAksPatchVersionUpgradeObject'. 
* Separated the Upgrade function from command 'Update-AzHdInsightOnAksCluster', the new command is 'Invoke-AzHdInsightOnAksClusterUpgrade'. 
* Separated the Upgrade function from command 'Update-AzHdInsightOnAksClusterPool', the new command is 'Invoke-AzHdInsightOnAksClusterPoolUpgrade'.

#### Az.Informatica 0.1.0
* First preview release for module Az.Informatica

#### Az.MachineLearningServices 1.1.0
* Updated API version to 2024-04-01
* Added Kind and HubResourceId parameters for Workspace cmdlets
* Fixed batch deployment creation issue
* Fixed Connection creation issue
* Added Connection Properties object cmdlets for connection creation
    - 'New-AzMLWorkspaceAadAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceAccessKeyAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceAccountKeyAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceApiKeyAuthWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceCustomKeysWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceManagedIdentityAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceNoneAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceOAuth2AuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspacePatAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceSasAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceServicePrincipalAuthTypeWorkspaceConnectionPropertiesObject'
    - 'New-AzMLWorkspaceUsernamePasswordAuthTypeWorkspaceConnectionPropertiesObject'
* Added Model reference object cmdlets for batch deployment creation
    - 'New-AzMLWorkspaceIdAssetReferenceObject'
    - 'New-AzMLWorkspaceDataPathAssetReferenceObject'
    - 'New-AzMLWorkspaceOutputPathAssetReferenceObject'

#### Az.NetAppFiles 0.17.0
* Updated to api-version 2024-03-01

#### Az.Nginx 1.1.0
* Added feature for auto scaling and upgradeprofile, and nginx configuration analysis

#### Az.Oracle 0.1.0
* First preview release for module Az.Oracle

#### Az.RedisCache 1.10.0
* Added support for Disabling Access Keys Authentication

#### Az.Resources 7.3.0
* Added null check and empty list check to the permissions object in the ToPSRoleDefinition method.
* Added argument completer for 'EnforcementMode', 'IdentityType'
    * 'New-AzPolicyAssignment'
    * 'New-AzPolicyExemption'
    * 'Update-AzPolicyAssignment'
    * 'Update-AzPolicyExemption'
* Fixed bug deserializing property: 'policyDefinitionReferenceId' [#25112] 
* Fixed overriding of Bicep parameters in Deployment cmdlets to support 'SecureString' parameters.
* Added Test cmdlets for Deployment Stacks.

#### Az.Sql 5.2.0
* Added breaking change announcement for cmdlets: 'New-AzSqlInstanceLink', 'Get-AzSqlInstanceLink', 'Remove-AzSqlInstanceLink', 'Update-AzSqlInstanceLink'.
* Added 'IsGeneralPurposeV2' and 'StorageIOps' parameters to 'New-AzSqlInstance', 'Set-AzSqlInstance' to enable the creation of GPv2 instances
* Added IsGeneralPurposeV2 and StorageIOps fields to the model of the managed instance so that it displays information about GPv2 instances that are returned by 'Get-AzSqlInstance'.
* Added new cmdlet 'Set-AzSqlDatabaseReplicationLink' for updating replication link type
* Updated 'Get-AzSqlDatabaseReplicationLink' to use the new sdk

#### Az.StackHCI 2.4.0
* Upgraded API version to 2024-04-01
* Allowed registration for 23H2 and above versions of the device

#### Az.Storage 7.2.0
* Upgraded Microsoft.Azure.Storage.DataMovement to 2.0.5

#### Az.StorageSync 2.3.0
* Fixed the Register-AzStorageSyncServer with Azure FileSync Agent v17
* Improved performance for Managed Identity migration cmdlet

## 12.1.0 - July 2024
#### Az.Accounts 3.0.1
* Disable WAM when the customers login with device code flow or username password (ROPC) flow to prevent a potential issue with token cache.
* Fixed [CVE-2024-35255](https://github.com/advisories/GHSA-m5vv-6r4h-3vj9)
* Updated 'Microsoft.Identity.Client.NativeInterop' to fix the WAM pop window issue in elevated mode [#24967]
* Updated the reference of Azure PowerShell Common to 1.3.98-preview.
* Limited promotional message to interactive scenarios only

#### Az.AksArc 0.1.0
* First preview release for module Az.AksArc

#### Az.AppComplianceAutomation 0.1.0
* First preview release for module Az.AppComplianceAutomation

#### Az.Batch 3.6.2
* Fixed a bug where 'New-AzBatchApplicationPackage' wouldn't work if the application 'AllowUpdates' parameter was set to 'False'.

#### Az.CodeSigning 0.1.2
* Updated signed 3rd party assembly Polly.dll to PSGallery

#### Az.Compute 8.1.0
* Added parameter '-SourceResourceId' to cmdlet 'Add-AzVMDataDisk'.
* Added parameter '-IdentityType' to cmdlet 'Update-AzDiskEncryptionSet'.
* Added 'Invoke-AzSpotPlacementScore' cmdlet, which calls the latest Spot Placement Score API. Set the original 'Invoke-AzSpotPlacementRecommender' as alias to avoid breaking changes.

#### Az.ConnectedMachine 0.8.0
* Updated the API version to 2024-03-31-preview.
* Added cmdlets 'Get-AzConnectedLicense', 'Get-AzConnectedNetworkSecurityPerimeterConfiguration', 'New-AzConnectedLicense', 'New-AzConnectedLicenseDetail', 'Remove-AzConnectedLicense' and 'Set-AzConnectedLicense'.

#### Az.CosmosDB 1.14.4
* Fixed the issue that Azure.Core.AccessToken is used before assigned.

#### Az.Databricks 1.8.0
* Updated the Az Databricks cmdlets to 2024-05-01 api version.

#### Az.DataFactory 1.18.5
* Added UAMI in DynamicsCrm LinkedService

#### Az.DataLakeStore 1.3.2
* Updated signed 3rd party assembly NLog.dll to PSGallery

#### Az.FrontDoor 1.11.1
* Fixed a not converting from string to base in CustomBlockResponseBody bug in updating waf policy

#### Az.Functions 4.1.0
* Upgraded to Microsoft.Web API version 2023-12-01 [#25347]
* Added support for creating function apps on container app [#22736]

#### Az.KeyVault 6.0.1
* Fixed an issue during merging certificate process. [#24323]

#### Az.Maintenance 1.4.2
* Fixed bug where rebootSettings property wasn't updating.

#### Az.Migrate 2.4.0
* Removed 'at lease one NIC needs to be user selected' constrain when creating/updating server replication (protected item)
* Added retries for calls to internal Get commands

#### Az.MySql 1.2.0
* Added cmdlets: 'Get-AzMySqlFlexibleServerAdvancedThreatProtectionSetting' and 'Update-AzMySqlFlexibleServerAdvancedThreatProtectionSetting'

#### Az.NetAppFiles 0.16.0
* Updated to api-version 2023-11-01
* Fixed some minor issues

#### Az.Network 7.8.0
* Added new cmdlets to support Save & Commit (AzureFirewallPolicy draft)
    - 'New-AzFirewallPolicyDraft'
    - 'New-AzFirewallPolicyRuleCollectionGroupDraft'
    - 'Get-AzFirewallPolicyDraft'
    - 'Get-AzFirewallPolicyRuleCollectionGroupDraft'
    - 'Set-AzFirewallPolicyDraft'
    - 'Set-AzFirewallPolicyRuleCollectionGroupDraft'
    - 'Remove-AzFirewallPolicyDraft'
    - 'Remove-AzFirewallPolicyRuleCollectionGroupDraft'
    - 'Deploy-AzFirewallPolicy'
* Added 'NoHealthyBackendsBehavior' to 'PSProbe', and updated corresponding cmdlets.
    - 'New-AzLoadBalancerProbeConfig'
    - 'Add-AzLoadBalancerProbeConfig'
    - 'Set-AzLoadBalancerProbeConfig'
* Upgraded API version to '2024-01-01'
* Updated cmdlet to add 'Premium' as a valid value for 'Sku' parameter and 'enableSessionRecording' feature for Bastion resources
    - 'New-AzBastion'
    - 'Set-AzBastion'
* Updated cmdlet 'Add-AzVirtualNetworkSubnetConfig', 'Set-AzVirtualNetworkSubnetConfig' and 'New-AzVirtualNetworkSubnetConfig' to support Network Identifier for Subnet Service Endpoint.
* Added cmdlet 'Restart-AzNetworkVirtualAppliance' for allowing a restart of Network Virtual Appliance instances from the customer subscription.
* Fixed a bug in 'Update-AzNetworkVirtualApplianceConnection'
* Updated the Azure Firewall and Azure Firewall Policy setter for their respective Private Range properties
  - Fixed a bug that prevented using /32 in private ranges on classic Azure Firewalls
  - Updated the error message to provide a suggested private range when the supplied range is not correctly masked by the host identifier
  - Added a new Allocate function for Azure Firewall that allows allocating customer public ip address to the firewall
  - Fixed a bug that caused firewalls and policies to lose their private range property value when using their 'Get' cmdlets

#### Az.NewRelic 0.2.0
* Updated API version from 2022-07-01 to 2024-01-01.
* Added cmdlets:
    - Get-AzNewRelicBillingInfo
    - Get-AzNewRelicConnectedPartnerResource
    - New-AzNewRelicFilteringTagObject
    - New-AzNewRelicMonitoredSubscription
    - Get-AzNewRelicMonitoredSubscription
    - Remove-AzNewRelicMonitoredSubscription
    - Update-AzNewRelicMonitoredSubscription
    - New-AzNewRelicMonitoredSubscriptionObject
    - Get-AzNewRelicMonitorLinkedResource
* Renamed cmdlet Get-AzNewRelicMonitorAppService to Get-AzNewRelicConnectedPartnerResource.
* Renamed cmdlet Get-AzNewRelicMonitorAppService to Get-AzNewRelicMonitoredAppService.
* Renamed cmdlet Get-AzNewRelicMonitorHost to Get-AzNewRelicMonitoredHost.
* Updated manage identity design.

#### Az.PaloAltoNetworks 0.3.0
* Upgraded managed identity parameters.
* Updated example for new managed identity.

#### Az.Resources 7.2.0
* Fixed 'Set-AzPolicyAssignment' loses description and Display Name [#25362]
* Fixed 'New-AzPolicyAssignment' string ID value handling for parameter '-PolicyDefinition'
* Fixed policy import issue with OP (requires serialization of null values)
* Fixed '-Scope' parameter handling at resource instance level
* Fixed error 'Get-AzPolicySetDefinition'cannot find matched parameter '-Name' [#25334]
* Fixed serialization issue with empty arrays in PolicyParameterObject
* Addressed a rare case where a service principal does not have AppId
* Introduced validation of MG scoped deployment stack during New/Set cmdlet execution.
* Updated Remove/New stack cmdlets with warnings for management groups ActionOnUnmanage and removed DeleteResourcesAndResourceGroups as valid ActionOnUnmanage value.
* Supported get and assign versioned policy definitions and sets
* Fixed syntax incompatible with windows powershell [#24971]
* Fixed bug with 'Get-AzPolicyExemption' requesting 'ParentResourcePath'
* Supported 'ServiceManagementReference' of Entra App
    * 'Get-AzADApplication'
    * 'New-AzADApplication'
    * 'Update-AzADApplication'
* Fixed deployment stack validation error surfacing.
* Fixed default formatting for output objects
* Removed '-InputObject' for
    * 'Get-AzPolicyAssignment'
    * 'Get-AzPolicyDefinition'
    * 'Get-AzPolicyExemption'
    * 'Get-AzPolicySetDefinition'
    * 'New-AzPolicyAssignment'
    * 'New-AzPolicyDefinition'
    * 'New-AzPolicySetDefinition'
* Implemented '-Version' and '-ListVersion' parameters on 'Get-AzPolicyDefinition' and 'Get-AzPolicySetDefinition'

#### Az.Sql 5.1.0
* Added cross-subscription support for 'Copy-AzSqlInstanceDatabase', 'Move-AzSqlInstanceDatabase'
* Added new parameter SecondaryType to 'Add-AzSqlDatabaseFromFailoverGroup'

#### Az.SqlVirtualMachine 2.3.0
* Enabled Microsoft entra id on SQL VM.

#### Az.Storage 7.1.0
* Fixed the issue that Azure.Core.AccessToken is used before assigned.
* Supported TLS1_3 when creating and updating a storage account 
    - 'New-AzStorageAccount'
    - 'Set-AzStorageAccount'
* Fixed sync copy blob issue with -AsJob is specified [#25105]
    - 'Copy-AzStorageBlob'
* Updated Storage.Management.Sdk to support API version 2023-05-01
* Updated 2 help examples of create storage account cmdlet, with MinimumTlsVersion as TLS1_2.
    - 'New-AzStorageAccount'

#### Az.StorageMover 1.4.0
* Added input parameter validation set for UploadLimitWeeklyRecurrenceObject
* Supported Uploaded Limit Schedule

#### Az.Synapse 3.0.9
* Updated Azure.Analytics.Synapse.Artifacts to 1.0.0-preview.20.
* Fixed the issue that Azure.Core.AccessToken is used before assigned.

#### Az.VMware 0.7.0
* Updated the AVS VMware cmdlets api version to '2023-09-01'. 

#### Az.Workloads 0.2.0
* Added trusted access parameter in Create and Register VIS.

## 12.0.0 - May 2024
#### Az.Accounts 3.0.0
* Web Account Manager (WAM) was set the default experience of interactive login. For more details please refer to https://go.microsoft.com/fwlink/?linkid=2272007
* Enabled secrets detection option by default.
* Fixed a null reference issue during the process of 'Get-AzContext -ListAvailable' [#24854].
* Supported interactive subscription selection for user login flow. See more details at [Announcing a new login experience with Azure PowerShell and Azure CLI
](https://techcommunity.microsoft.com/t5/azure-tools-blog/announcing-a-new-login-experience-with-azure-powershell-and/ba-p/4109357)
* Added config 'LoginExperienceV2' to allow customer to switch the default behavior of context selection back. Check the help document of 'Update-AzConfig' for more details.
* Supported auto-discovery of the endpoint of OperationalInsights (azure-powershell-common/pull/414)
* Updated the reference of Azure PowerShell Common to 1.3.94-preview.
* [Breaking Change] Removed config 'DisableErrorRecordsPersistence' to disable writing error records, error recording is now opt-in
* Added config 'EnableErrorRecordsPersistence' to enable writing error records to file system

#### Az.AnalysisServices 1.1.5
* Removed the outdated deps.json file.

#### Az.ApiManagement 4.0.3
* Removed the outdated deps.json file.

#### Az.Batch 3.6.1
* Removed the out-of-date breaking change message for 'Get-AzBatchCertificate' and 'New-AzBatchCertificate'.

#### Az.Billing 2.0.4
* Removed the outdated deps.json file.

#### Az.Blueprint 0.4.3
* Removed the outdated deps.json file.

#### Az.Chaos 0.1.0
* First preview release for module Az.Chaos

#### Az.Compute 8.0.0
* Added new optional parameter 'SecureVMGuestStateSAS' to cmdlet 'Grant-AzDiskAccess'.
* [Breaking Change] Added ValidateNotNullOrEmpty for '-ResourceGroupName' and '-VMScaleSetName' parameters to 'Get-AzVmss' cmdlet. [#20095]
* Added 'Etag' property to PSVirtualMachine and PSVirtualMachineScaleSet objects.   
* Added parameters '-IfMatch' and '-IfNoneMatch' to 'Update-AzVM', 'Update-AzVmss', 'New-AzVm', 'New-AzVmss', 'New-AzVmConfig', and 'New-AzVmssConfig' cmdlets.
* [Breaking Change] Cmdlet 'New-AzGalleryImageDefinition' will default parameter '-HyperVGeneration' to 'V2' if it is not set as 'V1' explicitly, and also default parameter '-Feature' by adding '@{Name='SecurityType';Value='TrustedLaunchSupported'}' if the 'SecurityType' feature is not set explicitly. 
* Resolved the bug with 'New-AzVMConfig' for '-CommunityGalleryImageId' and '-SharedGalleryImageId' parameters.
* [Breaking Change] Added ValidateNotNullOrEmpty for '-ResourceGroupName' and '-VMScaleSetName' parameters to 'Get-AzVmss' cmdlet. [#20095]
* [Breaking Change] Added new business logic to 'New-AzVmss' and 'New-AzVM' cmdlets. When the user explicitly sets the 'SecurityType' to 'Standard', the Image alias defaults to 'Win2022AzureEdition' to make future migrations to Trusted Launch easier.

#### Az.ConnectedVMware 0.1.2
* Fixed the placeholder in psd1 file.

#### Az.CosmosDB 1.14.3
* Removed the out-of-date breaking change message for 'Get-AzCosmosDBAccountKey'.

#### Az.CustomLocation 0.2.0
* Upgraded managed identity parameters.
* Updated example for new managed identity.

#### Az.DataBoxEdge 1.1.1
* Removed the outdated deps.json file.

#### Az.DataFactory 1.18.4
* Updated ADF encryption client SDK version to 5.29.8499.2

#### Az.DataLakeStore 1.3.1
* Removed the outdated deps.json file.

#### Az.DataShare 1.0.2
* Removed the outdated deps.json file.

#### Az.DeviceProvisioningServices 0.10.1
* Removed the outdated deps.json file.

#### Az.DevTestLabs 1.0.3
* Removed the outdated deps.json file.

#### Az.DnsResolver 1.0.0
* General availability for module Az.DnsResolver

#### Az.EdgeZones 0.1.1
* Fixed the placeholder in psd1 file.

#### Az.EventGrid 2.0.0
* Updated to use the 2023-06-01-preview API version.

#### Az.EventHub 5.0.0
* Moved cmdlets to V4

#### Az.FirmwareAnalysis 0.1.3
* Fixed the placeholder in psd1 file.

#### Az.Fleet 0.2.1
* Fixed the placeholder in psd1 file.

#### Az.FrontDoor 1.10.1
* Removed the outdated deps.json file.

#### Az.HPCCache 0.1.2
* Removed the outdated deps.json file.

#### Az.IotCentral 0.10.1
* Removed the outdated deps.json file.

#### Az.IotHub 2.7.6
* Removed the outdated deps.json file.

#### Az.KeyVault 6.0.0
* [Breaking change] Removed the offline fallback policy if specify parameter 'UseDefaultCVMPolicy' in 'Add-AzKeyVaultKey'. Key creation will fail if unable to get regional default CVM SKR policy from MAA Service Discovery API.
* [Breaking change] Removed parameter 'Value' from 'Invoke-AzKeyVaultKeyOperation'.
* [Breaking change] Removed property 'Result' from the output type 'PSKeyOperationResult' of 'Invoke-AzKeyVaultKeyOperation'.
* [Breaking Change] Replaced parameter 'EnableRbacAuthorization' by 'DisableRbacAuthorization' in 'New-AzKeyVault' and 'Update-AzKeyVault'.
    - RBAC will be enabled by default during the process of key vault creation. 

#### Az.KubernetesConfiguration 0.7.2
* Fixed issue that 'New-AzKubernetesExtension' installing Flux fails with error 'Failed to perform resource identity operation' [#22455]

#### Az.MachineLearning 1.1.4
* Removed the outdated deps.json file.

#### Az.MachineLearningServices 1.0.1
* Removed the outdated deps.json file.

#### Az.ManagedNetworkFabric 0.1.2
* Fixed the placeholder in psd1 file.

#### Az.Monitor 5.2.1
* Removed breaking change warning messages for Metric Management Plane
    * Get-AzMetric
    * Get-AzMetricDefinition
    * New-AzMetricFilter

#### Az.Network 7.6.0
* Added cmdlet 'New-AzVirtualApplianceNetworkProfile' to build network profile for network virtual appliance and pass as a parameter.
* Added cmdlet 'New-AzVirtualApplianceNetworkInterfaceConfiguration' and 'New-AzVirtualApplianceIpConfiguration' to build 'New-AzVirtualApplianceNetworkProfile'.
* Added support for ApplicationGatewaySkuFamily 
* Updated cmdlet to add the property of JSChallengeCookieExpirationInMins
    - 'New-AzApplicationGatewayFirewallPolicySetting'
* Added optional property 'HeaderValueMatcher' to 'New-AzApplicationGatewayRewriteRuleHeaderConfiguration'
* Added new cmdlet 'New-AzApplicationGatewayHeaderValueMatcher' to support for the new property 'HeaderValueMatcher'
* Added new cmdlet 'Update-AzVirtualApplianceInboundSecurityRule' to support Inbound Security Rule for Network Virtual Appliance
* Added new cmdlet 'New-AzVirtualApplianceInboundSecurityRulesProperty' to support for the property 'rules' of Inbound Security Rules
* Added AdminState parameter to Load Balancer Backend Address
    - 'New-AzLoadBalancerBackendAddressConfig'
* Updated PS SDK to older SDK removing identity field

#### Az.NetworkFunction 0.1.4
* Changed parsing logic in ATC custom cmdlet

#### Az.OperationalInsights 3.2.1
* Fixed an issue that 'Invoke-AzOperationalInsightsQuery' timed out after 100 seconds. The timeout is now bound to the '-Wait' parameter. (#16553)
* Removed the outdated deps.json file.

#### Az.PrivateDns 1.0.5
* Removed the outdated deps.json file.

#### Az.RecoveryServices 7.0.0
* [Breaking Change] Renamed the property 'ResouceType' of 'ASRVaultSettings' to 'ResourceType'. 

#### Az.RedisCache 1.9.1
* Fixed pattern for access policy resource names

#### Az.ResourceGraph 1.0.0
* General availability for module Az.ResourceGraph

#### Az.Resources 7.1.0
* Fixed deployment and deployment stack New/Set cmdlets to fail if template/parameter uri fails to downloads.
* Deployment Stack cmdlets GA release/updates.
* [Breaking Change] Redesigned CRUD cmdlets for 'PolicyAssignment', 'PolicyDefinition', 'PolicyExemption', 'PolicySetDefinition'. Please see Az 12 migration guide https://learn.microsoft.com/en-us/powershell/azure/migrate-az-12.0.0 for more detail.
* Added null check to the permissions object in the ToPSRoleDefinition method to return if the whole permissions object array is null.

#### Az.ServiceBus 4.0.0
* Moved cmdlets to V4.

#### Az.ServiceFabric 3.3.3
* Updated location of nodeType to use cluster location in stead of resource group location

#### Az.Sphere 0.1.1
* Fixed the placeholder in psd1 file.

#### Az.Sql 5.0.0
* Added multi-secondary support for 'Get-AzSqlDatabaseFailoverGroup', 'Remove-AzSqlDatabaseFromFailoverGroup' and 'Add-AzSqlDatabaseFromFailoverGroup'
* Changed default FailoverPolicy value for 'New-AzSqlDatabaseFailoverGroup', 'Set-AzSqlDatabaseFailoverGroup' from 'Automatic' to 'Manual'
* Added 'ManualCutover' and 'PerformCutover' parameters to 'Set-AzSqlInstance' for Azure Sql Sterling database to Azure Sql Hyperscale database
* Added 'OperationPhaseDetails' parameter to 'Get-AzSqlDatabaseActivity' and updated 'DatabaseOperations' Api to version '2022-11-01-preview' for .Net Sdk

#### Az.Ssh 0.2.1
* Removed the outdated deps.json file.

#### Az.StackHCIVM 1.0.4
* Fixed the placeholder in psd1 file.

#### Az.StandbyPool 0.1.1
* Fixed the placeholder in psd1 file.

#### Az.Storage 7.0.0
* Added a prompt that needs confirmation when upgrading a storage account from StorageV1 or BlobStorage to StorageV2. Can be suppressed with -Force.
    - 'Set-AzStorageAccount'
* Removed references to 'Microsoft.Azure.Storage.Queue' in Queue cmdlets 
    - 'Get-AzStorageQueue'
    - 'New-AzStorageQueue'
    - 'New-AzStorageQueueSASToken'
* When uploading an Azure File with write only SAS token, take the parameter -Path as destination file path, instead of destination directory path previously.
    - 'Set-AzStorageFileContent'

#### Az.StorageAction 0.1.0
* First preview release for module Az.StorageAction

#### Az.Support 2.0.0
* Converted Az.Support to autorest-based module.

#### Az.Synapse 3.0.8
* Upgraded 'Microsoft.DataTransfer.Gateway.Encryption' to '5.29.8499.2'

## 11.6.0 - April 2024
#### Az.Accounts 2.19.0
> [!IMPORTANT]
> Preannouncement: The default interactive login experience will change from browser based to 'Web Account Manager' (WAM) based on supported platforms, [learn more](https://learn.microsoft.com/en-us/entra/msal/dotnet/acquiring-tokens/desktop-mobile/wam). Only interactive login flow is influeced by WAM. This will take effect from the release of **May 21st**.
* Fixed secrets detection issues.

#### Az.ADDomainServices 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Advisor 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Aks 6.0.3
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Alb 0.1.3
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.AlertsManagement 0.6.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.AppConfiguration 1.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ApplicationInsights 2.2.5
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ArcResourceBridge 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Attestation 2.0.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Automanage 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.BareMetal 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Batch 3.6.0
* Added new properties 'ResourceTags'  and 'UpgradePolicy' to 'PSCloudPool' and 'PSPoolSpecification'.
* Added new property 'UpgradingOS' to 'PSNodeCounts'.
* Added new properties 'Caching', 'DiskSizeGB', 'ManagedDisk' and 'WriteAcceleratorEnabled' to 'PSOSDisk'.
* Added new properties 'SecurityProfile' and 'ServiceArtifactReference' to 'PSVirtualMachineConfigurations'.
* Added new property 'ScaleSetVmResourceId' to 'PSVirtualMachineInfo'.

#### Az.BillingBenefits 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.BotService 0.5.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Cdn 3.2.0
* Introduced secrets detection feature to safeguard sensitive data.
* Upgrade API version to 2024-02-01
* Added support to configure rules to scrub PII values from the AFDx logs when new or update a AFDx resource.

#### Az.ChangeAnalysis 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.CloudService 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Communication 0.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Compute 7.3.0
* Added cmdlet 'Invoke-AzSpotPlacementRecommender'.
* Fixed 'Update-AzCapacityReservationGroup' to remove Subscriptions from SharingProfile.

#### Az.ConfidentialLedger 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Confluent 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ConnectedKubernetes 0.10.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ConnectedMachine 0.7.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ConnectedNetwork 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ConnectedVMware 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ContainerInstance 4.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ContainerRegistry 4.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.CostManagement 0.3.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.CustomLocation 0.1.3
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.CustomProviders 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Dashboard 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DataBox 0.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Databricks 1.7.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Datadog 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DataMigration 0.14.6
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DataProtection 2.4.0
* Added vault tier restore and update backup instance for blobs.
* Added CmkEnryption parameters to Get-AzDataProtectionBackupVault, New-AzDataProtectionBackupVault and Update-AzDataProtectionBackupVault cmdlets.
* Added MUA support for DisableVaultImmutability, Restore, Stop-Protection, Suspend-backup, Disable soft delete operations.

#### Az.DedicatedHsm 0.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DesktopVirtualization 4.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DevCenter 1.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DeviceUpdate 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DigitalTwins 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DiskPool 0.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Dns 1.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DnsResolver 0.2.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DynatraceObservability 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.EdgeOrder 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.EdgeZones 0.1.0
* First preview release for module Az.EdgeZones

#### Az.Elastic 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ElasticSan 1.0.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.EventHub 4.2.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.FirmwareAnalysis 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Fleet 0.2.0
* Introduced secrets detection feature to safeguard sensitive data.
* Upgraded managed identity parameters
* Updated example for new managed identity
* Updated command description

#### Az.FluidRelay 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Functions 4.0.8
* Updated logic to populate tab completers and cache in the New-AzFunctionApp cmdlet

#### Az.GraphServices 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.GuestConfiguration 0.11.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.HanaOnAzure 0.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.HdInsightOnAks 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.HealthBot 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.HealthcareApis 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ImageBuilder 0.4.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ImportExport 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.KeyVault 5.3.0
* Introduced secrets detection feature to safeguard sensitive data.
* [Upcoming Breaking Change] Added breaking change warning message for parameter 'UseDefaultCVMPolicy' of 'Add-AzKeyVaultKey'.
    - The offline fallback policy will be removed. Key creation will fail if unable to get regional default CVM SKR policy from MAA Service Discovery API.
* Added parameter 'PolicyPath' in 'Add-AzKeyVaultCertificate' to support custom policy in the process of certificate enrollment. 
* Upgraded the API version of merging certificate to 7.5. [#24323]

#### Az.KubernetesConfiguration 0.7.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Kusto 2.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.LabServices 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.LoadTesting 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Logz 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ManagedNetworkFabric 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ManagedServiceIdentity 1.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ManagedServices 3.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Maps 0.8.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.MariaDb 0.2.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Marketplace 0.5.0
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.MarketplaceOrdering 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Migrate 2.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.MixedReality 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.MobileNetwork 0.4.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Monitor 5.2.0
* '-Location' parameter was removed from 'Update-AzActionGroup' and 'Update-AzDataCollectionRule' because they do not support updating the location.
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.MonitoringSolutions 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.MySql 1.1.2
* Fixed for various docs erroneously pointing to Postgres instead of MySQL

#### Az.Network 7.5.0
* Added cmdlet 'Convert-AzNetworkWatcherClassicConnectionMonitor' for converting a classic connection monitor to V2 connection monitor.

#### Az.NetworkAnalytics 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.NetworkCloud 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.NetworkFunction 0.1.3
* Introduced secrets detection feature to safeguard sensitive data.
* Added validation in New/Update collector policy cmdlets to throw exception if ExpressRoute Circuit bandwidth is less than 1G.

#### Az.NewRelic 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Nginx 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Orbital 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.PaloAltoNetworks 0.2.3
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Peering 0.4.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Portal 0.2.0
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.PostgreSql 1.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ProviderHub 0.3.0
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Purview 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Quantum 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Qumulo 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Quota 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.RecoveryServices 6.9.0
* Added support for MUA for disabling vault Immutability, increasing RPO for policy schedule, restore, stop protection with retain data.
* Added support for Enabling/Disabling the azure monitor and email notification alerts for site recovery in recovery services vault.

#### Az.RedisEnterpriseCache 1.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Relay 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Reservations 0.13.0
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ResourceGraph 0.13.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ResourceMover 1.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Resources 6.16.2
* Introduced secrets detection feature to safeguard sensitive data.
* Migrated SDK generation from autorest csharp to autorest powershell.

#### Az.Security 1.6.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.SecurityInsights 3.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.SelfHelp 0.2.0
* Added support for Discovery NLP API at Subscription and Tenant levels.
* Added support for SelfHelp API and Discovery API at Tenant level.
* Added support for Simplified Solutions API.

#### Az.ServiceBus 3.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ServiceLinker 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.SignalR 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Sphere 0.1.0
* First preview release for module Az.Sphere

#### Az.Sql 4.14.1
* Made 1.2 as default for MinimalTlsVersion when creating new Sql Server from Powershell
* Fixed an existing issue with 'Set-AzSqlInstanceActiveDirectoryAdministrator'

#### Az.SqlVirtualMachine 2.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.StackHCI 2.3.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.StackHCIVM 1.0.3
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.StandbyPool 0.1.0
* First preview release for module Az.StandbyPool

#### Az.Storage 6.2.0
* Introduced secrets detection feature to safeguard sensitive data.
* Fixed object replication policy time format parsing issue [#24434]
* Updated download offset and content length calculation logic for downloading files 
    - 'Get-AzStorageFileContent'

#### Az.StorageCache 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.StorageMover 1.3.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.StreamAnalytics 2.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Subscription 0.11.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Synapse 3.0.7
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.TimeSeriesInsights 0.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.VMware 0.6.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.VoiceServices 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Websites 3.2.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.WindowsIotServices 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Workloads 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

## 11.5.0 - April 2024
#### Az.Accounts 2.17.0
* Enabled globally disabling instance discovery before token acquisition [#22535].
* Implemented secrets detection feature for autorest modules.
* Added 'AsSecureString' to 'Get-AzAccessToken' to convert the returned token to SecureString [#24190].
* Upgraded Azure.Core to 1.37.0.

#### Az.Aks 6.0.2
* Fixed the 'Non-static method requires a target' error when updating the image version of the node pool. [#24337]

#### Az.Alb 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ApplicationInsights 2.2.4
* Fixed the issue that Update-AzApplicationInsights would incorrectly remove existing tags.

#### Az.Attestation 2.0.1
* Fixed vulnerability https://github.com/advisories/GHSA-8g9c-28fc-mcx2

#### Az.CodeSigning 0.1.1
* Upgraded Azure.Core to 1.37.0.

#### Az.Communication 0.3.0
* First preview release for module Az.EmailService

#### Az.Compute 7.2.0
* Added parameters '-scriptUriManagedIdentity', '-outputBlobManagedIdentity', '-errorBlobMangedIdentity', and '-TreatFailureAsDeploymentFailure' to cmdlets 'Set-AzVmRunCommand' and 'Set-AzVmssRunCommand'. 
* Added new parameter '-EnableAutomaticOSUpgrade' to 'New-AzVmss' cmdlet.
* Renamed parameter '-AutoOSUpgrade' to '-EnableAutomaticOSUpgrade' in 'New-AzVmssConfig' cmdlet for consistency. Using '-AutoOSUpgrade' as parameter name will continue to work as it is added as an alias.
* Upgraded Azure.Core to 1.37.0.
* Az.Compute is updated to use the 2023-07-03 GalleryRP, 2024-03-01 ComputeRP and 2023-10-02 DiskRP API.
* Added new parameter '-TierOption' to 'New-AzSnapshotConfig'.
* Added breaking change warnings for the May 2024 release. The warnings are for:
  'New-AzGalleryImageVersion' defaulting to turn on TrustedLaunchSupported and HyperVGeneration to V2.
  'New-AzVM' and 'New-AzVmss' will default to the image 'Windows Server 2022 Azure Edition' instead of 'Windows 2016 Datacenter' by default.
  'Get-AzVmss' will no longer allow empty values to 'ResourceGroupName' and 'VMScaleSetName' to avoid a bug where it will just return nothing.
* Added a new parameter '-SharingProfile' to 'New-AzCapacityReservationGroup' and 'Update-AzCapacityReservationGroup'.
* Added the new parameter 'SourceImageVMId' to the 'New-AzGalleryImageVersion' cmdlet. Also added some error messages for this new parameter and the existing parameter 'SourceImageId'. 

#### Az.ConnectedMachine 0.7.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ContainerRegistry 4.2.0
* Upgraded Azure.Core to 1.37.0.
* Fixed vulnerability https://github.com/advisories/GHSA-8g9c-28fc-mcx2
* Added exposeToken parameter for Connect-AzContainerRegistry to get token

#### Az.CosmosDB 1.14.2
* Upgraded Azure.Core to 1.37.0.

#### Az.CustomLocation 0.1.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.DataFactory 1.18.3
* Added ServiceNowV2, PostgreSqlV2, GoogleBigQuery in ADF
* Fixed headers property schema deserialize issue
* Fixed vulnerability https://github.com/advisories/GHSA-98g6-xh36-x2p7

#### Az.DataMigration 0.14.5
* Changed the Login Migration Console App source to NuGet.org and added versioning support for updating the console app.

#### Az.DataProtection 2.3.0
* Onboarded new workloads AzureDatabaseForPGFlexServer, AzureDatabaseForMySQL for data protection.

#### Az.ElasticSan 1.0.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.EventGrid 1.6.1
* Added breaking change messages due to structure update:
  - The cmdlet 'Set-AzEventGridTopic' will be removed.
  - In the 'Remove-AzEventGridSubscription' parameters will be deprecated.
  - In the 'Get-AzEventGrid*' the parameter 'ODataQuery', 'NextLink', 'ResourceId' will be removed.
  - In the 'New/Update-AzEventGrid*' parameters will be deprecated.

#### Az.EventHub 4.2.1
* Added Breaking Change Warning for parameter datatype change.

#### Az.FirmwareAnalysis 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Fleet 0.1.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.HdInsightOnAks 0.1.1
* Changes in the Cluster Pool
  - Enable create cluster pool with user network profile.
  - Enable get cluster pool available upgrade versions.
  - Enable upgrade cluster pool.
* Changes in the Cluster
  - Enable create Ranger cluster.
  - Enable get cluster available upgrade versions.
  - Enable set internal ingress.
  - Enable upgrade cluster.
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.KeyVault 5.2.2
* Introduced secrets detection feature to safeguard sensitive data.
* Formatted the output of Azure Key Vault certificate in removed state. [#24333]
* [Upcoming Breaking Change] Added breaking change warning message for parameter 'EnableRbacAuthorization' of 'New-AzKeyVault' and 'Update-AzKeyVault'.
    - RBAC will be enabled by default during the process of key vault creation. To disable RBAC authorization, please use parameter 'DisableRbacAuthorization'.
    - Parameter 'EnableRbacAuthorization' is expected to be removed in Az.KeyVault 6.0.0 and Az 12.0.0.
    - Parameter 'EnableRbacAuthorization' is expected to be replaced by  'DisableRbacAuthorization'.
* Upgraded Azure.Core to 1.37.0.

#### Az.MobileNetwork 0.4.0
* Three cmdlets were added: 'Remove-AzMobileNetworkBulkSimDelete', 'Update-AzMobileNetworkBulkSimUpload', 'Update-AzMobileNetworkBulkSimUploadEncrypted'.

#### Az.Monitor 5.1.1
* Added breaking change warning messages for Metric Management Plane
    * Get-AzMetric
    * Get-AzMetricDefinition
    * New-AzMetricFilter

#### Az.NetAppFiles 0.15.2
* Upgraded Azure.Core to 1.37.0.

#### Az.Network 7.4.1
* Fixed a bug caused by the introduction of the new property 'GlobalConfiguration' in 'PSApplicationGateway'

#### Az.PaloAltoNetworks 0.2.2
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.PolicyInsights 1.6.5
* Upgraded Azure.Core to 1.37.0.

#### Az.RecoveryServices 6.8.0
* Added option to set snapshot consistency type in policy cmdlets for creating or updating enhanced AzureVM policies.
* Fixed an issue while setting soft delete vault property. 

#### Az.Resources 6.16.1
* Added null check to the permissions object in the ToPSRoleDefinition method.
* Added dynamic parameters to stack New/Set cmdlets.
* Used correct JSON serializer settings for all templates-related deserialization.

#### Az.Security 1.6.1
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.ServiceBus 3.1.0
* Added Breaking Change Warning for parameter datatype change.

#### Az.StackHCIVM 1.0.2
* Updated API to 2024-01-01 version.
* Introduced secrets detection feature to safeguard sensitive data.

#### Az.Storage 6.1.3
* Introduced secrets detection feature to safeguard sensitive data.
* Upgraded Azure.Core to 1.37.0.
* Fixed upload file with OAuth authentication issue [#24289] 
    - 'Set-AzStorageFileContent'

#### Az.Support 1.0.1
* Added breaking change warning messages for cmdlet deprecation
    - New-AzSupportContactProfileObject
* Added breaking change warning messages for cmdlet rename
    - Get-AzSupportTicketCommunication
    - New-AzSupportTicketCommunication
* Added breaking change warning messages for parameter name and/or structure changes
    - Get-AzSupportService
    - Get-AzSupportProblemClassification
    - Get-AzSupportTicketCommunication
    - Get-AzSupportTicket
    - New-AzSupportTicket
    - Update-AzSupportTicket
* Added breaking change warning messages for output property name and/or structure changes
    - Get-AzSupportService
    - Get-AzSupportTicket
    - New-AzSupportTicket
    - Update-AzSupportTicket
* Added breaking change warning messages for new required parameters
    - New-AzSupportTicket
* Added breaking change warning messages for removed parameters
    - Get-AzSupportTicket
    - Get-AzSupportTicketCommunication
    - New-AzSupportTicket
* Added breaking change warning message for removal of pipe parameter set for list/new
    - New-AzSupportTicketCommunication
    - Get-AzSupportProblemClassification
    - Get-AzSupportTicketCommunication
* Added breaking change warning message for Get-AzSupportTicket retrieving tickets from the past week if no other parameters are specified
    - Get-AzSupportTicket

#### Az.Synapse 3.0.6
* Upgraded Azure.Core to 1.37.0.
* Fixed vulnerability https://github.com/advisories/GHSA-98g6-xh36-x2p7

#### Az.VMware 0.6.1
* Introduced secrets detection feature to safeguard sensitive data.

## 11.4.0 - March 2024
#### Az.Accounts 2.16.0
* Added a preview feature to detect secrets and sensitive information from the output of Azure PowerShell cmdlets to prevent leakage. Enable it by 'Set-AzConfig -DisplaySecretsWarning True'. Learn more at https://go.microsoft.com/fwlink/?linkid=2258844
* Fixed 'CacheDirectory' and 'CacheFile' out-of-sync issue in AzureRmContextSettings.json and the customers are not allowed to change these 2 properties.
* Redirected device code login messages from warning stream to information stream if use device authentication in 'Connect-AzAccount'.

#### Az.Cdn 3.1.2
* Fixed the case sensitive issue when do preparing migration steps for 'Start-AzFrontDoorCdnProfilePrepareMigration'

#### Az.CodeSigning 0.1.0
* First preview release for module Az.CodeSigning

#### Az.Compute 7.1.2
* Fixed 'New-AzVM' when a source image is specified to avoid an error on the 'Version' value.

#### Az.ConnectedMachine 0.7.0
* Added 'ScriptLocalPath' to 'New-AzConnectedMachineRunCommand' to let users add script files locally
* Added 'MachineName' parameter to the McahineExtension and MachineRunCommand models

#### Az.CosmosDB 1.14.1
* Fixed validation issues in same-account collection/container/graph and database/table/Gremlin restores, affecting the following cmdlets:
- Restore-AzCosmosDBSqlDatabase
- Restore-AzCosmosDBSqlContainer
- Restore-AzCosmosDBMongoDBDatabase
- Restore-AzCosmosDBMongoDBCollection
- Restore-AzCosmosDBGremlinDatabase
- Restore-AzCosmosDBGremlinGraph
- Restore-AzCosmosDBTable
* Upgraded SDK 'Azure.Security.KeyVault.Keys' TO 4.6.0-beta.1.
* Added breaking change message for ListConnectionStrings changes

#### Az.DataFactory 1.18.2
* Supported Snowflake V2 in ADF

#### Az.FirmwareAnalysis 0.1.0
* First preview release for module Az.FirmwareAnalysis

#### Az.KeyVault 5.2.1
* Supported 'HsmPlatform' in 'KeyAttributes'.

#### Az.LogicApp 1.5.1
* Removed the *.deps.json file that caused false positive security alerts. [#23603]

#### Az.Marketplace 0.4.0
* Added new features and capabilities to user and marketplace-admins:
    - Approve offer and plans with subscription granularity.
    - Enable\Disable Approve-All-Products on a collection.
    - Fetch all subscriptions in a tenant.
    - Get new plans notifications for the offers in the privatestore.
    - Get all approved offers and plans for a user.

#### Az.Monitor 5.1.0
* Added support for the Metric Data Plane

#### Az.RedisCache 1.9.0
* Upgraded API version to 2023-08-01
* Added support for flush operation
* Added support for update channels
* Added support for Microsoft Entra Authentication

#### Az.Resources 6.16.0
* Added breaking change warnings for Azure Policy cmdlets.
* Added 'AuxTenant' parameter in 'New-AzResourceGroupDeployment'to support cross-tenant deployment.
* Fixed bug with custom types and deployments whatif. [#13245]
* Fixed bug with nullable array parameters & outputs.
* Fixed bug with TemplateParameterUri not downloading parameters correctly.

#### Az.Security 1.6.0
* Added new cmdlets for Security Connectors
* Added new cmdlets for ApiCollections Security

#### Az.StackHCI 2.3.1
* Updated 'Set-AzStackHCI' to use HTTP PATCH for updating cluster resource instead of HTTP PUT and to only send updated properties.

#### Az.StackHCIVM 1.0.1
* Reported image download progress

#### Az.Storage 6.1.2
* Fixed parser logic when downloading blob from managed disk account with Sas Uri and bearer token on Linux and MacOS
    - 'Get-AzStorageBlobContent'
* Added warning messages for upcoming breaking changes in Queue cmdlets for removing references to 'Microsoft.Azure.Storage.Queue'
    - 'New-AzStorageQueue'
    - 'Get-AzStorageQueue'
    - 'New-AzStorageQueueSASToken'
* Added warning messages for an upcoming breaking change when uploading a file using SAS token without read permission 
    - 'Set-AzStorageFileContent'
* Added warning messages for an upcoming breaking change when upgrading a Storage account to StorageV2
    - 'Set-AzStorageAccount'

## 11.3.1 - February 2024
#### Az.Resources 6.15.1
* Fixed deadlock in Bicep CLI execution. [#24133]

## 11.3.0 - February 2024
#### Az.Accounts 2.15.1
* Upgraded the reference of Azure PowerShell Common to 1.3.90-preview.
* Upgraded Azure.Identity to 1.10.3 [#23018].
  - Renamed token cache from 'msal.cache' to 'msal.cache.cae' or 'masl.cache.nocae'.
* Enabled Continue Access Evaluation (CAE) for all Service Principals login methods.
* Supported signing in with Microsoft Account (MSA) via Web Account Manager (WAM). Enable it by 'Set-AzConfig -EnableLoginByWam True'.
* Adjusted output format to be more user-friendly for 'Get-AzContext/Tenant/Subscription' and 'Invoke-AzRestMethod'.
* Fixed the multiple 'x-ms-unique-id' values issue.

#### Az.Aks 6.0.1
* Fixed the resolve path issue in 'Install-AzAksCliTool'.

#### Az.ConnectedKubernetes 0.10.1
* Fixed custom location enable flag issue.

#### Az.DataFactory 1.18.1
* Added metadata Into StoreWriteSettings For Bug Fix
* Supported ADF Warehouse, Mysql V2 and Salesforce V2 in ADF

#### Az.DataMigration 0.14.4
* Added versioning to login migration console app.

#### Az.ElasticSan 1.0.0
* General availability for module Az.ElasticSan

#### Az.KeyVault 5.2.0
* Supported authentication via User Managed Identity by adding parameter 'UseUserManagedIdentity' and making 'SasToken' optional.

#### Az.ManagedNetworkFabric 0.1.0
* First preview release for module Az.ManagedNetworkFabric

#### Az.MariaDb 0.2.1
* Fixed an issue that updating password did not work.

#### Az.Migrate 2.3.0
* Added support for 'Data.Replication'

#### Az.Monitor 5.0.1
* Remove outdated breaking change warning [#24033]

#### Az.NetAppFiles 0.15.0
* Fixed some minor issues
* Updated to api-version 2023-07-01

#### Az.Network 7.4.0
* Fixed a few minor issues
* Updated 'New-AzApplicationGateway' to include 'EnableRequestBuffering' and 'EnableResponseBuffering' parameters
* Changed the Default Rule Set from CRS3.0 to DRS2.1 in 'NewAzureApplicationGatewayFirewallPolicy'
* Added optional property 'Profile' to 'New-AzFirewallPolicyIntrusionDetection' 
* Added new cmdlet to update Connection child resource of Network Virtual Appliance. - 'Update-AzNetworkVirtualApplianceConnection'
* Added support of 'InternetIngressIp' Property in New-AzNetworkVirtualAppliance
* Added the new cmdlet for supporting 'InternetIngressIp' Property with Network Virtual Appliances -'New-AzVirtualApplianceInternetIngressIpsProperty'
* Added a new AuxiliaryMode value 'AuxiliaryMode.Floating'
* Added support for AzureFirewallPacketCapture

#### Az.Nginx 1.0.0
* General availability of 'Az.Nginx' module

#### Az.RecoveryServices 6.7.1
* Added CRR support for taiwannorth, taiwannorthwest region.
* Added breaking change notification for cmdlets whose output type is 'ASRVaultSettings'.
* Added warning for Standard to Enhanced policy migration for AzureVMs.
* Updated Unregister-AzRecoveryServicesBackupContainer cmdlet to ouptput Job object if PassThru not given.
* Fixed issue with Get-AzRecoveryServicesVaultSettingsFile cmdlet to return private endpoint state for backup.

#### Az.Resources 6.15.0
* Supported '-SkipClientSideScopeValidation' in RoleAssignment and RoleDefinition related commands. [#22473]
* Updated Bicep build logic to use --stdout flag instead of creating a temporary file on disk.
* Fixed exception when '-ApiVersion' is specified for 'Get-AzResource', affected by some resource types.

#### Az.SpringCloud 0.3.1
* Added rename notification for Az.SpringCloud module.

#### Az.Sql 4.14.0
* Added 'DatabaseFormat' and 'PricingModel' parameters to 'New-AzSqlInstance', 'Set-AzSqlInstance'
* Added breaking change message for 'New-AzSqlDatabaseFailoverGroup' and 'Set-AzSqlDatabaseFailoverGroup'
    - The default value of 'FailoverPolicy' parameter will be changed from 'Automatic' to 'Manual'
* Added a new cmdlet for Azure SQL Managed Instance refresh external governance status
  - 'Invoke-AzSqlInstanceExternalGovernanceStatusRefresh'
* Updated 'Get-AzSqlInstance' to support returning the 'ExternalGovernanceStatus' property

#### Az.SqlVirtualMachine 2.2.0
* Fixed a bug of parameter 'VirtualMachineResourceId' of cmdlet 'New-AzSqlVM'.

#### Az.StackHCI 2.3.0
* Fixed issue for WAC.
* Restricted registration for 23H2 devices exclusively to cloud deployment.

#### Az.StackHCIVM 1.0.0
* General availability for module Az.StackHCIVM

#### Az.Storage 6.1.1
* Removed some code branches referencing Microsoft.Azure.Storage.Blob
    - 'Get-AzStorageBlob'
* Updated the prompt message when deleting a share snapshot and the output format when listing 
    - 'Remove-AzStorageShare'
    - 'Remove-AzRmStorageSahre'
    - 'Get-AzRmStorageShare'

#### Az.VMware 0.6.0
* Updated api version to '2023-03-01'

#### Az.Websites 3.2.0
* Fixed Ambiguous Positional Argument for 'New-AzWebAppSlot'

## 11.2.0 - January 2024
#### Az.Accounts 2.15.0
* Fixed the authentication issue when using 'FederatedToken' in Sovereign Clouds. [#23742]
* Added upcoming breaking change warning for deprecation of config parameter 'DisableErrorRecordsPersistence'.

#### Az.Alb 0.1.1
* Upgraded API version to 2023-11-01

#### Az.ApplicationInsights 2.2.3
* Enabled common parameter in get-azapplicationinsights 

#### Az.Automation 1.10.0
* Updated Module operation cmdlets to support Powershell 7.2

#### Az.Compute 7.1.1
* Fixed 'New-AzVmss' to correctly work when using '-EdgeZone' by creating the Load Balancer in the correct edge zone.
* Removed references to image aliases in 'New-AzVM' and 'New-AzVmss' to images that were removed.
* Az.Compute is updated to use the 2023-09-01 ComputeRP REST API calls. 

#### Az.ConnectedMachine 0.6.0
* This release, aimed at version 2023-10-03-preview of ConnectedMachine, introduces new commands alongside the existing ones
    - Get-AzConnectedMachineRunCommand: Retrieve run commands for an Azure Arc-Enabled Server
    - New-AzConnectedMachineRunCommand: Create a run command for an Azure Arc-Enabled Server
    - Remove-AzConnectedMachineRunCommand: Delete a run command for an Azure Arc-Enabled Server
    - Update-AzConnectedMachineRunCommand: Modify a run command for an Azure Arc-Enabled Server

#### Az.ContainerRegistry 4.1.3
* Fixed bug in 'Get-AzContainerRegistryManifest' returns only 100 results [#22922]

#### Az.CosmosDB 1.14.0
* Introduced Restore-AzCosmosDBSqlDatabase, Restore-AzCosmosDBSqlContainer to restore deleted database and containers in the same account for SQL.
* Introduced Restore-AzCosmosDBMongoDBDatabase, Restore-AzCosmosDBMongoDBCollection to restore deleted database and collections in the same account for MongoDB.
* Introduced Restore-AzCosmosDBGremlinDatabase, Restore-AzCosmosDBGremlinGraph to restore deleted database and graph in the same account for Gremlin.
* Introduced Restore-AzCosmosDBTable to restore deleted table in the same account.

#### Az.CustomLocation 0.1.1
* Upgraded api version to 2021-08-31-preview.

#### Az.DataProtection 2.2.0
* Added support for Cross region restore for Backup vaults

#### Az.DesktopVirtualization 4.3.0
* Removed AppAttach Cmdlets and ResetIcon parameter to Update-AzWvdApplication

#### Az.DevCenter 1.1.0
* Updated the default parameter set for Get-AzDevCenterUserSchedule to 'list'

#### Az.Fleet 0.1.0
* First preview release for module Az.Fleet

#### Az.HDInsight 6.1.0
* Added new feature: Enable secure channels while creating a new cluster.
* Fixed a bug: When creating a cluster without passing the version, the default version cannot be set to 'default'.

#### Az.KeyVault 5.1.0
* Added parameter 'ByteArrayValue' in 'Invoke-AzKeyVaultKeyOperation' to support operating byte array without conversion to secure string.
* Added Property 'RawResult' in the output type 'PSKeyOperationResult' of 'Invoke-AzKeyVaultKeyOperation'. 
* [Upcoming Breaking Change] Added breaking change warning message for parameter 'Value' in 'Invoke-AzKeyVaultKeyOperation'. 
    - Parameter 'Value' is expected to be removed in Az.KeyVault 6.0.0
    - 'ByteArrayValue' is the alternative of parameter 'Value' in byte array format
* [Upcoming Breaking Change] Added breaking change warning message for the output type 'PSKeyOperationResult' of 'Invoke-AzKeyVaultKeyOperation'. 
    - Property 'Result' is expected to be removed in Az.KeyVault 6.0.0
    - Property 'RawResult' is the alternative of parameter 'Result' in byte array format

#### Az.NetAppFiles 0.14.0
* Fixed some minor issues
* Updated to api-version 2023-05-01
* Added 'EncryptionKeySource', 'KeyVaultKeyName', 'KeyVaultResourceId', 'KeyVaultUri', 'IdentityType', 'UserAssignedIdentity' to 'New-AzNetAppFilesAccount' and 'Update-AzNetAppFilesAccount'
* Added new cmdlets 'Get-AzNetAppFilesNetworkSiblingSet' and 'Update-AzNetAppFilesNetworkSiblingSet' to query and update the network features of a network sibling set
* Added 'CoolAccessRetrievalPolicy' to 'New-AzNetAppFilesVolume' and 'Update-AzNetAppFilesVolume'
* Added 'SmbNonBrowsable' and 'SmbAccessBasedEnumeration' to 'Update-AzNetAppFilesVolume'

#### Az.Network 7.3.0
* Fixed a few minor issues
* Onboarded 'Microsoft.DBforPostgreSQL/flexibleServers' to private link cmdlets
* Fixed missing properties in PSBackendAddressPool

#### Az.PaloAltoNetworks 0.2.1
* Upgraded API version to 2023-09-01

#### Az.RecoveryServices 6.7.0
* Added support Edge zone VM restore
* Added cross zonal restore for snapshot recovery point

#### Az.Resources 6.13.0
* Added AppRoleAssigment related commands for service principal. [#18412]
* Added '-WithSource' parameter to 'Publish-AzBicepModule' for publishing source with a module (currently experimental)
* Supported nullable Bicep parameters in Deployment cmdlets
* Updated Get-AzRoleDefinition to api-version '2022-05-01-preview' and returns ABAC condition information
* Added a couple missing validators and completers to Deployment Stack cmdlets.

#### Az.ServiceFabric 3.3.2
* Fixed Az.ServiceFabric cannot be imported in arm64 platform.

#### Az.Sql 4.13.0
* Fixed 'Set-AzSqlDatabaseFailoverGroup' when going from multi-secondary to single secondary
* Added 'SecondaryComputeModel', 'AutoPauseDelayInMinutes' and 'MinimumCapacity' parameters within 'New-AzSqlDatabaseSecondary'

#### Az.Storage 6.1.0
* Defaults of AllowBlobPublicAccess and AllowCrossTenantReplication when creating a storage account were set to false by server changes. Please refer to https://techcommunity.microsoft.com/t5/azure-storage-blog/azure-storage-updating-some-default-security-settings-on-new/ba-p/3819554
    - 'New-AzStorageAccount'
* Supprted filter when listing file shares with management plane cmdlet 
    - 'Get-AzRmStorageShare'

#### Az.StorageMover 1.3.0
* Renamed SmbFileShare endpoint cmdlets

#### Az.StorageSync 2.1.1
* Updated dataset limit from 5 Tb to 100 Tib.

#### Az.Synapse 3.0.5
* Updated Azure.Analytics.Synapse.Artifacts to 1.0.0-preview.19
* Added ActionOnExistingTargetTable property for Synapse Link Connection

#### Az.Workloads 0.1.1
* Upgraded API version to 2023-10-01-preview

