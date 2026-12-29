// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>The updatable properties of the Association.</summary>
    public partial class AssociationUpdateProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationUpdateProperties,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationUpdatePropertiesInternal
    {

        /// <summary>Backing field for <see cref="AssociationType" /> property.</summary>
        private string _associationType;

        /// <summary>Association Type</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string AssociationType { get => this._associationType; set => this._associationType = value; }

        /// <summary>Internal Acessors for Subnet</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdate Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationUpdatePropertiesInternal.Subnet { get => (this._subnet = this._subnet ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AssociationSubnetUpdate()); set { {_subnet = value;} } }

        /// <summary>Backing field for <see cref="Subnet" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdate _subnet;

        /// <summary>Association Subnet</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdate Subnet { get => (this._subnet = this._subnet ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AssociationSubnetUpdate()); set => this._subnet = value; }

        /// <summary>Association ID.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string SubnetId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdateInternal)Subnet).Id; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdateInternal)Subnet).Id = value ?? null; }

        /// <summary>Creates an new <see cref="AssociationUpdateProperties" /> instance.</summary>
        public AssociationUpdateProperties()
        {

        }
    }
    /// The updatable properties of the Association.
    public partial interface IAssociationUpdateProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Association Type</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Association Type",
        SerializedName = @"associationType",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("subnets")]
        string AssociationType { get; set; }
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
        string SubnetId { get; set; }

    }
    /// The updatable properties of the Association.
    internal partial interface IAssociationUpdatePropertiesInternal

    {
        /// <summary>Association Type</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("subnets")]
        string AssociationType { get; set; }
        /// <summary>Association Subnet</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetUpdate Subnet { get; set; }
        /// <summary>Association ID.</summary>
        string SubnetId { get; set; }

    }
}