// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Extensions;

    /// <summary>Parameters to reschedule a maintenance event.</summary>
    public partial class MaintenanceEventRescheduleRequest :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventRescheduleRequest,
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Models.IMaintenanceEventRescheduleRequestInternal
    {

        /// <summary>Backing field for <see cref="PostponeToDateTime" /> property.</summary>
        private global::System.DateTime _postponeToDateTime;

        /// <summary>New start time in RFC3339 format.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Origin(Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.PropertyOrigin.Owned)]
        public global::System.DateTime PostponeToDateTime { get => this._postponeToDateTime; set => this._postponeToDateTime = value; }

        /// <summary>Creates an new <see cref="MaintenanceEventRescheduleRequest" /> instance.</summary>
        public MaintenanceEventRescheduleRequest()
        {

        }
    }
    /// Parameters to reschedule a maintenance event.
    public partial interface IMaintenanceEventRescheduleRequest :
        Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.IJsonSerializable
    {
        /// <summary>New start time in RFC3339 format.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.PostgreSqlFlexibleServer.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"New start time in RFC3339 format.",
        SerializedName = @"postponeToDateTime",
        PossibleTypes = new [] { typeof(global::System.DateTime) })]
        global::System.DateTime PostponeToDateTime { get; set; }

    }
    /// Parameters to reschedule a maintenance event.
    internal partial interface IMaintenanceEventRescheduleRequestInternal

    {
        /// <summary>New start time in RFC3339 format.</summary>
        global::System.DateTime PostponeToDateTime { get; set; }

    }
}