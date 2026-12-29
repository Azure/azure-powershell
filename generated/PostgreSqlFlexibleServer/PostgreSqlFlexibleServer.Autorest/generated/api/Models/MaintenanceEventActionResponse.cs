// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Response model for maintenance event reschedule and apply-now actions.</summary>
    public partial class MaintenanceEventActionResponse :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventActionResponse,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventActionResponseInternal
    {

        /// <summary>Backing field for <see cref="AppliedNow" /> property.</summary>
        private bool? _appliedNow;

        /// <summary>
        /// A value indicating whether this was an apply-now (immediate) action. True for ApplyNow; false for Reschedule.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public bool? AppliedNow { get => this._appliedNow; set => this._appliedNow = value; }

        /// <summary>Backing field for <see cref="LastUpdatedTime" /> property.</summary>
        private global::System.DateTime? _lastUpdatedTime;

        /// <summary>The time this maintenance event record was last updated (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? LastUpdatedTime { get => this._lastUpdatedTime; set => this._lastUpdatedTime = value; }

        /// <summary>Backing field for <see cref="MaintenanceEventId" /> property.</summary>
        private string _maintenanceEventId;

        /// <summary>The maintenance event name (maintenance ID).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string MaintenanceEventId { get => this._maintenanceEventId; set => this._maintenanceEventId = value; }

        /// <summary>Backing field for <see cref="PlannedEndTime" /> property.</summary>
        private global::System.DateTime? _plannedEndTime;

        /// <summary>The planned end time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? PlannedEndTime { get => this._plannedEndTime; set => this._plannedEndTime = value; }

        /// <summary>Backing field for <see cref="PlannedStartTime" /> property.</summary>
        private global::System.DateTime? _plannedStartTime;

        /// <summary>The planned start time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? PlannedStartTime { get => this._plannedStartTime; set => this._plannedStartTime = value; }

        /// <summary>Backing field for <see cref="ServerId" /> property.</summary>
        private string _serverId;

        /// <summary>The full Azure resource ID of the server.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string ServerId { get => this._serverId; set => this._serverId = value; }

        /// <summary>Backing field for <see cref="Status" /> property.</summary>
        private string _status;

        /// <summary>The status of the maintenance event.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string Status { get => this._status; set => this._status = value; }

        /// <summary>Creates an new <see cref="MaintenanceEventActionResponse" /> instance.</summary>
        public MaintenanceEventActionResponse()
        {

        }
    }
    /// Response model for maintenance event reschedule and apply-now actions.
    public partial interface IMaintenanceEventActionResponse :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>
        /// A value indicating whether this was an apply-now (immediate) action. True for ApplyNow; false for Reschedule.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"A value indicating whether this was an apply-now (immediate) action. True for ApplyNow; false for Reschedule.",
        SerializedName = @"appliedNow",
        PossibleTypes = new [] { typeof(bool) })]
        bool? AppliedNow { get; set; }
        /// <summary>The time this maintenance event record was last updated (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The time this maintenance event record was last updated (UTC).",
        SerializedName = @"lastUpdatedTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? LastUpdatedTime { get; set; }
        /// <summary>The maintenance event name (maintenance ID).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The maintenance event name (maintenance ID).",
        SerializedName = @"maintenanceEventId",
        PossibleTypes = new [] { typeof(string) })]
        string MaintenanceEventId { get; set; }
        /// <summary>The planned end time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The planned end time of the maintenance event (UTC).",
        SerializedName = @"plannedEndTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? PlannedEndTime { get; set; }
        /// <summary>The planned start time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The planned start time of the maintenance event (UTC).",
        SerializedName = @"plannedStartTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? PlannedStartTime { get; set; }
        /// <summary>The full Azure resource ID of the server.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The full Azure resource ID of the server.",
        SerializedName = @"serverId",
        PossibleTypes = new [] { typeof(string) })]
        string ServerId { get; set; }
        /// <summary>The status of the maintenance event.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The status of the maintenance event.",
        SerializedName = @"status",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PSArgumentCompleterAttribute("Planned", "InProgress", "Complete", "Rescheduled", "Canceled")]
        string Status { get; set; }

    }
    /// Response model for maintenance event reschedule and apply-now actions.
    internal partial interface IMaintenanceEventActionResponseInternal

    {
        /// <summary>
        /// A value indicating whether this was an apply-now (immediate) action. True for ApplyNow; false for Reschedule.
        /// </summary>
        bool? AppliedNow { get; set; }
        /// <summary>The time this maintenance event record was last updated (UTC).</summary>
        global::System.DateTime? LastUpdatedTime { get; set; }
        /// <summary>The maintenance event name (maintenance ID).</summary>
        string MaintenanceEventId { get; set; }
        /// <summary>The planned end time of the maintenance event (UTC).</summary>
        global::System.DateTime? PlannedEndTime { get; set; }
        /// <summary>The planned start time of the maintenance event (UTC).</summary>
        global::System.DateTime? PlannedStartTime { get; set; }
        /// <summary>The full Azure resource ID of the server.</summary>
        string ServerId { get; set; }
        /// <summary>The status of the maintenance event.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PSArgumentCompleterAttribute("Planned", "InProgress", "Complete", "Rescheduled", "Canceled")]
        string Status { get; set; }

    }
}