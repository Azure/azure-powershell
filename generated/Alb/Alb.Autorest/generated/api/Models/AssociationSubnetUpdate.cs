// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Association Subnet.</summary>
    public partial class AssociationSubnetUpdate :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdate,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdateInternal
    {

        /// <summary>Backing field for <see cref="Id" /> property.</summary>
        private string _id;

        /// <summary>Association ID.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string Id { get => this._id; set => this._id = value; }

        /// <summary>Creates an new <see cref="AssociationSubnetUpdate" /> instance.</summary>
        public AssociationSubnetUpdate()
        {

        }
    }
    /// Association Subnet.
    public partial interface IAssociationSubnetUpdate :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Association ID.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Association ID.",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string Id { get; set; }

    }
    /// Association Subnet.
    internal partial interface IAssociationSubnetUpdateInternal

    {
        /// <summary>Association ID.</summary>
        string Id { get; set; }

    }
}