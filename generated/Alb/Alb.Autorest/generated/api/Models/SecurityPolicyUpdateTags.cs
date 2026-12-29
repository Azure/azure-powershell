// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Resource tags.</summary>
    public partial class SecurityPolicyUpdateTags :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyUpdateTags,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.ISecurityPolicyUpdateTagsInternal
    {

        /// <summary>Creates an new <see cref="SecurityPolicyUpdateTags" /> instance.</summary>
        public SecurityPolicyUpdateTags()
        {

        }
    }
    /// Resource tags.
    public partial interface ISecurityPolicyUpdateTags :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IAssociativeArray<string>
    {

    }
    /// Resource tags.
    internal partial interface ISecurityPolicyUpdateTagsInternal

    {

    }
}