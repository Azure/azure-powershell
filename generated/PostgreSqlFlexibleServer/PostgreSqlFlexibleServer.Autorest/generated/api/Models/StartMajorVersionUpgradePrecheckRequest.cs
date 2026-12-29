// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Request model for starting a major version upgrade precheck.</summary>
    public partial class StartMajorVersionUpgradePrecheckRequest :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IStartMajorVersionUpgradePrecheckRequest,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IStartMajorVersionUpgradePrecheckRequestInternal
    {

        /// <summary>Backing field for <see cref="TargetVersion" /> property.</summary>
        private string _targetVersion;

        /// <summary>The target major version to upgrade to.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string TargetVersion { get => this._targetVersion; set => this._targetVersion = value; }

        /// <summary>Creates an new <see cref="StartMajorVersionUpgradePrecheckRequest" /> instance.</summary>
        public StartMajorVersionUpgradePrecheckRequest()
        {

        }
    }
    /// Request model for starting a major version upgrade precheck.
    public partial interface IStartMajorVersionUpgradePrecheckRequest :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>The target major version to upgrade to.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The target major version to upgrade to.",
        SerializedName = @"targetVersion",
        PossibleTypes = new [] { typeof(string) })]
        string TargetVersion { get; set; }

    }
    /// Request model for starting a major version upgrade precheck.
    internal partial interface IStartMajorVersionUpgradePrecheckRequestInternal

    {
        /// <summary>The target major version to upgrade to.</summary>
        string TargetVersion { get; set; }

    }
}