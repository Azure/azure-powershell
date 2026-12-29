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

namespace Microsoft.Azure.Commands.Resources.Test.UnitTests
{
    using System;
    using System.IO;
    using System.Management.Automation;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Implementation;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Implementation.CmdletBase;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.SdkClient;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.SdkModels;
    using Microsoft.Azure.Management.Resources.Models;
    using Microsoft.WindowsAzure.Commands.ScenarioTest;
    using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
    using Moq;
    using Xunit;

    public class DeploymentValidationLevelTests : RMTestBase
    {
        private readonly string templateFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Resources\sampleTemplateFile.json");

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(typeof(NewAzureResourceGroupDeploymentCmdlet))]
        [InlineData(typeof(NewAzureSubscriptionDeploymentCmdlet))]
        [InlineData(typeof(NewAzureManagementGroupDeploymentCmdlet))]
        [InlineData(typeof(NewAzureTenantDeploymentCmdlet))]
        public void DeploymentCreateCmdlet_UsesValidationLevelForDeployment(Type cmdletType)
        {
            PSDeploymentCmdletParameters actualParameters = null;
            var resourcesClientMock = new Mock<NewResourceManagerSdkClient>();
            resourcesClientMock
                .Setup(f => f.ExecuteResourceGroupDeployment(It.IsAny<PSDeploymentCmdletParameters>()))
                .Callback((PSDeploymentCmdletParameters p) => { actualParameters = p; });
            resourcesClientMock
                .Setup(f => f.ExecuteDeployment(It.IsAny<PSDeploymentCmdletParameters>()))
                .Callback((PSDeploymentCmdletParameters p) => { actualParameters = p; });

            var commandRuntimeMock = new Mock<ICommandRuntime>();
            SetupConfirmation(commandRuntimeMock);

            var cmdlet = (DeploymentCreateCmdlet)Activator.CreateInstance(cmdletType);
            cmdlet.CommandRuntime = commandRuntimeMock.Object;
            cmdlet.NewResourceManagerSdkClient = resourcesClientMock.Object;
            cmdlet.TemplateFile = templateFile;
            cmdlet.ValidationLevel = ValidationLevel.Template;

            cmdlet.ExecuteCmdlet();

            Assert.NotNull(actualParameters);
            Assert.Equal(ValidationLevel.Template, actualParameters.ValidationLevel);
        }
    }
}
