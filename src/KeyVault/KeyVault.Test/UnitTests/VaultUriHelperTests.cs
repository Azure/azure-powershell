using System;
using System.Collections.Generic;
using Microsoft.Azure.Commands.KeyVault.Models;
using Microsoft.Azure.Commands.KeyVault.Models.Secret;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Xunit;

namespace Microsoft.Azure.Commands.KeyVault.Test.UnitTests
{
    [Trait(Category.AcceptanceType, Category.CheckIn)]
    public class VaultUriHelperTests
    {
        [Theory]
        [InlineData("vault.azure.net", "vault.azure.net")]
        [InlineData(".vault.azure.cn", "vault.azure.cn")]
        [InlineData("VAULT.USGOVCLOUDAPI.NET.", "vault.usgovcloudapi.net")]
        [InlineData(" .vault.private.example. ", "vault.private.example")]
        public void UsesConfiguredSuffix(string suffix, string expected)
        {
            var helper = new VaultUriHelper(suffix);
            Assert.Equal($"https://sample.{expected}/", helper.CreateVaultAddress("sample"));
            Assert.Equal("sample", helper.GetVaultName($"https://sample.{expected}.:443/keys/key/version"));
        }

        [Theory]
        [InlineData("managedhsm.azure.net")]
        [InlineData("managedhsm.azure.cn")]
        [InlineData("managedhsm.usgovcloudapi.net")]
        [InlineData("hsm.private.example")]
        public void ManagedHsmUsesItsOwnSuffix(string suffix)
        {
            var helper = new VaultUriHelper("vault.azure.net", "." + suffix);
            Uri endpoint = helper.CreateManagedHsmUri("sample");
            Assert.Equal($"https://sample.{suffix}/", endpoint.AbsoluteUri);
            var hsm = new VaultUriHelper(suffix);
            var key = new Uri(endpoint, "keys/name/version");
            Assert.Equal(key, hsm.ValidateVaultUri(key.AbsoluteUri));
            Assert.Throws<ArgumentException>(() => hsm.ValidateVaultUri("https://sample.vault.azure.net/keys/name/version"));
        }

        [Fact]
        public void SecretIdUsesSelectedCloudAndWarnsOnlyOnMismatch()
        {
            var warnings = new List<string>();
            var helper = new VaultUriHelper("vault.azure.cn");
            var secret = new SecretUriComponents(helper.ValidateVaultUri("https://sample.vault.azure.cn/secrets/name/version", warnings.Add));
            Assert.Equal("sample", secret.VaultName);
            Assert.Equal("name", secret.SecretName);
            Assert.Equal("version", secret.SecretVersion);
            Assert.Empty(warnings);

            Assert.Throws<ArgumentException>(() => helper.ValidateVaultUri("https://other.vault.azure.net/secrets/private", warnings.Add));
            string warning = Assert.Single(warnings);
            Assert.Contains("Get-AzEnvironment", warning);
            Assert.DoesNotContain("private", warning);
            Assert.DoesNotContain("other", warning);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        [InlineData(".")]
        public void MissingSuffixCannotAuthorizeAnEndpoint(string suffix)
        {
            var helper = new VaultUriHelper(suffix);
            Assert.Throws<ArgumentException>(() => helper.ValidateVaultUri("https://sample.vault.azure.net"));
            Assert.Throws<ArgumentException>(() => helper.CreateVaultUri("sample"));
            Assert.Throws<ArgumentException>(() => helper.CreateManagedHsmUri("sample"));
        }

        [Theory]
        [InlineData("sample.example")]
        [InlineData("sample/path")]
        [InlineData("sample:443")]
        [InlineData("-sample")]
        public void ServiceNamesMustBeDnsLabels(string name)
        {
            var helper = new VaultUriHelper("vault.azure.net", "managedhsm.azure.net");
            Assert.Throws<ArgumentException>(() => helper.CreateVaultUri(name));
            Assert.Throws<ArgumentException>(() => helper.CreateManagedHsmUri(name));
        }

        [Fact]
        public void RejectsEmbeddedCredentialsWithoutEchoingUserInfo()
        {
            var helper = new VaultUriHelper("vault.example");
            var endpoint = new UriBuilder(Uri.UriSchemeHttps, "sample.vault.example")
            {
                UserName = "dummy-user",
                Password = Guid.NewGuid().ToString("N")
            };

            var error = Assert.Throws<ArgumentException>(() => helper.GetVaultName(endpoint.Uri.AbsoluteUri));
            Assert.DoesNotContain(endpoint.UserName, error.Message);
            Assert.DoesNotContain(endpoint.Password, error.Message);
        }

        [Theory]
        [InlineData("http://sample.vault.azure.net")]
        [InlineData("https://sample.vault.azure.cn")]
        [InlineData("https://samplevault.azure.net")]
        [InlineData("https://vault.azure.net")]
        [InlineData("https://sample.vault.azure.net.example")]
        [InlineData("https://sample_name.vault.azure.net")]
        [InlineData("not an absolute URI")]
        public void RejectsInvalidEndpointsWithoutEchoingInput(string address)
        {
            var helper = new VaultUriHelper("vault.azure.net");
            var error = Assert.Throws<ArgumentException>(() => helper.GetVaultName(address));
            Assert.DoesNotContain(address, error.Message);
        }
    }
}