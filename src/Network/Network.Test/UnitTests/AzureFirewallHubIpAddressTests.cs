// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0

using Microsoft.Azure.Commands.Network;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Management.Network.Models;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Newtonsoft.Json;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Commands.Network.Test.UnitTests
{
    public class AzureFirewallHubIpAddressTests
    {
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void HubIpAddressesMapAndSerializeIPv6Fields()
        {
            var psAddresses = new PSAzureFirewallHubIpAddresses
            {
                PublicIPs = new PSAzureFirewallHubPublicIpAddresses { Count = 1 },
                PublicIPv6s = new PSAzureFirewallHubPublicIpAddresses { Count = 2 }
            };

            var sdkAddresses = NetworkResourceManagerProfile.Mapper.Map<HubIPAddresses>(psAddresses);
            var payload = JObject.Parse(JsonConvert.SerializeObject(sdkAddresses));

            Assert.Equal(1, (int)payload["publicIPs"]["count"]);
            Assert.Equal(2, (int)payload["publicIPv6s"]["count"]);

            var roundTrip = JsonConvert.DeserializeObject<HubIPAddresses>("{\"privateIPAddress\":\"10.0.0.4\",\"publicIPs\":{\"count\":1},\"privateIPv6Address\":\"2001:db8::4\",\"publicIPv6s\":{\"count\":2}}");
            var mappedAddresses = NetworkResourceManagerProfile.Mapper.Map<PSAzureFirewallHubIpAddresses>(roundTrip);

            Assert.Equal("10.0.0.4", mappedAddresses.PrivateIPAddress);
            Assert.Equal("2001:db8::4", mappedAddresses.PrivateIPv6Address);
            Assert.Equal(2, mappedAddresses.PublicIPv6s.Count);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void HubIpAddressesCanBeIpv4Only()
        {
            var psAddresses = new PSAzureFirewallHubIpAddresses
            {
                PublicIPs = new PSAzureFirewallHubPublicIpAddresses { Count = 1 }
            };

            var sdkAddresses = NetworkResourceManagerProfile.Mapper.Map<HubIPAddresses>(psAddresses);

            Assert.Null(sdkAddresses.PublicIPv6s);
            Assert.Null(sdkAddresses.PrivateIPv6Address);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NewFirewallRejectsIpv6OnlyHubAddressConfiguration()
        {
            var command = new NewAzureFirewallCommand
            {
                SkuName = AzureFirewallSkuName.AzfwHub,
                HubIPAddress = new PSAzureFirewallHubIpAddresses
                {
                    PublicIPv6s = new PSAzureFirewallHubPublicIpAddresses { Count = 1 }
                }
            };

            var method = typeof(NewAzureFirewallCommand).GetMethod("CreateAzureFirewall", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method);

            var invocation = Assert.Throws<TargetInvocationException>(() => method.Invoke(command, null));
            Assert.Contains("IPv4 public IP count", invocation.InnerException.Message);
        }
    }
}
