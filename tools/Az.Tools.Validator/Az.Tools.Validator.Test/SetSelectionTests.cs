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
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>
    /// Parameter-set choice and mandatory parameters, as PowerShell decides them when a command runs: the default set
    /// wins if it fits; otherwise the one set whose own mandatory parameters are given; otherwise AmbiguousParameterSet.
    /// </summary>
    public class SetSelectionTests
    {
        // Outcomes measured with PowerShell's runtime binder on Az 17.1.0's parameter sets.
        [Theory]
        [InlineData("Add-AzAttestationPolicySigner -Signer 'x'", "AmbiguousParameterSet", "")]
        [InlineData("Add-AzIotHubConfiguration -Name 'x'", "MissingMandatoryParameter", "-IotHubName,-ResourceGroupName")]
        [InlineData("Add-AzKustoClusterCalloutPolicy", "MissingMandatoryParameter", "-ClusterName,-ResourceGroupName")]
        [InlineData("Add-AzCognitiveServicesAccountNetworkRule -ResourceGroupName 'x' -Name 'x'", "MissingMandatoryParameter", "-VirtualNetworkResourceId")]
        public void RealCmdletsMatchTheRuntime(string script, string code, string parameters)
        {
            var e = Assert.Single(Assert.Single(TestSupport.Check(script).Results).Errors);
            Assert.Equal(code, e.Code);
            Assert.Equal(parameters, string.Join(",", (e.Parameters ?? Array.Empty<string>()).OrderBy(p => p, StringComparer.Ordinal)));
        }

        private static CmdletData Make(string defaultSet, params (string Parameter, string Set, bool Mandatory)[] entries) =>
            Make(defaultSet, entries.Select(e => (e.Parameter, e.Set, e.Mandatory, -1)).ToArray());

        private static CmdletData Make(string defaultSet, params (string Parameter, string Set, bool Mandatory, int Position)[] entries)
        {
            var c = new CmdletData { Module = "Az.Test", Version = "1.0.0", Name = "Test-AzSetChoice", DefaultSet = defaultSet };
            foreach (string p in entries.Select(e => e.Parameter).Distinct())
            {
                c.Parameters.Add(new ParameterData { Name = p, Type = "System.String" });
            }

            foreach (var g in entries.GroupBy(e => e.Set))
            {
                var set = new SetData { Name = g.Key };
                set.Entries.AddRange(g.Select(e => new SetEntry(c.Parameters.FindIndex(p => p.Name == e.Parameter), e.Mandatory ? 1 : 0, e.Position)));
                c.Sets.Add(set);
            }

            return c;
        }

        /// <summary>What PowerShell's runtime binder does with a function declaring the same parameter sets.</summary>
        private static string Runtime(CmdletData c, string arguments)
        {
            using var sandbox = new Sandbox();
            string proxy = Sandbox.OnWorker(sandbox.Runspace, () => ProxyBuilder.Build(c)).TrimEnd();
            string function = proxy.Substring(0, proxy.Length - 1) + "$PSCmdlet.ParameterSetName }";
            using var ps = System.Management.Automation.PowerShell.Create(InitialSessionState.CreateDefault2());
            ps.AddScript(function + "\n" + c.Name + " " + arguments);
            try
            {
                var output = ps.Invoke();
                return ps.HadErrors ? ps.Streams.Error[0].FullyQualifiedErrorId.Split(',')[0] : "valid:" + output.Single();
            }
            catch (RuntimeException e)
            {
                return e.ErrorRecord.FullyQualifiedErrorId.Split(',')[0];
            }
        }

        private static CommandOutcome Validator(CmdletData c, string arguments)
        {
            var parsed = ScriptParser.Parse(c.Name + " " + arguments);
            var cmd = (CommandAst)parsed.Ast.Find(a => a is CommandAst, true);
            using var sandbox = new Sandbox();
            return Sandbox.OnWorker(sandbox.Runspace, () =>
            {
                sandbox.Ensure(new[] { c });
                return CommandChecker.Check(cmd, c, parsed, sandbox, Hooks.None);
            });
        }

        [Fact]
        public void DefaultSetWinsAndAsksForItsMandatoryParameters()
        {
            // S fits A and B. A is the default and needs X; B needs nothing. Mandatory in every fitting set: nothing.
            var c = Make("A", ("X", "A", true), ("S", "A", false), ("S", "B", false), ("Y", "B", false));
            Assert.Equal("MissingMandatoryParameter", Runtime(c, "-S s"));
            var e = Assert.Single(Validator(c, "-S s").Errors);
            Assert.Equal(("MissingMandatoryParameter", "-X"), (e.Code, e.Parameters.Single()));
        }

        [Fact]
        public void WithoutADefaultTheOneSetWhoseOwnMandatoryParametersAreGivenWins()
        {
            // P fits A (mandatory there, so given) and B (which also needs Q): A is used, and E, mandatory in all sets, is asked for.
            var c = Make(null, ("P", "A", true), ("P", "B", false), ("Q", "B", true), ("E", SetData.AllSets, true));
            Assert.Equal("valid:A", Runtime(c, "-P p -E e"));
            Assert.Equal("valid", Validator(c, "-P p -E e").Status);
            Assert.Equal("MissingMandatoryParameter", Runtime(c, "-P p"));
            var e = Assert.Single(Validator(c, "-P p").Errors);
            Assert.Equal(("MissingMandatoryParameter", "-E"), (e.Code, e.Parameters.Single()));
        }

        [Fact]
        public void WithoutADefaultAndNoSetWhoseOwnMandatoryParametersAreGivenItIsAmbiguous()
        {
            var c = Make(null, ("S", "A", false), ("X", "A", true), ("S", "B", false), ("Y", "B", true));
            Assert.Equal("AmbiguousParameterSet", Runtime(c, "-S s"));
            Assert.Equal("AmbiguousParameterSet", Assert.Single(Validator(c, "-S s").Errors).Code);
        }

        [Fact]
        public void ParametersFromDifferentSetsAreAmbiguous()
        {
            var c = Make("A", ("X", "A", false), ("Y", "B", false));
            Assert.Equal("AmbiguousParameterSet", Runtime(c, "-X x -Y y"));
            Assert.Equal("AmbiguousParameterSet", Assert.Single(Validator(c, "-X x -Y y").Errors).Code);
        }

        [Fact]
        public void APositionalValueBoundInSeveralSetsKeepsOnlyTheSetsTheyShare()
        {
            // The third value binds to D (Db), R (Pool) and M (Shard), all at position 2. The runtime keeps the sets all
            // three belong to (Shard, where R and D are named or later); StaticParameterBinder keeps all three sets and
            // reports AmbiguousParameterSet.
            var c = Make(
                "Other",
                ("O", "Other", true, -1),
                ("P", "Db", true, 0), ("S", "Db", true, 1), ("D", "Db", true, 2),
                ("P", "Pool", true, 0), ("S", "Pool", true, 1), ("R", "Pool", false, 2),
                ("P", "Shard", true, 0), ("S", "Shard", true, 1), ("M", "Shard", true, 2), ("D", "Shard", true, 3), ("R", "Shard", false, -1));
            Assert.Equal("valid:Shard", Runtime(c, "p s x"));
            var r = Validator(c, "p s x");
            Assert.True(r.Status == "valid", string.Join(", ", r.Errors.Select(e => e.Code)));
            Assert.Equal("valid:Pool", Runtime(c, "p s"));
            Assert.Equal("valid", Validator(c, "p s").Status);
        }

        [Fact]
        public void RealCmdletWithAPositionalValueInSeveralSets()
        {
            // Measured with PowerShell's runtime binder on the real Az.Sql 17.1.0 parameters and a real ParentObject: the
            // second value binds to ShardMapName, DatabaseName and RefreshCredentialName, and the set is SqlShardMapUsingParentObject.
            var c = Assert.Single(TestSupport.Check("Add-AzSqlElasticJobTarget 'x' 'x' -ParentObject $targetGroup").Results);
            Assert.True(c.Status == "valid", string.Join(", ", c.Errors.Select(e => e.Code)));
            Assert.Equal(new[] { "-ServerName", "-ShardMapName", "-DatabaseName", "-RefreshCredentialName", "-ParentObject" }, c.Parameters);
        }
    }
}
