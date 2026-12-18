// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>The updatable properties of the FileShare.</summary>
    public partial class FileShareUpdateProperties :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdateProperties,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal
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

        /// <summary>Internal Acessors for AutoKeyRotationErrorAdditionalInfo</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.AutoKeyRotationErrorAdditionalInfo { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorAdditionalInfo; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorAdditionalInfo = value ?? null /* arrayOf */; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorCode</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.AutoKeyRotationErrorCode { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorCode; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorCode = value ?? null; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorDetail</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.AutoKeyRotationErrorDetail { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorDetail; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorDetail = value ?? null /* arrayOf */; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorMessage</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.AutoKeyRotationErrorMessage { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorMessage; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorMessage = value ?? null; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorTarget</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.AutoKeyRotationErrorTarget { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorTarget; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationErrorTarget = value ?? null; }

        /// <summary>Internal Acessors for CustomerManagedKeyEncryptionKeyIdentity</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.CustomerManagedKeyEncryptionKeyIdentity { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryptionKeyIdentity; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryptionKeyIdentity = value ?? null /* model class */; }

        /// <summary>Internal Acessors for Encryption</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.Encryption { get => (this._encryption = this._encryption ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption()); set { {_encryption = value;} } }

        /// <summary>Internal Acessors for EncryptionAutoKeyRotationError</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.EncryptionAutoKeyRotationError { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationError; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).AutoKeyRotationError = value ?? null /* model class */; }

        /// <summary>Internal Acessors for EncryptionCurrentKeyEncryptionKeyUrl</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.EncryptionCurrentKeyEncryptionKeyUrl { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CurrentKeyEncryptionKeyUrl; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CurrentKeyEncryptionKeyUrl = value ?? null; }

        /// <summary>Internal Acessors for EncryptionCustomerManagedKeyEncryption</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.EncryptionCustomerManagedKeyEncryption { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryption; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).CustomerManagedKeyEncryption = value ?? null /* model class */; }

        /// <summary>Internal Acessors for EncryptionLastKeyRotationTimestamp</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.EncryptionLastKeyRotationTimestamp { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).LastKeyRotationTimestamp; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)Encryption).LastKeyRotationTimestamp = value ?? default(global::System.DateTime); }

        /// <summary>Internal Acessors for NfsProtocolProperty</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.NfsProtocolProperty { get => (this._nfsProtocolProperty = this._nfsProtocolProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.NfsProtocolProperties()); set { {_nfsProtocolProperty = value;} } }

        /// <summary>Internal Acessors for PublicAccessProperty</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal.PublicAccessProperty { get => (this._publicAccessProperty = this._publicAccessProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.PublicAccessProperties()); set { {_publicAccessProperty = value;} } }

        /// <summary>Backing field for <see cref="NfsProtocolProperty" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties _nfsProtocolProperty;

        /// <summary>Protocol settings specific NFS.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties NfsProtocolProperty { get => (this._nfsProtocolProperty = this._nfsProtocolProperty ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.NfsProtocolProperties()); set => this._nfsProtocolProperty = value; }

        /// <summary>Backing field for <see cref="ProvisionedIoPerSec" /> property.</summary>
        private int? _provisionedIoPerSec;

        /// <summary>The provisioned IO / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? ProvisionedIoPerSec { get => this._provisionedIoPerSec; set => this._provisionedIoPerSec = value; }

        /// <summary>Backing field for <see cref="ProvisionedStorageGiB" /> property.</summary>
        private int? _provisionedStorageGiB;

        /// <summary>
        /// The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file
        /// share's bill is the provisioned storage, regardless of the amount of used storage.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? ProvisionedStorageGiB { get => this._provisionedStorageGiB; set => this._provisionedStorageGiB = value; }

        /// <summary>Backing field for <see cref="ProvisionedThroughputMiBPerSec" /> property.</summary>
        private int? _provisionedThroughputMiBPerSec;

        /// <summary>The provisioned throughput / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public int? ProvisionedThroughputMiBPerSec { get => this._provisionedThroughputMiBPerSec; set => this._provisionedThroughputMiBPerSec = value; }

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

        /// <summary>Root squash defines how root users on clients are mapped to the NFS share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string RootSquash { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolPropertiesInternal)NfsProtocolProperty).RootSquash; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolPropertiesInternal)NfsProtocolProperty).RootSquash = value ?? null; }

        /// <summary>Creates an new <see cref="FileShareUpdateProperties" /> instance.</summary>
        public FileShareUpdateProperties()
        {

        }
    }
    /// The updatable properties of the FileShare.
    public partial interface IFileShareUpdateProperties :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
        /// <summary>The allowed set of subnets when access is restricted.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
        Update = true,
        Description = @"The allowed set of subnets when access is restricted.",
        SerializedName = @"allowedSubnets",
        PossibleTypes = new [] { typeof(string) })]
        System.Collections.Generic.List<string> AllowedSubnet { get; set; }
        /// <summary>The error additional info.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = false,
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
        Read = false,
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
        Read = false,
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
        Read = false,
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
        Read = false,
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
        Read = false,
        Create = false,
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
        Read = false,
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
        Read = false,
        Create = false,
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
        Read = false,
        Create = false,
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
        Read = false,
        Create = false,
        Update = false,
        Description = @"The UTC timestamp when the service last successfully rotated the active customer-managed key version.",
        SerializedName = @"lastKeyRotationTimestamp",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? EncryptionLastKeyRotationTimestamp { get;  }
        /// <summary>
        /// delegated identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity
        /// and userAssignedIdentity - internal use only.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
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
        Read = false,
        Create = false,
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
        Read = false,
        Create = false,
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
        Read = false,
        Create = false,
        Update = true,
        Description = @"User assigned identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity.",
        SerializedName = @"userAssignedIdentityResourceId",
        PossibleTypes = new [] { typeof(string) })]
        string KeyEncryptionKeyIdentityUserAssignedIdentityResourceId { get; set; }
        /// <summary>The provisioned IO / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
        Update = true,
        Description = @"The provisioned IO / sec of the share.",
        SerializedName = @"provisionedIOPerSec",
        PossibleTypes = new [] { typeof(int) })]
        int? ProvisionedIoPerSec { get; set; }
        /// <summary>
        /// The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file
        /// share's bill is the provisioned storage, regardless of the amount of used storage.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
        Update = true,
        Description = @"The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file share's bill is the provisioned storage, regardless of the amount of used storage.",
        SerializedName = @"provisionedStorageGiB",
        PossibleTypes = new [] { typeof(int) })]
        int? ProvisionedStorageGiB { get; set; }
        /// <summary>The provisioned throughput / sec of the share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
        Update = true,
        Description = @"The provisioned throughput / sec of the share.",
        SerializedName = @"provisionedThroughputMiBPerSec",
        PossibleTypes = new [] { typeof(int) })]
        int? ProvisionedThroughputMiBPerSec { get; set; }
        /// <summary>
        /// Gets or sets allow or disallow public network access to azure managed file share
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
        Update = true,
        Description = @"Gets or sets allow or disallow public network access to azure managed file share",
        SerializedName = @"publicNetworkAccess",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string PublicNetworkAccess { get; set; }
        /// <summary>Root squash defines how root users on clients are mapped to the NFS share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = false,
        Create = false,
        Update = true,
        Description = @"Root squash defines how root users on clients are mapped to the NFS share.",
        SerializedName = @"rootSquash",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NoRootSquash", "RootSquash", "AllSquash")]
        string RootSquash { get; set; }

    }
    /// The updatable properties of the FileShare.
    internal partial interface IFileShareUpdatePropertiesInternal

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
        /// <summary>Protocol settings specific NFS.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties NfsProtocolProperty { get; set; }
        /// <summary>The provisioned IO / sec of the share.</summary>
        int? ProvisionedIoPerSec { get; set; }
        /// <summary>
        /// The provisioned storage size of the share in GiB (1 GiB is 1024^3 bytes or 1073741824 bytes). A component of the file
        /// share's bill is the provisioned storage, regardless of the amount of used storage.
        /// </summary>
        int? ProvisionedStorageGiB { get; set; }
        /// <summary>The provisioned throughput / sec of the share.</summary>
        int? ProvisionedThroughputMiBPerSec { get; set; }
        /// <summary>The set of properties for control public access.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties PublicAccessProperty { get; set; }
        /// <summary>
        /// Gets or sets allow or disallow public network access to azure managed file share
        /// </summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string PublicNetworkAccess { get; set; }
        /// <summary>Root squash defines how root users on clients are mapped to the NFS share.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NoRootSquash", "RootSquash", "AllSquash")]
        string RootSquash { get; set; }

    }
}