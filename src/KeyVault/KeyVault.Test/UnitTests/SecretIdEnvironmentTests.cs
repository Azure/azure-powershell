using System;
using System.Security;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.KeyVault.Models;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Utilities.Common;
using Moq;
using Xunit;

namespace Microsoft.Azure.Commands.KeyVault.Test.UnitTests
{
    [Trait(Category.AcceptanceType, Category.CheckIn)]
    public class SecretIdEnvironmentTests : KeyVaultUnitTestBase
    {
        private const string BySecretUri = "BySecretUri";

        public SecretIdEnvironmentTests()
        {
            SetupTest();
            SetupConfirmation(commandRuntimeMock);
            currentProfile.DefaultContext.Environment = AzureEnvironment.PublicEnvironments[EnvironmentName.AzureChinaCloud];
        }

        private void VerifyWarning(bool expected)
        {
            commandRuntimeMock.Verify(r => r.WriteWarning(It.Is<string>(w =>
                w.Contains("'sample.vault.azure.cn'") && w.Contains("blocked in a future release"))),
                expected ? Times.Once() : Times.Never());
            commandRuntimeMock.Verify(r => r.WriteWarning(It.IsAny<string>()), expected ? Times.Once() : Times.Never());
        }

        [Theory]
        [InlineData("https://sample.vault.azure.cn/secrets/name/version", false)]
        [InlineData("https://sample.vault.azure.cn:443/secrets/name/version", false)]
        [InlineData("http://sample.vault.azure.cn/secrets/name/version", true)]
        [InlineData("https://sample.vault.azure.net/secrets/name/version", true)]
        [InlineData("https://sample.example/secrets/name/version", true)]
        public void GetWarnsOnMismatchAndContinues(string id, bool warns)
        {
            var cmdlet = new GetAzureKeyVaultSecret
            {
                CommandRuntime = commandRuntimeMock.Object,
                DataServiceClient = keyVaultClientMock.Object,
                Id = id
            };
            cmdlet.SetParameterSet(BySecretUri);
            cmdlet.ExecuteCmdlet();

            VerifyWarning(warns);
            keyVaultClientMock.Verify(c => c.GetSecret("sample", "name", "version"), Times.Once());
            keyVaultClientMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void SetWarnsOnMismatchAndContinues()
        {
            var cmdlet = new SetAzureKeyVaultSecret
            {
                CommandRuntime = commandRuntimeMock.Object,
                DataServiceClient = keyVaultClientMock.Object,
                Id = "https://sample.vault.azure.net/secrets/name",
                SecretValue = new SecureString()
            };
            cmdlet.SetParameterSet(BySecretUri);
            cmdlet.ExecuteCmdlet();

            VerifyWarning(true);
            keyVaultClientMock.Verify(c => c.SetSecret("sample", "name", cmdlet.SecretValue, It.IsAny<PSKeyVaultSecretAttributes>()), Times.Once());
            keyVaultClientMock.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("not an absolute URI")]
        [InlineData("ftp://sample.vault.azure.cn/secrets/name")]
        [InlineData("https://127.0.0.1/secrets/name")]
        public void MalformedIdStopsBeforeAnyRequest(string id)
        {
            var cmdlet = new GetAzureKeyVaultSecret
            {
                CommandRuntime = commandRuntimeMock.Object,
                DataServiceClient = keyVaultClientMock.Object,
                Id = id
            };
            cmdlet.SetParameterSet(BySecretUri);

            Assert.Throws<ArgumentException>(() => cmdlet.ExecuteCmdlet());
            keyVaultClientMock.VerifyNoOtherCalls();
        }
    }
}
