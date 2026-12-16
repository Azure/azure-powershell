// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.Extensions;

    /// <summary>
    /// Configuration for automatic failover to a cross-region replica during a regional outage.
    /// </summary>
    public partial class ServiceManagedFailoverProperties :
        Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models.IServiceManagedFailoverProperties,
        Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Models.IServiceManagedFailoverPropertiesInternal
    {

        /// <summary>Backing field for <see cref="Mode" /> property.</summary>
        private string _mode;

        /// <summary>Whether service-managed failover is enabled for the cluster.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Origin(Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.PropertyOrigin.Owned)]
        public string Mode { get => this._mode; set => this._mode = value; }

        /// <summary>Creates an new <see cref="ServiceManagedFailoverProperties" /> instance.</summary>
        public ServiceManagedFailoverProperties()
        {

        }
    }
    /// Configuration for automatic failover to a cross-region replica during a regional outage.
    public partial interface IServiceManagedFailoverProperties :
        Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.IJsonSerializable
    {
        /// <summary>Whether service-managed failover is enabled for the cluster.</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.Runtime.Info(
        Required = false,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Whether service-managed failover is enabled for the cluster.",
        SerializedName = @"mode",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string Mode { get; set; }

    }
    /// Configuration for automatic failover to a cross-region replica during a regional outage.
    internal partial interface IServiceManagedFailoverPropertiesInternal

    {
        /// <summary>Whether service-managed failover is enabled for the cluster.</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.DocumentDB.PSArgumentCompleterAttribute("Enabled", "Disabled")]
        string Mode { get; set; }

    }
}