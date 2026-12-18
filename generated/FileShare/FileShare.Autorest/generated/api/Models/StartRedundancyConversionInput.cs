// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>Input for starting a redundancy conversion.</summary>
    public partial class StartRedundancyConversionInput :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInput,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IStartRedundancyConversionInputInternal
    {

        /// <summary>Backing field for <see cref="TargetRedundancy" /> property.</summary>
        private string _targetRedundancy;

        /// <summary>The requested target redundancy for the conversion.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public string TargetRedundancy { get => this._targetRedundancy; set => this._targetRedundancy = value; }

        /// <summary>Creates an new <see cref="StartRedundancyConversionInput" /> instance.</summary>
        public StartRedundancyConversionInput()
        {

        }
    }
    /// Input for starting a redundancy conversion.
    public partial interface IStartRedundancyConversionInput :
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
    /// Input for starting a redundancy conversion.
    internal partial interface IStartRedundancyConversionInputInternal

    {
        /// <summary>The requested target redundancy for the conversion.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.FileShare.PSArgumentCompleterAttribute("Local", "Zone")]
        string TargetRedundancy { get; set; }

    }
}