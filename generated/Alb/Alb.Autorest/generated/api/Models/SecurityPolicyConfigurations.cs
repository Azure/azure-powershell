// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>SecurityPolicyConfigurations Subresource of Traffic Controller.</summary>
    public partial class SecurityPolicyConfigurations :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurations,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal
    {

        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string IPAccessRuleSecurityPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicyInternal)IPAccessRulesSecurityPolicy).Id; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicyInternal)IPAccessRulesSecurityPolicy).Id = value ?? null; }

        /// <summary>Backing field for <see cref="IPAccessRulesSecurityPolicy" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy _iPAccessRulesSecurityPolicy;

        /// <summary>Contains reference to a IpAccessRules-type security policy.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy IPAccessRulesSecurityPolicy { get => (this._iPAccessRulesSecurityPolicy = this._iPAccessRulesSecurityPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesSecurityPolicy()); set => this._iPAccessRulesSecurityPolicy = value; }

        /// <summary>Internal Acessors for IPAccessRulesSecurityPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal.IPAccessRulesSecurityPolicy { get => (this._iPAccessRulesSecurityPolicy = this._iPAccessRulesSecurityPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesSecurityPolicy()); set { {_iPAccessRulesSecurityPolicy = value;} } }

        /// <summary>Internal Acessors for WafSecurityPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyConfigurationsInternal.WafSecurityPolicy { get => (this._wafSecurityPolicy = this._wafSecurityPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafSecurityPolicy()); set { {_wafSecurityPolicy = value;} } }

        /// <summary>Backing field for <see cref="WafSecurityPolicy" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy _wafSecurityPolicy;

        /// <summary>Contains reference to a WAF-type security policy.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy WafSecurityPolicy { get => (this._wafSecurityPolicy = this._wafSecurityPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafSecurityPolicy()); set => this._wafSecurityPolicy = value; }

        /// <summary>Resource ID of the Waf Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string WafSecurityPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicyInternal)WafSecurityPolicy).Id; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicyInternal)WafSecurityPolicy).Id = value ?? null; }

        /// <summary>Creates an new <see cref="SecurityPolicyConfigurations" /> instance.</summary>
        public SecurityPolicyConfigurations()
        {

        }
    }
    /// SecurityPolicyConfigurations Subresource of Traffic Controller.
    public partial interface ISecurityPolicyConfigurations :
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
    /// SecurityPolicyConfigurations Subresource of Traffic Controller.
    internal partial interface ISecurityPolicyConfigurationsInternal

    {
        /// <summary>Resource ID of the Ip Access Rules Security Policy</summary>
        string IPAccessRuleSecurityPolicyId { get; set; }
        /// <summary>Contains reference to a IpAccessRules-type security policy.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesSecurityPolicy IPAccessRulesSecurityPolicy { get; set; }
        /// <summary>Contains reference to a WAF-type security policy.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy WafSecurityPolicy { get; set; }
        /// <summary>Resource ID of the Waf Security Policy</summary>
        string WafSecurityPolicyId { get; set; }

    }
}