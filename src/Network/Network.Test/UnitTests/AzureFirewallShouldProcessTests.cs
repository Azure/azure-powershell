// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Network;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Management.Network;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using Xunit;

namespace Commands.Network.Test.UnitTests
{
    /// <summary>
    /// The Azure Firewall cmdlets that change a resource have to ask ShouldProcess first, so that -WhatIf changes nothing.
    /// </summary>
    public class AzureFirewallShouldProcessTests
    {
        private const string SubscriptionId = "11111111-1111-1111-1111-111111111111";
        private const string ResourceGroupName = "firewall-rg";
        private const string FirewallName = "firewall";
        private const string PolicyName = "policy";
        private const string GroupName = "group";
        private const string ProviderPath = "/subscriptions/" + SubscriptionId + "/resourceGroups/" + ResourceGroupName + "/providers/Microsoft.Network/";
        private const string PolicyPath = ProviderPath + "firewallPolicies/" + PolicyName;
        private const string GroupPath = PolicyPath + "/ruleCollectionGroups/" + GroupName;

        private static readonly PSAzureFirewall Firewall = new PSAzureFirewall { ResourceGroupName = ResourceGroupName, Name = FirewallName };
        private static readonly PSAzureFirewallPolicy Policy = new PSAzureFirewallPolicy { ResourceGroupName = ResourceGroupName, Name = PolicyName };

        private readonly Mock<ICommandRuntime> runtime = new Mock<ICommandRuntime>();
        private readonly List<object> output = new List<object>();

        public AzureFirewallShouldProcessTests()
        {
            AzureSessionInitializer.InitializeAzureSession();
            runtime.Setup(value => value.WriteObject(It.IsAny<object>())).Callback<object>(output.Add);
        }

        public static IEnumerable<object[]> Cmdlets()
        {
            yield return new object[] { typeof(SetAzureFirewallCommand), "AzureFirewall", FirewallName, "PUT " + ProviderPath + "azureFirewalls/" + FirewallName };
            yield return new object[] { typeof(InvokeAzureFirewallPacketCaptureCommand), "AzureFirewall", FirewallName, "POST " + ProviderPath + "azureFirewalls/" + FirewallName + "/packetCapture" };
            yield return new object[] { typeof(InvokeAzureFirewallPacketCaptureOperationCommand), "AzureFirewall", FirewallName, "POST " + ProviderPath + "azureFirewalls/" + FirewallName + "/packetCaptureOperation" };
            yield return new object[] { typeof(SetAzureFirewallPolicyCommand), "InputObject", PolicyName, "PUT " + PolicyPath };
            yield return new object[] { typeof(SetAzureFirewallPolicyCommand), "ResourceId", PolicyName, "PUT " + PolicyPath };
            yield return new object[] { typeof(DeployAzureFirewallPolicyCommand), "InputObject", PolicyName, "POST " + PolicyPath + "/deploy" };
            yield return new object[] { typeof(SetAzureFirewallPolicyDraftCommand), "InputObject", PolicyName, "PUT " + PolicyPath + "/firewallPolicyDrafts/default" };
            yield return new object[] { typeof(SetAzureFirewallPolicyDraftCommand), "FirewallPolicyObject", PolicyName, "PUT " + PolicyPath + "/firewallPolicyDrafts/default" };
            yield return new object[] { typeof(NewAzureFirewallPolicyRuleCollectionGroupCommand), "FirewallPolicyObject", GroupName, "PUT " + GroupPath };
            yield return new object[] { typeof(SetAzureFirewallPolicyRuleGroupCommand), "FirewallPolicyObject", GroupName, "PUT " + GroupPath };
            yield return new object[] { typeof(NewAzureFirewallPolicyRuleCollectionGroupDraftCommand), "FirewallPolicyObject", GroupName, "PUT " + GroupPath + "/ruleCollectionGroupDrafts/default" };
            yield return new object[] { typeof(SetAzureFirewallPolicyRuleCollectionGroupDraftCommand), "FirewallPolicyObject", GroupName, "PUT " + GroupPath + "/ruleCollectionGroupDrafts/default" };
        }

