// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Major version upgrade precheck resource with validation results.</summary>
    public partial class MajorVersionUpgradePrecheckResourceProperties :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMajorVersionUpgradePrecheckResourceProperties,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMajorVersionUpgradePrecheckResourcePropertiesInternal
    {

        /// <summary>Backing field for <see cref="CreateTime" /> property.</summary>
        private global::System.DateTime? _createTime;

        /// <summary>The time when the precheck was created.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? CreateTime { get => this._createTime; set => this._createTime = value; }

        /// <summary>Internal Acessors for PrecheckResult</summary>
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResult Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMajorVersionUpgradePrecheckResourcePropertiesInternal.PrecheckResult { get => (this._precheckResult = this._precheckResult ?? new Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.PrecheckResult()); set { {_precheckResult = value;} } }

        /// <summary>Internal Acessors for PrecheckResultUpgradeSequence</summary>
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMajorVersionUpgradePrecheckResourcePropertiesInternal.PrecheckResultUpgradeSequence { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).UpgradeSequence; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).UpgradeSequence = value ?? null /* model class */; }

        /// <summary>Backing field for <see cref="PolicyDetail" /> property.</summary>
        private System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPolicyDetail> _policyDetail;

        /// <summary>Array of policy validation details.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPolicyDetail> PolicyDetail { get => this._policyDetail; set => this._policyDetail = value; }

        /// <summary>Backing field for <see cref="PrecheckResult" /> property.</summary>
        private Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResult _precheckResult;

        /// <summary>The detailed result of the precheck operation.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        internal Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResult PrecheckResult { get => (this._precheckResult = this._precheckResult ?? new Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.PrecheckResult()); set => this._precheckResult = value; }

        /// <summary>The action performed.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Inlined)]
        public string PrecheckResultAction { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).Action; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).Action = value ?? null; }

        /// <summary>Array of error information.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Inlined)]
        public System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> PrecheckResultErrorInfo { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).ErrorInfo; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).ErrorInfo = value ?? null /* arrayOf */; }

        /// <summary>Backing field for <see cref="Status" /> property.</summary>
        private string _status;

        /// <summary>The status of the precheck validation.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string Status { get => this._status; set => this._status = value; }

        /// <summary>Backing field for <see cref="TargetVersion" /> property.</summary>
        private string _targetVersion;

        /// <summary>The target PostgreSQL major version for the upgrade.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string TargetVersion { get => this._targetVersion; set => this._targetVersion = value; }

        /// <summary>The source PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Inlined)]
        public string UpgradeSequenceSourceVersion { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).UpgradeSequenceSourceVersion; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).UpgradeSequenceSourceVersion = value ?? null; }

        /// <summary>The target PostgreSQL version.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Inlined)]
        public string UpgradeSequenceTargetVersion { get => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).UpgradeSequenceTargetVersion; set => ((Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResultInternal)PrecheckResult).UpgradeSequenceTargetVersion = value ?? null; }

        /// <summary>
        /// Creates an new <see cref="MajorVersionUpgradePrecheckResourceProperties" /> instance.
        /// </summary>
        public MajorVersionUpgradePrecheckResourceProperties()
        {

        }
    }
    /// Major version upgrade precheck resource with validation results.
    public partial interface IMajorVersionUpgradePrecheckResourceProperties :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>The time when the precheck was created.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The time when the precheck was created.",
        SerializedName = @"createTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? CreateTime { get; set; }
        /// <summary>Array of policy validation details.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Array of policy validation details.",
        SerializedName = @"policyDetails",
        PossibleTypes = new [] { typeof(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPolicyDetail) })]
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPolicyDetail> PolicyDetail { get; set; }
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
        string PrecheckResultAction { get; set; }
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
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> PrecheckResultErrorInfo { get; set; }
        /// <summary>The status of the precheck validation.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The status of the precheck validation.",
        SerializedName = @"status",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PSArgumentCompleterAttribute("Validating", "Succeeded", "Failed", "Canceled")]
        string Status { get; set; }
        /// <summary>The target PostgreSQL major version for the upgrade.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The target PostgreSQL major version for the upgrade.",
        SerializedName = @"targetVersion",
        PossibleTypes = new [] { typeof(string) })]
        string TargetVersion { get; set; }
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
    /// Major version upgrade precheck resource with validation results.
    internal partial interface IMajorVersionUpgradePrecheckResourcePropertiesInternal

    {
        /// <summary>The time when the precheck was created.</summary>
        global::System.DateTime? CreateTime { get; set; }
        /// <summary>Array of policy validation details.</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPolicyDetail> PolicyDetail { get; set; }
        /// <summary>The detailed result of the precheck operation.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckResult PrecheckResult { get; set; }
        /// <summary>The action performed.</summary>
        string PrecheckResultAction { get; set; }
        /// <summary>Array of error information.</summary>
        System.Collections.Generic.List<Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IPrecheckErrorInfo> PrecheckResultErrorInfo { get; set; }
        /// <summary>The upgrade sequence information.</summary>
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IUpgradeSequence PrecheckResultUpgradeSequence { get; set; }
        /// <summary>The status of the precheck validation.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PSArgumentCompleterAttribute("Validating", "Succeeded", "Failed", "Canceled")]
        string Status { get; set; }
        /// <summary>The target PostgreSQL major version for the upgrade.</summary>
        string TargetVersion { get; set; }
        /// <summary>The source PostgreSQL version.</summary>
        string UpgradeSequenceSourceVersion { get; set; }
        /// <summary>The target PostgreSQL version.</summary>
        string UpgradeSequenceTargetVersion { get; set; }

    }
}