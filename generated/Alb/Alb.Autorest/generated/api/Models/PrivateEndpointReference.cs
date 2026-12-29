// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Reference to a private endpoint resource.</summary>
    public partial class PrivateEndpointReference :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPrivateEndpointReference,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPrivateEndpointReferenceInternal
    {

        /// <summary>Backing field for <see cref="Id" /> property.</summary>
        private string _id;

        /// <summary>Resource ID of the private endpoint.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string Id { get => this._id; }

        /// <summary>Internal Acessors for Id</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IPrivateEndpointReferenceInternal.Id { get => this._id; set { {_id = value;} } }

        /// <summary>Creates an new <see cref="PrivateEndpointReference" /> instance.</summary>
        public PrivateEndpointReference()
        {

        }
    }
    /// Reference to a private endpoint resource.
    public partial interface IPrivateEndpointReference :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Resource ID of the private endpoint.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Resource ID of the private endpoint.",
        SerializedName = @"id",
        PossibleTypes = new [] { typeof(string) })]
        string Id { get;  }

    }
    /// Reference to a private endpoint resource.
    internal partial interface IPrivateEndpointReferenceInternal

    {
        /// <summary>Resource ID of the private endpoint.</summary>
        string Id { get; set; }

    }
}