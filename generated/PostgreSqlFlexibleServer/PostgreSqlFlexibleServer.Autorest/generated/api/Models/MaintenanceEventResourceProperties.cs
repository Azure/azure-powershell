// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Properties of a maintenance event resource.</summary>
    public partial class MaintenanceEventResourceProperties :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourceProperties,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal
    {

        /// <summary>Backing field for <see cref="Deferrable" /> property.</summary>
        private bool? _deferrable;

        /// <summary>
        /// A value indicating whether this maintenance event can be rescheduled by the customer.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public bool? Deferrable { get => this._deferrable; }

        /// <summary>Backing field for <see cref="DeferralDeadline" /> property.</summary>
        private global::System.DateTime? _deferralDeadline;

        /// <summary>
        /// The latest date/time this maintenance event can be postponed to (UTC). Present only when deferrable is true.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? DeferralDeadline { get => this._deferralDeadline; }

        /// <summary>Backing field for <see cref="Description" /> property.</summary>
        private string _description;

        /// <summary>The human-readable description of the maintenance event.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string Description { get => this._description; }

        /// <summary>Backing field for <see cref="EndTime" /> property.</summary>
        private global::System.DateTime? _endTime;

        /// <summary>The scheduled end time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? EndTime { get => this._endTime; }

        /// <summary>Backing field for <see cref="EstimatedDowntime" /> property.</summary>
        private string _estimatedDowntime;

        /// <summary>
        /// The estimated downtime as an ISO 8601 duration string (e.g., 'PT60S' = 60 seconds).
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string EstimatedDowntime { get => this._estimatedDowntime; }

        /// <summary>Backing field for <see cref="LastUpdatedTime" /> property.</summary>
        private global::System.DateTime? _lastUpdatedTime;

        /// <summary>The time this maintenance event record was last updated (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? LastUpdatedTime { get => this._lastUpdatedTime; }

        /// <summary>Backing field for <see cref="MaintenanceEventId" /> property.</summary>
        private string _maintenanceEventId;

        /// <summary>
        /// A service-generated identifier for this maintenance event, assigned by the platform (e.g., 'YL1T-HFG'). The format is
        /// not contractual and clients should not attempt to parse or construct this value.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string MaintenanceEventId { get => this._maintenanceEventId; }

        /// <summary>Backing field for <see cref="MaintenanceType" /> property.</summary>
        private string _maintenanceType= @"PlannedMaintenance";

        /// <summary>The maintenance type (e.g., 'PlannedMaintenance').</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string MaintenanceType { get => this._maintenanceType; }

        /// <summary>Internal Acessors for Deferrable</summary>
        bool? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.Deferrable { get => this._deferrable; set { {_deferrable = value;} } }

        /// <summary>Internal Acessors for DeferralDeadline</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.DeferralDeadline { get => this._deferralDeadline; set { {_deferralDeadline = value;} } }

        /// <summary>Internal Acessors for Description</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.Description { get => this._description; set { {_description = value;} } }

        /// <summary>Internal Acessors for EndTime</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.EndTime { get => this._endTime; set { {_endTime = value;} } }

        /// <summary>Internal Acessors for EstimatedDowntime</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.EstimatedDowntime { get => this._estimatedDowntime; set { {_estimatedDowntime = value;} } }

        /// <summary>Internal Acessors for LastUpdatedTime</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.LastUpdatedTime { get => this._lastUpdatedTime; set { {_lastUpdatedTime = value;} } }

        /// <summary>Internal Acessors for MaintenanceEventId</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.MaintenanceEventId { get => this._maintenanceEventId; set { {_maintenanceEventId = value;} } }

        /// <summary>Internal Acessors for MaintenanceType</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.MaintenanceType { get => this._maintenanceType; set { {_maintenanceType = value;} } }

        /// <summary>Internal Acessors for OriginalStartTime</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.OriginalStartTime { get => this._originalStartTime; set { {_originalStartTime = value;} } }

        /// <summary>Internal Acessors for RescheduledFrom</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.RescheduledFrom { get => this._rescheduledFrom; set { {_rescheduledFrom = value;} } }

        /// <summary>Internal Acessors for StartTime</summary>
        global::System.DateTime? Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.StartTime { get => this._startTime; set { {_startTime = value;} } }

        /// <summary>Internal Acessors for Status</summary>
        string Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventResourcePropertiesInternal.Status { get => this._status; set { {_status = value;} } }

        /// <summary>Backing field for <see cref="OriginalStartTime" /> property.</summary>
        private global::System.DateTime? _originalStartTime;

        /// <summary>
        /// The initial scheduled start time before any reschedule (UTC). Equals startTime when the event has never been rescheduled.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? OriginalStartTime { get => this._originalStartTime; }

        /// <summary>Backing field for <see cref="RescheduledFrom" /> property.</summary>
        private global::System.DateTime? _rescheduledFrom;

        /// <summary>
        /// The previous scheduled start time before the most recent reschedule (UTC). Null if the event has never been rescheduled.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? RescheduledFrom { get => this._rescheduledFrom; }

        /// <summary>Backing field for <see cref="StartTime" /> property.</summary>
        private global::System.DateTime? _startTime;

        /// <summary>The scheduled start time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime? StartTime { get => this._startTime; }

        /// <summary>Backing field for <see cref="Status" /> property.</summary>
        private string _status;

        /// <summary>The customer-facing status of the maintenance event.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public string Status { get => this._status; }

        /// <summary>Creates an new <see cref="MaintenanceEventResourceProperties" /> instance.</summary>
        public MaintenanceEventResourceProperties()
        {

        }
    }
    /// Properties of a maintenance event resource.
    public partial interface IMaintenanceEventResourceProperties :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>
        /// A value indicating whether this maintenance event can be rescheduled by the customer.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"A value indicating whether this maintenance event can be rescheduled by the customer.",
        SerializedName = @"deferrable",
        PossibleTypes = new [] { typeof(bool) })]
        bool? Deferrable { get;  }
        /// <summary>
        /// The latest date/time this maintenance event can be postponed to (UTC). Present only when deferrable is true.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The latest date/time this maintenance event can be postponed to (UTC). Present only when deferrable is true.",
        SerializedName = @"deferralDeadline",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? DeferralDeadline { get;  }
        /// <summary>The human-readable description of the maintenance event.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The human-readable description of the maintenance event.",
        SerializedName = @"description",
        PossibleTypes = new [] { typeof(string) })]
        string Description { get;  }
        /// <summary>The scheduled end time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The scheduled end time of the maintenance event (UTC).",
        SerializedName = @"endTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? EndTime { get;  }
        /// <summary>
        /// The estimated downtime as an ISO 8601 duration string (e.g., 'PT60S' = 60 seconds).
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The estimated downtime as an ISO 8601 duration string (e.g., 'PT60S' = 60 seconds).",
        SerializedName = @"estimatedDowntime",
        PossibleTypes = new [] { typeof(string) })]
        string EstimatedDowntime { get;  }
        /// <summary>The time this maintenance event record was last updated (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The time this maintenance event record was last updated (UTC).",
        SerializedName = @"lastUpdatedTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? LastUpdatedTime { get;  }
        /// <summary>
        /// A service-generated identifier for this maintenance event, assigned by the platform (e.g., 'YL1T-HFG'). The format is
        /// not contractual and clients should not attempt to parse or construct this value.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"A service-generated identifier for this maintenance event, assigned by the platform (e.g., 'YL1T-HFG'). The format is not contractual and clients should not attempt to parse or construct this value.",
        SerializedName = @"maintenanceEventId",
        PossibleTypes = new [] { typeof(string) })]
        string MaintenanceEventId { get;  }
        /// <summary>The maintenance type (e.g., 'PlannedMaintenance').</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The maintenance type (e.g., 'PlannedMaintenance').",
        SerializedName = @"maintenanceType",
        PossibleTypes = new [] { typeof(string) })]
        string MaintenanceType { get;  }
        /// <summary>
        /// The initial scheduled start time before any reschedule (UTC). Equals startTime when the event has never been rescheduled.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The initial scheduled start time before any reschedule (UTC). Equals startTime when the event has never been rescheduled.",
        SerializedName = @"originalStartTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? OriginalStartTime { get;  }
        /// <summary>
        /// The previous scheduled start time before the most recent reschedule (UTC). Null if the event has never been rescheduled.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The previous scheduled start time before the most recent reschedule (UTC). Null if the event has never been rescheduled.",
        SerializedName = @"rescheduledFrom",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? RescheduledFrom { get;  }
        /// <summary>The scheduled start time of the maintenance event (UTC).</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The scheduled start time of the maintenance event (UTC).",
        SerializedName = @"startTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime? StartTime { get;  }
        /// <summary>The customer-facing status of the maintenance event.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = false,
        ReadOnly = true,
        Read = true,
        Create = false,
        Update = false,
        Description = @"The customer-facing status of the maintenance event.",
        SerializedName = @"status",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PSArgumentCompleterAttribute("Planned", "InProgress", "Complete", "Rescheduled", "Canceled")]
        string Status { get;  }

    }
    /// Properties of a maintenance event resource.
    internal partial interface IMaintenanceEventResourcePropertiesInternal

    {
        /// <summary>
        /// A value indicating whether this maintenance event can be rescheduled by the customer.
        /// </summary>
        bool? Deferrable { get; set; }
        /// <summary>
        /// The latest date/time this maintenance event can be postponed to (UTC). Present only when deferrable is true.
        /// </summary>
        global::System.DateTime? DeferralDeadline { get; set; }
        /// <summary>The human-readable description of the maintenance event.</summary>
        string Description { get; set; }
        /// <summary>The scheduled end time of the maintenance event (UTC).</summary>
        global::System.DateTime? EndTime { get; set; }
        /// <summary>
        /// The estimated downtime as an ISO 8601 duration string (e.g., 'PT60S' = 60 seconds).
        /// </summary>
        string EstimatedDowntime { get; set; }
        /// <summary>The time this maintenance event record was last updated (UTC).</summary>
        global::System.DateTime? LastUpdatedTime { get; set; }
        /// <summary>
        /// A service-generated identifier for this maintenance event, assigned by the platform (e.g., 'YL1T-HFG'). The format is
        /// not contractual and clients should not attempt to parse or construct this value.
        /// </summary>
        string MaintenanceEventId { get; set; }
        /// <summary>The maintenance type (e.g., 'PlannedMaintenance').</summary>
        string MaintenanceType { get; set; }
        /// <summary>
        /// The initial scheduled start time before any reschedule (UTC). Equals startTime when the event has never been rescheduled.
        /// </summary>
        global::System.DateTime? OriginalStartTime { get; set; }
        /// <summary>
        /// The previous scheduled start time before the most recent reschedule (UTC). Null if the event has never been rescheduled.
        /// </summary>
        global::System.DateTime? RescheduledFrom { get; set; }
        /// <summary>The scheduled start time of the maintenance event (UTC).</summary>
        global::System.DateTime? StartTime { get; set; }
        /// <summary>The customer-facing status of the maintenance event.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PSArgumentCompleterAttribute("Planned", "InProgress", "Complete", "Rescheduled", "Canceled")]
        string Status { get; set; }

    }
}