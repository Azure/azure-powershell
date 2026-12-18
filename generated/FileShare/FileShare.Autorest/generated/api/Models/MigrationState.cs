// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Extensions;

    /// <summary>Summary of the current migration state for the file share.</summary>
    public partial class MigrationState :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationState,
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationStateInternal
    {

        /// <summary>Internal Acessors for RedundancyConversionInProgress</summary>
        bool? Microsoft.Azure.PowerShell.Cmdlets.FileShare.Models.IMigrationStateInternal.RedundancyConversionInProgress { get => this._redundancyConversionInProgress; set { {_redundancyConversionInProgress = value;} } }

        /// <summary>Backing field for <see cref="RedundancyConversionInProgress" /> property.</summary>
        private bool? _redundancyConversionInProgress;

        /// <summary>Indicates whether a redundancy conversion is in progress for the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Origin(Microsoft.Azure.PowerShell.Cmdlets.FileShare.PropertyOrigin.Owned)]
        public bool? RedundancyConversionInProgress { get => this._redundancyConversionInProgress; }

        /// <summary>Creates an new <see cref="MigrationState" /> instance.</summary>
        public MigrationState()
        {

        }
    }
    /// Summary of the current migration state for the file share.
    public partial interface IMigrationState :
        Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.IJsonSerializable
    {
        /// <summary>Indicates whether a redundancy conversion is in progress for the file share.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.FileShare.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"Indicates whether a redundancy conversion is in progress for the file share.",
        SerializedName = @"redundancyConversionInProgress",
        PossibleTypes = new [] { typeof(bool) })]
        bool? RedundancyConversionInProgress { get;  }

    }
    /// Summary of the current migration state for the file share.
    internal partial interface IMigrationStateInternal

    {
        /// <summary>Indicates whether a redundancy conversion is in progress for the file share.</summary>
        bool? RedundancyConversionInProgress { get; set; }

    }
}