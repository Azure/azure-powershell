// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Commands.ResourceManager.Common.ArgumentCompleters;
using Microsoft.Azure.Management.Internal.Resources.Utilities.Models;
using Microsoft.Azure.Management.Network;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.Remove, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "AuthenticationPolicy", SupportsShouldProcess = true, ConfirmImpact = ConfirmImpact.High, DefaultParameterSetName = "ByName")]
    [OutputType(typeof(bool))]
    public class RemoveAzureAuthenticationPolicyCommand : AuthenticationPolicyBaseCmdlet
    {
        [Parameter(Mandatory = true, ParameterSetName = "ByName", ValueFromPipelineByPropertyName = true, HelpMessage = "The authentication policy name.")]
        [ResourceNameCompleter("Microsoft.Network/authenticationPolicies", "ResourceGroupName")]
        [ValidateNotNullOrEmpty]
        public string Name { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "ByName", ValueFromPipelineByPropertyName = true, HelpMessage = "The resource group name.")]
        [ResourceGroupCompleter]
        [ValidateNotNullOrEmpty]
        public string ResourceGroupName { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "ByResourceId", ValueFromPipelineByPropertyName = true, HelpMessage = "The authentication policy resource ID.")]
        [ValidateNotNullOrEmpty]
        public string ResourceId { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "ByInputObject", ValueFromPipeline = true, HelpMessage = "The authentication policy to remove.")]
        [ValidateNotNull]
        public PSAuthenticationPolicy InputObject { get; set; }

        [Parameter(HelpMessage = "Return true after successful deletion.")]
        public SwitchParameter PassThru { get; set; }

        [Parameter(HelpMessage = "Run the cmdlet in the background.")]
        public SwitchParameter AsJob { get; set; }

        public override void Execute()
        {
            base.Execute();
            if (InputObject != null)
            {
                EnsureContextSubscription(InputObject.Id, nameof(InputObject));
                ResourceGroupName = InputObject.ResourceGroupName;
                Name = InputObject.Name;
            }
            else if (ResourceId != null)
            {
                EnsureContextSubscription(ResourceId, nameof(ResourceId));
                var identifier = new ResourceIdentifier(ResourceId);
                ResourceGroupName = identifier.ResourceGroupName;
                Name = identifier.ResourceName;
            }

            if (ShouldProcess(Name, "Delete authentication policy"))
            {
                AuthenticationPolicyClient.Delete(ResourceGroupName, Name);
                if (PassThru)
                {
                    WriteObject(true);
                }
            }
        }
    }
}
