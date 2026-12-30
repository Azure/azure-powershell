// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Commands.ResourceManager.Common.ArgumentCompleters;
using Microsoft.Azure.Management.Internal.Resources.Utilities.Models;
using Microsoft.Azure.Management.Network;
using Microsoft.Azure.Management.Network.Models;
using System.Linq;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.Get, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "AuthenticationPolicy", DefaultParameterSetName = "ByName")]
    [OutputType(typeof(PSAuthenticationPolicy))]
    public class GetAzureAuthenticationPolicyCommand : AuthenticationPolicyBaseCmdlet
    {
        [Parameter(ParameterSetName = "ByName", ValueFromPipelineByPropertyName = true, HelpMessage = "The authentication policy name.")]
        [ResourceNameCompleter("Microsoft.Network/authenticationPolicies", "ResourceGroupName")]
        [SupportsWildcards]
        [ValidateNotNullOrEmpty]
        public string Name { get; set; }

        [Parameter(ParameterSetName = "ByName", ValueFromPipelineByPropertyName = true, HelpMessage = "The resource group name.")]
        [ResourceGroupCompleter]
        [SupportsWildcards]
        [ValidateNotNullOrEmpty]
        public string ResourceGroupName { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "ByResourceId", ValueFromPipelineByPropertyName = true, HelpMessage = "The authentication policy resource ID.")]
        [ValidateNotNullOrEmpty]
        public string ResourceId { get; set; }

        public override void Execute()
        {
            base.Execute();
            if (ResourceId != null)
            {
                EnsureContextSubscription(ResourceId, nameof(ResourceId));
                var identifier = new ResourceIdentifier(ResourceId);
                ResourceGroupName = identifier.ResourceGroupName;
                Name = identifier.ResourceName;
            }

            if (ShouldGetByName(ResourceGroupName, Name))
            {
                WriteObject(ToPsAuthenticationPolicy(AuthenticationPolicyClient.Get(ResourceGroupName, Name)));
            }
            else
            {
                var byGroup = ShouldListByResourceGroup(ResourceGroupName, Name);
                var page = byGroup ? AuthenticationPolicyClient.List(ResourceGroupName) : AuthenticationPolicyClient.ListAll();
                var policies = ListNextLink<AuthenticationPolicy>.GetAllResourcesByPollingNextLink(
                    page, nextLink => byGroup ? AuthenticationPolicyClient.ListNext(nextLink) : AuthenticationPolicyClient.ListAllNext(nextLink));
                WriteObject(TopLevelWildcardFilter(ResourceGroupName, Name, policies.Select(ToPsAuthenticationPolicy).ToList()), true);
            }
        }
    }
}
