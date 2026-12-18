// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>
    /// Response containing the status and details of the current or most recent redundancy conversion.
    /// </summary>
    public partial class RedundancyConversionStatusResponse :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponse,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal
    {

        /// <summary>Detailed information about why the redundancy conversion failed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string ConversionFailedDetailedReason { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionFailedDetailedReason; }

        /// <summary>The reason the redundancy conversion failed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string ConversionFailedReason { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionFailedReason; }

        /// <summary>The current status of the redundancy conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string ConversionStatus { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionStatus; }

        /// <summary>Internal Acessors for ConversionFailedDetailedReason</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal.ConversionFailedDetailedReason { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionFailedDetailedReason; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionFailedDetailedReason = value ?? null; }

        /// <summary>Internal Acessors for ConversionFailedReason</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal.ConversionFailedReason { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionFailedReason; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionFailedReason = value ?? null; }

        /// <summary>Internal Acessors for ConversionStatus</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal.ConversionStatus { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionStatus; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).ConversionStatus = value ?? null; }

        /// <summary>Internal Acessors for Property</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal.Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusOutput()); set { {_property = value;} } }

        /// <summary>Internal Acessors for TargetRedundancy</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusResponseInternal.TargetRedundancy { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).TargetRedundancy; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).TargetRedundancy = value ?? null; }

        /// <summary>Backing field for <see cref="Property" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput _property;

        /// <summary>Properties containing the redundancy conversion status output.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.RedundancyConversionStatusOutput()); set => this._property = value; }

        /// <summary>The target redundancy requested for the redundancy conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string TargetRedundancy { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal)Property).TargetRedundancy; }

        /// <summary>Creates an new <see cref="RedundancyConversionStatusResponse" /> instance.</summary>
        public RedundancyConversionStatusResponse()
        {

        }
    }
    /// Response containing the status and details of the current or most recent redundancy conversion.
    public partial interface IRedundancyConversionStatusResponse :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
        /// <summary>Detailed information about why the redundancy conversion failed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Detailed information about why the redundancy conversion failed.",
        SerializedName = @"conversionFailedDetailedReason",
        PossibleTypes = new [] { typeof(string) })]
        string ConversionFailedDetailedReason { get;  }
        /// <summary>The reason the redundancy conversion failed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The reason the redundancy conversion failed.",
        SerializedName = @"conversionFailedReason",
        PossibleTypes = new [] { typeof(string) })]
        string ConversionFailedReason { get;  }
        /// <summary>The current status of the redundancy conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The current status of the redundancy conversion.",
        SerializedName = @"conversionStatus",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SubmittedForConversion", "InProgress", "Complete", "Failed")]
        string ConversionStatus { get;  }
        /// <summary>The target redundancy requested for the redundancy conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The target redundancy requested for the redundancy conversion.",
        SerializedName = @"targetRedundancy",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string TargetRedundancy { get;  }

    }
    /// Response containing the status and details of the current or most recent redundancy conversion.
    internal partial interface IRedundancyConversionStatusResponseInternal

    {
        /// <summary>Detailed information about why the redundancy conversion failed.</summary>
        string ConversionFailedDetailedReason { get; set; }
        /// <summary>The reason the redundancy conversion failed.</summary>
        string ConversionFailedReason { get; set; }
        /// <summary>The current status of the redundancy conversion.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SubmittedForConversion", "InProgress", "Complete", "Failed")]
        string ConversionStatus { get; set; }
        /// <summary>Properties containing the redundancy conversion status output.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput Property { get; set; }
        /// <summary>The target redundancy requested for the redundancy conversion.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string TargetRedundancy { get; set; }

    }
}