// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Web Application Firewall Security Policy</summary>
    public partial class WafSecurityPolicy :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicy,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IWafSecurityPolicyInternal
    {

        /// <summary>Backing field for <see cref="Id" /> property.</summary>
        private string _id;

        /// <summary>Resource ID of the Waf Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string Id { get => this._id; set => this._id = value; }

        /// <summary>Creates an new <see cref="WafSecurityPolicy" /> instance.</summary>
        public WafSecurityPolicy()
        {

        }
    }
    /// Web Application Firewall Security Policy
    public partial interface IWafSecurityPolicy :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Resource ID of the Waf Security Policy</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Resource ID of the Waf Security Policy",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string Id { get; set; }

    }
    /// Web Application Firewall Security Policy
    internal partial interface IWafSecurityPolicyInternal

    {
        /// <summary>Resource ID of the Waf Security Policy</summary>
        string Id { get; set; }

    }
}