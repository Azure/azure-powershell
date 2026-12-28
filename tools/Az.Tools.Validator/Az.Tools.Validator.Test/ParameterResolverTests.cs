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

using System.Linq;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>
    /// Parameter names resolve as PowerShell's binder resolves them. Expected results were measured on pwsh 7.6.10 with a
    /// compiled cmdlet declaring the same static, ShouldProcess and dynamic (IDynamicParameters) parameters.
    /// </summary>
    public class ParameterResolverTests
    {
        private static readonly ParameterResolver s_probe = new ParameterResolver(new CmdletData
        {
            Name = "Test-Probe",
            ShouldProcess = true,
            Parameters =
            {
                new ParameterData { Name = "DefaultProfile", Type = "System.String" },
                new ParameterData { Name = "OutputFile", Type = "System.String" },
                new ParameterData { Name = "Name", Type = "System.String" },
                new ParameterData { Name = "NameSuffix", Type = "System.String" },
                new ParameterData { Name = "DebugLevel", Type = "System.String", Dynamic = true },
                new ParameterData { Name = "WarnMode", Type = "System.String", Dynamic = true },
                new ParameterData { Name = "InfoLevel", Type = "System.String", Dynamic = true },
                new ParameterData { Name = "Access", Type = "System.String", Dynamic = true },
            },
        });

        [Theory]
        [InlineData("De", "DefaultProfile")] // one declared match and a common one (Debug): the declared one
        [InlineData("O", "OutputFile")] // OutVariable and OutBuffer are common
        [InlineData("Out", "OutputFile")]
        [InlineData("Deb", "Debug")] // only Debug among static and common; dynamic DebugLevel isn't considered
        [InlineData("wa", "WarningAction")] // an exact alias wins
        [InlineData("Ac", "Access")] // nothing static or common matches: dynamic
        [InlineData("Wh", "WhatIf")]
        public void Resolves(string written, string expected)
        {
            Assert.Equal(expected, s_probe.Resolve(written, out var ambiguous));
            Assert.Empty(ambiguous);
        }

        [Theory]
        [InlineData("Inf", "InformationAction,InformationVariable")] // two common, no declared (dynamic InfoLevel isn't considered)
        [InlineData("Na", "Name,NameSuffix")] // two declared
        [InlineData("W", "WarningAction,WarningVariable,WhatIf")] // ShouldProcess parameters count as common
        public void StaysAmbiguous(string written, string candidates)
        {
            Assert.Null(s_probe.Resolve(written, out var ambiguous));
            Assert.Equal(candidates.Split(','), ambiguous);
        }

        [Fact]
        public void DefaultProfileAbbreviationIsValidOnAzCmdlets()
        {
            var r = TestSupport.Check("Get-AzVM -ResourceGroupName rg -Name vm -De $ctx");
            var c = Assert.Single(r.Results);
            Assert.Equal("valid", c.Status);
            Assert.Equal(new[] { "-ResourceGroupName", "-Name", "-DefaultProfile" }, c.Parameters);
        }

        [Fact]
        public void TwoCommonParametersAndNoDeclaredOneAreAmbiguous()
        {
            var store = MetadataStore.Instance;
            var vm = store.Load("Az.Compute", store.Versions("Az.Compute").Last()).Resolve("Get-AzVM");
            Assert.DoesNotContain(vm.Parameters, p => p.Name.StartsWith("Inf", System.StringComparison.OrdinalIgnoreCase));
            var e = Assert.Single(Assert.Single(TestSupport.Check("Get-AzVM -Inf x").Results).Errors);
            Assert.Equal("AmbiguousParameter", e.Code);
            Assert.Equal(new[] { "-InformationAction", "-InformationVariable" }, e.Suggestions);
        }

        [Fact]
        public void TwoDeclaredParametersAndACommonOneAreAmbiguous()
        {
            // An Az cmdlet with -Description as well as -DefaultProfile: -De matches both and -Debug.
            var store = MetadataStore.Instance;
            var cmdlet = store.Load("Az.Resources", store.Versions("Az.Resources").Last()).Cmdlets.Values
                .Where(c => c.Find("Description") != null && c.Find("DefaultProfile") != null
                    && c.Parameters.Count(p => p.Name.StartsWith("De", System.StringComparison.OrdinalIgnoreCase) || p.Aliases.Any(a => a.StartsWith("De", System.StringComparison.OrdinalIgnoreCase))) == 2)
                .OrderBy(c => c.Name, System.StringComparer.Ordinal)
                .First();
            var e = Assert.Single(Assert.Single(TestSupport.Check(cmdlet.Name + " -De x").Results).Errors, x => x.Code == "AmbiguousParameter");
            Assert.Contains("-Debug", e.Suggestions);
            Assert.Contains("-DefaultProfile", e.Suggestions);
            Assert.Contains("-Description", e.Suggestions);
        }
    }
}
