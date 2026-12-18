// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PowerShell;

    /// <summary>
    /// Encryption settings for the file share. Composes the standard common encryption type with read-only customer-managed key
    /// rotation status owned by the file share resource provider. Automatic key rotation follows the Azure Storage account model
    /// and is derived from the key URL shape: an unversioned customerManagedKeyEncryption.keyEncryptionKeyUrl opts into automatic
    /// rotation to the latest key version, while a versioned URL pins a specific version.
    /// </summary>
    [System.ComponentModel.TypeConverter(typeof(FileShareEncryptionTypeConverter))]
    public partial class FileShareEncryption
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
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption DeserializeFromDictionary(global::System.Collections.IDictionary content)
        {
            return new FileShareEncryption(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption DeserializeFromPSObject(global::System.Management.Automation.PSObject content)
        {
            return new FileShareEncryption(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        internal FileShareEncryption(global::System.Collections.IDictionary content)
        {
            bool returnNow = false;
            BeforeDeserializeDictionary(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("CustomerManagedKeyEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryption = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption) content.GetValueForProperty("CustomerManagedKeyEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryption, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.CustomerManagedKeyEncryptionTypeConverter.ConvertFrom);
            }
            if (content.Contains("AutoKeyRotationError"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationError = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail) content.GetValueForProperty("AutoKeyRotationError",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationError, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom);
            }
            if (content.Contains("InfrastructureEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).InfrastructureEncryption = (string) content.GetValueForProperty("InfrastructureEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).InfrastructureEncryption, global::System.Convert.ToString);
            }
            if (content.Contains("CurrentKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CurrentKeyEncryptionKeyUrl = (string) content.GetValueForProperty("CurrentKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CurrentKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("LastKeyRotationTimestamp"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).LastKeyRotationTimestamp = (global::System.DateTime?) content.GetValueForProperty("LastKeyRotationTimestamp",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).LastKeyRotationTimestamp, (v) => v is global::System.DateTime _v ? _v : global::System.Xml.XmlConvert.ToDateTime( v.ToString() , global::System.Xml.XmlDateTimeSerializationMode.Unspecified));
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyIdentity"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyIdentity = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyIdentity",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyIdentity, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.KeyEncryptionKeyIdentityTypeConverter.ConvertFrom);
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyUrl = (string) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorCode"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorCode = (string) content.GetValueForProperty("AutoKeyRotationErrorCode",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorCode, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorMessage"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorMessage = (string) content.GetValueForProperty("AutoKeyRotationErrorMessage",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorMessage, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorTarget"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorTarget = (string) content.GetValueForProperty("AutoKeyRotationErrorTarget",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorTarget, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorDetail"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorDetail = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>) content.GetValueForProperty("AutoKeyRotationErrorDetail",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorDetail, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom));
            }
            if (content.Contains("AutoKeyRotationErrorAdditionalInfo"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorAdditionalInfo = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>) content.GetValueForProperty("AutoKeyRotationErrorAdditionalInfo",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorAdditionalInfo, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorAdditionalInfoTypeConverter.ConvertFrom));
            }
            if (content.Contains("KeyEncryptionKeyIdentityType"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityType = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityType",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityType, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityFederatedClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityFederatedClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityFederatedClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityFederatedClientId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityDelegatedIdentityClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityDelegatedIdentityClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId, global::System.Convert.ToString);
            }
            AfterDeserializeDictionary(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareEncryption"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        internal FileShareEncryption(global::System.Management.Automation.PSObject content)
        {
            bool returnNow = false;
            BeforeDeserializePSObject(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("CustomerManagedKeyEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryption = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ICustomerManagedKeyEncryption) content.GetValueForProperty("CustomerManagedKeyEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryption, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.CustomerManagedKeyEncryptionTypeConverter.ConvertFrom);
            }
            if (content.Contains("AutoKeyRotationError"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationError = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail) content.GetValueForProperty("AutoKeyRotationError",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationError, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom);
            }
            if (content.Contains("InfrastructureEncryption"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).InfrastructureEncryption = (string) content.GetValueForProperty("InfrastructureEncryption",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).InfrastructureEncryption, global::System.Convert.ToString);
            }
            if (content.Contains("CurrentKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CurrentKeyEncryptionKeyUrl = (string) content.GetValueForProperty("CurrentKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CurrentKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("LastKeyRotationTimestamp"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).LastKeyRotationTimestamp = (global::System.DateTime?) content.GetValueForProperty("LastKeyRotationTimestamp",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).LastKeyRotationTimestamp, (v) => v is global::System.DateTime _v ? _v : global::System.Xml.XmlConvert.ToDateTime( v.ToString() , global::System.Xml.XmlDateTimeSerializationMode.Unspecified));
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyIdentity"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyIdentity = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IKeyEncryptionKeyIdentity) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyIdentity",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyIdentity, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.KeyEncryptionKeyIdentityTypeConverter.ConvertFrom);
            }
            if (content.Contains("CustomerManagedKeyEncryptionKeyUrl"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyUrl = (string) content.GetValueForProperty("CustomerManagedKeyEncryptionKeyUrl",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).CustomerManagedKeyEncryptionKeyUrl, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorCode"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorCode = (string) content.GetValueForProperty("AutoKeyRotationErrorCode",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorCode, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorMessage"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorMessage = (string) content.GetValueForProperty("AutoKeyRotationErrorMessage",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorMessage, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorTarget"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorTarget = (string) content.GetValueForProperty("AutoKeyRotationErrorTarget",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorTarget, global::System.Convert.ToString);
            }
            if (content.Contains("AutoKeyRotationErrorDetail"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorDetail = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>) content.GetValueForProperty("AutoKeyRotationErrorDetail",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorDetail, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorDetail>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorDetailTypeConverter.ConvertFrom));
            }
            if (content.Contains("AutoKeyRotationErrorAdditionalInfo"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorAdditionalInfo = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>) content.GetValueForProperty("AutoKeyRotationErrorAdditionalInfo",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).AutoKeyRotationErrorAdditionalInfo, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IErrorAdditionalInfo>(__y, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.ErrorAdditionalInfoTypeConverter.ConvertFrom));
            }
            if (content.Contains("KeyEncryptionKeyIdentityType"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityType = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityType",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityType, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityUserAssignedIdentityResourceId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityUserAssignedIdentityResourceId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityFederatedClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityFederatedClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityFederatedClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityFederatedClientId, global::System.Convert.ToString);
            }
            if (content.Contains("KeyEncryptionKeyIdentityDelegatedIdentityClientId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId = (string) content.GetValueForProperty("KeyEncryptionKeyIdentityDelegatedIdentityClientId",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryptionInternal)this).KeyEncryptionKeyIdentityDelegatedIdentityClientId, global::System.Convert.ToString);
            }
            AfterDeserializePSObject(content);
        }

        /// <summary>
        /// Creates a new instance of <see cref="FileShareEncryption" />, deserializing the content from a json string.
        /// </summary>
        /// <param name="jsonText">a string containing a JSON serialized instance of this model.</param>
        /// <returns>an instance of the <see cref="FileShareEncryption" /> model class.</returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareEncryption FromJsonString(string jsonText) => FromJson(Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Json.JsonNode.Parse(jsonText));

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
    /// Encryption settings for the file share. Composes the standard common encryption type with read-only customer-managed key
    /// rotation status owned by the file share resource provider. Automatic key rotation follows the Azure Storage account model
    /// and is derived from the key URL shape: an unversioned customerManagedKeyEncryption.keyEncryptionKeyUrl opts into automatic
    /// rotation to the latest key version, while a versioned URL pins a specific version.
    [System.ComponentModel.TypeConverter(typeof(FileShareEncryptionTypeConverter))]
    public partial interface IFileShareEncryption

    {

    }
}