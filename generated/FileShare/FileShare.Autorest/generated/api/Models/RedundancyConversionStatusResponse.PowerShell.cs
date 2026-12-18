// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.PowerShell;

    /// <summary>
    /// Response containing the status and details of the current or most recent redundancy conversion.
    /// </summary>
    [System.ComponentModel.TypeConverter(typeof(RedundancyConversionStatusResponseTypeConverter))]
    public partial class RedundancyConversionStatusResponse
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
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusResponse"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponse" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponse DeserializeFromDictionary(global::System.Collections.IDictionary content)
        {
            return new RedundancyConversionStatusResponse(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusResponse"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponse" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponse DeserializeFromPSObject(global::System.Management.Automation.PSObject content)
        {
            return new RedundancyConversionStatusResponse(content);
        }

        /// <summary>
        /// Creates a new instance of <see cref="RedundancyConversionStatusResponse" />, deserializing the content from a json string.
        /// </summary>
        /// <param name="jsonText">a string containing a JSON serialized instance of this model.</param>
        /// <returns>
        /// an instance of the <see cref="RedundancyConversionStatusResponse" /> model class.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponse FromJsonString(string jsonText) => FromJson(Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Json.JsonNode.Parse(jsonText));

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusResponse"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        internal RedundancyConversionStatusResponse(global::System.Collections.IDictionary content)
        {
            bool returnNow = false;
            BeforeDeserializeDictionary(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("Property"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).Property = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput) content.GetValueForProperty("Property",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).Property, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusOutputTypeConverter.ConvertFrom);
            }
            if (content.Contains("TargetRedundancy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).TargetRedundancy = (string) content.GetValueForProperty("TargetRedundancy",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).TargetRedundancy, global::System.Convert.ToString);
            }
            if (content.Contains("ConversionStatus"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionStatus = (string) content.GetValueForProperty("ConversionStatus",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionStatus, global::System.Convert.ToString);
            }
            if (content.Contains("ConversionFailedReason"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedReason = (string) content.GetValueForProperty("ConversionFailedReason",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedReason, global::System.Convert.ToString);
            }
            if (content.Contains("ConversionFailedDetailedReason"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedDetailedReason = (string) content.GetValueForProperty("ConversionFailedDetailedReason",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedDetailedReason, global::System.Convert.ToString);
            }
            AfterDeserializeDictionary(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusResponse"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        internal RedundancyConversionStatusResponse(global::System.Management.Automation.PSObject content)
        {
            bool returnNow = false;
            BeforeDeserializePSObject(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("Property"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).Property = (Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput) content.GetValueForProperty("Property",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).Property, Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusOutputTypeConverter.ConvertFrom);
            }
            if (content.Contains("TargetRedundancy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).TargetRedundancy = (string) content.GetValueForProperty("TargetRedundancy",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).TargetRedundancy, global::System.Convert.ToString);
            }
            if (content.Contains("ConversionStatus"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionStatus = (string) content.GetValueForProperty("ConversionStatus",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionStatus, global::System.Convert.ToString);
            }
            if (content.Contains("ConversionFailedReason"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedReason = (string) content.GetValueForProperty("ConversionFailedReason",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedReason, global::System.Convert.ToString);
            }
            if (content.Contains("ConversionFailedDetailedReason"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedDetailedReason = (string) content.GetValueForProperty("ConversionFailedDetailedReason",((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal)this).ConversionFailedDetailedReason, global::System.Convert.ToString);
            }
            AfterDeserializePSObject(content);
        }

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
    /// Response containing the status and details of the current or most recent redundancy conversion.
    [System.ComponentModel.TypeConverter(typeof(RedundancyConversionStatusResponseTypeConverter))]
    public partial interface IRedundancyConversionStatusResponse

    {

    }
}