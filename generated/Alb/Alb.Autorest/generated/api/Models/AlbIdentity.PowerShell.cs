// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.PowerShell;

    [System.ComponentModel.TypeConverter(typeof(AlbIdentityTypeConverter))]
    public partial class AlbIdentity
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
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AlbIdentity"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        internal AlbIdentity(global::System.Collections.IDictionary content)
        {
            bool returnNow = false;
            BeforeDeserializeDictionary(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("SubscriptionId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SubscriptionId = (string) content.GetValueForProperty("SubscriptionId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SubscriptionId, global::System.Convert.ToString);
            }
            if (content.Contains("ResourceGroupName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).ResourceGroupName = (string) content.GetValueForProperty("ResourceGroupName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).ResourceGroupName, global::System.Convert.ToString);
            }
            if (content.Contains("TrafficControllerName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).TrafficControllerName = (string) content.GetValueForProperty("TrafficControllerName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).TrafficControllerName, global::System.Convert.ToString);
            }
            if (content.Contains("AssociationName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).AssociationName = (string) content.GetValueForProperty("AssociationName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).AssociationName, global::System.Convert.ToString);
            }
            if (content.Contains("FrontendName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).FrontendName = (string) content.GetValueForProperty("FrontendName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).FrontendName, global::System.Convert.ToString);
            }
            if (content.Contains("SecurityPolicyName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SecurityPolicyName = (string) content.GetValueForProperty("SecurityPolicyName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SecurityPolicyName, global::System.Convert.ToString);
            }
            if (content.Contains("PrivateEndpointConnectionName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateEndpointConnectionName = (string) content.GetValueForProperty("PrivateEndpointConnectionName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateEndpointConnectionName, global::System.Convert.ToString);
            }
            if (content.Contains("PrivateLinkResourceName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateLinkResourceName = (string) content.GetValueForProperty("PrivateLinkResourceName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateLinkResourceName, global::System.Convert.ToString);
            }
            if (content.Contains("Id"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).Id = (string) content.GetValueForProperty("Id",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).Id, global::System.Convert.ToString);
            }
            AfterDeserializeDictionary(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AlbIdentity"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        internal AlbIdentity(global::System.Management.Automation.PSObject content)
        {
            bool returnNow = false;
            BeforeDeserializePSObject(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("SubscriptionId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SubscriptionId = (string) content.GetValueForProperty("SubscriptionId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SubscriptionId, global::System.Convert.ToString);
            }
            if (content.Contains("ResourceGroupName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).ResourceGroupName = (string) content.GetValueForProperty("ResourceGroupName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).ResourceGroupName, global::System.Convert.ToString);
            }
            if (content.Contains("TrafficControllerName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).TrafficControllerName = (string) content.GetValueForProperty("TrafficControllerName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).TrafficControllerName, global::System.Convert.ToString);
            }
            if (content.Contains("AssociationName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).AssociationName = (string) content.GetValueForProperty("AssociationName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).AssociationName, global::System.Convert.ToString);
            }
            if (content.Contains("FrontendName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).FrontendName = (string) content.GetValueForProperty("FrontendName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).FrontendName, global::System.Convert.ToString);
            }
            if (content.Contains("SecurityPolicyName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SecurityPolicyName = (string) content.GetValueForProperty("SecurityPolicyName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).SecurityPolicyName, global::System.Convert.ToString);
            }
            if (content.Contains("PrivateEndpointConnectionName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateEndpointConnectionName = (string) content.GetValueForProperty("PrivateEndpointConnectionName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateEndpointConnectionName, global::System.Convert.ToString);
            }
            if (content.Contains("PrivateLinkResourceName"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateLinkResourceName = (string) content.GetValueForProperty("PrivateLinkResourceName",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).PrivateLinkResourceName, global::System.Convert.ToString);
            }
            if (content.Contains("Id"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).Id = (string) content.GetValueForProperty("Id",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentityInternal)this).Id, global::System.Convert.ToString);
            }
            AfterDeserializePSObject(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AlbIdentity"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentity" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentity DeserializeFromDictionary(global::System.Collections.IDictionary content)
        {
            return new AlbIdentity(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AlbIdentity"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentity" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentity DeserializeFromPSObject(global::System.Management.Automation.PSObject content)
        {
            return new AlbIdentity(content);
        }

        /// <summary>
        /// Creates a new instance of <see cref="AlbIdentity" />, deserializing the content from a json string.
        /// </summary>
        /// <param name="jsonText">a string containing a JSON serialized instance of this model.</param>
        /// <returns>an instance of the <see cref="AlbIdentity" /> model class.</returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAlbIdentity FromJsonString(string jsonText) => FromJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode.Parse(jsonText));

        /// <summary>Serializes this instance to a json string.</summary>

        /// <returns>a <see cref="System.String" /> containing this model serialized to JSON text.</returns>
        public string ToJsonString() => ToJson(null, Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.SerializationMode.IncludeAll)?.ToString();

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
    [System.ComponentModel.TypeConverter(typeof(AlbIdentityTypeConverter))]
    public partial interface IAlbIdentity

    {

    }
}