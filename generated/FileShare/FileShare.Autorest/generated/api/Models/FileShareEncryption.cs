// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>
    /// Encryption settings for the file share. Composes the standard common encryption type with read-only customer-managed key
    /// rotation status owned by the file share resource provider. Automatic key rotation follows the Azure Storage account model
    /// and is derived from the key URL shape: an unversioned customerManagedKeyEncryption.keyEncryptionKeyUrl opts into automatic
    /// rotation to the latest key version, while a versioned URL pins a specific version.
    /// </summary>
    public partial class FileShareEncryption :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal
    {

        /// <summary>Backing field for <see cref="AutoKeyRotationError" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail _autoKeyRotationError;

        /// <summary>
        /// The last customer-actionable error encountered while automatically rotating to the latest key version.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail AutoKeyRotationError { get => (this._autoKeyRotationError = this._autoKeyRotationError ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetail()); }

        /// <summary>The error additional info.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> AutoKeyRotationErrorAdditionalInfo { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).AdditionalInfo; }

        /// <summary>The error code.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string AutoKeyRotationErrorCode { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Code; }

        /// <summary>The error details.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> AutoKeyRotationErrorDetail { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Detail; }

        /// <summary>The error message.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string AutoKeyRotationErrorMessage { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Message; }

        /// <summary>The error target.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string AutoKeyRotationErrorTarget { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Target; }

        /// <summary>Backing field for <see cref="CurrentKeyEncryptionKeyUrl" /> property.</summary>
        private string _currentKeyEncryptionKeyUrl;

        /// <summary>
        /// The versioned key encryption key URL currently applied to the file share by the service. When an unversioned keyEncryptionKeyUrl
        /// is supplied, this reflects the resolved latest key version currently in use.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string CurrentKeyEncryptionKeyUrl { get => this._currentKeyEncryptionKeyUrl; }

        /// <summary>Backing field for <see cref="CustomerManagedKeyEncryption" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption _customerManagedKeyEncryption;

        /// <summary>All Customer-managed key encryption properties for the resource.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption CustomerManagedKeyEncryption { get => (this._customerManagedKeyEncryption = this._customerManagedKeyEncryption ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.CustomerManagedKeyEncryption()); set => this._customerManagedKeyEncryption = value; }

        /// <summary>
        /// key encryption key Url, versioned or non-versioned. Ex: https://contosovault.vault.azure.net/keys/contosokek/562a4bb76b524a1493a6afe8e536ee78
        /// or https://contosovault.vault.azure.net/keys/contosokek.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string CustomerManagedKeyEncryptionKeyUrl { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyUrl; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyUrl = value ?? null; }

        /// <summary>Backing field for <see cref="InfrastructureEncryption" /> property.</summary>
        private string _infrastructureEncryption;

        /// <summary>Values are enabled and disabled.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string InfrastructureEncryption { get => this._infrastructureEncryption; set => this._infrastructureEncryption = value; }

        /// <summary>
        /// delegated identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity
        /// and userAssignedIdentity - internal use only.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityDelegatedIdentityClientId { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityDelegatedIdentityClientId; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityDelegatedIdentityClientId = value ?? null; }

        /// <summary>
        /// application client identity to use for accessing key encryption key Url in a different tenant. Ex: f83c6b1b-4d34-47e4-bb34-9d83df58b540
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityFederatedClientId { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityFederatedClientId; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityFederatedClientId = value ?? null; }

        /// <summary>
        /// The type of identity to use. Values can be systemAssignedIdentity, userAssignedIdentity, or delegatedResourceIdentity.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityType { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityType; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityType = value ?? null; }

        /// <summary>
        /// User assigned identity to use for accessing key encryption key Url. Ex: /subscriptions/fa5fc227-a624-475e-b696-cdd604c735bc/resourceGroups/<resource
        /// group>/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myId. Mutually exclusive with identityType systemAssignedIdentity.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string KeyEncryptionKeyIdentityUserAssignedIdentityResourceId { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId = value ?? null; }

        /// <summary>Backing field for <see cref="LastKeyRotationTimestamp" /> property.</summary>
        private global::System.DateTime? _lastKeyRotationTimestamp;

        /// <summary>
        /// The UTC timestamp when the service last successfully rotated the active customer-managed key version.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public global::System.DateTime? LastKeyRotationTimestamp { get => this._lastKeyRotationTimestamp; }

        /// <summary>Internal Acessors for AutoKeyRotationError</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.AutoKeyRotationError { get => (this._autoKeyRotationError = this._autoKeyRotationError ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetail()); set { {_autoKeyRotationError = value;} } }

        /// <summary>Internal Acessors for AutoKeyRotationErrorAdditionalInfo</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.AutoKeyRotationErrorAdditionalInfo { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).AdditionalInfo; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).AdditionalInfo = value ?? null /* arrayOf */; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorCode</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.AutoKeyRotationErrorCode { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Code; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Code = value ?? null; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorDetail</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail> Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.AutoKeyRotationErrorDetail { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Detail; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Detail = value ?? null /* arrayOf */; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorMessage</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.AutoKeyRotationErrorMessage { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Message; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Message = value ?? null; }

        /// <summary>Internal Acessors for AutoKeyRotationErrorTarget</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.AutoKeyRotationErrorTarget { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Target; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetailInternal)AutoKeyRotationError).Target = value ?? null; }

        /// <summary>Internal Acessors for CurrentKeyEncryptionKeyUrl</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.CurrentKeyEncryptionKeyUrl { get => this._currentKeyEncryptionKeyUrl; set { {_currentKeyEncryptionKeyUrl = value;} } }

        /// <summary>Internal Acessors for CustomerManagedKeyEncryption</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.CustomerManagedKeyEncryption { get => (this._customerManagedKeyEncryption = this._customerManagedKeyEncryption ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.CustomerManagedKeyEncryption()); set { {_customerManagedKeyEncryption = value;} } }

        /// <summary>Internal Acessors for CustomerManagedKeyEncryptionKeyIdentity</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.CustomerManagedKeyEncryptionKeyIdentity { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentity; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryptionInternal)CustomerManagedKeyEncryption).KeyEncryptionKeyIdentity = value ?? null /* model class */; }

        /// <summary>Internal Acessors for LastKeyRotationTimestamp</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal.LastKeyRotationTimestamp { get => this._lastKeyRotationTimestamp; set { {_lastKeyRotationTimestamp = value;} } }

        /// <summary>Creates an new <see cref="FileShareEncryption" /> instance.</summary>
        public FileShareEncryption()
        {

        }
    }
    /// Encryption settings for the file share. Composes the standard common encryption type with read-only customer-managed key
    /// rotation status owned by the file share resource provider. Automatic key rotation follows the Azure Storage account model
    /// and is derived from the key URL shape: an unversioned customerManagedKeyEncryption.keyEncryptionKeyUrl opts into automatic
    /// rotation to the latest key version, while a versioned URL pins a specific version.
    public partial interface IFileShareEncryption :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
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
        string CurrentKeyEncryptionKeyUrl { get;  }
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
        string InfrastructureEncryption { get; set; }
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
        global::System.DateTime? LastKeyRotationTimestamp { get;  }

    }
    /// Encryption settings for the file share. Composes the standard common encryption type with read-only customer-managed key
    /// rotation status owned by the file share resource provider. Automatic key rotation follows the Azure Storage account model
    /// and is derived from the key URL shape: an unversioned customerManagedKeyEncryption.keyEncryptionKeyUrl opts into automatic
    /// rotation to the latest key version, while a versioned URL pins a specific version.
    internal partial interface IFileShareEncryptionInternal

    {
        /// <summary>
        /// The last customer-actionable error encountered while automatically rotating to the latest key version.
        /// </summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail AutoKeyRotationError { get; set; }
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
        /// The versioned key encryption key URL currently applied to the file share by the service. When an unversioned keyEncryptionKeyUrl
        /// is supplied, this reflects the resolved latest key version currently in use.
        /// </summary>
        string CurrentKeyEncryptionKeyUrl { get; set; }
        /// <summary>All Customer-managed key encryption properties for the resource.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption CustomerManagedKeyEncryption { get; set; }
        /// <summary>
        /// All identity configuration for Customer-managed key settings defining which identity should be used to auth to Key Vault.
        /// </summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity CustomerManagedKeyEncryptionKeyIdentity { get; set; }
        /// <summary>
        /// key encryption key Url, versioned or non-versioned. Ex: https://contosovault.vault.azure.net/keys/contosokek/562a4bb76b524a1493a6afe8e536ee78
        /// or https://contosovault.vault.azure.net/keys/contosokek.
        /// </summary>
        string CustomerManagedKeyEncryptionKeyUrl { get; set; }
        /// <summary>Values are enabled and disabled.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("enabled", "disabled")]
        string InfrastructureEncryption { get; set; }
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
        /// The UTC timestamp when the service last successfully rotated the active customer-managed key version.
        /// </summary>
        global::System.DateTime? LastKeyRotationTimestamp { get; set; }

    }
}