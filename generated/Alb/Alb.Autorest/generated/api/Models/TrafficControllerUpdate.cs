// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>The type used for update operations of the TrafficController.</summary>
    public partial class TrafficControllerUpdate :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdate,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateInternal
    {

        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string IPAccessRuleSecurityPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).IPAccessRuleSecurityPolicyId; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).IPAccessRuleSecurityPolicyId = value ?? null; }

        /// <summary>Internal Acessors for Property</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateProperties Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateInternal.Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerUpdateProperties()); set { {_property = value;} } }

        /// <summary>Internal Acessors for SecurityPolicyConfiguration</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateInternal.SecurityPolicyConfiguration { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).SecurityPolicyConfiguration; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).SecurityPolicyConfiguration = value ?? null /* model class */; }

        /// <summary>Internal Acessors for SecurityPolicyConfigurationIPAccessRulesSecurityPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateInternal.SecurityPolicyConfigurationIPAccessRulesSecurityPolicy { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).SecurityPolicyConfigurationIPAccessRulesSecurityPolicy = value ?? null /* model class */; }

        /// <summary>Internal Acessors for SecurityPolicyConfigurationWafSecurityPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateInternal.SecurityPolicyConfigurationWafSecurityPolicy { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).SecurityPolicyConfigurationWafSecurityPolicy; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).SecurityPolicyConfigurationWafSecurityPolicy = value ?? null /* model class */; }

        /// <summary>Backing field for <see cref="Property" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateProperties _property;

        /// <summary>The resource-specific properties for this resource.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateProperties Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerUpdateProperties()); set => this._property = value; }

        /// <summary>Backing field for <see cref="Tag" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateTags _tag;

        /// <summary>Resource tags.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateTags Tag { get => (this._tag = this._tag ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.TrafficControllerUpdateTags()); set => this._tag = value; }

        /// <summary>Resource ID of the Waf Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string WafSecurityPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).WafSecurityPolicyId; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal)Property).WafSecurityPolicyId = value ?? null; }

        /// <summary>Creates an new <see cref="TrafficControllerUpdate" /> instance.</summary>
        public TrafficControllerUpdate()
        {

        }
    }
    /// The type used for update operations of the TrafficController.
    public partial interface ITrafficControllerUpdate :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Resource ID of the Ip Access Rules Security Policy",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string IPAccessRuleSecurityPolicyId { get; set; }
        /// <summary>Resource tags.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Resource tags.",
        SerializedName = @"tags",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateTags) })]
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateTags Tag { get; set; }
        /// <summary>Resource ID of the Waf Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Resource ID of the Waf Security Policy",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string WafSecurityPolicyId { get; set; }

    }
    /// The type used for update operations of the TrafficController.
    internal partial interface ITrafficControllerUpdateInternal

    {
        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        string IPAccessRuleSecurityPolicyId { get; set; }
        /// <summary>The resource-specific properties for this resource.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateProperties Property { get; set; }
        /// <summary>Security Policy Configuration</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations SecurityPolicyConfiguration { get; set; }
        /// <summary>Contains reference to a IpAccessRules-type security policy.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy SecurityPolicyConfigurationIPAccessRulesSecurityPolicy { get; set; }
        /// <summary>Contains reference to a WAF-type security policy.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy SecurityPolicyConfigurationWafSecurityPolicy { get; set; }
        /// <summary>Resource tags.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateTags Tag { get; set; }
        /// <summary>Resource ID of the Waf Security Policy</summary>
        string WafSecurityPolicyId { get; set; }

    }
}