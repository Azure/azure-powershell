// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>File share offer dimensions.</summary>
    public partial class FileShareOfferInput :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInput,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal
    {

        /// <summary>Backing field for <see cref="MediaTier" /> property.</summary>
        private string _mediaTier;

        /// <summary>The storage media tier. Defaults to SSD.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string MediaTier { get => this._mediaTier; set => this._mediaTier = value; }

        /// <summary>Backing field for <see cref="Protocol" /> property.</summary>
        private string _protocol;

        /// <summary>The file sharing protocol. Defaults to NFS.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string Protocol { get => this._protocol; set => this._protocol = value; }

        /// <summary>Backing field for <see cref="ScaleMode" /> property.</summary>
        private string _scaleMode;

        /// <summary>The scale mode. Defaults to Compatibility.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string ScaleMode { get => this._scaleMode; set => this._scaleMode = value; }

        /// <summary>Creates an new <see cref="FileShareOfferInput" /> instance.</summary>
        public FileShareOfferInput()
        {

        }
    }
    /// File share offer dimensions.
    public partial interface IFileShareOfferInput :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
        /// <summary>The storage media tier. Defaults to SSD.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The storage media tier. Defaults to SSD.",
        SerializedName = @"mediaTier",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SSD", "HDD")]
        string MediaTier { get; set; }
        /// <summary>The file sharing protocol. Defaults to NFS.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The file sharing protocol. Defaults to NFS.",
        SerializedName = @"protocol",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NFS")]
        string Protocol { get; set; }
        /// <summary>The scale mode. Defaults to Compatibility.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The scale mode. Defaults to Compatibility.",
        SerializedName = @"scaleMode",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Compatibility", "Scale")]
        string ScaleMode { get; set; }

    }
    /// File share offer dimensions.
    internal partial interface IFileShareOfferInputInternal

    {
        /// <summary>The storage media tier. Defaults to SSD.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SSD", "HDD")]
        string MediaTier { get; set; }
        /// <summary>The file sharing protocol. Defaults to NFS.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NFS")]
        string Protocol { get; set; }
        /// <summary>The scale mode. Defaults to Compatibility.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Compatibility", "Scale")]
        string ScaleMode { get; set; }

    }
}