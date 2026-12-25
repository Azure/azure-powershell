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

namespace Microsoft.Azure.Commands.Resources.Test.UnitTests.Utilities
{
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Utilities;
    using Microsoft.WindowsAzure.Commands.ScenarioTest;
    using Xunit;

    public class TemplateUtilityTests
    {
        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("https://example.com/main.json", "sv=1&sig=a%2Fb%3D", "https://example.com/main.json?sv=1&sig=a%2Fb%3D")]
        [InlineData("https://example.com/main.json", "?sv=1", "https://example.com/main.json?sv=1")]
        [InlineData("https://example.com/main.json?foo=bar", "sv=1", "https://example.com/main.json?sv=1")]
        [InlineData("https://example.com/main.json?foo=bar#fragment", "?sv=1", "https://example.com/main.json?sv=1")]
        [InlineData("https://example.com/main.json#fragment", "sv=1", "https://example.com/main.json?sv=1")]
        [InlineData("https://example.com/main.json?foo=bar", null, "https://example.com/main.json?foo=bar")]
        [InlineData("https://example.com/main.json?foo=bar", "", "https://example.com/main.json?foo=bar")]
        [InlineData(null, "sv=1", null)]
        public void ReplaceQueryString_ReturnsTemplateUriWithQueryString(string templateUri, string queryString, string expected)
        {
            Assert.Equal(expected, TemplateUtility.ReplaceQueryString(templateUri, queryString));
        }
    }
}
