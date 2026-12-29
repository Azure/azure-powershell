// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License. See License.txt in the project root for license information.
// Changes may cause incorrect behavior and will be lost if the code is regenerated.
namespace Microsoft.Azure.PowerShell.Cmdlets.Alb.Models
{
    using static Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Extensions;

    /// <summary>Ip Access Policy Rules</summary>
    public partial class IPAccessRule :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRule,
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Models.IIPAccessRuleInternal
    {

        /// <summary>Backing field for <see cref="Action" /> property.</summary>
        private string _action;

        /// <summary>Action of the Rule</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string Action { get => this._action; set => this._action = value; }

        /// <summary>Backing field for <see cref="Name" /> property.</summary>
        private string _name;

        /// <summary>Name of the Ip Access Rule</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public string Name { get => this._name; set => this._name = value; }

        /// <summary>Backing field for <see cref="Priority" /> property.</summary>
        private int _priority;

        /// <summary>
        /// The priority of the rule. The value can be between 1 and 500. The priority number must be unique for each rule in the
        /// collection. The lower the priority number, the higher the priority of the rule.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public int Priority { get => this._priority; set => this._priority = value; }

        /// <summary>Backing field for <see cref="SourceAddressPrefix" /> property.</summary>
        private System.Collections.Generic.List<string> _sourceAddressPrefix;

        /// <summary>
        /// Source Address Prefixed Applied by the Rule. Asterisk '*' can also be used to match all source IPs.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Origin(Microsoft.Azure.PowerShell.Cmdlets.Alb.PropertyOrigin.Owned)]
        public System.Collections.Generic.List<string> SourceAddressPrefix { get => this._sourceAddressPrefix; set => this._sourceAddressPrefix = value; }

        /// <summary>Creates an new <see cref="IPAccessRule" /> instance.</summary>
        public IPAccessRule()
        {

        }
    }
    /// Ip Access Policy Rules
    public partial interface IIPAccessRule :
        Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.IJsonSerializable
    {
        /// <summary>Action of the Rule</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Action of the Rule",
        SerializedName = @"action",
        PossibleTypes = new [] { typeof(string) })]
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("allow", "deny")]
        string Action { get; set; }
        /// <summary>Name of the Ip Access Rule</summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Name of the Ip Access Rule",
        SerializedName = @"name",
        PossibleTypes = new [] { typeof(string) })]
        string Name { get; set; }
        /// <summary>
        /// The priority of the rule. The value can be between 1 and 500. The priority number must be unique for each rule in the
        /// collection. The lower the priority number, the higher the priority of the rule.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"The priority of the rule. The value can be between 1 and 500. The priority number must be unique for each rule in the collection. The lower the priority number, the higher the priority of the rule.",
        SerializedName = @"priority",
        PossibleTypes = new [] { typeof(int) })]
        int Priority { get; set; }
        /// <summary>
        /// Source Address Prefixed Applied by the Rule. Asterisk '*' can also be used to match all source IPs.
        /// </summary>
        [Microsoft.Azure.PowerShell.Cmdlets.Alb.Runtime.Info(
        Required = true,
        ReadOnly = false,
        Read = true,
        Create = true,
        Update = true,
        Description = @"Source Address Prefixed Applied by the Rule. Asterisk '*' can also be used to match all source IPs.",
        SerializedName = @"sourceAddressPrefixes",
        PossibleTypes = new [] { typeof(string) })]
        System.Collections.Generic.List<string> SourceAddressPrefix { get; set; }

    }
    /// Ip Access Policy Rules
    internal partial interface IIPAccessRuleInternal

    {
        /// <summary>Action of the Rule</summary>
        [global::Microsoft.Azure.PowerShell.Cmdlets.Alb.PSArgumentCompleterAttribute("allow", "deny")]
        string Action { get; set; }
        /// <summary>Name of the Ip Access Rule</summary>
        string Name { get; set; }
        /// <summary>
        /// The priority of the rule. The value can be between 1 and 500. The priority number must be unique for each rule in the
        /// collection. The lower the priority number, the higher the priority of the rule.
        /// </summary>
        int Priority { get; set; }
        /// <summary>
        /// Source Address Prefixed Applied by the Rule. Asterisk '*' can also be used to match all source IPs.
        /// </summary>
        System.Collections.Generic.List<string> SourceAddressPrefix { get; set; }

    }
}