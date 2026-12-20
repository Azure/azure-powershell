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
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Text.Json;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>G3: every proxy in the shipped data defines, with exactly the metadata's parameters, aliases and sets.</summary>
    public class G3ProxyIntegrity
    {
        private static readonly HashSet<string> s_common = new HashSet<string>(ParameterResolver.CommonParameters.Concat(new[] { "WhatIf", "Confirm" }), StringComparer.OrdinalIgnoreCase);
        private readonly ITestOutputHelper _out;

        public G3ProxyIntegrity(ITestOutputHelper output) => _out = output;

        internal static List<string> Compare(CmdletData c, FunctionInfo fi)
        {
            var diffs = new List<string>();
            Dictionary<string, ParameterMetadata> ps;
            try
            {
                ps = fi.Parameters;
            }
            catch (Exception e)
            {
                diffs.Add(c.Name + ": metadata error " + e.GetType().Name);
                return diffs;
            }

            var names = ps.Keys.Where(k => !s_common.Contains(k)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!names.SetEquals(c.Parameters.Select(p => p.Name)))
            {
                diffs.Add(c.Name + ": parameter names differ (" + names.Count + " vs " + c.Parameters.Count + ")");
            }

            if (ps.ContainsKey("WhatIf") != c.ShouldProcess)
            {
                diffs.Add(c.Name + ": ShouldProcess differs");
            }

            if (!string.Equals(fi.DefaultParameterSet, c.DefaultSet, StringComparison.Ordinal))
            {
                diffs.Add(c.Name + ": default set " + fi.DefaultParameterSet + " vs " + c.DefaultSet);
            }

            for (int i = 0; i < c.Parameters.Count; i++)
            {
                var p = c.Parameters[i];
                if (!ps.TryGetValue(p.Name, out var m))
                {
                    continue;
                }

                if (!m.Aliases.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(p.Aliases))
                {
                    diffs.Add(c.Name + " -" + p.Name + ": aliases differ");
                }

                if ((m.ParameterType == typeof(SwitchParameter)) != p.IsSwitch)
                {
                    diffs.Add(c.Name + " -" + p.Name + ": switch differs");
                }

                int index = i;
                var expected = c.Sets.SelectMany(s => s.Entries.Where(e => e.Parameter == index).Select(e => (s.Name, Entry: e))).ToList();
                if (expected.Count == 0)
                {
                    expected.Add((SetData.AllSets, new SetEntry(i, 0, int.MinValue)));
                }

                if (m.ParameterSets.Count != expected.Count)
                {
                    diffs.Add(c.Name + " -" + p.Name + ": " + m.ParameterSets.Count + " sets vs " + expected.Count);
                    continue;
                }

                foreach (var (set, e) in expected)
                {
                    if (!m.ParameterSets.TryGetValue(set, out var sm))
                    {
                        diffs.Add(c.Name + " -" + p.Name + ": missing set " + set);
                        continue;
                    }

                    int position = e.Position >= 0 ? e.Position : int.MinValue;
                    if (sm.IsMandatory != e.Mandatory || sm.Position != position || sm.ValueFromPipeline != e.FromPipeline || sm.ValueFromPipelineByPropertyName != e.FromPipelineByPropertyName
                        || sm.ValueFromRemainingArguments != e.FromRemainingArguments)
                    {
                        diffs.Add(c.Name + " -" + p.Name + " [" + set + "]: flags differ");
                    }
                }
            }

            return diffs;
        }

        internal static (int Cmdlets, List<string> Diffs) CheckAll(bool unsafePaging, Func<CmdletData, bool> filter = null)
        {
            var store = MetadataStore.Instance;
            var diffs = new List<string>();
            int n = 0;
            using var sandbox = new Sandbox { UnsafePaging = unsafePaging };
            Sandbox.OnWorker(sandbox.Runspace, () =>
            {
                foreach (string module in store.Modules.OrderBy(m => m, StringComparer.Ordinal))
                {
                    foreach (var version in store.Versions(module))
                    {
                        var cmdlets = store.Load(module, version).Cmdlets.Values.Where(c => filter == null || filter(c)).ToList();
                        if (cmdlets.Count == 0)
                        {
                            continue;
                        }

                        try
                        {
                            sandbox.Ensure(cmdlets);
                        }
                        catch (Exception e)
                        {
                            diffs.Add(module + " " + version + ": definition failed: " + e.Message);
                            continue;
                        }

                        foreach (var c in cmdlets)
                        {
                            n++;
                            if (sandbox.Function(c.Name) is not FunctionInfo fi)
                            {
                                diffs.Add(c.Name + ": not defined");
                                continue;
                            }

                            diffs.AddRange(Compare(c, fi).Select(d => module + " " + version + " " + d));
                        }
                    }
                }

                return 0;
            });
            return (n, diffs);
        }

        [Fact]
        public void EveryShippedProxyMatchesItsMetadata()
        {
            var (n, diffs) = CheckAll(unsafePaging: false);
            _out.WriteLine(n + " cmdlets checked; " + diffs.Count + " differences");
            foreach (var d in diffs.Take(20))
            {
                _out.WriteLine(d);
            }

            int expected = MetadataStore.Instance.Modules.Sum(m => MetadataStore.Instance.Versions(m).Sum(v => MetadataStore.Instance.Load(m, v).Cmdlets.Count));
            Assert.True(expected > 0, "the embedded data has no cmdlets");
            Assert.Equal(expected, n);
            Assert.Empty(diffs);
        }

        [Fact]
        public void TheStoreHasEveryPinnedAndEmbeddedModuleVersion()
        {
            // So the count above covers all the data: checked against the embedded files and pins, not the store's own lists.
            var store = MetadataStore.Instance;
            var embedded = typeof(MetadataStore).Assembly.GetManifestResourceNames().Where(r => r.StartsWith("data/modules/", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
            Assert.Equal(embedded.Count, store.Modules.Sum(m => store.Versions(m).Count));
            using var doc = JsonDocument.Parse(SyntheticMetadata.Embedded("data/releases.json.gz"));
            var pins = doc.RootElement.GetProperty("releases").EnumerateArray().SelectMany(r => r.GetProperty("modules").EnumerateObject())
                .Concat(doc.RootElement.GetProperty("preview").EnumerateObject())
                .Select(p => (Module: p.Name, Version: p.Value.GetString())).Distinct().ToList();
            Assert.NotEmpty(pins);
            Assert.DoesNotContain(pins, p => !embedded.Contains("data/modules/" + p.Module + "/" + p.Version + ".json.gz"));
            Assert.DoesNotContain(pins, p => !store.Versions(p.Module).Any(v => store.VersionText(p.Module, v) == p.Version));
        }

        [Fact]
        public void SupportsPagingVariantIsCaught()
        {
            var (n, diffs) = CheckAll(unsafePaging: true, c => c.Paging);
            Assert.True(n >= 1);
            Assert.Contains(diffs, d => d.Contains("Get-AzStorageFileHandle"));
        }

        [Fact]
        public void StorageFileHandlePagingParametersBindAndBadParameterIsCaught()
        {
            var r = TestSupport.Check("Get-AzStorageFileHandle -ShareName s -First 5 -Skip 1 -IncludeTotalCount\nGet-AzStorageFileHandle -ShareName s -BadParam 1");
            Assert.DoesNotContain(r.Results[0].Errors, e => e.Code == "NamedParameterNotFound");
            Assert.Contains(r.Results[1].Errors, e => e.Code == "NamedParameterNotFound");
        }

        [Theory]
        [InlineData('\'')]
        [InlineData('\u2018')]
        [InlineData('\u2019')]
        [InlineData('\u201A')]
        [InlineData('\u201B')]
        public void QuoteKeepsEverySingleQuoteInsideTheString(char quote)
        {
            // PowerShell ends a single-quoted string at any of these; unescaped, the rest would run as code.
            string value = "a" + quote + ")] $P) }; Remove-Item x #" + quote + quote + "b";
            var ast = System.Management.Automation.Language.Parser.ParseInput(ProxyBuilder.Quote(value), out _, out var errors);
            Assert.Empty(errors);
            var s = Assert.IsType<System.Management.Automation.Language.StringConstantExpressionAst>(
                ast.Find(a => a is System.Management.Automation.Language.StringConstantExpressionAst, true));
            Assert.Equal(value, s.Value);
            Assert.Equal(System.Management.Automation.Language.StringConstantType.SingleQuoted, s.StringConstantType);
            Assert.Single(ast.EndBlock.Statements);
        }

        private const string ModuleJson = """
            {"module":"Az.Test","version":"1.0.0","types":["System.String"],"cmdlets":[{"name":"Get-AzThing","defaultSet":"DEFAULT",
             "parameters":[{"name":"NAME","type":0,"aliases":["ALIAS"]}],"sets":[{"name":"SET","parameters":[[0,1,0]]}]}]}
            """;

        [Theory]
        [InlineData("NAME", "Name\n")]
        [InlineData("ALIAS", "a\u2019)] $P) }; Remove-Item x #")]
        [InlineData("ALIAS", "a'b")]
        [InlineData("SET", "S\u2018et")]
        [InlineData("SET", "S'et")]
        [InlineData("DEFAULT", "D\u201Bx")]
        [InlineData("System.String", "System.String, EvilAssembly")]
        [InlineData("System.String", "System.String,EvilAssembly")]
        [InlineData("System.String", "System.Collections.Generic.List`1[[System.String, EvilAssembly]]")]
        public void HostileMetadataIsRejectedWhenLoaded(string field, string hostile)
        {
            Assert.NotNull(MetadataStore.Instance.Parse(System.Text.Encoding.UTF8.GetBytes(ModuleJson)));
            string json = ModuleJson.Replace("\"" + field + "\"", System.Text.Json.JsonSerializer.Serialize(hostile));
            Assert.Throws<System.IO.InvalidDataException>(() => MetadataStore.Instance.Parse(System.Text.Encoding.UTF8.GetBytes(json)));
        }

        [Theory]
        [InlineData("aliases", "[\"a\u2019)] $P\"]")]
        [InlineData("sets", "[[\"S'et\",0,-1]]")]
        [InlineData("type", "\"System.String, EvilAssembly\"")]
        [InlineData("remaining", "{\"Extra\":[\"S'et\"]}")]
        [InlineData("remaining", "{\"Ex'tra\":[\"S\"]}")]
        public void HostileDynamicParameterDataIsRejected(string field, string hostile)
        {
            string ok = "{\"alwaysDynamic\":[\"AcquirePolicyToken\"],\"cmdlets\":{\"Get-AzThing\":[{\"name\":\"Extra\",\"type\":\"System.String\",\"aliases\":[\"E\"],\"sets\":[[\"S\",0,-1]]}]},"
                + "\"remainingArguments\":{\"Get-AzThing\":{\"Extra\":[\"S\"]}}}";
            string bad = field switch
            {
                "aliases" => ok.Replace("[\"E\"]", hostile),
                "sets" => ok.Replace("[[\"S\",0,-1]]", hostile),
                "remaining" => ok.Replace("{\"Extra\":[\"S\"]}", hostile),
                _ => ok.Replace("\"System.String\"", hostile),
            };
            static void Parse(string json) => MetadataStore.ParseDynamic(
                System.Text.Json.JsonDocument.Parse(json).RootElement,
                new HashSet<string>(),
                new Dictionary<string, List<MetadataStore.DynamicParameter>>(),
                new Dictionary<string, Dictionary<string, HashSet<string>>>());
            Parse(ok);
            Assert.Throws<System.IO.InvalidDataException>(() => Parse(bad));
        }
    }
}
