// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Resource tags.</summary>
    public partial class AssociationUpdateTags :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationUpdateTags,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationUpdateTagsInternal
    {

        /// <summary>Creates an new <see cref="AssociationUpdateTags" /> instance.</summary>
        public AssociationUpdateTags()
        {

        }
    }
    /// Resource tags.
    public partial interface IAssociationUpdateTags :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IAssociativeArray<string>
    {

    }
    /// Resource tags.
    internal partial interface IAssociationUpdateTagsInternal

    {

    }
}