        [Theory]
        [MemberData(nameof(Cmdlets))]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DeclinedCmdletChangesNothing(Type cmdlet, string input, string target, string change)
        {
            runtime.Setup(value => value.ShouldProcess(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

            var requests = Execute(cmdlet, input);

            Assert.DoesNotContain(change, requests);
            Assert.All(requests, request => Assert.StartsWith("GET ", request));
            Assert.Empty(output);
            runtime.Verify(value => value.ShouldProcess(target, It.IsNotNull<string>()), Times.Once);
        }

        [Theory]
        [MemberData(nameof(Cmdlets))]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AcceptedCmdletMakesTheChange(Type cmdlet, string input, string target, string change)
        {
            runtime.Setup(value => value.ShouldProcess(target, It.IsNotNull<string>())).Returns(true);

            var requests = Execute(cmdlet, input);

            Assert.Equal(change, Assert.Single(requests, request => !request.StartsWith("GET ")));
        }

        private List<string> Execute(Type cmdletType, string input)
        {
            var handler = new FirewallHandler();
            using (var client = new NetworkManagementClient(new TokenCredentials("offline-test-token"), handler) { SubscriptionId = SubscriptionId, LongRunningOperationRetryTimeout = 0 })
            {
                var cmdlet = (NetworkBaseCmdlet)Activator.CreateInstance(cmdletType);
                cmdlet.CommandRuntime = runtime.Object;
                cmdlet.NetworkClient = new NetworkClient(client);

                foreach (var parameter in Parameters(cmdletType, input))
                {
                    cmdletType.GetProperty(parameter.Key).SetValue(cmdlet, parameter.Value);
                    cmdlet.MyInvocation.BoundParameters.Add(parameter.Key, parameter.Value);
                }

                cmdlet.Execute();
            }

            return handler.Requests;
        }

        private static Dictionary<string, object> Parameters(Type cmdlet, string input)
        {
            var parameters = new Dictionary<string, object>();
            switch (input)
            {
                case "AzureFirewall":
                    parameters.Add(input, Firewall);
                    break;
                case "ResourceId":
                    parameters.Add(input, PolicyPath);
                    break;
                case "InputObject" when cmdlet == typeof(SetAzureFirewallPolicyDraftCommand):
                    parameters.Add(input, new PSAzureFirewallPolicyDraft { Id = PolicyPath + "/firewallPolicyDrafts/default" });
                    break;
                default:
                    parameters.Add(input, Policy);
                    break;
            }

            if (cmdlet.GetProperty("Parameter") != null)
            {
                parameters.Add("Parameter", new PSAzureFirewallPacketCaptureParameters { DurationInSeconds = 30, NumberOfPacketsToCapture = 100 });
            }

            if (cmdlet.GetProperty("RuleCollection") != null)
            {
                parameters.Add(cmdlet.GetProperty("Name") != null ? "Name" : "AzureFirewallPolicyRuleCollectionGroupName", GroupName);
                parameters.Add("Priority", 100u);
            }

            return parameters;
        }

        private sealed class FirewallHandler : DelegatingHandler
        {
            public List<string> Requests { get; } = new List<string>();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request.Method + " " + request.RequestUri.AbsolutePath);

                var accepted = request.Method == HttpMethod.Post;
                var response = new HttpResponseMessage(accepted ? HttpStatusCode.Accepted : HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent("{\"properties\":{\"provisioningState\":\"Succeeded\"}}", Encoding.UTF8, "application/json")
                };

                if (accepted)
                {
                    response.Headers.Location = new Uri("https://management.azure.com/operation-result");
                }

                return Task.FromResult(response);
            }
        }
    }
}
