// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>SecurityPolicy Properties.</summary>
    public partial class SecurityPolicyProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyProperties,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyPropertiesInternal
    {

        /// <summary>Ip Access Policy Rules List</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> IPAccessRulePolicyRule { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicyInternal)IPAccessRulesPolicy).Rule; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicyInternal)IPAccessRulesPolicy).Rule = value ?? null /* arrayOf */; }

        /// <summary>Backing field for <see cref="IPAccessRulesPolicy" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicy _iPAccessRulesPolicy;

        /// <summary>
        /// Ip Access Policy of the Traffic Controller Security Policy. Single Security Policy can have only one policy type set.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicy IPAccessRulesPolicy { get => (this._iPAccessRulesPolicy = this._iPAccessRulesPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesPolicy()); set => this._iPAccessRulesPolicy = value; }

        /// <summary>Internal Acessors for IPAccessRulesPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyPropertiesInternal.IPAccessRulesPolicy { get => (this._iPAccessRulesPolicy = this._iPAccessRulesPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPAccessRulesPolicy()); set { {_iPAccessRulesPolicy = value;} } }

        /// <summary>Internal Acessors for PolicyType</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyPropertiesInternal.PolicyType { get => this._policyType; set { {_policyType = value;} } }

        /// <summary>Internal Acessors for ProvisioningState</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyPropertiesInternal.ProvisioningState { get => this._provisioningState; set { {_provisioningState = value;} } }

        /// <summary>Internal Acessors for WafPolicy</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafPolicy Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyPropertiesInternal.WafPolicy { get => (this._wafPolicy = this._wafPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafPolicy()); set { {_wafPolicy = value;} } }

        /// <summary>Backing field for <see cref="PolicyType" /> property.</summary>
        private string _policyType;

        /// <summary>Type of the Traffic Controller Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string PolicyType { get => this._policyType; }

        /// <summary>Backing field for <see cref="ProvisioningState" /> property.</summary>
        private string _provisioningState;

        /// <summary>Provisioning State of Traffic Controller SecurityPolicy Resource</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string ProvisioningState { get => this._provisioningState; }

        /// <summary>Backing field for <see cref="WafPolicy" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafPolicy _wafPolicy;

        /// <summary>
        /// Web Application Firewall Policy of the Traffic Controller Security Policy. Single Security Policy can have only one policy
        /// type set.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafPolicy WafPolicy { get => (this._wafPolicy = this._wafPolicy ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.WafPolicy()); set => this._wafPolicy = value; }

        /// <summary>Resource ID of the WAF</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string WafPolicyId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafPolicyInternal)WafPolicy).Id; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafPolicyInternal)WafPolicy).Id = value ?? null; }

        /// <summary>Creates an new <see cref="SecurityPolicyProperties" /> instance.</summary>
        public SecurityPolicyProperties()
        {

        }
    }
    /// SecurityPolicy Properties.
    public partial interface ISecurityPolicyProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Ip Access Policy Rules List</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Ip Access Policy Rules List",
        SerializedName = @"rules",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule) })]
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> IPAccessRulePolicyRule { get; set; }
        /// <summary>Type of the Traffic Controller Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Type of the Traffic Controller Security Policy",
        SerializedName = @"policyType",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("waf", "ipAccessRules")]
        string PolicyType { get;  }
        /// <summary>Provisioning State of Traffic Controller SecurityPolicy Resource</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Provisioning State of Traffic Controller SecurityPolicy Resource",
        SerializedName = @"provisioningState",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("Provisioning", "Updating", "Deleting", "Accepted", "Succeeded", "Failed", "Canceled")]
        string ProvisioningState { get;  }
        /// <summary>Resource ID of the WAF</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Resource ID of the WAF",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string WafPolicyId { get; set; }

    }
    /// SecurityPolicy Properties.
    internal partial interface ISecurityPolicyPropertiesInternal

    {
        /// <summary>Ip Access Policy Rules List</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> IPAccessRulePolicyRule { get; set; }
        /// <summary>
        /// Ip Access Policy of the Traffic Controller Security Policy. Single Security Policy can have only one policy type set.
        /// </summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicy IPAccessRulesPolicy { get; set; }
        /// <summary>Type of the Traffic Controller Security Policy</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("waf", "ipAccessRules")]
        string PolicyType { get; set; }
        /// <summary>Provisioning State of Traffic Controller SecurityPolicy Resource</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("Provisioning", "Updating", "Deleting", "Accepted", "Succeeded", "Failed", "Canceled")]
        string ProvisioningState { get; set; }
        /// <summary>
        /// Web Application Firewall Policy of the Traffic Controller Security Policy. Single Security Policy can have only one policy
        /// type set.
        /// </summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafPolicy WafPolicy { get; set; }
        /// <summary>Resource ID of the WAF</summary>
        string WafPolicyId { get; set; }

    }
}