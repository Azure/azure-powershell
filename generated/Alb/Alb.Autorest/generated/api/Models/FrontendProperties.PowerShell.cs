// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.PowerShell;

    /// <summary>Frontend Properties.</summary>
    [System.ComponentModel.TypeConverter(typeof(FrontendPropertiesTypeConverter))]
    public partial class FrontendProperties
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
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.FrontendProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendProperties" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendProperties DeserializeFromDictionary(global::System.Collections.IDictionary content)
        {
            return new FrontendProperties(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.FrontendProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        /// <returns>
        /// an instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendProperties" />.
        /// </returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendProperties DeserializeFromPSObject(global::System.Management.Automation.PSObject content)
        {
            return new FrontendProperties(content);
        }

        /// <summary>
        /// Creates a new instance of <see cref="FrontendProperties" />, deserializing the content from a json string.
        /// </summary>
        /// <param name="jsonText">a string containing a JSON serialized instance of this model.</param>
        /// <returns>an instance of the <see cref="FrontendProperties" /> model class.</returns>
        public static Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendProperties FromJsonString(string jsonText) => FromJson(Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Json.JsonNode.Parse(jsonText));

        /// <summary>
        /// Deserializes a <see cref="global::System.Collections.IDictionary" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.FrontendProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Collections.IDictionary content that should be used.</param>
        internal FrontendProperties(global::System.Collections.IDictionary content)
        {
            bool returnNow = false;
            BeforeDeserializeDictionary(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("Association"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Association = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendAssociation) content.GetValueForProperty("Association",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Association, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.FrontendAssociationTypeConverter.ConvertFrom);
            }
            if (content.Contains("SecurityPolicyConfiguration"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfiguration = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations) content.GetValueForProperty("SecurityPolicyConfiguration",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfiguration, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurationsTypeConverter.ConvertFrom);
            }
            if (content.Contains("Fqdn"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Fqdn = (string) content.GetValueForProperty("Fqdn",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Fqdn, global::System.Convert.ToString);
            }
            if (content.Contains("PublicNetworkAccess"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).PublicNetworkAccess = (string) content.GetValueForProperty("PublicNetworkAccess",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).PublicNetworkAccess, global::System.Convert.ToString);
            }
            if (content.Contains("ProvisioningState"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).ProvisioningState = (string) content.GetValueForProperty("ProvisioningState",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).ProvisioningState, global::System.Convert.ToString);
            }
            if (content.Contains("AssociationId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).AssociationId = (string) content.GetValueForProperty("AssociationId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).AssociationId, global::System.Convert.ToString);
            }
            if (content.Contains("SecurityPolicyConfigurationWafSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationWafSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("WafSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).WafSecurityPolicyId = (string) content.GetValueForProperty("WafSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).WafSecurityPolicyId, global::System.Convert.ToString);
            }
            if (content.Contains("IPAccessRuleSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).IPAccessRuleSecurityPolicyId = (string) content.GetValueForProperty("IPAccessRuleSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).IPAccessRuleSecurityPolicyId, global::System.Convert.ToString);
            }
            AfterDeserializeDictionary(content);
        }

        /// <summary>
        /// Deserializes a <see cref="global::System.Management.Automation.PSObject" /> into a new instance of <see cref="Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.FrontendProperties"
        /// />.
        /// </summary>
        /// <param name="content">The global::System.Management.Automation.PSObject content that should be used.</param>
        internal FrontendProperties(global::System.Management.Automation.PSObject content)
        {
            bool returnNow = false;
            BeforeDeserializePSObject(content, ref returnNow);
            if (returnNow)
            {
                return;
            }
            // actually deserialize
            if (content.Contains("Association"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Association = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendAssociation) content.GetValueForProperty("Association",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Association, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.FrontendAssociationTypeConverter.ConvertFrom);
            }
            if (content.Contains("SecurityPolicyConfiguration"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfiguration = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations) content.GetValueForProperty("SecurityPolicyConfiguration",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfiguration, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurationsTypeConverter.ConvertFrom);
            }
            if (content.Contains("Fqdn"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Fqdn = (string) content.GetValueForProperty("Fqdn",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).Fqdn, global::System.Convert.ToString);
            }
            if (content.Contains("PublicNetworkAccess"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).PublicNetworkAccess = (string) content.GetValueForProperty("PublicNetworkAccess",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).PublicNetworkAccess, global::System.Convert.ToString);
            }
            if (content.Contains("ProvisioningState"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).ProvisioningState = (string) content.GetValueForProperty("ProvisioningState",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).ProvisioningState, global::System.Convert.ToString);
            }
            if (content.Contains("AssociationId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).AssociationId = (string) content.GetValueForProperty("AssociationId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).AssociationId, global::System.Convert.ToString);
            }
            if (content.Contains("SecurityPolicyConfigurationWafSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationWafSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationWafSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy = (Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy) content.GetValueForProperty("SecurityPolicyConfigurationIPAccessRulesSecurityPolicy",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy, Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesSecurityPolicyTypeConverter.ConvertFrom);
            }
            if (content.Contains("WafSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).WafSecurityPolicyId = (string) content.GetValueForProperty("WafSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).WafSecurityPolicyId, global::System.Convert.ToString);
            }
            if (content.Contains("IPAccessRuleSecurityPolicyId"))
            {
                ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).IPAccessRuleSecurityPolicyId = (string) content.GetValueForProperty("IPAccessRuleSecurityPolicyId",((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IFrontendPropertiesInternal)this).IPAccessRuleSecurityPolicyId, global::System.Convert.ToString);
            }
            AfterDeserializePSObject(content);
        }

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
    /// Frontend Properties.
    [System.ComponentModel.TypeConverter(typeof(FrontendPropertiesTypeConverter))]
    public partial interface IFrontendProperties

    {

    }
}