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
    using System.Management.Automation;
    using System.Reflection;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Implementation;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Implementation.DeploymentStacks;
    using Microsoft.WindowsAzure.Commands.ScenarioTest;
    using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
    using Xunit;

    public class DeploymentQueryStringTests : RMTestBase
    {
        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(typeof(NewAzureResourceGroupDeploymentCmdlet))]
        [InlineData(typeof(TestAzureResourceGroupDeploymentCmdlet))]
        [InlineData(typeof(NewAzResourceGroupDeploymentStack))]
        public void GetDynamicParameters_ReplacesQueryStringOfTemplateUri(Type cmdletType)
        {
            dynamic cmdlet = Activator.CreateInstance(cmdletType);
            cmdlet.TemplateUri = "https://example.com/main.json?foo=bar";
            cmdlet.QueryString = "?sv=1&sig=a%2Fb";
            // With this parameter the template is not downloaded.
            cmdlet.MyInvocation.BoundParameters["SkipTemplateParameterPrompt"] = new SwitchParameter(true);

            cmdlet.GetDynamicParameters();

            FieldInfo templateUriField = cmdletType.GetField("protectedTemplateUri", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.Equal("https://example.com/main.json?sv=1&sig=a%2Fb", templateUriField.GetValue(cmdlet));
        }
    }
}
