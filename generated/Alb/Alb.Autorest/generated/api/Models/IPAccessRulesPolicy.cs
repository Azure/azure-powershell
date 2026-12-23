// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Ip Access Policy</summary>
    public partial class IPAccessRulesPolicy :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicy,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRulesPolicyInternal
    {

        /// <summary>Backing field for <see cref="Rule" /> property.</summary>
        private System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> _rule;

        /// <summary>Ip Access Policy Rules List</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> Rule { get => this._rule; set => this._rule = value; }

        /// <summary>Creates an new <see cref="IPAccessRulesPolicy" /> instance.</summary>
        public IPAccessRulesPolicy()
        {

        }
    }
    /// Ip Access Policy
    public partial interface IIPAccessRulesPolicy :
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
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> Rule { get; set; }

    }
    /// Ip Access Policy
    internal partial interface IIPAccessRulesPolicyInternal

    {
        /// <summary>Ip Access Policy Rules List</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule> Rule { get; set; }

    }
}