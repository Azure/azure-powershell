// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.PowerShell;

    /// <summary>Traffic Controller Properties.</summary>
    [System.ComponentModel.TypeConverter(typeof(TrafficControllerPropertiesTypeConverter))]
    public partial class TrafficControllerProperties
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
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties DeserializeFromDictionary(global::System.Collections.IDictionary content)
        {
            return new TrafficControllerProperties(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties DeserializeFromPSObject(global::System.Management.Automation.PSObject content)
        {
            return new TrafficControllerProperties(content);
        }

        /// <summary>
        /// Creates a new instance of <see cref="TrafficControllerProperties" />, deserializing the content from a json string.
        /// </summary>
        /// <param name="jsonText">a string containing a JSON serialized instance of this model.</param>
        /// <returns>an instance of the <see cref="TrafficControllerProperties" /> model class.</returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerProperties FromJsonString(string jsonText) => FromJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode.Parse(jsonText));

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

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        internal TrafficControllerProperties(global::System.Collections.IDictionary content)
        {
            bool returnNow = false;
            BeforeDeserializeDictionary(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("SecurityPolicyConfiguration"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfiguration = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations) content.GetValueForProperty("SecurityPolicyConfiguration",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfiguration, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurationsTypeConverter.ConvertFrom);
            }
            if (content.Contains("ConfigurationEndpoint"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ConfigurationEndpoint = (System.Collections.Generic.List<string>) content.GetValueForProperty("ConfigurationEndpoint",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ConfigurationEndpoint, __y => TypeConverterExtensions.SelectToList<string>(__y, global::System.Convert.ToString));
            }
            if (content.Contains("Frontend"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Frontend = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("Frontend",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Frontend, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("Association"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Association = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("Association",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Association, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("SecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicy = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("SecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicy, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("PrivateEndpointConnection"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).PrivateEndpointConnection = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("PrivateEndpointConnection",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).PrivateEndpointConnection, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("ProvisioningState"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ProvisioningState = (string) content.GetValueForProperty("ProvisioningState",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ProvisioningState, global::System.Convert.ToString);
            }
            if (content.Contains("SecurityPolicyConfigurationWafSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationWafSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("WafSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).WafSecurityPolicyId = (string) content.GetValueForProperty("WafSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).WafSecurityPolicyId, global::System.Convert.ToString);
            }
            if (content.Contains("IPAccessRuleSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).IPAccessRuleSecurityPolicyId = (string) content.GetValueForProperty("IPAccessRuleSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).IPAccessRuleSecurityPolicyId, global::System.Convert.ToString);
            }
            AfterDeserializeDictionary(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        internal TrafficControllerProperties(global::System.Management.Automation.PSObject content)
        {
            bool returnNow = false;
            BeforeDeserializePSObject(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("SecurityPolicyConfiguration"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfiguration = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations) content.GetValueForProperty("SecurityPolicyConfiguration",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfiguration, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurationsTypeConverter.ConvertFrom);
            }
            if (content.Contains("ConfigurationEndpoint"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ConfigurationEndpoint = (System.Collections.Generic.List<string>) content.GetValueForProperty("ConfigurationEndpoint",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ConfigurationEndpoint, __y => TypeConverterExtensions.SelectToList<string>(__y, global::System.Convert.ToString));
            }
            if (content.Contains("Frontend"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Frontend = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("Frontend",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Frontend, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("Association"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Association = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("Association",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).Association, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("SecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicy = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("SecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicy, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("PrivateEndpointConnection"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).PrivateEndpointConnection = (System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>) content.GetValueForProperty("PrivateEndpointConnection",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).PrivateEndpointConnection, __y => TypeConverterExtensions.SelectToList<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId>(__y, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ResourceIdTypeConverter.ConvertFrom));
            }
            if (content.Contains("ProvisioningState"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ProvisioningState = (string) content.GetValueForProperty("ProvisioningState",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).ProvisioningState, global::System.Convert.ToString);
            }
            if (content.Contains("SecurityPolicyConfigurationWafSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationWafSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("WafSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).WafSecurityPolicyId = (string) content.GetValueForProperty("WafSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).WafSecurityPolicyId, global::System.Convert.ToString);
            }
            if (content.Contains("IPAccessRuleSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).IPAccessRuleSecurityPolicyId = (string) content.GetValueForProperty("IPAccessRuleSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerPropertiesInternal)this).IPAccessRuleSecurityPolicyId, global::System.Convert.ToString);
            }
            AfterDeserializePSObject(content);
        }
    }
    /// Traffic Controller Properties.
    [System.ComponentModel.TypeConverter(typeof(TrafficControllerPropertiesTypeConverter))]
    public partial interface ITrafficControllerProperties

    {

    }
}