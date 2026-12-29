// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Upgrade sequence information.</summary>
    public partial class UpgradeSequence :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequenceInternal
    {

        /// <summary>Backing field for <see cref="SourceVersion" /> property.</summary>
        private string _sourceVersion;

        /// <summary>The source PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string SourceVersion { get => this._sourceVersion; set => this._sourceVersion = value; }

        /// <summary>Backing field for <see cref="TargetVersion" /> property.</summary>
        private string _targetVersion;

        /// <summary>The target PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string TargetVersion { get => this._targetVersion; set => this._targetVersion = value; }

        /// <summary>Creates an new <see cref="UpgradeSequence" /> instance.</summary>
        public UpgradeSequence()
        {

        }
    }
    /// Upgrade sequence information.
    public partial interface IUpgradeSequence :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>The source PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The source PostgreSQL version.",
        SerializedName = @"sourceVersion",
        PossibleTypes = new [] { typeof(string) })]
        string SourceVersion { get; set; }
        /// <summary>The target PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The target PostgreSQL version.",
        SerializedName = @"targetVersion",
        PossibleTypes = new [] { typeof(string) })]
        string TargetVersion { get; set; }

    }
    /// Upgrade sequence information.
    internal partial interface IUpgradeSequenceInternal

    {
        /// <summary>The source PostgreSQL version.</summary>
        string SourceVersion { get; set; }
        /// <summary>The target PostgreSQL version.</summary>
        string TargetVersion { get; set; }

    }
}