// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>Request structure for the file share limits API.</summary>
    public partial class FileShareLimitsRequest :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareLimitsRequest,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareLimitsRequestInternal
    {

        /// <summary>The storage media tier. Defaults to SSD.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string MediaTier { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal)Property).MediaTier; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal)Property).MediaTier = value ?? null; }

        /// <summary>Internal Acessors for Property</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInput Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareLimitsRequestInternal.Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareOfferInput()); set { {_property = value;} } }

        /// <summary>Backing field for <see cref="Property" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInput _property;

        /// <summary>Properties used to select the file share offer.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInput Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.FileShareOfferInput()); set => this._property = value; }

        /// <summary>The file sharing protocol. Defaults to NFS.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string Protocol { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal)Property).Protocol; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal)Property).Protocol = value ?? null; }

        /// <summary>The scale mode. Defaults to Compatibility.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string ScaleMode { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal)Property).ScaleMode; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInputInternal)Property).ScaleMode = value ?? null; }

        /// <summary>Creates an new <see cref="FileShareLimitsRequest" /> instance.</summary>
        public FileShareLimitsRequest()
        {

        }
    }
    /// Request structure for the file share limits API.
    public partial interface IFileShareLimitsRequest :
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
    /// Request structure for the file share limits API.
    internal partial interface IFileShareLimitsRequestInternal

    {
        /// <summary>The storage media tier. Defaults to SSD.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("SSD", "HDD")]
        string MediaTier { get; set; }
        /// <summary>Properties used to select the file share offer.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IFileShareOfferInput Property { get; set; }
        /// <summary>The file sharing protocol. Defaults to NFS.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("NFS")]
        string Protocol { get; set; }
        /// <summary>The scale mode. Defaults to Compatibility.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Compatibility", "Scale")]
        string ScaleMode { get; set; }

    }
}