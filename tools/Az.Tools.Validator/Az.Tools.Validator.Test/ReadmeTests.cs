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
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>The README documents every field and code the validator emits.</summary>
    [Collection(Sequential.Name)]
    public class ReadmeTests
    {
        // Between them, these produce every code (and so every optional field) the validator has.
        private static readonly string[] s_scripts =
        {
            "New-AzVM -Sizee x\nNew-AzStorageAcount\nGet-AzureRmVM\nGet-AzVM -Inf x\nGet-AzVM -Name x -Name y\nGet-AzVM -Name",
            "Get-AzResourceGroup a b c\nNew-AzResourceGroup\nNew-AzStorageAccount -ResourceGroupName r -Name n -Location l -SkuName X",
            "Set-AzKeyVaultSecret -VaultName v -Name n -SecretValue 'p'\nRemove-AzResourceGroup -Name rg -Force $true\nRemove-AzResourceGroup -Force $false",
            "Add-AzAttestationPolicySigner -Signer 'x'\nNew-AzResourceGroup -Name <rg> -Location l\n$x = <y>\nforeach ($a in $b) {",
            "Get-MgUser\nGet-AzVM @p\nImport-Module Contoso\nGet-AzWidget",
            "Enable-AzureRmAlias\nGet-AzureRmVM\nEnable-EntraAzureADAlias\nGet-AzureADUser\nworkflow W { }",
            "New-AzResourceGroupDeployment -ResourceGroupName rg -TemplateFile t.json -storageSkuZq x\n$a ?? $b\nusing module X\nconfiguration C { }\nclass K : NoSuchTypeZq { }",
            "Invoke-Expression 'Get-AzVM'",
            "Write-Output x",
            "Write-Output x\nGet-AzVM",
            "$rg = 'rg'; $app = 'demo'; Get-AzWebAppSlot $rg $app\n$PSDefaultParameterValues['x:y'] = 1\nNew-AzResourceGroup -Name rg",
            "using module $x\nGet-AzVM",
        };

        private static string Readme => File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(ReadmeTests).Assembly.Location), "README.md"));

        [Fact]
        public void TheHelpHasNoPlaceholders()
        {
            // platyPS writes {{ Fill ... }} for anything not described, such as -ProgressAction, which the release pipeline
            // strips only from src/*/help.
            var files = Directory.GetFiles(Path.Combine(Path.GetDirectoryName(typeof(ReadmeTests).Assembly.Location), "help"), "*.md");
            Assert.Contains(files, f => Path.GetFileName(f) == "Test-AzScript.md");
            Assert.All(files, f => Assert.DoesNotMatch(@"\{\{.*?\}\}", File.ReadAllText(f)));
        }

        private static void Walk(JsonElement e, HashSet<string> names, HashSet<string> codes)
        {
            if (e.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in e.EnumerateObject())
                {
                    if (p.Name == "code")
                    {
                        codes.Add(p.Value.GetString());
                    }

                    // Module names are keys under versions.modules, not schema fields.
                    if (!p.Name.StartsWith("Az.", StringComparison.Ordinal))
                    {
                        names.Add(p.Name);
                    }

                    Walk(p.Value, names, codes);
                }
            }
            else if (e.ValueKind == JsonValueKind.Array)
            {
                foreach (var x in e.EnumerateArray())
                {
                    Walk(x, names, codes);
                }
            }
        }

        [Fact]
        public void EveryFieldAndCodeIsDocumented()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var codes = new HashSet<string>(StringComparer.Ordinal);
            var file = Path.Combine(TestSupport.NewDirectory(), "bad.ps1");
            File.WriteAllBytes(file, new byte[] { 0x47, 0x65, 0x74, 0x2D, 0x41, 0x7A, 0x56, 0x4D, 0x20, 0xFF });
            var installed = TestSupport.NewDirectory();
            Directory.CreateDirectory(Path.Combine(installed, "Az.Resources", "99.0.0"));
            File.WriteAllText(Path.Combine(installed, "Az.Resources", "99.0.0", "Az.Resources.psd1"), "@{ ModuleVersion = '99.0.0' }");

            var store = Data.MetadataStore.Instance;
            string preview = store.Modules.Where(m => !store.InRollup(m)).OrderBy(m => m, StringComparer.Ordinal).First();
            string previewCmdlet = store.Load(preview, store.Versions(preview).Last()).Cmdlets.Keys.OrderBy(k => k, StringComparer.Ordinal).First();
            var results = s_scripts.Select(s => TestSupport.Check(s)).ToList();
            results.Add(TestSupport.Check("New-AzResourceGroup -Bogus 1", installed));
            results.Add(TestSupport.Check(previewCmdlet));
            results.Add(TestSupport.Check("using module X\nGet-AzVM", hooks: new Analysis.Hooks { SkipNeutralize = true }));
            results.Add(TestSupport.Check("Get-AzVM", azVersion: "1.0.0"));
            foreach (var r in results)
            {
                using var doc = JsonDocument.Parse(TestSupport.Json(r));
                Walk(doc.RootElement, names, codes);
            }

            var output = TestSupport.RunInProcess("Test-AzScript -LiteralPath " + TestSupport.Quote(file) + " -AsJson", out var ps);
            using (ps)
            using (var doc = JsonDocument.Parse(output.Single().ToString()))
            {
                Walk(doc.RootElement, names, codes);
            }

            // Fields the samples can't produce on their own.
            names.UnionWith(new[] { "errorId", "minimum", "maximum", "requiresModule" });
            string readme = Readme;
            var undocumented = names.Concat(codes).Where(n => !readme.Contains("`" + n + "`", StringComparison.Ordinal) && !readme.Contains("\"" + n + "\":", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.True(undocumented.Count == 0, "not in the README: " + string.Join(", ", undocumented));
            Assert.True(codes.Count >= 32, "the samples should produce most codes, got " + codes.Count + ": " + string.Join(", ", codes.OrderBy(c => c)));
        }
    }
}
