// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Commands.Network.Models;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.New, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "ApplicationGatewayAuthConfig", DefaultParameterSetName = "ByResourceId")]
    [OutputType(typeof(PSApplicationGatewayAuthConfig))]
    public class NewAzureApplicationGatewayAuthConfigCommand : NetworkBaseCmdlet
    {
        [Parameter(Mandatory = true, HelpMessage = "The authentication configuration name.")]
        [ValidateNotNullOrEmpty]
        public string Name { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "ByResourceId", HelpMessage = "The authentication policy resource ID.")]
        [ValidateNotNullOrEmpty]
        public string AuthenticationPolicyId { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "ByResource", HelpMessage = "The authentication policy.")]
        [ValidateNotNull]
        public PSAuthenticationPolicy AuthenticationPolicy { get; set; }

        public PSApplicationGatewayAuthConfig NewObject()
        {
            var id = AuthenticationPolicy?.Id ?? AuthenticationPolicyId;
            if (string.IsNullOrEmpty(id))
            {
                const string message = "The authentication policy must have a resource ID.";
                throw new AzPSArgumentException(message, nameof(AuthenticationPolicy), message);
            }

            return new PSApplicationGatewayAuthConfig
            {
                Name = Name,
                AuthenticationPolicy = new PSResourceId { Id = id }
            };
        }

        public override void Execute()
        {
            base.Execute();
            WriteObject(NewObject());
        }
    }
}
