// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>Parameters for starting a redundancy conversion.</summary>
    public partial class StartRedundancyConversionRequest :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionRequest,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionRequestInternal
    {

        /// <summary>Internal Acessors for Property</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInput Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionRequestInternal.Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.StartRedundancyConversionInput()); set { {_property = value;} } }

        /// <summary>Backing field for <see cref="Property" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInput _property;

        /// <summary>Properties containing the redundancy conversion input.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInput Property { get => (this._property = this._property ?? new Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.StartRedundancyConversionInput()); set => this._property = value; }

        /// <summary>The requested target redundancy for the conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Inlined)]
        public string TargetRedundancy { get => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInputInternal)Property).TargetRedundancy; set => ((Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInputInternal)Property).TargetRedundancy = value ; }

        /// <summary>Creates an new <see cref="StartRedundancyConversionRequest" /> instance.</summary>
        public StartRedundancyConversionRequest()
        {

        }
    }
    /// Parameters for starting a redundancy conversion.
    public partial interface IStartRedundancyConversionRequest :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
        /// <summary>The requested target redundancy for the conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The requested target redundancy for the conversion.",
        SerializedName = @"targetRedundancy",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string TargetRedundancy { get; set; }

    }
    /// Parameters for starting a redundancy conversion.
    internal partial interface IStartRedundancyConversionRequestInternal

    {
        /// <summary>Properties containing the redundancy conversion input.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInput Property { get; set; }
        /// <summary>The requested target redundancy for the conversion.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string TargetRedundancy { get; set; }

    }
}