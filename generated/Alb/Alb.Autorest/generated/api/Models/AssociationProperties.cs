// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Association Properties.</summary>
    public partial class AssociationProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationProperties,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationPropertiesInternal
    {

        /// <summary>Backing field for <see cref="AssociationType" /> property.</summary>
        private string _associationType= @"subnets";

        /// <summary>Association Type</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string AssociationType { get => this._associationType; }

        /// <summary>Internal Acessors for AssociationType</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationPropertiesInternal.AssociationType { get => this._associationType; set { {_associationType = value;} } }

        /// <summary>Internal Acessors for ProvisioningState</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationPropertiesInternal.ProvisioningState { get => this._provisioningState; set { {_provisioningState = value;} } }

        /// <summary>Internal Acessors for Subnet</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnet Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationPropertiesInternal.Subnet { get => (this._subnet = this._subnet ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AssociationSubnet()); set { {_subnet = value;} } }

        /// <summary>Backing field for <see cref="ProvisioningState" /> property.</summary>
        private string _provisioningState;

        /// <summary>Provisioning State of Traffic Controller Association Resource</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string ProvisioningState { get => this._provisioningState; }

        /// <summary>Backing field for <see cref="Subnet" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnet _subnet;

        /// <summary>Association Subnet</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnet Subnet { get => (this._subnet = this._subnet ?? new Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.AssociationSubnet()); set => this._subnet = value; }

        /// <summary>Association ID.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Inlined)]
        public string SubnetId { get => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetInternal)Subnet).Id; set => ((Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnetInternal)Subnet).Id = value ?? null; }

        /// <summary>Creates an new <see cref="AssociationProperties" /> instance.</summary>
        public AssociationProperties()
        {

        }
    }
    /// Association Properties.
    public partial interface IAssociationProperties :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Association Type</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = true,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Association Type",
        SerializedName = @"associationType",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("subnets")]
        string AssociationType { get;  }
        /// <summary>Provisioning State of Traffic Controller Association Resource</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Provisioning State of Traffic Controller Association Resource",
        SerializedName = @"provisioningState",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("Provisioning", "Updating", "Deleting", "Accepted", "Succeeded", "Failed", "Canceled")]
        string ProvisioningState { get;  }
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
    /// Association Properties.
    internal partial interface IAssociationPropertiesInternal

    {
        /// <summary>Association Type</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("subnets")]
        string AssociationType { get; set; }
        /// <summary>Provisioning State of Traffic Controller Association Resource</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("Provisioning", "Updating", "Deleting", "Accepted", "Succeeded", "Failed", "Canceled")]
        string ProvisioningState { get; set; }
        /// <summary>Association Subnet</summary>
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IAssociationSubnet Subnet { get; set; }
        /// <summary>Association ID.</summary>
        string SubnetId { get; set; }

    }
}