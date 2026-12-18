// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PowerShell;

    /// <summary>The updatable properties of the FileShare.</summary>
    [System.ComponentModel.TypeConverter(typeof(FileShareUpdatePropertiesTypeConverter))]
    public partial class FileShareUpdateProperties
    {

        /// <summary>
        /// <c>AfterDeserializeDictionary</c> will be called after the deserialization has finished, allowing customization of the
        /// object before it is returned. Implement this method in a partial class to enable this behavior
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>

        partial void AfterDeserializeDictionary(global::System.Collections.IDictionary content);

        /// <summary>
        /// <c>AfterDeserializePSObject</c> will be called after the deserialization has finished, allowing customization of the object
        /// before it is returned. Implement this method in a partial class to enable this behavior
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>

        partial void AfterDeserializePSObject(global::System.Management.Automation.PSObject content);

        /// <summary>
        /// <c>BeforeDeserializeDictionary</c> will be called before the deserialization has commenced, allowing complete customization
        /// of the object before it is deserialized.
        /// If you wish to disable the default deserialization entirely, return <c>true</c> in the <paramref name="returnNow" /> output
        /// parameter.
        /// Implement this method in a partial class to enable this behavior.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <param name="returnNow">Determines if the rest of the serialization should be processed, or if the method should return
        /// instantly.</param>

        partial void BeforeDeserializeDictionary(global::System.Collections.IDictionary content, ref bool returnNow);

        /// <summary>
        /// <c>BeforeDeserializePSObject</c> will be called before the deserialization has commenced, allowing complete customization
        /// of the object before it is deserialized.
        /// If you wish to disable the default deserialization entirely, return <c>true</c> in the <paramref name="returnNow" /> output
        /// parameter.
        /// Implement this method in a partial class to enable this behavior.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <param name="returnNow">Determines if the rest of the serialization should be processed, or if the method should return
        /// instantly.</param>

        partial void BeforeDeserializePSObject(global::System.Management.Automation.PSObject content, ref bool returnNow);

        /// <summary>
        /// <c>OverrideToString</c> will be called if it is implemented. Implement this method in a partial class to enable this behavior
        /// </summary>
        /// <param name="stringResult">/// instance serialized to a string, normally it is a Json</param>
        /// <param name="returnNow">/// set returnNow to true if you provide a customized OverrideToString function</param>

        partial void OverrideToString(ref string stringResult, ref bool returnNow);

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareUpdateProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdateProperties" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdateProperties DeserializeFromDictionary(global::System.Collections.IDictionary content)
        {
            return new FileShareUpdateProperties(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareUpdateProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdateProperties" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdateProperties DeserializeFromPSObject(global::System.Management.Automation.PSObject content)
        {
            return new FileShareUpdateProperties(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareUpdateProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        internal FileShareUpdateProperties(global::System.Collections.IDictionary content)
        {
            bool returnNow = false;
            BeforeDeserializeDictionary(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("NfsProtocolProperty"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).NfsProtocolProperty = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties) content.GetValueForProperty("NfsProtocolProperty",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).NfsProtocolProperty, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.NfsProtocolPropertiesTypeConverter.ConvertFrom);
            }
            if (content.Contains("PublicAccessProperty"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicAccessProperty = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties) content.GetValueForProperty("PublicAccessProperty",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicAccessProperty, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.PublicAccessPropertiesTypeConverter.ConvertFrom);
            }
            if (content.Contains("Encryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).Encryption = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption) content.GetValueForProperty("Encryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).Encryption, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryptionTypeConverter.ConvertFrom);
            }
            if (content.Contains("ProvisionedStorageGiB"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedStorageGiB = (int?) content.GetValueForProperty("ProvisionedStorageGiB",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedStorageGiB, (__y)=> (int) global::System.Convert.ChangeType(__y, typeof(int)));
            }
            if (content.Contains("ProvisionedIoPerSec"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedIoPerSec = (int?) content.GetValueForProperty("ProvisionedIoPerSec",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedIoPerSec, (__y)=> (int) global::System.Convert.ChangeType(__y, typeof(int)));
            }
            if (content.Contains("ProvisionedThroughputMiBPerSec"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedThroughputMiBPerSec = (int?) content.GetValueForProperty("ProvisionedThroughputMiBPerSec",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedThroughputMiBPerSec, (__y)=> (int) global::System.Convert.ChangeType(__y, typeof(int)));
            }
            if (content.Contains("PublicNetworkAccess"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicNetworkAccess = (string) content.GetValueForProperty("PublicNetworkAccess",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicNetworkAccess, global::System.Convert.ToString);
            }
            if (content.Contains("AllowedSubnet"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AllowedSubnet = (System.Collections.Generic.List<string>) content.GetValueForProperty("AllowedSubnet",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AllowedSubnet, __y => TypeConverterExtensions.SelectToList<string>(__y, global::System.Convert.ToString));
            }
            if (content.Contains("EncryptionInfrastructureEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInfrastructureEncryption = (string) content.GetValueForProperty("EncryptionInfrastructureEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInfrastructureEncryption, global::System.Convert.ToString);
            }
            if (content.Contains("RootSquash"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).RootSquash = (string) content.GetValueForProperty("RootSquash",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).RootSquash, global::System.Convert.ToString);
            }
            if (content.Contains("EncryptionInTransitRequired"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInTransitRequired = (string) content.GetValueForProperty("EncryptionInTransitRequired",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInTransitRequired, global::System.Convert.ToString);
            }
            if (content.Contains("EncryptionCustomerManagedKeyEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCustomerManagedKeyEncryption = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption) content.GetValueForProperty("EncryptionCustomerManagedKeyEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCustomerManagedKeyEncryption, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.CustomerManagedKeyEncryptionTypeConverter.ConvertFrom);
            }
            if (content.Contains("EncryptionAutoKeyRotationError"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionAutoKeyRotationError = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail) content.GetValueForProperty("EncryptionAutoKeyRotationError",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionAutoKeyRotationError, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom);
            }
            if (content.Contains("EncryptionCurrentKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCurrentKeyEncryptionKeyUrl = (string) content.GetValueForProperty("EncryptionCurrentKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCurrentKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("EncryptionLastKeyRotationTimestamp"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionLastKeyRotationTimestamp = (global::System.DateTime?) content.GetValueForProperty("EncryptionLastKeyRotationTimestamp",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionLastKeyRotationTimestamp, (v) => v is global::System.DateTime _v ? _v : global::System.Xml.XmlConvert.ToDateTime( v.ToString() , global::System.Xml.XmlDateTimeSerializationMode.Unspecified));
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyIdentity"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyIdentity = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyIdentity",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyIdentity, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.KeyEncryptionKeyIdentityTypeConverter.ConvertFrom);
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyUrl = (string) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorCode"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorCode = (string) content.GetValueForProperty("AutoKeyRotationErrorCode",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorCode, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorMessage"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorMessage = (string) content.GetValueForProperty("AutoKeyRotationErrorMessage",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorMessage, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorTarget"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorTarget = (string) content.GetValueForProperty("AutoKeyRotationErrorTarget",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorTarget, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorDetail"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorDetail = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>) content.GetValueForProperty("AutoKeyRotationErrorDetail",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorDetail, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom));
            }
            if (content.Contains("AutoKeyRotationErrorAdditionalInfo"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorAdditionalInfo = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>) content.GetValueForProperty("AutoKeyRotationErrorAdditionalInfo",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorAdditionalInfo, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorAdditionalInfoTypeConverter.ConvertFrom));
            }
            if (content.Contains("KeyEncryptionKeyIdentityType"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityType = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityType",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityType, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityFederatedClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityFederatedClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityFederatedClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityFederatedClientId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityDelegatedIdentityClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityDelegatedIdentityClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId, global::System.Convert.ToString);
            }
            AfterDeserializeDictionary(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareUpdateProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        internal FileShareUpdateProperties(global::System.Management.Automation.PSObject content)
        {
            bool returnNow = false;
            BeforeDeserializePSObject(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("NfsProtocolProperty"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).NfsProtocolProperty = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.INfsProtocolProperties) content.GetValueForProperty("NfsProtocolProperty",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).NfsProtocolProperty, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.NfsProtocolPropertiesTypeConverter.ConvertFrom);
            }
            if (content.Contains("PublicAccessProperty"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicAccessProperty = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IPublicAccessProperties) content.GetValueForProperty("PublicAccessProperty",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicAccessProperty, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.PublicAccessPropertiesTypeConverter.ConvertFrom);
            }
            if (content.Contains("Encryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).Encryption = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption) content.GetValueForProperty("Encryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).Encryption, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryptionTypeConverter.ConvertFrom);
            }
            if (content.Contains("ProvisionedStorageGiB"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedStorageGiB = (int?) content.GetValueForProperty("ProvisionedStorageGiB",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedStorageGiB, (__y)=> (int) global::System.Convert.ChangeType(__y, typeof(int)));
            }
            if (content.Contains("ProvisionedIoPerSec"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedIoPerSec = (int?) content.GetValueForProperty("ProvisionedIoPerSec",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedIoPerSec, (__y)=> (int) global::System.Convert.ChangeType(__y, typeof(int)));
            }
            if (content.Contains("ProvisionedThroughputMiBPerSec"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedThroughputMiBPerSec = (int?) content.GetValueForProperty("ProvisionedThroughputMiBPerSec",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).ProvisionedThroughputMiBPerSec, (__y)=> (int) global::System.Convert.ChangeType(__y, typeof(int)));
            }
            if (content.Contains("PublicNetworkAccess"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicNetworkAccess = (string) content.GetValueForProperty("PublicNetworkAccess",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).PublicNetworkAccess, global::System.Convert.ToString);
            }
            if (content.Contains("AllowedSubnet"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AllowedSubnet = (System.Collections.Generic.List<string>) content.GetValueForProperty("AllowedSubnet",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AllowedSubnet, __y => TypeConverterExtensions.SelectToList<string>(__y, global::System.Convert.ToString));
            }
            if (content.Contains("EncryptionInfrastructureEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInfrastructureEncryption = (string) content.GetValueForProperty("EncryptionInfrastructureEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInfrastructureEncryption, global::System.Convert.ToString);
            }
            if (content.Contains("RootSquash"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).RootSquash = (string) content.GetValueForProperty("RootSquash",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).RootSquash, global::System.Convert.ToString);
            }
            if (content.Contains("EncryptionInTransitRequired"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInTransitRequired = (string) content.GetValueForProperty("EncryptionInTransitRequired",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionInTransitRequired, global::System.Convert.ToString);
            }
            if (content.Contains("EncryptionCustomerManagedKeyEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCustomerManagedKeyEncryption = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption) content.GetValueForProperty("EncryptionCustomerManagedKeyEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCustomerManagedKeyEncryption, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.CustomerManagedKeyEncryptionTypeConverter.ConvertFrom);
            }
            if (content.Contains("EncryptionAutoKeyRotationError"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionAutoKeyRotationError = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail) content.GetValueForProperty("EncryptionAutoKeyRotationError",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionAutoKeyRotationError, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom);
            }
            if (content.Contains("EncryptionCurrentKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCurrentKeyEncryptionKeyUrl = (string) content.GetValueForProperty("EncryptionCurrentKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionCurrentKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("EncryptionLastKeyRotationTimestamp"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionLastKeyRotationTimestamp = (global::System.DateTime?) content.GetValueForProperty("EncryptionLastKeyRotationTimestamp",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).EncryptionLastKeyRotationTimestamp, (v) => v is global::System.DateTime _v ? _v : global::System.Xml.XmlConvert.ToDateTime( v.ToString() , global::System.Xml.XmlDateTimeSerializationMode.Unspecified));
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyIdentity"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyIdentity = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyIdentity",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyIdentity, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.KeyEncryptionKeyIdentityTypeConverter.ConvertFrom);
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyUrl = (string) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).CustomerManagedKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorCode"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorCode = (string) content.GetValueForProperty("AutoKeyRotationErrorCode",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorCode, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorMessage"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorMessage = (string) content.GetValueForProperty("AutoKeyRotationErrorMessage",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorMessage, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorTarget"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorTarget = (string) content.GetValueForProperty("AutoKeyRotationErrorTarget",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorTarget, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorDetail"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorDetail = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>) content.GetValueForProperty("AutoKeyRotationErrorDetail",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorDetail, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom));
            }
            if (content.Contains("AutoKeyRotationErrorAdditionalInfo"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorAdditionalInfo = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>) content.GetValueForProperty("AutoKeyRotationErrorAdditionalInfo",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).AutoKeyRotationErrorAdditionalInfo, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorAdditionalInfoTypeConverter.ConvertFrom));
            }
            if (content.Contains("KeyEncryptionKeyIdentityType"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityType = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityType",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityType, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityFederatedClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityFederatedClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityFederatedClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityFederatedClientId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityDelegatedIdentityClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityDelegatedIdentityClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdatePropertiesInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId, global::System.Convert.ToString);
            }
            AfterDeserializePSObject(content);
        }

        /// <summary>
        /// Creates a new instance of <see cref="FileShareUpdateProperties" />, deserializing the content from a json string.
        /// </summary>
        /// <param name="jsonText">a string containing a JSON serialized instance of this model.</param>
        /// <returns>an instance of the <see cref="FileShareUpdateProperties" /> model class.</returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareUpdateProperties FromJsonString(string jsonText) => FromJson(Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Json.JsonNode.Parse(jsonText));

        /// <summary>Serializes this instance to a json string.</summary>

        /// <returns>a <see cref="System.String" /> containing this model serialized to JSON text.</returns>
        public string ToJsonString() => ToJson(null, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.SerializationMode.IncludeAll)?.ToString();

        public override string ToString()
        {
            var returnNow = false;
            var result = global::System.String.Empty;
            OverrideToString(ref result, ref returnNow);
            if (returnNow)
            {
                return result;
            }
            return ToJsonString();
        }
    }
    /// The updatable properties of the FileShare.
    [System.ComponentModel.TypeConverter(typeof(FileShareUpdatePropertiesTypeConverter))]
    public partial interface IFileShareUpdateProperties

    {

    }
}