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

using Microsoft.Azure.Authentication.Test.Config;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Config.Definitions;
using Microsoft.Azure.Commands.Common.Authentication.Utilities;
using Microsoft.WindowsAzure.Commands.Common.Test.Mocks;
using Microsoft.WindowsAzure.Commands.ScenarioTest;

using System.Reflection;
using System.Runtime.InteropServices;

using Xunit;

namespace Common.Authentication.Test
{
    public class PowerShellTokenCacheProviderTests : ConfigTestsBase
    {
        private const string PrivateHost = "https://login.example.invalid/";
        private const string PublicHost = "https://login.microsoftonline.com/";
        private const string DiscoveryDisabled = @"{""Az"":{""DisableInstanceDiscovery"":true}}";

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(PrivateHost, DiscoveryDisabled, false, false)]
        [InlineData(PrivateHost, "{}", true, false)]
        [InlineData(PublicHost, "{}", true, true)]
        [InlineData(PublicHost, DiscoveryDisabled, false, true)]
        [InlineData(PublicHost, @"{""Az"":{""EnableLoginByWam"":false}}", true, false)]
        [InlineData(null, DiscoveryDisabled, false, false)]
        public void PublicClientsHonorDiscoveryAndBrokerSettings(string host, string settings, bool expectDiscovery, bool expectWam)
        {
            var store = new MockDataStore();
            store.WriteFile("config.json", settings);
            var config = GetConfigManager(new InitSettings { DataStore = store, Path = "config.json" },
                new DisableInstanceDiscoveryConfig(), new EnableLoginByWamConfig());

            // AzConfigReader caches the manager across AzureSession replacements.
            var field = typeof(AzConfigReader).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            var original = field.GetValue(null);
            try
            {
                field.SetValue(null, config);
                var provider = new InMemoryTokenCacheProvider();
                const string tenant = "contoso.onmicrosoft.com";
                var clients = new[]
                {
                    provider.CreatePublicClient(host == null ? null : host + tenant),
                    provider.CreatePublicClient(host, tenant)
                };

                foreach (var client in clients)
                {
                    // MSAL exposes this flag on the concrete configuration, not on IAppConfig.
                    var discovery = client.AppConfig.GetType().GetProperty("IsInstanceDiscoveryEnabled");
                    Assert.Equal(expectDiscovery, discovery.GetValue(client.AppConfig));
                    Assert.Equal(expectWam && RuntimeInformation.IsOSPlatform(OSPlatform.Windows), client.AppConfig.IsBrokerEnabled);
                    if (host != null)
                    {
                        Assert.Equal(host + tenant + "/", client.Authority);
                    }
                }
            }
            finally
            {
                field.SetValue(null, original);
            }
        }
    }
}
