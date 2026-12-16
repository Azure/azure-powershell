// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Commands.ResourceManager.Common.Tags;
using Microsoft.Azure.Management.Network;
using Microsoft.Azure.Management.Network.Models;
using System;
using System.Linq;
using System.Management.Automation;

namespace Microsoft.Azure.Commands.Network
{
    public abstract class AuthenticationPolicyBaseCmdlet : NetworkBaseCmdlet
    {
        public IAuthenticationPoliciesOperations AuthenticationPolicyClient
        {
            get { return NetworkClient.NetworkManagementClient.AuthenticationPolicies; }
        }

        public PSAuthenticationPolicy ToPsAuthenticationPolicy(AuthenticationPolicy policy)
        {
            var result = NetworkResourceManagerProfile.Mapper.Map<PSAuthenticationPolicy>(policy);
            result.Tag = TagsConversionHelper.CreateTagHashtable(policy.Tags);
            result.ResourceGroupName = GetResourceGroup(policy.Id);
            return result;
        }

        public AuthenticationPolicy ToSdkAuthenticationPolicy(PSAuthenticationPolicy policy)
        {
            if (!string.Equals(policy.UserTrustProviderType, "entra", StringComparison.OrdinalIgnoreCase))
            {
                throw new PSArgumentException("UserTrustProviderType must be entra.");
            }

            if (policy.OnUnauthenticatedRequest != null &&
                !new[] { "allow", "authenticate", "deny" }.Contains(policy.OnUnauthenticatedRequest, StringComparer.OrdinalIgnoreCase))
            {
                throw new PSArgumentException("OnUnauthenticatedRequest must be allow, authenticate, or deny.");
            }

            if (policy.Identity?.Type != null &&
                policy.Identity.Type != ResourceIdentityType.UserAssigned &&
                policy.Identity.Type != ResourceIdentityType.None)
            {
                throw new PSArgumentException("Authentication policies support only user-assigned identities.");
            }

            var result = NetworkResourceManagerProfile.Mapper.Map<AuthenticationPolicy>(policy);
            result.Tags = TagsConversionHelper.CreateTagDictionary(policy.Tag, validate: true);
            result.Properties.OnUnauthenticatedRequest = policy.OnUnauthenticatedRequest?.ToLowerInvariant();
            result.Validate();
            return result;
        }

        public PSManagedServiceIdentity CreateIdentity(string[] identityIds)
        {
            return new PSManagedServiceIdentity
            {
                Type = identityIds.Length == 0 ? ResourceIdentityType.None : ResourceIdentityType.UserAssigned,
                UserAssignedIdentities = identityIds.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(
                    id => id, id => new PSManagedServiceIdentityUserAssignedIdentitiesValue(),
                    StringComparer.OrdinalIgnoreCase)
            };
        }
    }
}
