// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// ----------------------------------------------------------------------------------

using Microsoft.Azure.Commands.Network;
using Microsoft.Azure.Commands.Network.Models;
using Microsoft.Azure.Management.Network;
using Microsoft.Azure.Management.Network.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Xunit;

namespace Commands.Network.Test.UnitTests
{
    public class ApplicationGatewaySniAndCertRelaxationTests
    {
        private const string SubscriptionId = "00000000-0000-0000-0000-000000000000";

        private static T WithClient<T>(T command) where T : NetworkBaseCmdlet
        {
            command.NetworkClient = new NetworkClient(
                new NetworkManagementClient(new TokenCredentials("offline-test-token")) { SubscriptionId = SubscriptionId });
            return command;
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void BackendSettingsNewObjectAppliesDefaultsWhenFlagsAreNotSpecified()
        {
            var settings = WithClient(new NewAzureApplicationGatewayBackendSettingsCommand
            {
                Name = "settings01",
                Port = 443,
                Protocol = "TLS"
            }).NewObject();

            Assert.False(settings.PickServerNameIndicationFromBackendAddress);
            Assert.True(settings.ValidateCertChainAndExpiry);
            Assert.True(settings.ValidateSNI);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void BackendSettingsNewObjectHonorsExplicitFlags()
        {
            var settings = WithClient(new NewAzureApplicationGatewayBackendSettingsCommand
            {
                Name = "settings01",
                Port = 443,
                Protocol = "TLS",
                PickServerNameIndicationFromBackendAddress = true,
                ValidateCertChainAndExpiry = false,
                ValidateSNI = false
            }).NewObject();

            Assert.True(settings.PickServerNameIndicationFromBackendAddress);
            Assert.False(settings.ValidateCertChainAndExpiry);
            Assert.False(settings.ValidateSNI);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ProbeNewObjectAppliesDefaultsWhenSniIsNotSpecified()
        {
            var probe = WithClient(new NewAzureApplicationGatewayProbeConfigCommand
            {
                Name = "probe01",
                Protocol = "TLS",
                Interval = 30,
                Timeout = 30,
                UnhealthyThreshold = 3
            }).NewObject();

            Assert.Null(probe.ServerNameIndication);
            Assert.True(probe.PickServerNameIndicationFromBackendSettings);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ProbeNewObjectHonorsExplicitSniSettings()
        {
            var probe = WithClient(new NewAzureApplicationGatewayProbeConfigCommand
            {
                Name = "probe01",
                Protocol = "TLS",
                Interval = 30,
                Timeout = 30,
                UnhealthyThreshold = 3,
                ServerNameIndication = "backend.contoso.com",
                PickServerNameIndicationFromBackendSettings = false
            }).NewObject();

            Assert.Equal("backend.contoso.com", probe.ServerNameIndication);
            Assert.False(probe.PickServerNameIndicationFromBackendSettings);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void BackendSettingsFlagsRoundTripThroughSdkModel()
        {
            var psSettings = new PSApplicationGatewayBackendSettings
            {
                Name = "settings01",
                PickServerNameIndicationFromBackendAddress = true,
                ValidateCertChainAndExpiry = false,
                ValidateSNI = false
            };

            var sdkSettings = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayBackendSettings>(psSettings);

            Assert.True(sdkSettings.PickServerNameIndicationFromBackendAddress);
            Assert.False(sdkSettings.ValidateCertChainAndExpiry);
            Assert.False(sdkSettings.ValidateSni);

            var roundTripped = NetworkResourceManagerProfile.Mapper.Map<PSApplicationGatewayBackendSettings>(sdkSettings);

            Assert.True(roundTripped.PickServerNameIndicationFromBackendAddress);
            Assert.False(roundTripped.ValidateCertChainAndExpiry);
            Assert.False(roundTripped.ValidateSNI);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void BackendSettingsUnsetFlagsStayNullThroughSdkModel()
        {
            var sdkSettings = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayBackendSettings>(
                new PSApplicationGatewayBackendSettings { Name = "settings01" });

            Assert.Null(sdkSettings.PickServerNameIndicationFromBackendAddress);
            Assert.Null(sdkSettings.ValidateCertChainAndExpiry);
            Assert.Null(sdkSettings.ValidateSni);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ProbeSniSettingsRoundTripThroughSdkModel()
        {
            var psProbe = new PSApplicationGatewayProbe
            {
                Name = "probe01",
                ServerNameIndication = "backend.contoso.com",
                PickServerNameIndicationFromBackendSettings = false
            };

            var sdkProbe = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayProbe>(psProbe);

            Assert.Equal("backend.contoso.com", sdkProbe.ServerNameIndication);
            Assert.False(sdkProbe.PickServerNameIndicationFromBackendSettings);

            var roundTripped = NetworkResourceManagerProfile.Mapper.Map<PSApplicationGatewayProbe>(sdkProbe);

            Assert.Equal("backend.contoso.com", roundTripped.ServerNameIndication);
            Assert.False(roundTripped.PickServerNameIndicationFromBackendSettings);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ProbeUnsetSniSettingsStayNullThroughSdkModel()
        {
            var sdkProbe = NetworkResourceManagerProfile.Mapper.Map<ApplicationGatewayProbe>(
                new PSApplicationGatewayProbe { Name = "probe01" });

            Assert.Null(sdkProbe.ServerNameIndication);
            Assert.Null(sdkProbe.PickServerNameIndicationFromBackendSettings);
        }
    }
}
