// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Resource ID definition used by parent to reference child resources.</summary>
    public partial class ResourceId :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceId,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IResourceIdInternal
    {

        /// <summary>Backing field for <see cref="Id" /> property.</summary>
        private string _id;

        /// <summary>Resource ID of child resource.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string Id { get => this._id; set => this._id = value; }

        /// <summary>Creates an new <see cref="ResourceId" /> instance.</summary>
        public ResourceId()
        {

        }
    }
    /// Resource ID definition used by parent to reference child resources.
    public partial interface IResourceId :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Resource ID of child resource.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Resource ID of child resource.",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string Id { get; set; }

    }
    /// Resource ID definition used by parent to reference child resources.
    internal partial interface IResourceIdInternal

    {
        /// <summary>Resource ID of child resource.</summary>
        string Id { get; set; }

    }
}