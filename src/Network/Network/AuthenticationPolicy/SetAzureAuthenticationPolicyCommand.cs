// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Management.Network;
using Microsoft.Azure.Management.Network.Models;
using Microsoft.WindowsAzure.Commands.Utilities.Common;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    [Cmdlet(VerbsCommon.Set, ResourceManager.Common.AzureRMConstants.AzureRMPrefix + "AuthenticationPolicy", SupportsShouldProcess = true)]
    [OutputType(typeof(PSAuthenticationPolicy))]
    public class SetAzureAuthenticationPolicyCommand : AuthenticationPolicyBaseCmdlet
    {
        [Parameter(Mandatory = true, ValueFromPipeline = true, HelpMessage = "The authentication policy to update. Modify the object returned by Get-AzAuthenticationPolicy.")]
        [ValidateNotNull]
        public PSAuthenticationPolicy InputObject { get; set; }

        [Parameter(HelpMessage = "Replace the user-assigned identity resource IDs. Supply an empty array to remove all identities.")]
        [AllowEmptyCollection]
        [ValidateNotNull]
        public string[] UserAssignedIdentityId { get; set; }

        [Parameter(HelpMessage = "Run the cmdlet in the background.")]
        public SwitchParameter AsJob { get; set; }

        public override void Execute()
        {
            base.Execute();
            EnsureContextSubscription(InputObject.Id, nameof(InputObject));
            var sdkPolicy = ToSdkAuthenticationPolicy(InputObject);
            if (this.IsParameterBound(c => c.UserAssignedIdentityId))
            {
                sdkPolicy.Identity = NetworkResourceManagerProfile.Mapper.Map<ManagedServiceIdentity>(CreateIdentity(UserAssignedIdentityId));
            }

            if (ShouldProcess(InputObject.Name, "Update authentication policy"))
            {
                WriteObject(ToPsAuthenticationPolicy(AuthenticationPolicyClient.CreateOrUpdate(
                    InputObject.ResourceGroupName, InputObject.Name, sdkPolicy)));
            }
        }
    }
}
