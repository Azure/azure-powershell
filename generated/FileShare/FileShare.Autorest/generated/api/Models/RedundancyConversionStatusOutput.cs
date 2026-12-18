// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>The status and details of the current or most recent redundancy conversion.</summary>
    public partial class RedundancyConversionStatusOutput :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutput,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal
    {

        /// <summary>Backing field for <see cref="ConversionFailedDetailedReason" /> property.</summary>
        private string _conversionFailedDetailedReason;

        /// <summary>Detailed information about why the redundancy conversion failed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string ConversionFailedDetailedReason { get => this._conversionFailedDetailedReason; }

        /// <summary>Backing field for <see cref="ConversionFailedReason" /> property.</summary>
        private string _conversionFailedReason;

        /// <summary>The reason the redundancy conversion failed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string ConversionFailedReason { get => this._conversionFailedReason; }

        /// <summary>Backing field for <see cref="ConversionStatus" /> property.</summary>
        private string _conversionStatus;

        /// <summary>The current status of the redundancy conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string ConversionStatus { get => this._conversionStatus; }

        /// <summary>Internal Acessors for ConversionFailedDetailedReason</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal.ConversionFailedDetailedReason { get => this._conversionFailedDetailedReason; set { {_conversionFailedDetailedReason = value;} } }

        /// <summary>Internal Acessors for ConversionFailedReason</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal.ConversionFailedReason { get => this._conversionFailedReason; set { {_conversionFailedReason = value;} } }

        /// <summary>Internal Acessors for ConversionStatus</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal.ConversionStatus { get => this._conversionStatus; set { {_conversionStatus = value;} } }

        /// <summary>Internal Acessors for TargetRedundancy</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IRedundancyConversionStatusOutputInternal.TargetRedundancy { get => this._targetRedundancy; set { {_targetRedundancy = value;} } }

        /// <summary>Backing field for <see cref="TargetRedundancy" /> property.</summary>
        private string _targetRedundancy;

        /// <summary>The target redundancy requested for the redundancy conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string TargetRedundancy { get => this._targetRedundancy; }

        /// <summary>Creates an new <see cref="RedundancyConversionStatusOutput" /> instance.</summary>
        public RedundancyConversionStatusOutput()
        {

        }
    }
    /// The status and details of the current or most recent redundancy conversion.
    public partial interface IRedundancyConversionStatusOutput :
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
    /// The status and details of the current or most recent redundancy conversion.
    internal partial interface IRedundancyConversionStatusOutputInternal

    {
        /// <summary>Detailed information about why the redundancy conversion failed.</summary>
        string ConversionFailedDetailedReason { get; set; }
        /// <summary>The reason the redundancy conversion failed.</summary>
        string ConversionFailedReason { get; set; }
        /// <summary>The current status of the redundancy conversion.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SubmittedForConversion", "InProgress", "Complete", "Failed")]
        string ConversionStatus { get; set; }
        /// <summary>The target redundancy requested for the redundancy conversion.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string TargetRedundancy { get; set; }

    }
}