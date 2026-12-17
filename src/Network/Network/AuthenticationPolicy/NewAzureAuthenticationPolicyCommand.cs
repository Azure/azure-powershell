// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Commands.ResourceManager.Common.ArgumentCompleters;
using Microsoft.Azure.Management.Network;
using System.Collections;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.New, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "AuthenticationPolicy", SupportsShouldProcess = true)]
    [OutputType(typeof(PSAuthenticationPolicy))]
    public class NewAzureAuthenticationPolicyCommand : AuthenticationPolicyBaseCmdlet
    {
        [Parameter(Mandatory = true, ValueFromPipelineByPropertyName = true, HelpMessage = "The authentication policy name.")]
        [ValidateNotNullOrEmpty]
        public string Name { get; set; }

        [Parameter(Mandatory = true, ValueFromPipelineByPropertyName = true, HelpMessage = "The resource group name.")]
        [ResourceGroupCompleter]
        [ValidateNotNullOrEmpty]
        public string ResourceGroupName { get; set; }

        [Parameter(Mandatory = true, HelpMessage = "The authentication policy location.")]
        [LocationCompleter("Microsoft.Network/authenticationPolicies")]
        [ValidateNotNullOrEmpty]
        public string Location { get; set; }

        [Parameter(Mandatory = true, HelpMessage = "The authentication provider configuration.")]
        [ValidateNotNull]
        public PSAuthenticationProviderProperties AuthenticationProperties { get; set; }

        [Parameter(HelpMessage = "The user trust provider type. Only entra is supported.")]
        [ValidateSet("entra")]
        public string UserTrustProviderType { get; set; } = "entra";

        [Parameter(HelpMessage = "The action for unauthenticated requests. If omitted, the service chooses the policy-specific default.")]
        [ValidateSet("allow", "authenticate", "deny")]
        public string OnUnauthenticatedRequest { get; set; }

        [Parameter(HelpMessage = "User-assigned identity resource IDs used to access the Key Vault client secret.")]
        [ValidateNotNullOrEmpty]
        public string[] UserAssignedIdentityId { get; set; }

        [Parameter(HelpMessage = "Resource tags.")]
        public Hashtable Tag { get; set; }

        [Parameter(HelpMessage = "Run the cmdlet in the background.")]
        public SwitchParameter AsJob { get; set; }

        public override void Execute()
        {
            base.Execute();
            var policy = new PSAuthenticationPolicy
            {
                Name = Name,
                Location = Location,
                UserTrustProviderType = UserTrustProviderType,
                AuthenticationProperties = AuthenticationProperties,
                OnUnauthenticatedRequest = OnUnauthenticatedRequest,
                Identity = UserAssignedIdentityId == null ? null : CreateIdentity(UserAssignedIdentityId),
                Tag = Tag
            };
            var sdkPolicy = ToSdkAuthenticationPolicy(policy);

            if (ShouldProcess(Name, "Create authentication policy"))
            {
                if (IsResourcePresent(() => AuthenticationPolicyClient.Get(ResourceGroupName, Name)))
                {
                    const string message = "The authentication policy already exists. Use Set-AzAuthenticationPolicy to update it.";
                    throw new AzPSArgumentException(message, nameof(Name), message);
                }

                WriteObject(ToPsAuthenticationPolicy(AuthenticationPolicyClient.CreateOrUpdate(ResourceGroupName, Name, sdkPolicy)));
            }
        }
    }
}
