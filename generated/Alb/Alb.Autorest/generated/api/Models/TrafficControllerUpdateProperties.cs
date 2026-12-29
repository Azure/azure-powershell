// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>The updatable properties of the TrafficController.</summary>
    public partial class TrafficControllerUpdateProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdateProperties,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal
    {

        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string IPAccessRuleSecurityPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).IPAccessRuleSecurityPolicyId; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).IPAccessRuleSecurityPolicyId = value ?? null; }

        /// <summary>Internal Acessors for SecurityPolicyConfiguration</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal.SecurityPolicyConfiguration { get => (this._securityPolicyConfiguration = this._securityPolicyConfiguration ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurations()); set { {_securityPolicyConfiguration = value;} } }

        /// <summary>Internal Acessors for SecurityPolicyConfigurationIPAccessRulesSecurityPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal.SecurityPolicyConfigurationIPAccessRulesSecurityPolicy { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).IPAccessRulesSecurityPolicy; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).IPAccessRulesSecurityPolicy = value ?? null /* model class */; }

        /// <summary>Internal Acessors for SecurityPolicyConfigurationWafSecurityPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ITrafficControllerUpdatePropertiesInternal.SecurityPolicyConfigurationWafSecurityPolicy { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).WafSecurityPolicy; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).WafSecurityPolicy = value ?? null /* model class */; }

        /// <summary>Backing field for <see cref="SecurityPolicyConfiguration" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations _securityPolicyConfiguration;

        /// <summary>Security Policy Configuration</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations SecurityPolicyConfiguration { get => (this._securityPolicyConfiguration = this._securityPolicyConfiguration ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.SecurityPolicyConfigurations()); set => this._securityPolicyConfiguration = value; }

        /// <summary>Resource ID of the Waf Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string WafSecurityPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).WafSecurityPolicyId; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal)SecurityPolicyConfiguration).WafSecurityPolicyId = value ?? null; }

        /// <summary>Creates an new <see cref="TrafficControllerUpdateProperties" /> instance.</summary>
        public TrafficControllerUpdateProperties()
        {

        }
    }
    /// The updatable properties of the TrafficController.
    public partial interface ITrafficControllerUpdateProperties :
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
    /// The updatable properties of the TrafficController.
    internal partial interface ITrafficControllerUpdatePropertiesInternal

    {
        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        string IPAccessRuleSecurityPolicyId { get; set; }
        /// <summary>Security Policy Configuration</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations SecurityPolicyConfiguration { get; set; }
        /// <summary>Contains reference to a IpAccessRules-type security policy.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy SecurityPolicyConfigurationIPAccessRulesSecurityPolicy { get; set; }
        /// <summary>Contains reference to a WAF-type security policy.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy SecurityPolicyConfigurationWafSecurityPolicy { get; set; }
        /// <summary>Resource ID of the Waf Security Policy</summary>
        string WafSecurityPolicyId { get; set; }

    }
}