// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Commands.ResourceManager.Common.Tags;
using Microsoft.Azure.Management.Internal.Resources.Utilities.Models;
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
                const string message = "UserTrustProviderType must be entra.";
                throw new AzPSArgumentException(message, nameof(PSAuthenticationPolicy.UserTrustProviderType), message);
            }

            if (policy.OnUnauthenticatedRequest != null &&
                !new[] { "allow", "authenticate", "deny" }.Contains(policy.OnUnauthenticatedRequest, StringComparer.OrdinalIgnoreCase))
            {
                const string message = "OnUnauthenticatedRequest must be allow, authenticate, or deny.";
                throw new AzPSArgumentException(message, nameof(PSAuthenticationPolicy.OnUnauthenticatedRequest), message);
            }

            if (policy.Identity?.Type != null &&
                policy.Identity.Type != ResourceIdentityType.UserAssigned &&
                policy.Identity.Type != ResourceIdentityType.None)
            {
                const string message = "Authentication policies support only user-assigned identities.";
                throw new AzPSArgumentException(message, nameof(PSAuthenticationPolicy.Identity), message);
            }

            var result = NetworkResourceManagerProfile.Mapper.Map<AuthenticationPolicy>(policy);
            result.Tags = TagsConversionHelper.CreateTagDictionary(policy.Tag, validate: true);
            result.Properties.OnUnauthenticatedRequest = policy.OnUnauthenticatedRequest?.ToLowerInvariant();
            result.Validate();
            return result;
        }

        private const string PolicyResourceType = "Microsoft.Network/authenticationPolicies";

        // Only the group and name are passed to the SDK, which always targets the context
        // subscription; an ID of another type or subscription would act on the wrong policy.
        public void ValidatePolicyResourceId(string resourceId, string parameterName)
        {
            if (string.IsNullOrEmpty(resourceId))
            {
                return;
            }

            var identifier = new ResourceIdentifier(resourceId);
            if (!string.Equals(identifier.ResourceType, PolicyResourceType, StringComparison.OrdinalIgnoreCase))
            {
                var typeMessage = $"The resource ID must identify a {PolicyResourceType} resource.";
                throw new AzPSArgumentException(typeMessage, parameterName, typeMessage);
            }

            var subscription = identifier.Subscription;
            var current = NetworkClient.NetworkManagementClient.SubscriptionId;
            if (!string.IsNullOrEmpty(subscription) && !string.Equals(subscription, current, StringComparison.OrdinalIgnoreCase))
            {
                const string desensitized = "The authentication policy belongs to a different subscription than the current context. Use Set-AzContext to select that subscription.";
                var message = $"The authentication policy belongs to subscription '{subscription}', but the current context uses subscription '{current}'. Use Set-AzContext to select that subscription.";
                throw new AzPSArgumentException(message, parameterName, desensitized);
            }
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
