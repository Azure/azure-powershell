// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Management.Automation;
using System.Net;
using System.Threading;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Commands.Network;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Management.Network;
using Microsoft.Azure.Management.Network.Models;
using Microsoft.Rest;
using Microsoft.Rest.Azure;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Commands.Network.Test.UnitTests
{
    public class AuthenticationPolicyTests
    {
        private const string PolicyId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.Network/authenticationPolicies/policy";
        private const string IdentityId = "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/identity";
        private readonly Mock<IAuthenticationPoliciesOperations> operations = new Mock<IAuthenticationPoliciesOperations>(MockBehavior.Strict);
        private readonly Mock<ICommandRuntime> runtime = new Mock<ICommandRuntime>();
        private readonly List<object> output = new List<object>();

        private static PSAuthenticationPolicy Policy()
        {
            return new PSAuthenticationPolicy
            {
                Id = PolicyId,
                Name = "policy",
                ResourceGroupName = "rg",
                Location = "westus",
                AuthenticationProperties = new PSAuthenticationProviderProperties
                {
                    Issuer = "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/",
                    ClientId = "11111111-1111-1111-1111-111111111111",
                    JwksUri = "https://login.microsoftonline.com/common/discovery/v2.0/keys",
                    Audience = "api://application"
                }
            };
        }

        private T Configure<T>(T command, bool shouldProcess = true) where T : NetworkBaseCmdlet
        {
            AzureSessionInitializer.InitializeAzureSession();
            var client = new Mock<INetworkManagementClient>();
            client.SetupGet(c => c.AuthenticationPolicies).Returns(operations.Object);
            client.SetupGet(c => c.SubscriptionId).Returns("00000000-0000-0000-0000-000000000000");
            command.NetworkClient = new NetworkClient(client.Object);
            runtime.Setup(r => r.ShouldProcess(It.IsAny<string>(), It.IsAny<string>())).Returns(shouldProcess);
            runtime.Setup(r => r.WriteObject(It.IsAny<object>())).Callback<object>(output.Add);
            runtime.Setup(r => r.WriteObject(It.IsAny<object>(), true)).Callback<object, bool>((value, _) =>
            {
                foreach (var item in (IEnumerable)value)
                {
                    output.Add(item);
                }
            });
            command.CommandRuntime = runtime.Object;
            return command;
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void JwtPolicyRoundTripsWithoutInventingSigninDefaults()
        {
            var command = new NewAzureAuthenticationPolicyCommand();
            var sdk = command.ToSdkAuthenticationPolicy(Policy());
            using (var client = new NetworkManagementClient(new TokenCredentials("test")))
            {
                var body = JObject.Parse(JsonConvert.SerializeObject(sdk, client.SerializationSettings));
                Assert.Equal("entra", (string)body["properties"]["userTrustProviderType"]);
                Assert.Null(body["properties"]["onUnauthenticatedRequest"]);
                Assert.Null(body["properties"]["authenticationProperties"]["scope"]);
                Assert.Null(body["identity"]);
            }

            var result = command.ToPsAuthenticationPolicy(sdk);
            Assert.Equal("rg", result.ResourceGroupName);
            Assert.Equal("entra", result.UserTrustProviderType);
            Assert.Equal("api://application", result.AuthenticationProperties.Audience);
            Assert.Null(result.AuthenticationProperties.ClientSecret);
            Assert.Null(result.AuthenticationProperties.Scope);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SigninPolicyPreservesIdentityTagsAndProviderProperties()
        {
            var command = new NewAzureAuthenticationPolicyCommand();
            var policy = Policy();
            policy.AuthenticationProperties = new NewAzureAuthenticationPolicyProviderConfigCommand
            {
                Issuer = policy.AuthenticationProperties.Issuer,
                ClientId = policy.AuthenticationProperties.ClientId,
                ClientSecret = "https://vault.vault.azure.net/secrets/client",
                Scope = new[] { "openid", "profile" },
                SessionTimeout = 3600,
                SessionCookieName = "AuthSession"
            }.NewObject();
            policy.OnUnauthenticatedRequest = "Authenticate";
            policy.Identity = command.CreateIdentity(new[] { IdentityId });
            policy.Tag = new Hashtable { ["environment"] = "test" };

            var sdk = command.ToSdkAuthenticationPolicy(policy);
            var result = command.ToPsAuthenticationPolicy(sdk);

            Assert.Equal("authenticate", sdk.Properties.OnUnauthenticatedRequest);
            Assert.Equal("3600", sdk.Properties.AuthenticationProperties.SessionTimeout);
            Assert.Equal("AuthSession", result.AuthenticationProperties.SessionCookieName);
            Assert.Equal(new[] { "openid", "profile" }, result.AuthenticationProperties.Scope);
            Assert.Equal(policy.AuthenticationProperties.ClientSecret, result.AuthenticationProperties.ClientSecret);
            Assert.Equal(ResourceIdentityType.UserAssigned, result.Identity.Type);
            Assert.True(result.Identity.UserAssignedIdentities.ContainsKey(IdentityId));
            Assert.Equal("test", result.Tag["environment"]);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ProviderConfigurationRejectsSecretValuesAndMissingRequiredProperties()
        {
            var command = new NewAzureAuthenticationPolicyProviderConfigCommand
            {
                Issuer = Policy().AuthenticationProperties.Issuer,
                ClientId = Policy().AuthenticationProperties.ClientId,
                ClientSecret = "not-a-key-vault-url"
            };
            Assert.Throws<ValidationException>(() => command.NewObject());
            command.ClientSecret = null;
            command.ClientId = null;
            Assert.Throws<ValidationException>(() => command.NewObject());
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewCreatesPolicyAndDoesNotOverwriteExistingResources()
        {
            var command = Configure(new NewAzureAuthenticationPolicyCommand
            {
                Name = "policy", ResourceGroupName = "rg", Location = "westus",
                AuthenticationProperties = Policy().AuthenticationProperties,
                OnUnauthenticatedRequest = "deny", UserAssignedIdentityId = new[] { IdentityId }
            });
            operations.Setup(c => c.GetWithHttpMessagesAsync("rg", "policy", null, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new CloudException { Response = new HttpResponseMessageWrapper(new System.Net.Http.HttpResponseMessage(HttpStatusCode.NotFound), "") });
            operations.Setup(c => c.CreateOrUpdateWithHttpMessagesAsync("rg", "policy", It.IsAny<AuthenticationPolicy>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync((string _, string __, AuthenticationPolicy body, Dictionary<string, List<string>> ___, CancellationToken ____) =>
                {
                    Assert.Equal("deny", body.Properties.OnUnauthenticatedRequest);
                    Assert.True(body.Identity.UserAssignedIdentities.ContainsKey(IdentityId));
                    body.Id = PolicyId;
                    return new AzureOperationResponse<AuthenticationPolicy> { Body = body };
                });
            command.Execute();
            Assert.IsType<PSAuthenticationPolicy>(Assert.Single(output));

            operations.Setup(c => c.GetWithHttpMessagesAsync("rg", "policy", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureOperationResponse<AuthenticationPolicy> { Body = command.ToSdkAuthenticationPolicy(Policy()) });
            var duplicate = Assert.Throws<AzPSArgumentException>(() => command.Execute());
            Assert.Equal(nameof(command.Name), duplicate.ParamName);
            Assert.Equal(duplicate.Message, duplicate.DesensitizedErrorMessage);
            operations.Verify(c => c.CreateOrUpdateWithHttpMessagesAsync("rg", "policy", It.IsAny<AuthenticationPolicy>(), null, It.IsAny<CancellationToken>()), Times.Once);
        }

        private static string PolicyJson(string name, string resourceGroup)
        {
            return "{\"id\":\"/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/" + resourceGroup +
                "/providers/Microsoft.Network/authenticationPolicies/" + name + "\",\"name\":\"" + name +
                "\",\"properties\":{\"authenticationProperties\":{\"issuer\":\"https://issuer/\",\"clientId\":\"11111111-1111-1111-1111-111111111111\"}}}";
        }

        [Theory]
        [InlineData("rg", "pol*", "policy/rg,policy2/rg")]
        [InlineData(null, "pol*", "policy/rg,policy2/rg2")]
        [InlineData("*2", null, "policy2/rg2,other2/rg2")]
        [InlineData("*2", "pol*", "policy2/rg2")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ListFollowsCorrectNextLinkAndFiltersWildcards(string resourceGroup, string name, string expected)
        {
            var byGroup = resourceGroup == "rg";
            var secondGroup = byGroup ? "rg" : "rg2";
            var first = new Page<AuthenticationPolicy>();
            JsonConvert.PopulateObject("{\"value\":[" + PolicyJson("policy", "rg") + "," + PolicyJson("other", "rg") + "],\"nextLink\":\"next-page\"}", first);
            var second = new Page<AuthenticationPolicy>();
            JsonConvert.PopulateObject("{\"value\":[" + PolicyJson("policy2", secondGroup) + "," + PolicyJson("other2", secondGroup) + "]}", second);
            if (byGroup)
            {
                operations.Setup(c => c.ListWithHttpMessagesAsync("rg", null, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AzureOperationResponse<IPage<AuthenticationPolicy>> { Body = first });
                operations.Setup(c => c.ListNextWithHttpMessagesAsync("next-page", null, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AzureOperationResponse<IPage<AuthenticationPolicy>> { Body = second });
            }
            else
            {
                operations.Setup(c => c.ListAllWithHttpMessagesAsync(null, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AzureOperationResponse<IPage<AuthenticationPolicy>> { Body = first });
                operations.Setup(c => c.ListAllNextWithHttpMessagesAsync("next-page", null, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AzureOperationResponse<IPage<AuthenticationPolicy>> { Body = second });
            }

            Configure(new GetAzureAuthenticationPolicyCommand { ResourceGroupName = resourceGroup, Name = name }).Execute();
            var actual = output.ConvertAll(o =>
            {
                var policy = Assert.IsType<PSAuthenticationPolicy>(o);
                return policy.Name + "/" + policy.ResourceGroupName;
            });
            Assert.Equal(expected.Split(','), actual);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void InvalidPoliciesAreRejectedBeforeAnyServiceCall()
        {
            var noId = new NewAzureApplicationGatewayAuthConfigCommand { Name = "auth", AuthenticationPolicy = new PSAuthenticationPolicy() };
            var error = Assert.Throws<AzPSArgumentException>(() => noId.NewObject());
            Assert.Equal(nameof(NewAzureApplicationGatewayAuthConfigCommand.AuthenticationPolicy), error.ParamName);
            Assert.Equal(error.Message, error.DesensitizedErrorMessage);

            var invalidProvider = Policy();
            invalidProvider.UserTrustProviderType = "other";
            var invalidAction = Policy();
            invalidAction.OnUnauthenticatedRequest = "invalid";
            var systemAssigned = Policy();
            systemAssigned.Identity = new PSManagedServiceIdentity { Type = ResourceIdentityType.SystemAssigned };
            var cases = new[]
            {
                Tuple.Create(invalidProvider, nameof(PSAuthenticationPolicy.UserTrustProviderType)),
                Tuple.Create(invalidAction, nameof(PSAuthenticationPolicy.OnUnauthenticatedRequest)),
                Tuple.Create(systemAssigned, nameof(PSAuthenticationPolicy.Identity))
            };
            foreach (var testCase in cases)
            {
                error = Assert.Throws<AzPSArgumentException>(() => Configure(new SetAzureAuthenticationPolicyCommand { InputObject = testCase.Item1 }).Execute());
                Assert.Equal(testCase.Item2, error.ParamName);
                Assert.Equal(error.Message, error.DesensitizedErrorMessage);
            }

            operations.VerifyNoOtherCalls();
            Assert.Empty(output);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GetByResourceIdAndSetPreserveUnchangedProperties()
        {
            var sdk = new NewAzureAuthenticationPolicyCommand().ToSdkAuthenticationPolicy(Policy());
            operations.Setup(c => c.GetWithHttpMessagesAsync("rg", "policy", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureOperationResponse<AuthenticationPolicy> { Body = sdk });
            Configure(new GetAzureAuthenticationPolicyCommand { ResourceId = PolicyId }).Execute();
            var policy = Assert.IsType<PSAuthenticationPolicy>(Assert.Single(output));
            policy.AuthenticationProperties.Audience = "api://updated";
            operations.Setup(c => c.CreateOrUpdateWithHttpMessagesAsync("rg", "policy", It.IsAny<AuthenticationPolicy>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync((string _, string __, AuthenticationPolicy body, Dictionary<string, List<string>> ___, CancellationToken ____) =>
                {
                    Assert.Equal("api://updated", body.Properties.AuthenticationProperties.Audience);
                    Assert.Equal(sdk.Properties.AuthenticationProperties.Issuer, body.Properties.AuthenticationProperties.Issuer);
                    Assert.Equal(sdk.Properties.AuthenticationProperties.JwksUri, body.Properties.AuthenticationProperties.JwksUri);
                    return new AzureOperationResponse<AuthenticationPolicy> { Body = body };
                });
            Configure(new SetAzureAuthenticationPolicyCommand { InputObject = policy }).Execute();
            Assert.Equal(2, output.Count);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SetReplacesOrRemovesIdentitiesWhenExplicitlyBound(bool remove)
        {
            var policy = Policy();
            policy.Identity = new NewAzureAuthenticationPolicyCommand().CreateIdentity(new[] { IdentityId });
            var ids = remove ? Array.Empty<string>() : new[] { IdentityId + "2" };
            var command = Configure(new SetAzureAuthenticationPolicyCommand { InputObject = policy, UserAssignedIdentityId = ids });
            command.MyInvocation.BoundParameters.Add(nameof(command.UserAssignedIdentityId), ids);
            operations.Setup(c => c.CreateOrUpdateWithHttpMessagesAsync("rg", "policy", It.IsAny<AuthenticationPolicy>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync((string _, string __, AuthenticationPolicy body, Dictionary<string, List<string>> ___, CancellationToken ____) =>
                {
                    Assert.Equal(remove ? ResourceIdentityType.None : ResourceIdentityType.UserAssigned, body.Identity.Type);
                    Assert.Equal(ids, body.Identity.UserAssignedIdentities.Keys);
                    return new AzureOperationResponse<AuthenticationPolicy> { Body = body };
                });
            command.Execute();
            Assert.IsType<PSAuthenticationPolicy>(Assert.Single(output));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RemoveSupportsResourceIdAndPipelineObject(bool byId)
        {
            operations.Setup(c => c.DeleteWithHttpMessagesAsync("rg", "policy", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureOperationResponse());
            Configure(new RemoveAzureAuthenticationPolicyCommand
            {
                ResourceId = byId ? PolicyId : null,
                InputObject = byId ? null : Policy(),
                PassThru = true
            }).Execute();
            Assert.True(Assert.IsType<bool>(Assert.Single(output)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ForeignResourceIdsAreRejectedBeforeAnyServiceCall()
        {
            var otherId = PolicyId.Replace("00000000-0000-0000-0000-000000000000", "22222222-2222-2222-2222-222222222222");
            var gatewayId = PolicyId.Replace("authenticationPolicies", "applicationGateways");
            var otherPolicy = Policy();
            otherPolicy.Id = otherId;
            var commands = new System.Tuple<System.Action, string>[]
            {
                System.Tuple.Create<System.Action, string>(() => Configure(new GetAzureAuthenticationPolicyCommand { ResourceId = otherId }).Execute(), "different subscription"),
                System.Tuple.Create<System.Action, string>(() => Configure(new RemoveAzureAuthenticationPolicyCommand { ResourceId = otherId }).Execute(), "different subscription"),
                System.Tuple.Create<System.Action, string>(() => Configure(new RemoveAzureAuthenticationPolicyCommand { InputObject = otherPolicy }).Execute(), "different subscription"),
                System.Tuple.Create<System.Action, string>(() => Configure(new SetAzureAuthenticationPolicyCommand { InputObject = otherPolicy }).Execute(), "different subscription"),
                System.Tuple.Create<System.Action, string>(() => Configure(new GetAzureAuthenticationPolicyCommand { ResourceId = gatewayId }).Execute(), "Microsoft.Network/authenticationPolicies"),
                System.Tuple.Create<System.Action, string>(() => Configure(new RemoveAzureAuthenticationPolicyCommand { ResourceId = gatewayId }).Execute(), "Microsoft.Network/authenticationPolicies")
            };
            foreach (var command in commands)
            {
                var error = Assert.Throws<AzPSArgumentException>(command.Item1);
                Assert.Contains(command.Item2, error.DesensitizedErrorMessage);
            }

            operations.VerifyNoOtherCalls();
            runtime.Verify(r => r.ShouldProcess(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void WhatIfPreventsAllServiceOperations()
        {
            Configure(new NewAzureAuthenticationPolicyCommand
            {
                Name = "policy", ResourceGroupName = "rg", Location = "westus",
                AuthenticationProperties = Policy().AuthenticationProperties
            }, false).Execute();
            Configure(new SetAzureAuthenticationPolicyCommand { InputObject = Policy() }, false).Execute();
            Configure(new RemoveAzureAuthenticationPolicyCommand { ResourceId = PolicyId }, false).Execute();
            operations.VerifyNoOtherCalls();
            Assert.Empty(output);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void GatewayBindingsRoundTripOnEveryRoutingSurface(bool empty)
        {
            var binding = new NewAzureApplicationGatewayAuthConfigCommand { Name = "auth", AuthenticationPolicyId = PolicyId }.NewObject();
            var bindings = empty ? new List<PSApplicationGatewayAuthConfig>() : new List<PSApplicationGatewayAuthConfig> { binding };
            var gateway = new PSApplicationGateway
            {
                RequestRoutingRules = new List<PSApplicationGatewayRequestRoutingRule>
                {
                    new PSApplicationGatewayRequestRoutingRule { Name = "basic", AuthConfigs = bindings }
                },
                AdvancedRoutingMaps = new List<PSApplicationGatewayAdvancedRoutingMap>
                {
                    new PSApplicationGatewayAdvancedRoutingMap
                    {
                        Name = "map", DefaultAuthConfigs = bindings,
                        AdvancedRoutingRules = new List<PSApplicationGatewayAdvancedRoutingRule>
                        {
                            new PSApplicationGatewayAdvancedRoutingRule { Name = "advanced", Priority = 1, AuthConfigs = bindings }
                        }
                    }
                }
            };
            var sdk = NetworkResourceManagerProfile.Mapper.Map<ApplicationGateway>(gateway);
            var result = NetworkResourceManagerProfile.Mapper.Map<PSApplicationGateway>(sdk);
            var collections = new[]
            {
                result.RequestRoutingRules[0].AuthConfigs,
                result.AdvancedRoutingMaps[0].DefaultAuthConfigs,
                result.AdvancedRoutingMaps[0].AdvancedRoutingRules[0].AuthConfigs
            };
            foreach (var collection in collections)
            {
                if (empty)
                {
                    Assert.Empty(collection);
                }
                else
                {
                    Assert.Equal(PolicyId, Assert.Single(collection).AuthenticationPolicy.Id);
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void UnconfiguredBindingsRemainNullInsteadOfEmptyArrays()
        {
            var request = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayRequestRoutingRule>(new PSApplicationGatewayRequestRoutingRule());
            var rule = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayAdvancedRoutingRule>(new PSApplicationGatewayAdvancedRoutingRule());
            var map = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayAdvancedRoutingMap>(new PSApplicationGatewayAdvancedRoutingMap());
            Assert.Null(request.AuthConfigs);
            Assert.Null(rule.Properties.AuthConfigs);
            Assert.Null(map.Properties.DefaultAuthConfigs);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RoutingBuildersCarryPolicyBindings()
        {
            var binding = new NewAzureApplicationGatewayAuthConfigCommand { Name = "auth", AuthenticationPolicy = Policy() }.NewObject();
            var bindings = new[] { binding };
            var request = Configure(new NewAzureApplicationGatewayRequestRoutingRuleCommand { Name = "basic", RuleType = "Basic", AuthConfig = bindings }).NewObject();
            var rule = new NewAzureApplicationGatewayAdvancedRoutingRuleConfigCommand { Name = "advanced", Priority = 1, AuthConfig = bindings }.NewObject();
            var map = Configure(new NewAzureApplicationGatewayAdvancedRoutingMapCommand { Name = "map", AdvancedRoutingRule = new[] { rule }, DefaultAuthConfig = bindings }).NewObject();
            Assert.Equal(PolicyId, Assert.Single(request.AuthConfigs).AuthenticationPolicy.Id);
            Assert.Equal(PolicyId, Assert.Single(map.DefaultAuthConfigs).AuthenticationPolicy.Id);
            Assert.Equal(PolicyId, Assert.Single(Assert.Single(map.AdvancedRoutingRules).AuthConfigs).AuthenticationPolicy.Id);
        }
    }
}
