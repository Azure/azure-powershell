// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Precheck result details.</summary>
    public partial class PrecheckResult :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResult,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal
    {

        /// <summary>Backing field for <see cref="Action" /> property.</summary>
        private string _action;

        /// <summary>The action performed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string Action { get => this._action; set => this._action = value; }

        /// <summary>Backing field for <see cref="ErrorInfo" /> property.</summary>
        private System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> _errorInfo;

        /// <summary>Array of error information.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> ErrorInfo { get => this._errorInfo; set => this._errorInfo = value; }

        /// <summary>Internal Acessors for UpgradeSequence</summary>
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal.UpgradeSequence { get => (this._upgradeSequence = this._upgradeSequence ?? new Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.UpgradeSequence()); set { {_upgradeSequence = value;} } }

        /// <summary>Backing field for <see cref="UpgradeSequence" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence _upgradeSequence;

        /// <summary>The upgrade sequence information.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence UpgradeSequence { get => (this._upgradeSequence = this._upgradeSequence ?? new Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.UpgradeSequence()); set => this._upgradeSequence = value; }

        /// <summary>The source PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Inlined)]
        public string UpgradeSequenceSourceVersion { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequenceInternal)UpgradeSequence).SourceVersion; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequenceInternal)UpgradeSequence).SourceVersion = value ?? null; }

        /// <summary>The target PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Inlined)]
        public string UpgradeSequenceTargetVersion { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequenceInternal)UpgradeSequence).TargetVersion; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequenceInternal)UpgradeSequence).TargetVersion = value ?? null; }

        /// <summary>Creates an new <see cref="PrecheckResult" /> instance.</summary>
        public PrecheckResult()
        {

        }
    }
    /// Precheck result details.
    public partial interface IPrecheckResult :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>The action performed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The action performed.",
        SerializedName = @"action",
        PossibleTypes = new [] { typeof(string) })]
        string Action { get; set; }
        /// <summary>Array of error information.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Array of error information.",
        SerializedName = @"errorInfo",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo) })]
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> ErrorInfo { get; set; }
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
        string UpgradeSequenceSourceVersion { get; set; }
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
        string UpgradeSequenceTargetVersion { get; set; }

    }
    /// Precheck result details.
    internal partial interface IPrecheckResultInternal

    {
        /// <summary>The action performed.</summary>
        string Action { get; set; }
        /// <summary>Array of error information.</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> ErrorInfo { get; set; }
        /// <summary>The upgrade sequence information.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence UpgradeSequence { get; set; }
        /// <summary>The source PostgreSQL version.</summary>
        string UpgradeSequenceSourceVersion { get; set; }
        /// <summary>The target PostgreSQL version.</summary>
        string UpgradeSequenceTargetVersion { get; set; }

    }
}