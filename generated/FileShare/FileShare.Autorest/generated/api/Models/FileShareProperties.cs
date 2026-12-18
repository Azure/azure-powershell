// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>File share properties</summary>
    public partial class FileShareProperties :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareProperties,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal
    {

        /// <summary>The allowed set of subnets when access is restricted.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<string> AllowedSubnet { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessPropertiesInternal)PublicAccessProperty).AllowedSubnet; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessPropertiesInternal)PublicAccessProperty).AllowedSubnet = value ?? null /* arrayOf */; }

        /// <summary>The error additional info.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> AutoKeyRotationErrorAdditionalInfo { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorAdditionalInfo; }

        /// <summary>The error code.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string AutoKeyRotationErrorCode { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorCode; }

        /// <summary>The error details.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> AutoKeyRotationErrorDetail { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorDetail; }

        /// <summary>The error message.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string AutoKeyRotationErrorMessage { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorMessage; }

        /// <summary>The error target.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string AutoKeyRotationErrorTarget { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorTarget; }

        /// <summary>
        /// key encryption key Url, versioned or non-versioned. Ex: https://contosovault.vault.azure.net/keys/contosokek/562a4bb76b524a1493a6afe8e536ee78
        /// or https://contosovault.vault.azure.net/keys/contosokek.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string CustomerManagedKeyEncryptionKeyUrl { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryptionKeyUrl; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryptionKeyUrl = value ?? null; }

        /// <summary>Backing field for <see cref="Encryption" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption _encryption;

        /// <summary>Encryption settings for the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption Encryption { get => (this._encryption = this._encryption ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption()); set => this._encryption = value; }

        /// <summary>
        /// The versioned key encryption key URL currently applied to the file share by the service. When an unversioned keyEncryptionKeyUrl
        /// is supplied, this reflects the resolved latest key version currently in use.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string EncryptionCurrentKeyEncryptionKeyUrl { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CurrentKeyEncryptionKeyUrl; }

        /// <summary>Encryption in transit defines whether data is encrypted for NFS shares.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string EncryptionInTransitRequired { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolPropertiesInternal)NfsProtocolProperty).EncryptionInTransitRequired; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolPropertiesInternal)NfsProtocolProperty).EncryptionInTransitRequired = value ?? null; }

        /// <summary>Values are enabled and disabled.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string EncryptionInfrastructureEncryption { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).InfrastructureEncryption; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).InfrastructureEncryption = value ?? null; }

        /// <summary>
        /// The UTC timestamp when the service last successfully rotated the active customer-managed key version.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public global::System.DateTime? EncryptionLastKeyRotationTimestamp { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).LastKeyRotationTimestamp; }

        /// <summary>Backing field for <see cref="HostName" /> property.</summary>
        private string _hostName;

        /// <summary>The host name of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string HostName { get => this._hostName; }

        /// <summary>Backing field for <see cref="IncludedBurstIoPerSec" /> property.</summary>
        private int? _includedBurstIoPerSec;

        /// <summary>
        /// Burst IOPS are extra buffer IOPS enabling you to consume more than your provisioned IOPS for a short period of time, depending
        /// on the burst credits available for your share.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? IncludedBurstIoPerSec { get => this._includedBurstIoPerSec; }

        /// <summary>
        /// delegated identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity
        /// and userAssignedIdentity - internal use only.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityDelegatedIdentityClientId { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityDelegatedIdentityClientId; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityDelegatedIdentityClientId = value ?? null; }

        /// <summary>
        /// application client identity to use for accessing key encryption key Url in a different tenant. Ex: f83c6b1b-4d34-47e4-bb34-9d83df58b540
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityFederatedClientId { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityFederatedClientId; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityFederatedClientId = value ?? null; }

        /// <summary>
        /// The type of identity to use. Values can be systemAssignedIdentity, userAssignedIdentity, or delegatedResourceIdentity.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityType { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityType; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityType = value ?? null; }

        /// <summary>
        /// User assigned identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityUserAssignedIdentityResourceId { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId = value ?? null; }

        /// <summary>Backing field for <see cref="MaxBurstIoPerSecCredit" /> property.</summary>
        private long? _maxBurstIoPerSecCredit;

        /// <summary>
        /// Max burst IOPS credits shows the maximum number of burst credits the share can have at the current IOPS provisioning level.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public long? MaxBurstIoPerSecCredit { get => this._maxBurstIoPerSecCredit; }

        /// <summary>Backing field for <see cref="MediaTier" /> property.</summary>
        private string _mediaTier;

        /// <summary>The storage media tier of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string MediaTier { get => this._mediaTier; set => this._mediaTier = value; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorAdditionalInfo</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.AutoKeyRotationErrorAdditionalInfo { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorAdditionalInfo; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorAdditionalInfo = value ?? null /* arrayOf */; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorCode</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.AutoKeyRotationErrorCode { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorCode; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorCode = value ?? null; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorDetail</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.AutoKeyRotationErrorDetail { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorDetail; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorDetail = value ?? null /* arrayOf */; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorMessage</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.AutoKeyRotationErrorMessage { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorMessage; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorMessage = value ?? null; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorTarget</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.AutoKeyRotationErrorTarget { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorTarget; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorTarget = value ?? null; }

        /// <summary>Internal Acessors for CustomerManagedKeyEncryptionKeyIdentity</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.CustomerManagedKeyEncryptionKeyIdentity { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryptionKeyIdentity; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryptionKeyIdentity = value ?? null /* model class */; }

        /// <summary>Internal Acessors for Encryption</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.Encryption { get => (this._encryption = this._encryption ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption()); set { {_encryption = value;} } }

        /// <summary>Internal Acessors for EncryptionAutoKeyRotationError</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.EncryptionAutoKeyRotationError { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationError; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationError = value ?? null /* model class */; }

        /// <summary>Internal Acessors for EncryptionCurrentKeyEncryptionKeyUrl</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.EncryptionCurrentKeyEncryptionKeyUrl { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CurrentKeyEncryptionKeyUrl; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CurrentKeyEncryptionKeyUrl = value ?? null; }

        /// <summary>Internal Acessors for EncryptionCustomerManagedKeyEncryption</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.EncryptionCustomerManagedKeyEncryption { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryption; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryption = value ?? null /* model class */; }

        /// <summary>Internal Acessors for EncryptionLastKeyRotationTimestamp</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.EncryptionLastKeyRotationTimestamp { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).LastKeyRotationTimestamp; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).LastKeyRotationTimestamp = value ?? default(global::System.DateTime); }

        /// <summary>Internal Acessors for HostName</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.HostName { get => this._hostName; set { {_hostName = value;} } }

        /// <summary>Internal Acessors for IncludedBurstIoPerSec</summary>
        int? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.IncludedBurstIoPerSec { get => this._includedBurstIoPerSec; set { {_includedBurstIoPerSec = value;} } }

        /// <summary>Internal Acessors for MaxBurstIoPerSecCredit</summary>
        long? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.MaxBurstIoPerSecCredit { get => this._maxBurstIoPerSecCredit; set { {_maxBurstIoPerSecCredit = value;} } }

        /// <summary>Internal Acessors for MigrationState</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationState Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.MigrationState { get => (this._migrationState = this._migrationState ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.MigrationState()); set { {_migrationState = value;} } }

        /// <summary>Internal Acessors for MigrationStateRedundancyConversionInProgress</summary>
        bool? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.MigrationStateRedundancyConversionInProgress { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationStateInternal)MigrationState).RedundancyConversionInProgress; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationStateInternal)MigrationState).RedundancyConversionInProgress = value ?? default(bool); }

        /// <summary>Internal Acessors for NfsProtocolProperty</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.NfsProtocolProperty { get => (this._nfsProtocolProperty = this._nfsProtocolProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.NfsProtocolProperties()); set { {_nfsProtocolProperty = value;} } }

        /// <summary>Internal Acessors for PrivateEndpointConnection</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPrivateEndpointConnection> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.PrivateEndpointConnection { get => this._privateEndpointConnection; set { {_privateEndpointConnection = value;} } }

        /// <summary>Internal Acessors for ProvisionedIoPerSecNextAllowedDowngrade</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.ProvisionedIoPerSecNextAllowedDowngrade { get => this._provisionedIoPerSecNextAllowedDowngrade; set { {_provisionedIoPerSecNextAllowedDowngrade = value;} } }

        /// <summary>Internal Acessors for ProvisionedStorageNextAllowedDowngrade</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.ProvisionedStorageNextAllowedDowngrade { get => this._provisionedStorageNextAllowedDowngrade; set { {_provisionedStorageNextAllowedDowngrade = value;} } }

        /// <summary>Internal Acessors for ProvisionedThroughputNextAllowedDowngrade</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.ProvisionedThroughputNextAllowedDowngrade { get => this._provisionedThroughputNextAllowedDowngrade; set { {_provisionedThroughputNextAllowedDowngrade = value;} } }

        /// <summary>Internal Acessors for ProvisioningState</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.ProvisioningState { get => this._provisioningState; set { {_provisioningState = value;} } }

        /// <summary>Internal Acessors for PublicAccessProperty</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileSharePropertiesInternal.PublicAccessProperty { get => (this._publicAccessProperty = this._publicAccessProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.PublicAccessProperties()); set { {_publicAccessProperty = value;} } }

        /// <summary>Backing field for <see cref="MigrationState" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationState _migrationState;

        /// <summary>The current migration state of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationState MigrationState { get => (this._migrationState = this._migrationState ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.MigrationState()); }

        /// <summary>Indicates whether a redundancy conversion is in progress for the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public bool? MigrationStateRedundancyConversionInProgress { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationStateInternal)MigrationState).RedundancyConversionInProgress; }

        /// <summary>Backing field for <see cref="MountName" /> property.</summary>
        private string _mountName;

        /// <summary>
        /// The name of the file share as seen by the end user when mounting the share, such as in a URI or UNC format in their operating
        /// system.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string MountName { get => this._mountName; set => this._mountName = value; }

        /// <summary>Backing field for <see cref="NfsProtocolProperty" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties _nfsProtocolProperty;

        /// <summary>Protocol settings specific NFS.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties NfsProtocolProperty { get => (this._nfsProtocolProperty = this._nfsProtocolProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.NfsProtocolProperties()); set => this._nfsProtocolProperty = value; }

        /// <summary>Backing field for <see cref="PrivateEndpointConnection" /> property.</summary>
        private System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPrivateEndpointConnection> _privateEndpointConnection;

        /// <summary>The list of associated private endpoint connections.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPrivateEndpointConnection> PrivateEndpointConnection { get => this._privateEndpointConnection; }

        /// <summary>Backing field for <see cref="Protocol" /> property.</summary>
        private string _protocol;

        /// <summary>The file sharing protocol for this file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string Protocol { get => this._protocol; set => this._protocol = value; }

        /// <summary>Backing field for <see cref="ProvisionedIoPerSec" /> property.</summary>
        private int? _provisionedIoPerSec;

        /// <summary>The provisioned IO / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? ProvisionedIoPerSec { get => this._provisionedIoPerSec; set => this._provisionedIoPerSec = value; }

        /// <summary>
        /// Backing field for <see cref="ProvisionedIoPerSecNextAllowedDowngrade" /> property.
        /// </summary>
        private global::System.DateTime? _provisionedIoPerSecNextAllowedDowngrade;

        /// <summary>
        /// A date/time value that specifies when the provisioned IOPS for the file share is permitted to be reduced.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public global::System.DateTime? ProvisionedIoPerSecNextAllowedDowngrade { get => this._provisionedIoPerSecNextAllowedDowngrade; }

        /// <summary>Backing field for <see cref="ProvisionedStorageGiB" /> property.</summary>
        private int? _provisionedStorageGiB;

        /// <summary>
        /// The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file
        /// share's bill is the provisioned storage, regardless of the amount of used storage.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? ProvisionedStorageGiB { get => this._provisionedStorageGiB; set => this._provisionedStorageGiB = value; }

        /// <summary>
        /// Backing field for <see cref="ProvisionedStorageNextAllowedDowngrade" /> property.
        /// </summary>
        private global::System.DateTime? _provisionedStorageNextAllowedDowngrade;

        /// <summary>
        /// A date/time value that specifies when the provisioned storage for the file share is permitted to be reduced.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public global::System.DateTime? ProvisionedStorageNextAllowedDowngrade { get => this._provisionedStorageNextAllowedDowngrade; }

        /// <summary>Backing field for <see cref="ProvisionedThroughputMiBPerSec" /> property.</summary>
        private int? _provisionedThroughputMiBPerSec;

        /// <summary>The provisioned throughput / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? ProvisionedThroughputMiBPerSec { get => this._provisionedThroughputMiBPerSec; set => this._provisionedThroughputMiBPerSec = value; }

        /// <summary>
        /// Backing field for <see cref="ProvisionedThroughputNextAllowedDowngrade" /> property.
        /// </summary>
        private global::System.DateTime? _provisionedThroughputNextAllowedDowngrade;

        /// <summary>
        /// A date/time value that specifies when the provisioned throughput for the file share is permitted to be reduced.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public global::System.DateTime? ProvisionedThroughputNextAllowedDowngrade { get => this._provisionedThroughputNextAllowedDowngrade; }

        /// <summary>Backing field for <see cref="ProvisioningState" /> property.</summary>
        private string _provisioningState;

        /// <summary>The status of the last operation.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string ProvisioningState { get => this._provisioningState; }

        /// <summary>Backing field for <see cref="PublicAccessProperty" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties _publicAccessProperty;

        /// <summary>The set of properties for control public access.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties PublicAccessProperty { get => (this._publicAccessProperty = this._publicAccessProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.PublicAccessProperties()); set => this._publicAccessProperty = value; }

        /// <summary>Backing field for <see cref="PublicNetworkAccess" /> property.</summary>
        private string _publicNetworkAccess;

        /// <summary>
        /// Gets or sets allow or disallow public network access to azure managed file share
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string PublicNetworkAccess { get => this._publicNetworkAccess; set => this._publicNetworkAccess = value; }

        /// <summary>Backing field for <see cref="Redundancy" /> property.</summary>
        private string _redundancy;

        /// <summary>The chosen redundancy level of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string Redundancy { get => this._redundancy; set => this._redundancy = value; }

        /// <summary>Root squash defines how root users on clients are mapped to the NFS share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string RootSquash { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolPropertiesInternal)NfsProtocolProperty).RootSquash; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolPropertiesInternal)NfsProtocolProperty).RootSquash = value ?? null; }

        /// <summary>Backing field for <see cref="ScaleMode" /> property.</summary>
        private string _scaleMode;

        /// <summary>The scale mode selected when the file share is created.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string ScaleMode { get => this._scaleMode; set => this._scaleMode = value; }

        /// <summary>Creates an new <see cref="FileShareProperties" /> instance.</summary>
        public FileShareProperties()
        {

        }
    }
    /// File share properties
    public partial interface IFileShareProperties :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
        /// <summary>The allowed set of subnets when access is restricted.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The allowed set of subnets when access is restricted.",
        SerializedName = @"allowedSubnets",
        PossibleTypes = new [] { typeof(string) })]
        System.Collections.Generic.List<string> AllowedSubnet { get; set; }
        /// <summary>The error additional info.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The error additional info.",
        SerializedName = @"additionalInfo",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo) })]
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> AutoKeyRotationErrorAdditionalInfo { get;  }
        /// <summary>The error code.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The error code.",
        SerializedName = @"code",
        PossibleTypes = new [] { typeof(string) })]
        string AutoKeyRotationErrorCode { get;  }
        /// <summary>The error details.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The error details.",
        SerializedName = @"details",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail) })]
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> AutoKeyRotationErrorDetail { get;  }
        /// <summary>The error message.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The error message.",
        SerializedName = @"message",
        PossibleTypes = new [] { typeof(string) })]
        string AutoKeyRotationErrorMessage { get;  }
        /// <summary>The error target.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The error target.",
        SerializedName = @"target",
        PossibleTypes = new [] { typeof(string) })]
        string AutoKeyRotationErrorTarget { get;  }
        /// <summary>
        /// key encryption key Url, versioned or non-versioned. Ex: https://contosovault.vault.azure.net/keys/contosokek/562a4bb76b524a1493a6afe8e536ee78
        /// or https://contosovault.vault.azure.net/keys/contosokek.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"key encryption key Url, versioned or non-versioned. Ex: https://contosovault.vault.azure.net/keys/contosokek/562a4bb76b524a1493a6afe8e536ee78 or https://contosovault.vault.azure.net/keys/contosokek.",
        SerializedName = @"keyEncryptionKeyUrl",
        PossibleTypes = new [] { typeof(string) })]
        string CustomerManagedKeyEncryptionKeyUrl { get; set; }
        /// <summary>
        /// The versioned key encryption key URL currently applied to the file share by the service. When an unversioned keyEncryptionKeyUrl
        /// is supplied, this reflects the resolved latest key version currently in use.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The versioned key encryption key URL currently applied to the file share by the service. When an unversioned keyEncryptionKeyUrl is supplied, this reflects the resolved latest key version currently in use.",
        SerializedName = @"currentKeyEncryptionKeyUrl",
        PossibleTypes = new [] { typeof(string) })]
        string EncryptionCurrentKeyEncryptionKeyUrl { get;  }
        /// <summary>Encryption in transit defines whether data is encrypted for NFS shares.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Encryption in transit defines whether data is encrypted for NFS shares.",
        SerializedName = @"encryptionInTransitRequired",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string EncryptionInTransitRequired { get; set; }
        /// <summary>Values are enabled and disabled.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Values are enabled and disabled.",
        SerializedName = @"infrastructureEncryption",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("enabled", "disabled")]
        string EncryptionInfrastructureEncryption { get; set; }
        /// <summary>
        /// The UTC timestamp when the service last successfully rotated the active customer-managed key version.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The UTC timestamp when the service last successfully rotated the active customer-managed key version.",
        SerializedName = @"lastKeyRotationTimestamp",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? EncryptionLastKeyRotationTimestamp { get;  }
        /// <summary>The host name of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The host name of the file share.",
        SerializedName = @"hostName",
        PossibleTypes = new [] { typeof(string) })]
        string HostName { get;  }
        /// <summary>
        /// Burst IOPS are extra buffer IOPS enabling you to consume more than your provisioned IOPS for a short period of time, depending
        /// on the burst credits available for your share.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Burst IOPS are extra buffer IOPS enabling you to consume more than your provisioned IOPS for a short period of time, depending on the burst credits available for your share.",
        SerializedName = @"includedBurstIOPerSec",
        PossibleTypes = new [] { typeof(int) })]
        int? IncludedBurstIoPerSec { get;  }
        /// <summary>
        /// delegated identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity
        /// and userAssignedIdentity - internal use only.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"delegated identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity and userAssignedIdentity - internal use only.",
        SerializedName = @"delegatedIdentityClientId",
        PossibleTypes = new [] { typeof(string) })]
        string KeyEncryptionKeyIdentityDelegatedIdentityClientId { get; set; }
        /// <summary>
        /// application client identity to use for accessing key encryption key Url in a different tenant. Ex: f83c6b1b-4d34-47e4-bb34-9d83df58b540
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"application client identity to use for accessing key encryption key Url in a different tenant. Ex: f83c6b1b-4d34-47e4-bb34-9d83df58b540",
        SerializedName = @"federatedClientId",
        PossibleTypes = new [] { typeof(string) })]
        string KeyEncryptionKeyIdentityFederatedClientId { get; set; }
        /// <summary>
        /// The type of identity to use. Values can be systemAssignedIdentity, userAssignedIdentity, or delegatedResourceIdentity.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The type of identity to use. Values can be systemAssignedIdentity, userAssignedIdentity, or delegatedResourceIdentity.",
        SerializedName = @"identityType",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("systemAssignedIdentity", "userAssignedIdentity", "delegatedResourceIdentity")]
        string KeyEncryptionKeyIdentityType { get; set; }
        /// <summary>
        /// User assigned identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"User assigned identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity.",
        SerializedName = @"userAssignedIdentityResourceId",
        PossibleTypes = new [] { typeof(string) })]
        string KeyEncryptionKeyIdentityUserAssignedIdentityResourceId { get; set; }
        /// <summary>
        /// Max burst IOPS credits shows the maximum number of burst credits the share can have at the current IOPS provisioning level.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Max burst IOPS credits shows the maximum number of burst credits the share can have at the current IOPS provisioning level.",
        SerializedName = @"maxBurstIOPerSecCredits",
        PossibleTypes = new [] { typeof(long) })]
        long? MaxBurstIoPerSecCredit { get;  }
        /// <summary>The storage media tier of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = false,
        Description = @"The storage media tier of the file share.",
        SerializedName = @"mediaTier",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SSD", "HDD")]
        string MediaTier { get; set; }
        /// <summary>Indicates whether a redundancy conversion is in progress for the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Indicates whether a redundancy conversion is in progress for the file share.",
        SerializedName = @"redundancyConversionInProgress",
        PossibleTypes = new [] { typeof(bool) })]
        bool? MigrationStateRedundancyConversionInProgress { get;  }
        /// <summary>
        /// The name of the file share as seen by the end user when mounting the share, such as in a URI or UNC format in their operating
        /// system.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = false,
        Description = @"The name of the file share as seen by the end user when mounting the share, such as in a URI or UNC format in their operating system.",
        SerializedName = @"mountName",
        PossibleTypes = new [] { typeof(string) })]
        string MountName { get; set; }
        /// <summary>The list of associated private endpoint connections.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The list of associated private endpoint connections.",
        SerializedName = @"privateEndpointConnections",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPrivateEndpointConnection) })]
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPrivateEndpointConnection> PrivateEndpointConnection { get;  }
        /// <summary>The file sharing protocol for this file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = false,
        Description = @"The file sharing protocol for this file share.",
        SerializedName = @"protocol",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NFS")]
        string Protocol { get; set; }
        /// <summary>The provisioned IO / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The provisioned IO / sec of the share.",
        SerializedName = @"provisionedIOPerSec",
        PossibleTypes = new [] { typeof(int) })]
        int? ProvisionedIoPerSec { get; set; }
        /// <summary>
        /// A date/time value that specifies when the provisioned IOPS for the file share is permitted to be reduced.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"A date/time value that specifies when the provisioned IOPS for the file share is permitted to be reduced.",
        SerializedName = @"provisionedIOPerSecNextAllowedDowngrade",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? ProvisionedIoPerSecNextAllowedDowngrade { get;  }
        /// <summary>
        /// The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file
        /// share's bill is the provisioned storage, regardless of the amount of used storage.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file share's bill is the provisioned storage, regardless of the amount of used storage.",
        SerializedName = @"provisionedStorageGiB",
        PossibleTypes = new [] { typeof(int) })]
        int? ProvisionedStorageGiB { get; set; }
        /// <summary>
        /// A date/time value that specifies when the provisioned storage for the file share is permitted to be reduced.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"A date/time value that specifies when the provisioned storage for the file share is permitted to be reduced.",
        SerializedName = @"provisionedStorageNextAllowedDowngrade",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? ProvisionedStorageNextAllowedDowngrade { get;  }
        /// <summary>The provisioned throughput / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The provisioned throughput / sec of the share.",
        SerializedName = @"provisionedThroughputMiBPerSec",
        PossibleTypes = new [] { typeof(int) })]
        int? ProvisionedThroughputMiBPerSec { get; set; }
        /// <summary>
        /// A date/time value that specifies when the provisioned throughput for the file share is permitted to be reduced.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"A date/time value that specifies when the provisioned throughput for the file share is permitted to be reduced.",
        SerializedName = @"provisionedThroughputNextAllowedDowngrade",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? ProvisionedThroughputNextAllowedDowngrade { get;  }
        /// <summary>The status of the last operation.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The status of the last operation.",
        SerializedName = @"provisioningState",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Succeeded", "Failed", "Canceled", "Provisioning", "Updating", "Deleting", "Accepted", "Created", "TransientFailure", "Creating", "Patching", "Posting")]
        string ProvisioningState { get;  }
        /// <summary>
        /// Gets or sets allow or disallow public network access to azure managed file share
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Gets or sets allow or disallow public network access to azure managed file share",
        SerializedName = @"publicNetworkAccess",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string PublicNetworkAccess { get; set; }
        /// <summary>The chosen redundancy level of the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = false,
        Description = @"The chosen redundancy level of the file share.",
        SerializedName = @"redundancy",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string Redundancy { get; set; }
        /// <summary>Root squash defines how root users on clients are mapped to the NFS share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Root squash defines how root users on clients are mapped to the NFS share.",
        SerializedName = @"rootSquash",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NoRootSquash", "RootSquash", "AllSquash")]
        string RootSquash { get; set; }
        /// <summary>The scale mode selected when the file share is created.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = false,
        Description = @"The scale mode selected when the file share is created.",
        SerializedName = @"scaleMode",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Compatibility", "Scale")]
        string ScaleMode { get; set; }

    }
    /// File share properties
    internal partial interface IFileSharePropertiesInternal

    {
        /// <summary>The allowed set of subnets when access is restricted.</summary>
        System.Collections.Generic.List<string> AllowedSubnet { get; set; }
        /// <summary>The error additional info.</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> AutoKeyRotationErrorAdditionalInfo { get; set; }
        /// <summary>The error code.</summary>
        string AutoKeyRotationErrorCode { get; set; }
        /// <summary>The error details.</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> AutoKeyRotationErrorDetail { get; set; }
        /// <summary>The error message.</summary>
        string AutoKeyRotationErrorMessage { get; set; }
        /// <summary>The error target.</summary>
        string AutoKeyRotationErrorTarget { get; set; }
        /// <summary>
        /// All identity configuration for Customer-managed key settings defining which identity should be used to auth to Key Vault.
        /// </summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity CustomerManagedKeyEncryptionKeyIdentity { get; set; }
        /// <summary>
        /// key encryption key Url, versioned or non-versioned. Ex: https://contosovault.vault.azure.net/keys/contosokek/562a4bb76b524a1493a6afe8e536ee78
        /// or https://contosovault.vault.azure.net/keys/contosokek.
        /// </summary>
        string CustomerManagedKeyEncryptionKeyUrl { get; set; }
        /// <summary>Encryption settings for the file share.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption Encryption { get; set; }
        /// <summary>
        /// The last customer-actionable error encountered while automatically rotating to the latest key version.
        /// </summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail EncryptionAutoKeyRotationError { get; set; }
        /// <summary>
        /// The versioned key encryption key URL currently applied to the file share by the service. When an unversioned keyEncryptionKeyUrl
        /// is supplied, this reflects the resolved latest key version currently in use.
        /// </summary>
        string EncryptionCurrentKeyEncryptionKeyUrl { get; set; }
        /// <summary>All Customer-managed key encryption properties for the resource.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption EncryptionCustomerManagedKeyEncryption { get; set; }
        /// <summary>Encryption in transit defines whether data is encrypted for NFS shares.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string EncryptionInTransitRequired { get; set; }
        /// <summary>Values are enabled and disabled.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("enabled", "disabled")]
        string EncryptionInfrastructureEncryption { get; set; }
        /// <summary>
        /// The UTC timestamp when the service last successfully rotated the active customer-managed key version.
        /// </summary>
        global::System.DateTime? EncryptionLastKeyRotationTimestamp { get; set; }
        /// <summary>The host name of the file share.</summary>
        string HostName { get; set; }
        /// <summary>
        /// Burst IOPS are extra buffer IOPS enabling you to consume more than your provisioned IOPS for a short period of time, depending
        /// on the burst credits available for your share.
        /// </summary>
        int? IncludedBurstIoPerSec { get; set; }
        /// <summary>
        /// delegated identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity
        /// and userAssignedIdentity - internal use only.
        /// </summary>
        string KeyEncryptionKeyIdentityDelegatedIdentityClientId { get; set; }
        /// <summary>
        /// application client identity to use for accessing key encryption key Url in a different tenant. Ex: f83c6b1b-4d34-47e4-bb34-9d83df58b540
        /// </summary>
        string KeyEncryptionKeyIdentityFederatedClientId { get; set; }
        /// <summary>
        /// The type of identity to use. Values can be systemAssignedIdentity, userAssignedIdentity, or delegatedResourceIdentity.
        /// </summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("systemAssignedIdentity", "userAssignedIdentity", "delegatedResourceIdentity")]
        string KeyEncryptionKeyIdentityType { get; set; }
        /// <summary>
        /// User assigned identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity.
        /// </summary>
        string KeyEncryptionKeyIdentityUserAssignedIdentityResourceId { get; set; }
        /// <summary>
        /// Max burst IOPS credits shows the maximum number of burst credits the share can have at the current IOPS provisioning level.
        /// </summary>
        long? MaxBurstIoPerSecCredit { get; set; }
        /// <summary>The storage media tier of the file share.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SSD", "HDD")]
        string MediaTier { get; set; }
        /// <summary>The current migration state of the file share.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationState MigrationState { get; set; }
        /// <summary>Indicates whether a redundancy conversion is in progress for the file share.</summary>
        bool? MigrationStateRedundancyConversionInProgress { get; set; }
        /// <summary>
        /// The name of the file share as seen by the end user when mounting the share, such as in a URI or UNC format in their operating
        /// system.
        /// </summary>
        string MountName { get; set; }
        /// <summary>Protocol settings specific NFS.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties NfsProtocolProperty { get; set; }
        /// <summary>The list of associated private endpoint connections.</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPrivateEndpointConnection> PrivateEndpointConnection { get; set; }
        /// <summary>The file sharing protocol for this file share.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NFS")]
        string Protocol { get; set; }
        /// <summary>The provisioned IO / sec of the share.</summary>
        int? ProvisionedIoPerSec { get; set; }
        /// <summary>
        /// A date/time value that specifies when the provisioned IOPS for the file share is permitted to be reduced.
        /// </summary>
        global::System.DateTime? ProvisionedIoPerSecNextAllowedDowngrade { get; set; }
        /// <summary>
        /// The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file
        /// share's bill is the provisioned storage, regardless of the amount of used storage.
        /// </summary>
        int? ProvisionedStorageGiB { get; set; }
        /// <summary>
        /// A date/time value that specifies when the provisioned storage for the file share is permitted to be reduced.
        /// </summary>
        global::System.DateTime? ProvisionedStorageNextAllowedDowngrade { get; set; }
        /// <summary>The provisioned throughput / sec of the share.</summary>
        int? ProvisionedThroughputMiBPerSec { get; set; }
        /// <summary>
        /// A date/time value that specifies when the provisioned throughput for the file share is permitted to be reduced.
        /// </summary>
        global::System.DateTime? ProvisionedThroughputNextAllowedDowngrade { get; set; }
        /// <summary>The status of the last operation.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Succeeded", "Failed", "Canceled", "Provisioning", "Updating", "Deleting", "Accepted", "Created", "TransientFailure", "Creating", "Patching", "Posting")]
        string ProvisioningState { get; set; }
        /// <summary>The set of properties for control public access.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties PublicAccessProperty { get; set; }
        /// <summary>
        /// Gets or sets allow or disallow public network access to azure managed file share
        /// </summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string PublicNetworkAccess { get; set; }
        /// <summary>The chosen redundancy level of the file share.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string Redundancy { get; set; }
        /// <summary>Root squash defines how root users on clients are mapped to the NFS share.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NoRootSquash", "RootSquash", "AllSquash")]
        string RootSquash { get; set; }
        /// <summary>The scale mode selected when the file share is created.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Compatibility", "Scale")]
        string ScaleMode { get; set; }

    }
}