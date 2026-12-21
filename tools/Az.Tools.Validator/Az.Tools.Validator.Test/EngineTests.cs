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
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>Engine behaviour on synthetic scripts, against the embedded metadata.</summary>
    public class EngineTests
    {
        private static ValidationResult Check(string script) => TestSupport.Check(script);

        private static CommandResult One(string script)
        {
            var r = Check(script);
            return Assert.Single(r.Results);
        }

        private static CmdletData Latest(string module, string name)
        {
            var store = MetadataStore.Instance;
            return store.Load(module, store.Versions(module).Last()).Resolve(name);
        }

        // ------------------------------------------------------------ valid forms

        [Theory]
        [InlineData("New-AzResourceGroup -Name rg -Location eastus")]
        [InlineData("new-azresourcegroup -name rg -location eastus")]
        [InlineData("New-AzResourceGroup -ResourceGroupName rg -Loc eastus")]
        [InlineData("New-AzResourceGroup rg eastus")]
        [InlineData("New-AzResourceGroup -Name:rg -Location:'eastus' -Force:$false")]
        [InlineData("New-AzResourceGroup -Name rg -Location eastus -ErrorAction Stop -Verbose -OutVariable o")]
        [InlineData("New-AzResourceGroup -Name rg -Location eastus -ea 0 -wa 0")]
        [InlineData("New-AzResourceGroup -Name rg -Location eastus -WhatIf -Confirm:$false")]
        [InlineData("Az.Resources\\New-AzResourceGroup -Name rg -Location eastus")]
        [InlineData("& New-AzResourceGroup -Name rg -Location eastus")]
        [InlineData("Login-AzAccount -Identity")]
        [InlineData("Get-AzStorageFileHandle -ShareName s -First 5 -Skip 2")]
        public void ValidFormsAreValid(string script)
        {
            var c = One(script);
            Assert.True(c.Status == "valid", string.Join(", ", c.Errors.Select(e => e.Code + ": " + e.Message)));
            Assert.NotNull(c.Source);
        }

        [Fact]
        public void ParametersAreCanonicalInTheOrderWritten()
        {
            var c = One("New-AzResourceGroup -Loc eastus -ResourceGroupName rg -ea 0 -Force");
            Assert.Equal(new[] { "-Location", "-Name", "-ErrorAction", "-Force" }, c.Parameters);
            Assert.Equal(new[] { "-Name", "-Location" }, One("New-AzResourceGroup rg eastus").Parameters);
        }

        // ------------------------------------------------------------ parameter errors

        [Fact]
        public void UnknownParameterHasSuggestions()
        {
            var c = One("New-AzVM -ResourceGroupName rg -Name vm -Sizee 'Standard_B2s'");
            var e = Assert.Single(c.Errors);
            Assert.Equal("NamedParameterNotFound", e.Code);
            Assert.Equal(new[] { "-Sizee" }, e.Parameters);
            Assert.Equal("-Size", e.Suggestions[0]);
        }

        [Fact]
        public void WhatIfNeedsShouldProcess()
        {
            Assert.False(Latest("Az.Compute", "Get-AzVM").ShouldProcess);
            Assert.Contains("NamedParameterNotFound", TestSupport.Codes(One("Get-AzVM -WhatIf")));
        }

        [Fact]
        public void AmbiguousAbbreviationListsTheCandidates()
        {
            var data = Latest("Az.Compute", "New-AzVM");
            var resolver = new ParameterResolver(data);
            string prefix = data.Parameters.Select(p => p.Name.Substring(0, 2)).First(p => resolver.Resolve(p, out var a) == null && a.Count > 1);
            var e = Assert.Single(One("New-AzVM -" + prefix + " x").Errors, x => x.Code == "AmbiguousParameter");
            Assert.True(e.Suggestions.Count > 1);
        }

        [Fact]
        public void StaticParametersWinOverDynamicOnes()
        {
            // An abbreviation that matches one static parameter and a dynamic one (AcquirePolicyToken) binds the static one.
            var store = MetadataStore.Instance;
            var found = store.Modules.Where(store.InRollup).SelectMany(m => store.Load(m, store.Versions(m).Last()).Cmdlets.Values)
                .Select(c => (Cmdlet: c, Static: c.Parameters.Where(p => !p.Dynamic && p.Name.StartsWith("Ac", StringComparison.OrdinalIgnoreCase)).ToList()))
                .First(x => x.Static.Count == 1 && x.Cmdlet.Parameters.Any(p => p.Dynamic && p.Name == "AcquirePolicyToken"));
            var r = One(found.Cmdlet.Name + " -Ac x");
            Assert.DoesNotContain(r.Errors, e => e.Code == "AmbiguousParameter");
            Assert.Contains("-" + found.Static[0].Name, r.Parameters);
        }

        [Fact]
        public void SessionDependentDynamicParametersComeFromTheSurvey()
        {
            // These cmdlets add their context-name parameters only once the user has saved contexts, so SerializedCmdlets
            // leaves them out; the survey of the real modules records them.
            Assert.True(Latest("Az.Accounts", "Select-AzContext").Find("Name").Dynamic);
            Assert.Equal("valid", One("Select-AzContext -Name dev").Status);
            Assert.Equal("valid", One("Remove-AzContext -Name dev -Force").Status);
            var renamed = One("Rename-AzContext dev prod");
            Assert.Equal("valid", renamed.Status);
            Assert.Equal(new[] { "-SourceName", "-TargetName" }, renamed.Parameters);
            var missing = Assert.Single(One("Rename-AzContext -SourceName dev").Errors);
            Assert.Equal("MissingMandatoryParameter", missing.Code);
            Assert.Equal(new[] { "-TargetName" }, missing.Parameters);
        }

        [Fact]
        public void DuplicatesMissingArgumentsAndPositionalErrors()
        {
            Assert.Contains("ParameterAlreadyBound", TestSupport.Codes(One("Get-AzVM -Name x -Name y")));
            Assert.Contains("ParameterAlreadyBound", TestSupport.Codes(One("Get-AzVM -Name x -VMName y")));
            Assert.Contains("MissingArgument", TestSupport.Codes(One("Get-AzVM -Name")));
            Assert.Contains("MissingArgument", TestSupport.Codes(One("Get-AzVM -Name -ResourceGroupName rg")));
            var p = Assert.Single(One("Get-AzResourceGroup a b c").Errors);
            Assert.Equal("PositionalParameterNotFound", p.Code);
            Assert.Null(p.Parameters);

            // Identical values with no positional parameter make StaticParameterBinder throw; errors found without it stand.
            var thrown = One("Get-AzResourceGroup a b x x -Name y -Name z");
            Assert.Equal("invalid", thrown.Status);
            Assert.Contains("ParameterAlreadyBound", TestSupport.Codes(thrown));
            Assert.Equal("InternalError", One("Get-AzResourceGroup a b x x").Reason.Code);
        }

        [Fact]
        public void TwoMissingMandatoryParametersInOneSet()
        {
            var e = Assert.Single(One("New-AzResourceGroup").Errors);
            Assert.Equal("MissingMandatoryParameter", e.Code);
            Assert.Equal(new[] { "-Location", "-Name" }, e.Parameters.OrderBy(x => x, StringComparer.Ordinal));
        }

        [Fact]
        public void PipelineSuppliesMandatoryParametersOnlyDownstream()
        {
            Assert.Equal("valid", Check("Get-AzVM -ResourceGroupName rg | Stop-AzVM -Force").Results.Last().Status);
            Assert.Contains("MissingMandatoryParameter", TestSupport.Codes(One("Stop-AzVM -Force")));
        }

        [Fact]
        public void SwitchFollowedByABoolean()
        {
            var invalid = One("Remove-AzResourceGroup -Name rg -Force $true");
            Assert.Equal("invalid", invalid.Status);
            var e = Assert.Single(invalid.Errors);
            Assert.Equal("SwitchParameterValue", e.Code);
            Assert.Equal(new[] { "-Force", "-Force:$false" }, e.Suggestions);

            // PowerShell binds $true to -Name positionally: it runs, but not as meant.
            var warned = One("Remove-AzResourceGroup -Force $false");
            Assert.Contains(warned.Warnings, w => w.Code == "SwitchParameterValue");
        }

        // Enter-AzVM's -SshArgument takes remaining arguments (ValueFromRemainingArguments) in all its sets, and has no
        // positional parameters; PowerShell binds these as listed.
        [Theory]
        [InlineData("Enter-AzVM -ResourceGroupName rg -Name vm -- -L 8080", "-ResourceGroupName,-Name,-SshArgument")]
        [InlineData("Enter-AzVM -ResourceGroupName rg -Name vm extra1 extra2", "-ResourceGroupName,-Name,-SshArgument")]
        [InlineData("Enter-AzVM -Ip 1.2.3.4 -vvv", "-Ip,-SshArgument")]
        [InlineData("$p = @{ Ip = '1.2.3.4'; vvv = $true }\nEnter-AzVM @p", "-Ip,-SshArgument")]
        [InlineData("Enter-AzVM -Ip 1.2.3.4 -- -L @('x', '')", "-Ip,-SshArgument")]
        [InlineData("Enter-AzVM -Ip 1.2.3.4 -- { hostname }", "-Ip,-SshArgument")]
        [InlineData("Enter-AzVM -Ip 1.2.3.4 -SshArgument -vvv", "-Ip,-SshArgument")]
        [InlineData("Enter-AzVM -Ip 1.2.3.4 -LocalUser -vvv", "-Ip,-LocalUser")]
        public void RemainingArgumentsGoToTheParameterThatTakesThem(string script, string parameters)
        {
            foreach (string azVersion in new[] { null, "Latest" })
            {
                var c = TestSupport.Single(TestSupport.Check(script, TestSupport.NewDirectory(), azVersion: azVersion), "Enter-AzVM");
                Assert.True(c.Status == "valid", string.Join(", ", c.Errors.Select(e => e.Code + ": " + e.Message)));
                Assert.Equal(parameters, string.Join(",", c.Parameters));
            }
        }

        // An abbreviation is a parameter name before it's a remaining argument: PowerShell binds the ssh-style -L to
        // -LocalUser. On a synthetic cmdlet, so a parameter added to a real one can't make the abbreviation ambiguous.
        [Theory]
        [InlineData("-Name vm -L 8080:localhost:80", "-Name,-LocalUser")]
        [InlineData("-Name vm -vvv", "-Name,-" + SyntheticMetadata.RemainingParameter)]
        [InlineData("-Name vm -- -L 8080", "-Name,-" + SyntheticMetadata.RemainingParameter)]
        public void AnAbbreviationBindsBeforeRemainingArguments(string arguments, string parameters)
        {
            foreach (string azVersion in new[] { null, "Latest" })
            {
                var r = TestSupport.Check(SyntheticMetadata.RemoteCmdlet + " " + arguments, TestSupport.NewDirectory(), azVersion: azVersion, store: SyntheticMetadata.Store);
                var c = TestSupport.Single(r, SyntheticMetadata.RemoteCmdlet);
                Assert.True(c.Status == "valid", string.Join(", ", c.Errors.Select(e => e.Code + ": " + e.Message)));
                Assert.Equal(parameters, string.Join(",", c.Parameters));
            }
        }

        [Fact]
        public void RemainingArgumentsAreStillChecked()
        {
            // -SshArgument is [ValidateNotNullOrEmpty()]: PowerShell rejects the empty value, also when it goes with an
            // unknown name, and the sets still need their mandatory parameters (PowerShell binds rg and vm to -SshArgument).
            Assert.Contains("ParameterArgumentValidationError", TestSupport.Codes(One("Enter-AzVM -Ip 1.2.3.4 extra ''")));
            Assert.Contains("ParameterArgumentValidationError", TestSupport.Codes(One("Enter-AzVM -Ip 1.2.3.4 -vvv ''")));
            Assert.Contains("ParameterArgumentValidationError", TestSupport.Codes(One("Enter-AzVM -Ip 1.2.3.4 -vvv:''")));
            Assert.Contains("ParameterArgumentValidationError", TestSupport.Codes(TestSupport.Single(Check("$p = @{ Ip = '1.2.3.4'; vvv = '' }\nEnter-AzVM @p"), "Enter-AzVM")));
            Assert.Contains("MissingMandatoryParameter", TestSupport.Codes(One("Enter-AzVM rg vm")));
            Assert.Contains("AmbiguousParameter", TestSupport.Codes(One("Enter-AzVM -Ip 1.2.3.4 -o x")));

            // Given by name, -SshArgument takes nothing more; given by a key added only in some cases, it may.
            Assert.Equal(new[] { "NamedParameterNotFound" }, TestSupport.Codes(One("Enter-AzVM -Ip 1.2.3.4 -SshArgument foo -vvv")));
            Assert.Equal(new[] { "PositionalParameterNotFound" }, TestSupport.Codes(One("Enter-AzVM -Ip 1.2.3.4 -SshArgument foo extra")));
            foreach (string rest in new[] { "-vvv", "extra" })
            {
                var c = TestSupport.Single(Check("$p = @{ Ip = '1.2.3.4' }\nif ($x) { $p.SshArgument = 'a' }\nEnter-AzVM @p " + rest), "Enter-AzVM");
                Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason?.Code));
            }
        }

        [Fact]
        public void ANameThatMatchesNoParameterIsTheValueOfTheParameterBeforeIt()
        {
            // PowerShell gives -Name the value "-vvv"; a parameter's name, or one with its own value, leaves -Name without one.
            var c = One("Get-AzResourceGroup -Name -vvv");
            Assert.Equal(("valid", "-Name"), (c.Status, string.Join(",", c.Parameters)));
            Assert.Contains("MissingArgument", TestSupport.Codes(One("Get-AzResourceGroup -Name -Location")));
            Assert.Contains("MissingArgument", TestSupport.Codes(One("Get-AzResourceGroup -Name -vvv:3")));
        }

        [Fact]
        public void CmdletsWithoutARemainingArgumentsParameterStillReportUnknownNamesAndExtraValues()
        {
            Assert.Equal(new[] { "NamedParameterNotFound" }, TestSupport.Codes(One("Get-AzVM -ResourceGroupName rg -vvv")));
            Assert.Equal(new[] { "PositionalParameterNotFound" }, TestSupport.Codes(One("New-AzResourceGroup rg eastus extra")));
            Assert.Equal(new[] { "NamedParameterNotFound" }, TestSupport.Codes(One("Export-AzSshConfig -Ip 1.2.3.4 -ConfigFilePath c -vvv")));
        }

        [Fact]
        public void SurveyedRemainingArgumentsAreFlaggedInTheModuleData()
        {
            var store = MetadataStore.Instance;
            Assert.Contains("Enter-AzVM", store.RemainingArguments.Keys);
            foreach (var (cmdlet, parameters) in store.RemainingArguments)
            {
                var data = store.ModulesFor(cmdlet).Select(m => store.Load(m, store.Versions(m).Last()).Resolve(cmdlet)).Single(c => c != null);
                foreach (var (parameter, sets) in parameters)
                {
                    Assert.All(sets, s => Assert.Equal(parameter, data.RemainingIn(s)));
                }
            }

            Assert.False(Latest("Az.Ssh", "Export-AzSshConfig").TakesRemainingArguments);
            Assert.False(Latest("Az.Compute", "Get-AzVM").TakesRemainingArguments);
        }

        // ------------------------------------------------------------ values and placeholders

        [Fact]
        public void LiteralValuesAreChecked()
        {
            var e = Assert.Single(One("New-AzStorageAccount -ResourceGroupName rg -Name sa -Location l -SkuName 'Standard_XYZ'").Errors);
            Assert.Equal("ParameterArgumentValidationError", e.Code);
            Assert.Equal("-SkuName", e.Parameter);
            Assert.Contains("Standard_LRS", e.AllowedValues);
            Assert.Equal("valid", One("New-AzStorageAccount -ResourceGroupName rg -Name sa -Location l -SkuName standard_lrs").Status);
            Assert.Contains("ParameterArgumentValidationError", TestSupport.Codes(One("New-AzResourceGroup -Name '' -Location l")));
        }

        [Fact]
        public void RangeIsChecked()
        {
            var store = MetadataStore.Instance;
            var (cmdlet, parameter) = store.Modules.Where(store.InRollup).SelectMany(m => store.Load(m, store.Versions(m).Last()).Cmdlets.Values)
                .SelectMany(c => c.Parameters.Where(p => p.Maximum != null && int.TryParse(p.Maximum, out int max) && max < int.MaxValue && !p.Dynamic
                    && (p.Type == "System.Int32" || p.Type == "System.Nullable`1[System.Int32]")).Select(p => (c, p)))
                .First();
            var e = Assert.Single(One(cmdlet.Name + " -" + parameter.Name + " " + (long.Parse(parameter.Maximum) + 1)).Errors, x => x.Code == "ParameterArgumentValidationError");
            Assert.Equal(parameter.Maximum, e.Maximum);
        }

        [Fact]
        public void PlaceholdersAreValidAndEchoedSafely()
        {
            var c = One("New-AzStorageAccount -ResourceGroupName $rg -Name ${sa} -Location $env:LOC -SkuName '<sku>' -Kind $(Get-Kind) -AccessTier \"$tier-x\" -Tag $vm.Tags");
            Assert.Equal("valid", c.Status);
            var echoed = c.Placeholders.ToDictionary(p => p.Parameter, p => p.Value);
            Assert.Equal("$rg", echoed["-ResourceGroupName"]);
            Assert.Equal("${sa}", echoed["-Name"]);
            Assert.Equal("$env:LOC", echoed["-Location"]);
            Assert.Equal("'<sku>'", echoed["-SkuName"]);
            Assert.Equal("$(...)", echoed["-Kind"]);
            Assert.Equal("\"...\"", echoed["-AccessTier"]);
            Assert.Equal("$vm.Tags", echoed["-Tag"]);
            Assert.Equal("(...)", One("Get-AzVM -ResourceGroupName rg -Name $lookup.'vm1'").Placeholders.Single(p => p.Parameter == "-Name").Value);

            var remote = One("Invoke-Command { Get-AzVM -Name $using:vmName -ResourceGroupName $using:rg.Name }");
            Assert.Equal(new[] { "$using:vmName", "(...)" }, remote.Placeholders.Select(p => p.Value));
        }

        [Fact]
        public void SecureStringParameterRejectsStrings()
        {
            Assert.Contains("ParameterArgumentTransformationError", TestSupport.Codes(One("Set-AzKeyVaultSecret -VaultName kv -Name n -SecretValue '<secret>'")));
            Assert.Contains("ParameterArgumentTransformationError", TestSupport.Codes(One("Set-AzKeyVaultSecret -VaultName kv -Name n -SecretValue 'p@ss'")));
            Assert.Equal("valid", One("Set-AzKeyVaultSecret -VaultName kv -Name n -SecretValue $secure").Status);
        }

        [Fact]
        public void BarePlaceholdersAreRewrittenWithExactPositions()
        {
            var r = Check("$rg = <resource-group>\nNew-AzResourceGroup -Name <resource-group> -Location 'eastus'");
            var c = Assert.Single(r.Results);
            Assert.Equal("valid", c.Status);
            var w = Assert.Single(c.Warnings);
            Assert.Equal(("UnquotedPlaceholder", 2, 27), (w.Code, w.Line.Value, w.Column.Value));
            Assert.Equal("<resource-group>", c.Placeholders.Single().Value);
            var note = Assert.Single(r.Notes, n => n.Code == "UnquotedPlaceholder");
            Assert.Equal((1, 7), (note.Line.Value, note.Column.Value));
        }

        [Fact]
        public void UnsafeBarePlaceholderStaysAParseError()
        {
            var r = Check("New-AzResourceGroup -Name <it's \"x\"> -Location l");
            Assert.Contains(r.Results, x => x.Errors.Any(e => e.Code == "ParseError" && e.ErrorId == "RedirectionNotSupported"));
        }

        // ------------------------------------------------------------ splats

        [Theory]
        [InlineData("$p = @{ Name = 'rg'; Location = 'l' }\nNew-AzResourceGroup @p", "valid")]
        [InlineData("$p = [ordered]@{ Name = 'rg' }\n$p.Location = 'l'\nNew-AzResourceGroup @p", "valid")]
        [InlineData("$p = @{ Name = 'rg' }\n$p['Location'] = 'l'\nNew-AzResourceGroup @p", "valid")]
        [InlineData("$p = @{ Name = 'rg' }\n$p.Add('Location', 'l')\nNew-AzResourceGroup @p", "valid")]
        [InlineData("$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("$p = @{ Name = 'rg'; Locaton = 'l' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("$p = @{ Name = 'rg'; Location = 'l' }\nNew-AzResourceGroup @p -Location x", "valid")]
        [InlineData("$a = @{ Name = 'rg' }\n$b = @{ Name = 'x'; Location = 'l' }\nNew-AzResourceGroup @a @b", "invalid")]
        [InlineData("$p = @{ Name = 'rg' }\nif ($x) { $p.Location = 'l' }\nNew-AzResourceGroup @p", "unchecked")]
        [InlineData("$p = @{ Name = 'rg'; DnsPrefixZq = 'x' }\nif ($x) { $p.Location = 'l' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("$p = @{ Name = 'rg'; Location = 'l' }\nif ($x) { $p.BogusZq = 1 }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("$p = @{ Name = 'rg' }\nif ($x) { $p.Tag = @{} }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("$p = @{ Name = 'rg'; Location = 'l' }\nif ($x) { $p.Tag = @{}; $p.Force = $true }\nNew-AzResourceGroup @p", "valid")]
        [InlineData("$p = @{ Name = 'rg'; Location = 'l' }\nforeach ($t in $tags) { $p[$t] = 1 }\nNew-AzResourceGroup @p", "unchecked")]
        [InlineData("$p = Get-Params\nNew-AzResourceGroup @p", "unchecked")]
        [InlineData("New-AzResourceGroup @PSBoundParameters", "unchecked")]
        [InlineData("$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p -Bogus 1", "invalid")]
        [InlineData("foreach ($n in $names) {\n  $p = @{ Name = $n; Location = 'l' }\n  New-AzResourceGroup @p\n}", "valid")]
        [InlineData("$a = @{ Name = 'rg' }\n$b = @{ Location = 'l' }\nif ($x) { $b.Name = 'y' }\nNew-AzResourceGroup @a @b", "unchecked")]
        [InlineData("$p = @{ Location = 'l' }\nNew-AzResourceGroup -Name @p", "invalid")]
        [InlineData("$p = @{ Name = 'rg' }\n$p = @{ Name = 'rg'; Location = 'l' }\nNew-AzResourceGroup @p", "unchecked")]
        public void Splats(string script, string status)
        {
            var c = TestSupport.Single(Check(script), "New-AzResourceGroup");
            Assert.True(status == c.Status, c.Status + ": " + string.Join(", ", c.Errors.Select(e => e.Code)) + " " + c.Reason?.Code);
            if (status == "unchecked")
            {
                Assert.Equal("UnresolvedSplat", c.Reason.Code);
            }
        }

        [Fact]
        public void ASplatAfterAParameterIsNotItsValue()
        {
            // PowerShell expands the splat into parameters, so -Name has no value (measured with a function, pwsh 7.6.10).
            string modulePath = Environment.GetEnvironmentVariable("PSModulePath");
            try
            {
                using var ps = System.Management.Automation.PowerShell.Create();
                ps.AddScript("function f { [CmdletBinding()] param($Name, $Location) }\n$p = @{ Location = 'l' }\ntry { f -Name @p; 'bound' } catch { $_.FullyQualifiedErrorId }");
                Assert.StartsWith("MissingArgument", ps.Invoke().Single().ToString());
            }
            finally
            {
                Environment.SetEnvironmentVariable("PSModulePath", modulePath);
            }

            var c = One("$p = @{ Location = 'l' }\nNew-AzResourceGroup -Name @p");
            var e = Assert.Single(c.Errors);
            Assert.Equal(("MissingArgument", "-Name"), (e.Code, e.Parameters.Single()));
        }

        // ------------------------------------------------------------ structure and classification

        [Fact]
        public void CommandsAreFoundEverywhere()
        {
            string script = string.Join("\n",
                "function f { Get-AzVM -Bogus 1 }",
                "class K { [void] M() { Get-AzVM -Bogus 2 } }",
                "foreach ($i in 1..2) { Get-AzVM -Bogus 3 }",
                "try { Get-AzVM -Bogus 4 } catch { }",
                "1..2 | ForEach-Object { Get-AzVM -Bogus 5 }",
                "$x = $(Get-AzVM -Bogus 6)",
                "$h = @{ k = (Get-AzVM -Bogus 7) }",
                "Write-Output 'Get-AzVM -Bogus 8' # Get-AzVM -Bogus 9");
            var r = Check(script);
            Assert.Equal(7, r.Results.Count(x => x.CommandName == "Get-AzVM" && x.Status == "invalid"));
        }

        [Fact]
        public void ScriptDefinedVerbAzFunctionsAndAliasesAreIgnored()
        {
            var r = Check("function Get-AzThing { }\nSet-Alias -Name Get-AzOther -Value Get-AzThing\nGet-AzThing -Any 1\nGet-AzOther");
            Assert.Empty(r.Results);
            Assert.Contains(r.Notes, n => n.Code == "NoAzCommands");
        }

        [Fact]
        public void WorkflowIsUncheckedAndTheRestIsChecked()
        {
            var r = Check("workflow W {\n  Get-AzVM -Bogus 1\n  parallel { Get-AzVM }\n}\nGet-AzVM -Bogus 2");
            Assert.Equal(2, r.Results.Count);
            Assert.Equal("WorkflowNotChecked", r.Results[0].Reason.Code);
            Assert.Equal(("Get-AzVM", 5, "invalid"), (r.Results[1].CommandName, r.Results[1].Line, r.Results[1].Status));
            Assert.DoesNotContain(r.Results, x => x.Errors.Any(e => e.Code == "ParseError"));
        }

        [Theory]
        [InlineData("Get-AzureRmVM -Name x", "RetiredModule", "Get-AzVM")]
        [InlineData("Get-AzureADUser", "RetiredModule", null)]
        [InlineData("Get-MsolUser", "RetiredModule", null)]
        [InlineData("Get-AzureVM -ServiceName s", "RetiredModule", null)]
        [InlineData("Install-Module AzureRM -Force", "RetiredModule", null)]
        [InlineData("Import-Module MSOnline", "RetiredModule", null)]
        [InlineData("Import-Module -Name @('AzureRM', 'Az.Cdn')", "RetiredModule", null)]
        [InlineData("Import-Module -Name @('AzureRM'; 'Az.Cdn')", "RetiredModule", null)]
        [InlineData("Import-Module -FullyQualifiedName @('AzureRM', 'Az.Cdn')", "RetiredModule", null)]
        [InlineData("Install-Module @('AzureRM', $other) -Force", "RetiredModule", null)]
        [InlineData("Login-Azure", "CommandNotFoundException", null)]
        [InlineData("Get-AzVirtualMachineZq", "CommandNotFoundException", null)]
        public void FindTheRightCommand(string script, string code, string suggestion)
        {
            var c = One(script);
            Assert.Equal("invalid", c.Status);
            var e = Assert.Single(c.Errors);
            Assert.Equal(code, e.Code);
            if (suggestion != null)
            {
                Assert.Equal(suggestion, e.Suggestions[0]);
            }
        }

        [Fact]
        public void CommandSuggestionsPreferTheSameVerb()
        {
            var e = Assert.Single(One("New-AzStorageAcount -Name x").Errors);
            Assert.Equal("New-AzStorageAccount", e.Suggestions[0]);
            Assert.All(e.Suggestions, s => Assert.StartsWith("New-", s));
        }

        [Theory]
        [InlineData("Enable-AzureRmAlias\nGet-AzureRmVM", "AzureRmAliasEnabled")]
        [InlineData("Enable-EntraAzureADAlias\nGet-AzureADUser", "AzureADAliasEnabled")]
        [InlineData("Get-MgUser -All", "ModuleNotCovered")]
        [InlineData("Enable-AzPredictor", "ModuleNotCovered")]
        [InlineData("Import-Module Contoso.Tools\nGet-AzWidget", "MayComeFromOtherModule")]
        [InlineData("#Requires -Modules Contoso.Tools\nGet-AzWidget", "MayComeFromOtherModule")]
        public void UncheckedReasons(string script, string reason)
        {
            var c = Check(script).Results.Last();
            Assert.Equal("unchecked", c.Status);
            Assert.Equal(reason, c.Reason.Code);
        }

        [Theory]
        [InlineData(". ./helpers.ps1\nGet-AzMyHelperZq -Name x")]
        [InlineData(". $PSScriptRoot/helpers.ps1\nGet-AzMyHelperZq -Name x")]
        [InlineData(". $path\nGet-AzMyHelperZq -Name x")]
        [InlineData("function Invoke-Helper { Get-AzMyHelperZq -Name x }\n. ./helpers.ps1\nInvoke-Helper")]
        [InlineData("function Import-Helper { . ./helpers.ps1 }\nGet-AzMyHelperZq -Name x")]
        [InlineData("foreach ($f in $files) {\n  Get-AzMyHelperZq -Name x\n  . $f\n}")]
        [InlineData("param($h)\nend { Get-AzMyHelperZq -Name x }\nbegin { . $h }")]
        [InlineData("param($h)\nprocess {\n  if ($_ -eq 2) { Get-AzMyHelperZq -Name x }\n  . $h\n}")]
        [InlineData("$map = @{}\n$map[(Get-AzMyHelperZq -Name x)] = . $h")]
        [InlineData("class TestItem22 {\n  [string] $value = $(Get-AzMyHelperZq -Name x)\n}\n. $h")]
        [InlineData("class TestItem22b {\n  [string] Read() { return (Get-AzMyHelperZq -Name x) }\n}\n. $h")]
        [InlineData("using module 'Microsoft.Graph.Examples/Helpers.psm1'\nGet-AzMyHelperZq -Name x")]
        [InlineData("Import-Module ./Microsoft.PowerShell.Examples/Helpers.psm1\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module ./helpers.psm1\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module Contoso.Tools\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module @{ ModuleName = 'Contoso.Tools'; ModuleVersion = '1.0' }\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module \"$root/helpers.psm1\"\nGet-AzMyHelperZq -Name x")]
        [InlineData("Get-AzMyHelperZq -Name x\nusing module Contoso.Tools")]
        public void ADotSourcedScriptOrUsingModuleMayProvideAnUnknownName(string script)
        {
            // A dot-sourced script may define functions in the script's scope (from where it runs on, or for code that may
            // run later: a function, script block, class, another named block, the next process input, or the left side
            // of an assignment, which runs after the right); a using module statement applies to the whole script; a path
            // is another module whatever its name looks like.
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "Get-AzMyHelperZq");
            Assert.Equal(("unchecked", "MayComeFromOtherModule"), (c.Status, c.Reason.Code));
        }

        [Theory]
        [InlineData("Get-AzMyHelperZq -Name x\n. ./helpers.ps1")]
        [InlineData("& ./helpers.ps1\nGet-AzMyHelperZq -Name x")]
        [InlineData(". { Write-Output hi }\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module Az.Compute\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module @{ ModuleName = 'Az.Compute'; ModuleVersion = '1.0' }\nGet-AzMyHelperZq -Name x")]
        [InlineData("using module @{\n  ModuleName = 'Az.Compute'\n  ModuleVersion = '1.0'\n}\nGet-AzMyHelperZq -Name x")]
        public void AnUnknownNameNothingCanProvideStaysInvalid(string script)
        {
            // Before the dot-source; the call operator, whose functions don't last; a script block literal; an Az module.
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "Get-AzMyHelperZq");
            Assert.Equal("CommandNotFoundException", Assert.Single(c.Errors).Code);
        }

        [Theory]
        [InlineData(". ./helpers.ps1\nGet-AzVM -Typo 1")]
        [InlineData("using module Contoso.Tools\nGet-AzVM -Typo 1")]
        public void KnownCmdletsAreStillCheckedAfterADotSourceOrUsingModule(string script)
        {
            Assert.Equal("NamedParameterNotFound", Assert.Single(Assert.Single(Check(script).Results, x => x.CommandName == "Get-AzVM").Errors).Code);
        }

        [Fact]
        public void TemplateParametersAreNotChecked()
        {
            var store = MetadataStore.Instance;
            var templates = store.Modules.Where(store.InRollup).SelectMany(m => store.Load(m, store.Versions(m).Last()).Cmdlets.Values).Where(c => c.Template).Select(c => c.Name).ToList();
            Assert.Contains("New-AzResourceGroupDeployment", templates);
            Assert.Contains(templates, t => t.Contains("DeploymentStack"));
            Assert.DoesNotContain("New-AzTemplateSpec", templates);

            var c = One("New-AzResourceGroupDeployment -ResourceGroupName rg -TemplateFile ./t.json -storageName x -sku:y");
            Assert.Equal("valid", c.Status);
            var info = Assert.Single(c.Info, i => i.Code == "TemplateParametersNotChecked");
            Assert.Equal(new[] { "-storageName", "-sku" }, info.Parameters);

            // The template cmdlets are the deployment cmdlets that take a template file, whichever Az release added them: none
            // missing (their template parameters would be reported as not found), and no others.
            var deployments = store.Modules.Where(store.InRollup).SelectMany(m => store.Load(m, store.Versions(m).Last()).Cmdlets.Values)
                .Where(d => d.Find("TemplateFile") != null && d.Name.Contains("Deployment", StringComparison.Ordinal)).Select(d => d.Name);
            Assert.Equal(deployments.OrderBy(t => t, StringComparer.Ordinal), templates.OrderBy(t => t, StringComparer.Ordinal));
            string stack = templates.Where(t => t.StartsWith("New-", StringComparison.Ordinal) && t.Contains("DeploymentStack")).OrderBy(t => t, StringComparer.Ordinal).First();
            var s = One(stack + " -Name s -TemplateFile ./t.json -vnetName x");
            Assert.DoesNotContain(s.Errors, e => e.Code == "NamedParameterNotFound");
            Assert.Equal(new[] { "-vnetName" }, Assert.Single(s.Info, i => i.Code == "TemplateParametersNotChecked").Parameters);
        }

        [Fact]
        public void OtherBinderErrorIdsPassThroughWithoutTheirMessages()
        {
            var plain = CommandChecker.BinderFinding("SomeNewBindingError", null, "Get-AzVM");
            Assert.Equal(("SomeNewBindingError", "Get-AzVM: the parameters can't be bound (SomeNewBindingError)."), (plain.Code, plain.Message));
            var named = CommandChecker.BinderFinding("SomeNewBindingError", "Name", "Get-AzVM");
            Assert.Equal(new[] { "-Name" }, named.Parameters);
        }

        [Fact]
        public void PreviewModuleNotInstalledNeedsInstalling()
        {
            var store = MetadataStore.Instance;
            string module = store.Modules.Where(m => !store.InRollup(m)).OrderBy(m => m, StringComparer.Ordinal).First();
            string name = store.Load(module, store.Versions(module).Last()).Cmdlets.Keys.OrderBy(k => k, StringComparer.Ordinal).First();
            var c = One(name);
            Assert.Equal(module, c.RequiresModule);
            Assert.Contains(c.Info, i => i.Code == "RequiresModule");
            Assert.Null(One("Get-AzVM").RequiresModule);
        }

        // ------------------------------------------------------------ parse errors and notes

        [Fact]
        public void ParseErrorsAreResultsAndOtherCommandsAreStillChecked()
        {
            var r = Check("Get-AzVM -Bogus 1\nforeach ($vm in Get-AzVM) {\n    Stop-AzVM -Id $vm.Id -Force\r\nNew-AzResourceGroup -Name rg -Location l");
            Assert.Equal("invalid", r.Status);
            var parse = Assert.Single(r.Results, x => x.CommandName == null);
            Assert.Equal("MissingEndCurlyBrace", parse.Errors.Single().ErrorId);
            Assert.Equal("valid", TestSupport.Single(r, "New-AzResourceGroup").Status);
            Assert.Equal(4, TestSupport.Single(r, "New-AzResourceGroup").Line);
        }

        [Fact]
        public void TypesFromUnloadedModulesAreANote()
        {
            var r = Check("class Vm : Microsoft.Azure.Commands.Compute.Models.PSVirtualMachine { }\nGet-AzVM");
            Assert.Equal("valid", r.Status);
            Assert.Contains(r.Notes, n => n.Code == "TypeNotChecked");
        }

        [Theory]
        [InlineData("Get-AzVM && Get-AzVM", "&&")]
        [InlineData("Get-AzVM || Get-AzVM", "||")]
        [InlineData("$a = $b ? 1 : 2", "?:")]
        [InlineData("$a = $b ?? 1", "??")]
        [InlineData("$a ??= 1", "??=")]
        [InlineData("${a}?.b", "?.")]
        [InlineData("${a}?[0]", "?[]")]
        [InlineData("Get-AzVM &", "&")]
        [InlineData("function f { clean { } }", "clean")]
        public void PowerShell7SyntaxIsNoted(string script, string construct)
        {
            Assert.Contains(Check(script).Notes, n => n.Code == "PowerShell7Syntax" && n.Construct == construct && n.Line == 1);
        }

        [Fact]
        public void NothingCheckedIsUnchecked()
        {
            var r = Check("Write-Output 'hello'\naz group list");
            Assert.Equal("unchecked", r.Status);
            Assert.False(r.IsValid);
            var note = Assert.Single(r.Notes);
            Assert.Equal("NoAzCommands", note.Code);
            Assert.Equal(
                "{\"schemaVersion\":\"1.0\",\"status\":\"unchecked\",\"isValid\":false,\"summary\":{\"commands\":0,\"valid\":0,\"invalid\":0,\"unchecked\":0},"
                + "\"results\":[],\"notes\":[{\"code\":\"NoAzCommands\",\"message\":\"No Az PowerShell commands were found; nothing was checked.\",\"index\":0}],"
                + "\"versions\":{\"powerShell\":\"7.4.7\",\"validator\":\"" + Engine.ValidatorVersion + "\",\"data\":[" + string.Join(",", MetadataStore.Instance.Releases.Select(x => "\"" + x.Version + "\"").Reverse()) + "],\"target\":\"installed\"}}",
                TestSupport.Json(r));

            var iex = Check("Invoke-Expression 'Get-AzVM -Name x'");
            Assert.Equal("unchecked", iex.Status);
            Assert.Contains(iex.Notes, n => n.Code == "AzNotChecked");
            Assert.DoesNotContain(iex.Notes, n => n.Code == "NoAzCommands");
        }

        [Fact]
        public void TheManifestProjectAndEngineReportOneVersion()
        {
            // A version bump has to change the manifest and Directory.Build.props together; the engine reports the assembly's.
            string dir = Path.Combine(Path.GetDirectoryName(typeof(EngineTests).Assembly.Location), "version");
            string manifest = ManifestReader.Read(Path.Combine(dir, "Az.Tools.Validator.psd1")).ModuleVersion;
            string project = XDocument.Load(Path.Combine(dir, "Directory.Build.props")).Descendants("Version").Single().Value;
            Assert.False(string.IsNullOrEmpty(manifest));
            Assert.Equal(manifest, project);
            Assert.Equal(manifest, Engine.ValidatorVersion);
        }

        [Fact]
        public void BlankedWordsAreNotIgnoredCommands()
        {
            var r = Check("using module Contoso.Tools\nusing assembly .\\x.dll\nconfiguration 'C' { Node x { } }\nGet-AzVM");
            Assert.Equal("valid", r.Status);
            Assert.DoesNotContain(r.Notes, n => n.Code == "IgnoredCommands");
            Assert.Equal(2, r.Notes.Count(n => n.Code == "UsingStatementNotChecked"));
            Assert.Single(r.Notes, n => n.Code == "ConfigurationNotChecked");
        }

        [Fact]
        public void SeveralInputsAreNumbered()
        {
            var r = TestSupport.Check(new[] { "Get-AzVM", "Get-AzVM -Bogus 1", string.Empty });
            Assert.Equal(new[] { 0, 1 }, r.Results.Select(x => x.Index));
            Assert.Equal("invalid", r.Status);
            Assert.Contains(r.Notes, n => n.Code == "NoAzCommands" && n.Index == 2);
        }

        [Fact]
        public void AnInputWithNoAzCommandsDoesNotMakeTheResultUnchecked()
        {
            // The code blocks of one answer: a setup line or sample output alongside the Az code.
            var r = TestSupport.Check(new[] { "New-AzResourceGroup -Name rg -Location eastus", "Write-Output 'done'\nName  Location" });
            Assert.Equal("valid", r.Status);
            Assert.True(r.IsValid);
            var note = Assert.Single(r.Notes);
            Assert.Equal(("NoAzCommands", 1), (note.Code, note.Index));

            Assert.Equal("unchecked", TestSupport.Check(new[] { "Write-Output 'a'", "az group list" }).Status);
            Assert.Equal("invalid", TestSupport.Check(new[] { "Get-AzVM -Bogus 1", "Write-Output 'a'" }).Status);
        }

        [Fact]
        public void AzCodeOnlyInStringsRunAsCodeMakesTheResultUnchecked()
        {
            Assert.Equal("unchecked", TestSupport.Check(new[] { "Get-AzVM -Name vm", "Invoke-Expression 'Get-AzVM -Name x'" }).Status);

            // Within one input, as before: commands that were checked decide the status, and the string is a note.
            var one = Check("Get-AzVM -Name vm\nInvoke-Expression 'Get-AzVM -Name x'");
            Assert.Equal("valid", one.Status);
            Assert.Contains(one.Notes, n => n.Code == "AzNotChecked");
        }

        [Fact]
        public void SeveralParseErrorsOnALineAreOneResult()
        {
            // Pasted table output: 14 errors on the separator line, one on the next.
            var r = Check("Get-AzVM\n----------------- ---- --------\nrg1 vm1 eastus");
            Assert.Equal(3, r.Summary.Commands);
            var line2 = Assert.Single(r.Results, x => x.Line == 2).Errors.Single();
            Assert.Equal(("ParseError", "OperatorRequiresVariableOrProperty", 14), (line2.Code, line2.ErrorId, line2.Count));
            Assert.Equal(3, Assert.Single(r.Results, x => x.Line == 2).Column);
            var line3 = Assert.Single(r.Results, x => x.Line == 3).Errors.Single();
            Assert.Equal(("UnexpectedToken", (int?)null), (line3.ErrorId, line3.Count));
            Assert.Contains("\"errorId\":\"OperatorRequiresVariableOrProperty\",\"count\":14", TestSupport.Json(r));
        }

        // ------------------------------------------------------------ Which Az version is checked

        private static string InstallFake(params (string Module, string Version, string Exports)[] modules)
        {
            string root = TestSupport.NewDirectory();
            foreach (var (module, version, exports) in modules)
            {
                string dir = Path.Combine(root, module, version);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, module + ".psd1"), "@{ ModuleVersion = '" + version + "'; CmdletsToExport = @(" + (exports ?? string.Empty) + "); FunctionsToExport = @(); AliasesToExport = @() }");
            }

            return root;
        }

        /// <summary>One installed module whose manifest has these export keys, as written.</summary>
        private static string InstallManifest(string module, string version, string exportKeys)
        {
            string root = TestSupport.NewDirectory();
            string dir = Path.Combine(root, module, version);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, module + ".psd1"), "@{\n    ModuleVersion = '" + version + "'\n" + exportKeys + "\n}\n");
            return root;
        }

        [Fact]
        public void InstalledVersionsSelectTheMetadata()
        {
            // A module with two versions in the data, whichever releases it has.
            const string module = SyntheticMetadata.VersionedModule, oldest = SyntheticMetadata.OldVersion, newest = SyntheticMetadata.NewVersion;
            const string Good = SyntheticMetadata.VersionedCmdlet + " -Name x", Bad = Good + " -Bogus 1";
            ValidationResult Run(string script, string modules) => TestSupport.Check(script, modules, store: SyntheticMetadata.Store);

            var exact = Run(Bad, InstallFake((module, oldest, null)));
            Assert.Equal((oldest, oldest), (exact.Versions.Modules[module].Installed, exact.Versions.Modules[module].Checked));
            Assert.Equal("invalid", exact.Status);

            var newer = Run(Bad, InstallFake((module, "99.0.0", null)));
            Assert.Equal(newest, newer.Versions.Modules[module].Checked);
            Assert.Equal("MetadataVersionUnavailable", newer.Results.Single().Reason.Code);
            Assert.Equal("valid", Run(Good, InstallFake((module, "99.0.0", null))).Status);

            var older = Run(Bad, InstallFake((module, "0.0.1", null)));
            Assert.Equal(oldest, older.Versions.Modules[module].Checked);

            var none = Run(Bad, TestSupport.NewDirectory());
            Assert.Null(none.Versions.Modules[module].Installed);
            Assert.Equal(newest, none.Versions.Modules[module].Checked);

            var two = Run(Bad, InstallFake((module, oldest, null), (module, newest, null)));
            Assert.Equal(newest, two.Versions.Modules[module].Installed);
        }

        [Fact]
        public void ScriptPinsSelectTheMetadata()
        {
            // A pin selects the older of two versions in the data, whichever releases it has.
            var store = SyntheticMetadata.Store;
            const string module = SyntheticMetadata.VersionedModule, oldest = SyntheticMetadata.OldVersion, Command = SyntheticMetadata.VersionedCmdlet + " -Name x";
            string installed = InstallFake((module, "99.0.0", null));
            string Checked(string script) => TestSupport.Check(script, installed, store: store).Versions.Modules[module].Checked;
            Assert.Equal(SyntheticMetadata.NewVersion, Checked(Command));
            Assert.Equal(oldest, Checked("#Requires -Modules @{ ModuleName = '" + module + "'; RequiredVersion = '" + oldest + "' }\n" + Command));
            Assert.Equal(oldest, Checked("Import-Module " + module + " -RequiredVersion " + oldest + "\n" + Command));

            var release = store.Releases.Last();
            Assert.Equal((oldest, oldest), (release.Modules[module], Checked("#Requires -Modules @{ ModuleName = 'Az'; RequiredVersion = '" + release.Version + "' }\n" + Command)));
        }

        [Fact]
        public void EachCommandIsBoundAgainstTheVersionChosenForIt()
        {
            // Before and after an import that pins a version, one cmdlet is checked against two versions. Each command must be
            // bound against its own, in either order, whatever was bound before in this call or an earlier one (C2).
            const string module = SyntheticMetadata.VersionedModule, oldest = SyntheticMetadata.OldVersion, newest = SyntheticMetadata.NewVersion;
            const string cmdlet = SyntheticMetadata.VersionedCmdlet;
            string call = cmdlet + " -" + SyntheticMetadata.AddedParameter + " 'x'";
            string newThenOld = call + "\nImport-Module " + module + " -RequiredVersion " + oldest + "\n" + call;
            string oldThenNew = call + "\nImport-Module " + module + " -RequiredVersion " + newest + "\n" + call;
            string none = TestSupport.NewDirectory(), installedOld = InstallFake((module, oldest, null));
            string Run(string script, string modules, string azVersion)
            {
                var r = TestSupport.Check(script, modules, azVersion: azVersion, store: SyntheticMetadata.Store);
                return string.Join("; ", r.Results.Where(x => x.CommandName == cmdlet).Select(x => x.Line + " " + x.Status + " " + (x.Reason?.Code
                    ?? string.Join(",", x.Errors.Select(e => e.Code).Where(e => e == "NamedParameterNotFound")))).Select(s => s.TrimEnd()));
            }

            for (int i = 0; i < 2; i++)
            {
                // The newest version has the parameter and the oldest doesn't. Before the import, the command is checked against
                // the version it has without it (the newest, or the installed oldest), so a finding there is unchecked.
                Assert.Equal("1 valid; 3 invalid NamedParameterNotFound", Run(newThenOld, none, "Latest"));
                Assert.Equal("1 unchecked MetadataVersionUnavailable; 3 valid", Run(oldThenNew, installedOld, null));
            }
        }

        // ------------------------------------------------------------ Values PowerShell converts, splats, aliases, --

        [Theory]
        [InlineData("'2,048'")]
        [InlineData("' 2048 '")]
        [InlineData("'2KB'")]
        [InlineData("2048.0")]
        [InlineData("'0x800'")]
        public void AValueIsCheckedAfterTheConversionPowerShellApplies(string keySize)
        {
            // -KeySize is an [int] with ValidateSet(2048, 3072, 4096, ...): PowerShell converts each of these to 2048 first.
            string script = "New-AzKeyVaultCertificatePolicy -IssuerName Self -SubjectName 'CN=demo' -KeySize " + keySize + " -SecretContentType application/x-pkcs12";
            var c = One(script);
            Assert.True(c.Status == "valid", string.Join(", ", c.Errors.Select(e => e.Code)));
            Assert.Equal("ParameterArgumentValidationError", Assert.Single(One(script.Replace(keySize, "'1,024'")).Errors).Code);
        }

        [Theory]
        [InlineData("System.Int32", null, "1", "10", false, "10.4", false)]
        [InlineData("System.Int32", null, "1", "10", false, "10.6", true)]
        [InlineData("System.Int32", null, "1", "10", false, "'0x5'", false)]
        [InlineData("System.Int32", null, null, null, true, "$null", false)]
        [InlineData("System.Int32", null, null, null, true, "''", false)]
        [InlineData("System.Nullable`1[System.Int32]", null, null, null, true, "$null", true)]
        [InlineData("System.String", null, null, null, true, "''", true)]
        [InlineData("System.String", "1,Basic", null, null, false, "1.0", false)]
        [InlineData("System.String", "1,Basic", null, null, false, "basic", false)]
        [InlineData("System.String", "1,Basic", null, null, false, "x", true)]
        [InlineData("System.String[]", "a,b", null, null, false, "'a','c'", true)]
        [InlineData("System.UInt32", null, "1", "10", false, "'-1'", false)]
        [InlineData("System.UInt32", null, "1", "100", false, "101", true)]
        [InlineData("System.Nullable`1[System.UInt32]", null, "5", "10", false, "1", true)]
        [InlineData("System.Single", null, "0", "1", false, "2", true)]
        [InlineData("System.Object[]", null, null, null, true, "$null", true)]
        [InlineData("System.Int32[]", null, null, null, true, "($null)", true)]
        [InlineData("System.Int32[]", null, null, null, true, "@($null)", false)]
        [InlineData("System.Int32[]", null, null, null, true, "$null, 1", false)]
        [InlineData("System.String", "RSA,EC", null, null, false, "'RS\u200BA'", false)]
        [InlineData("System.String", "RSA,EC", null, null, false, "'R\u00ADSA'", false)]
        [InlineData("System.String", "RSA,EC", null, null, false, "'RSB'", true)]
        [InlineData("Microsoft.Azure.Commands.Network.DevicePathEnum", "Primary,Secondary", null, null, false, "x", false)]
        public void LiteralsAreValidatedAsTheirConvertedValue(string type, string set, string min, string max, bool notNullOrEmpty, string value, bool error)
        {
            // Probed against real binding on pwsh 7.6: an [int] takes 10.4 as 10, '0x5' as 5, and $null or '' as 0; a
            // number given to a [string] keeps its text when written as an argument; enums and '-1' for a [uint32] fail to
            // convert, which isn't reported. A lone $null is a null array (@($null) isn't); ValidateSet compares as the
            // invariant culture does, ignoring a zero-width space or soft hyphen.
            var p = new ParameterData { Name = "X", Type = type, ValidateSet = set?.Split(','), Minimum = min, Maximum = max, NotNullOrEmpty = notNullOrEmpty };
            var ast = System.Management.Automation.Language.Parser.ParseInput("f -X " + value, out _, out _);
            var argument = ((System.Management.Automation.Language.CommandAst)ast.EndBlock.Statements[0].Find(a => a is System.Management.Automation.Language.CommandAst, true)).CommandElements[2];
            var f = Values.Check(p, Values.Classify(argument, new Parsing.ParsedInput()));
            Assert.Equal(error, f != null);
        }

        [Theory]
        [InlineData("New-AzResourceGroup -- rg eastus")]
        [InlineData("New-AzResourceGroup -Location eastus -Name -- rg")]
        [InlineData("New-AzResourceGroup -- -Name eastus")]
        public void DoubleDashEndsTheParameters(string script)
        {
            // After --, every argument is a value, even one that starts with a dash; -Name -- rg gives -Name the value rg.
            var c = One(script);
            Assert.True(c.Status == "valid", string.Join(", ", c.Errors.Select(e => e.Code)));
            Assert.Equal("PositionalParameterNotFound", Assert.Single(One("New-AzResourceGroup -Name rg -Location eastus -- -Force").Errors).Code);
        }

        [Theory]
        [InlineData("$a = @('rg', 'eastus'); New-AzResourceGroup -Name @a")]
        [InlineData("function New-Group { New-AzResourceGroup -Name @args }")]
        [InlineData("New-AzResourceGroup -Name @PSBoundParameters")]
        [InlineData("$h = @{ Location = 'eastus' }; New-AzResourceGroup -Name @h rg")]
        [InlineData("$h = @{ Location = 'eastus' }; New-AzResourceGroup -Name @h -- rg")]
        public void AParameterBeforeASplatThatMaySupplyItsValueIsUnchecked(string script)
        {
            // An array splat is positional arguments: -Name @a gives -Name the first element. After a hashtable splat,
            // -Name takes the next value (probed: -Name @h rg gives -Name rg).
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason.Code));
            Assert.Equal("MissingArgument", Assert.Single(One("$h = @{ Location = 'eastus' }; New-AzResourceGroup -Name @h").Errors).Code);
            Assert.Equal("MissingArgument", Assert.Single(One("$h = @{ Location = 'eastus' }; New-AzResourceGroup -Name @h -Force").Errors).Code);

            // The values after the splat go to the parameter before it (Stop to -ErrorAction), not to positions.
            var key = One("$p = @{ ResourceGroupName = 'rg'; AutomationAccountName = 'aa' }; New-AzAutomationKey -ErrorAction @p Stop Primary");
            Assert.Equal(("unchecked", "UnresolvedSplat"), (key.Status, key.Reason.Code));
        }

        [Theory]
        [InlineData("$p = @{ Name = 'rg' }; $q = $p; $q.Location = 'eastus'; New-AzResourceGroup @p")]
        [InlineData("function Add-Location($h) { $h.Location = 'eastus' }\n$p = @{ Name = 'rg' }; Add-Location $p; New-AzResourceGroup @p")]
        [InlineData("function Add-Location { $p.Location = 'eastus' }\n$p = @{ Name = 'rg' }; Add-Location; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; $p | Add-Location; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; $all = @($p); New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; $x.Merge($p); New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; $script:p.Location = 'eastus'; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; $p.Merge(@{ Location = 'eastus' }); New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; $q = $p.SyncRoot; $q.Location = 'eastus'; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; foreach ($q in $p) { $q.Location = 'eastus' }; New-AzResourceGroup @p")]
        [InlineData("$p = @{}; $p.Name, $p.Location = 'rg', 'eastus'; New-AzResourceGroup @p")]
        [InlineData("function Set-Location2 { $p.Location = 'eastus' }\nfunction Invoke-Create {\n $p = @{ Name = 'rg' }\n Set-Location2\n New-AzResourceGroup @p\n}\nInvoke-Create")]
        [InlineData("function Set-Location2 {\n if ($x) { $p = @{} }\n $p.Location = 'eastus'\n}\nfunction Invoke-Create {\n $p = @{ Name = 'rg' }\n Set-Location2\n New-AzResourceGroup @p\n}")]
        [InlineData("function Set-Location2 { $p = @{}; $script:p.Location = 'eastus' }\n$p = @{ Name = 'rg' }\nSet-Location2\nNew-AzResourceGroup @p")]
        [InlineData("$p = @{ Location = 'eastus' }; $p.Name++; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Location = 'eastus' }; $p['Name']--; New-AzResourceGroup @p")]
        public void ASplatWhoseHashtableMayChangeOutOfSightIsUnchecked(string script)
        {
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason.Code));
        }

        [Theory]
        [InlineData("$p = @{ Name = 'rg' }; if ($p.Count -gt 0) { New-AzResourceGroup @p }")]
        [InlineData("$p = @{ Name = 'rg' }; Write-Output \"$($p.Name) $p\"; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; if ($p.ContainsKey('Name') -and -not $p['Location']) { }; New-AzResourceGroup @p")]
        [InlineData("$p = @{ Name = 'rg' }; if ($p) { }; New-AzResourceGroup @p; New-AzResourceGroup @p")]
        [InlineData("function Set-Other { $p = @{}; $p.Location = 'eastus' }\nfunction Invoke-Create {\n $p = @{ Name = 'rg' }\n Set-Other\n New-AzResourceGroup @p\n}")]
        [InlineData("$p = @{ Location = 'eastus' }\nfunction Invoke-Create {\n $p = @{ Name = 'rg' }\n New-AzResourceGroup @p\n}")]
        public void ReadingASplatsHashtableKeepsItResolved(string script)
        {
            // Another function's own $p, or the script-level $p, isn't the $p a function assigns itself.
            Assert.All(Check(script).Results.Where(x => x.CommandName == "New-AzResourceGroup"), c => Assert.Equal("MissingMandatoryParameter", Assert.Single(c.Errors).Code));
        }

        // A command that may replace, clear or remove the splatted variable before the call (by name, a pattern, a name that
        // can't be read or one from the pipeline, or a path written on the variable: drive) leaves its keys unknown.
        [Theory]
        [InlineData("Set-Variable -Name p -Value @{ Name = 'rg'; Location = 'eastus' }")]
        [InlineData("Set-Variable p @{ Name = 'rg'; Location = 'eastus' }")]
        [InlineData("sv -Name 'q', 'p' -Value 1")]
        [InlineData("set p 1")]
        [InlineData("Microsoft.PowerShell.Utility\\Set-Variable -Na p -Va 1")]
        [InlineData("[pscustomobject]@{ Name = 'p' } | Set-Variable -Value 1")]
        [InlineData("New-Variable -Name p -Value @{} -Force")]
        [InlineData("nv p @{} -Force")]
        [InlineData("Clear-Variable p")]
        [InlineData("clv -Name p")]
        [InlineData("Remove-Variable p")]
        [InlineData("rv -Name P*")]
        [InlineData("Remove-Variable -Name 'p['")]
        [InlineData("Remove-Variable -Name $name")]
        [InlineData("Remove-Variable @names")]
        [InlineData("Set-Item variable:p @{ Name = 'rg'; Location = 'eastus' }")]
        [InlineData("si -Path Variable:\\p -Value @{}")]
        [InlineData("Set-Item -LiteralPath 'variable:/p' -Value @{}")]
        [InlineData("New-Item variable:p -Value @{} -Force")]
        [InlineData("ni -Path variable: -Name p -Value @{}")]
        [InlineData("Clear-Item variable:p")]
        [InlineData("cli -Path Microsoft.PowerShell.Core\\Variable::p")]
        [InlineData("Remove-Item variable:p")]
        [InlineData("ri variable:\\p")]
        [InlineData("del variable:p")]
        [InlineData("Remove-Item \"variable:$name\"")]
        [InlineData("Set-Item variable:.\\p @{}")]
        [InlineData("Push-Location Variable:\\; Set-Item p @{}; Pop-Location")]
        [InlineData("${variable:p} = @{ Name = 'rg'; Location = 'eastus' }")]
        [InlineData("$variable:p = @{}")]
        [InlineData("function Reset { Set-Variable -Name p -Value @{} -Scope 1 }\nReset")]
        [InlineData("1..2 | ForEach-Object { Remove-Variable p }")]
        public void ACommandThatMayReplaceTheSplatVariableMakesItUnresolved(string write)
        {
            var c = Assert.Single(Check("$p = @{ Name = 'rg' }\n" + write + "\nNew-AzResourceGroup @p").Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason?.Code));

            // Later in a loop that repeats the call, it may run before the next one.
            var loop = Assert.Single(Check("$p = @{ Name = 'rg' }\nforeach ($i in 1..2) {\n New-AzResourceGroup @p\n " + write + "\n}").Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(("unchecked", "UnresolvedSplat"), (loop.Status, loop.Reason?.Code));
        }

        [Theory]
        [InlineData("Set-Variable -Name q -Value @{}")]
        [InlineData("Set-Variable q @{}")]
        [InlineData("sv q @{ Name = 'x' }")]
        [InlineData("Remove-Variable -Name pq, 'q*'")]
        [InlineData("Get-Variable p")]
        [InlineData("Remove-Item ./p.txt")]
        [InlineData("Set-Item q 1")]
        [InlineData("Remove-Item \"C:\\temp\\$name\"")]
        [InlineData("Set-Item env:p 1")]
        [InlineData("Set-Item variable:q 1")]
        [InlineData("Set-Location C:\\temp\nRemove-Item p.txt")]
        [InlineData("Set-Variable -Name \"q$i\" -Value 1")]
        public void AVariableCommandOnAnotherNameChangesNothing(string write)
        {
            // A relative path counts only when the script sets its location to the variable: drive (by its text), an
            // expandable path only when its text before the first variable is on that drive, and an expandable name only
            // when the splat's name starts with that text.
            foreach (string script in new[] { "$p = @{ Name = 'rg' }\n" + write + "\nNew-AzResourceGroup @p", "$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p\n" + write })
            {
                var c = Assert.Single(Check(script).Results, x => x.CommandName == "New-AzResourceGroup");
                Assert.Equal("MissingMandatoryParameter", Assert.Single(c.Errors).Code);
            }

            // After the call (not in a loop), even one on its name can't change the hashtable it used.
            Assert.Equal("MissingMandatoryParameter", Assert.Single(One("$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p\nSet-Variable p @{}\nRemove-Item variable:p").Errors).Code);
        }

        // A write may run before the call however they're written: in the call's own arguments, before a script block that
        // runs the call later, or in a switch over several values.
        [Theory]
        [InlineData("$p = @{ Name = 'rg' }\nNew-AzResourceGroup -Tag $(Set-Variable p @{ Name = 'rg'; Location = 'l' }; @{}) @p")]
        [InlineData("$p = @{ Name = 'rg' }\n$f = { New-AzResourceGroup @p }\nSet-Variable p @{ Name = 'rg'; Location = 'l' }\n& $f")]
        [InlineData("$p = @{ Name = 'rg' }\nswitch (1, 2) { 2 { New-AzResourceGroup @p } 1 { Set-Variable p @{ Name = 'rg'; Location = 'l' } } }")]
        public void AWriteThatMayRunBeforeTheCallMakesTheSplatUnresolved(string script)
        {
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason?.Code));
        }

        // Scripts that create an output folder or clean up files keep their splats checked: an item path counts only when its
        // text shows the variable: drive, and a variable name built at run time only when the splat's name starts with its
        // constant text. {K} adds a key to the splat and {X} a parameter to the call; the key is what shows the splat was read.
        [Theory]
        [InlineData("New-Item -ItemType Directory -Path $outDir -Force\n$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nGet-AzVM @params{X}")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nNew-Item -ItemType Directory -Path $outDir -Force\nGet-AzVM @params{X}")]
        [InlineData("function Remove-Temp { param($p) Remove-Item $p -Force }\n$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nGet-AzVM @params{X}\nRemove-Temp $tmp")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nGet-ChildItem $dir | ForEach-Object { Remove-Item $_.FullName }\nGet-AzVM @params{X}")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'{K} }\n'vm1', 'vm2' | ForEach-Object { Get-AzVM @params -Name $_{X} }\nRemove-Item $logFile")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nforeach ($f in $files) { Remove-Item $f }\nGet-AzVM @params{X}")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nGet-ChildItem $dir -Filter *.tmp | Remove-Item\nGet-AzVM @params{X}")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nforeach ($i in 1..3) {\n  Get-AzVM @params{X}\n  Set-Variable -Name \"vm$i\" -Value $vm\n}")]
        [InlineData("Remove-Variable * -ErrorAction SilentlyContinue\n$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nGet-AzVM @params{X}")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nNew-Item -Path \"$outDir\\report.txt\" -ItemType File -Force\nGet-AzVM @params{X}")]
        [InlineData("Set-Location $PSScriptRoot\n$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nRemove-Item params.json\nGet-AzVM @params{X}")]
        [InlineData("Set-Location $tempDir\n$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nRemove-Item * -Recurse -Force\nGet-AzVM @params{X}")]
        [InlineData("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'{K} }\nRemove-Item @cleanup\nGet-AzVM @params{X}")]
        public void AScriptThatCreatesOrRemovesFilesKeepsItsSplatsChecked(string template)
        {
            foreach (string azVersion in new[] { null, "Latest" })
            {
                CommandResult Run(string key, string parameter) =>
                    TestSupport.Single(TestSupport.Check(template.Replace("{K}", key).Replace("{X}", parameter), azVersion: azVersion), "Get-AzVM");

                Assert.Equal("valid", Run(string.Empty, string.Empty).Status);
                foreach (var (key, parameter) in new[] { (string.Empty, " -Bogus 1"), ("; Bogus = 1", string.Empty) })
                {
                    var c = Run(key, parameter);
                    Assert.Equal(("invalid", "NamedParameterNotFound"), (c.Status, Assert.Single(c.Errors).Code));
                }
            }
        }

        [Theory]
        [InlineData("Remove-Item variable:params")]
        [InlineData("Set-Item -Path Variable::params -Value @{ ResourceGroupName = 'rg' }")]
        [InlineData("${variable:params} = @{ ResourceGroupName = 'rg' }")]
        [InlineData("Remove-Item \"Variable::para$suffix\"")]
        [InlineData("Remove-Item \"variable:vm$i\"")]
        [InlineData("$sep = '\\'; Set-Item \"variable:.${sep}params\" @{}")]
        [InlineData("Set-Variable -Name \"para$x\" -Value @{}")]
        [InlineData("$n = 'a'; Clear-Variable \"p``${n}rams*\"")]
        [InlineData("Remove-Variable \"$prefix*\"")]
        [InlineData("Set-Location variable:\nRemove-Item params")]
        [InlineData("Push-Location \"variable:$sub\"\nNew-Item -Name params -Value @{} -Force")]
        public void AWriteWhoseTextShowsTheVariableStillMakesTheSplatUnresolved(string write)
        {
            foreach (string azVersion in new[] { null, "Latest" })
            {
                var c = TestSupport.Single(TestSupport.Check("$params = @{ ResourceGroupName = 'rg'; Name = 'vm1'; Bogus = 1 }\n" + write + "\nGet-AzVM @params", azVersion: azVersion), "Get-AzVM");
                Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason?.Code));
            }
        }

        // A write in a statement before the assignment's, in the same block of the splat's scope, can't change the hashtable the
        // call gets. One in a function, script block or trap, in a loop (or process block) that also contains the call, in
        // another named block (they run in their own order) or in the same pipeline, may run after it; and a call in a trap
        // may run before the assignment.
        [Theory]
        [InlineData("Set-Variable p @{ Name = 'rg'; Location = 'l' }\n$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("Remove-Item variable:p -ErrorAction SilentlyContinue\n$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("if ($reset) { Remove-Variable p -ErrorAction SilentlyContinue }\n$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("foreach ($n in 'p', 'q') { Remove-Variable $n -ErrorAction SilentlyContinue }\n$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p", "invalid")]
        [InlineData("Remove-Variable p -ErrorAction SilentlyContinue\nif ($x) {\n  $p = @{ Name = 'rg' }\n  New-AzResourceGroup @p\n}", "invalid")]
        [InlineData("function Run {\n  end { Set-Variable p @{ Name = 'rg'; Location = 'l' }; $p = @{ Name = 'rg' }; New-AzResourceGroup @p }\n}\nRun", "invalid")]
        [InlineData("function Reset { Set-Variable p @{ Name = 'rg'; Location = 'l' } -Scope 1 }\n$p = @{ Name = 'rg' }\nReset\nNew-AzResourceGroup @p", "unchecked")]
        [InlineData("$reset = { Set-Variable p @{ Name = 'rg'; Location = 'l' } }\n$p = @{ Name = 'rg' }\n. $reset\nNew-AzResourceGroup @p", "unchecked")]
        [InlineData("trap { Set-Variable p @{ Name = 'rg'; Location = 'l' }; continue }\n$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p", "unchecked")]
        [InlineData("$p = @{ Name = 'rg' }\nNew-AzResourceGroup @p\ntrap { Set-Variable p @{ Name = 'rg'; Location = 'l' }; continue }", "unchecked")]
        [InlineData("foreach ($i in 1..2) {\n  Set-Variable p @{ Name = 'rg'; Location = 'l' }\n  if ($i -eq 1) { $p = @{ Name = 'rg' }; $f = { New-AzResourceGroup @p } }\n  if ($i -eq 2) { & $f }\n}", "unchecked")]
        [InlineData("function Run {\n  end { Set-Variable p @{ Name = 'rg'; Location = 'l' }; & $run }\n  begin { $p = @{ Name = 'rg' }; $run = { New-AzResourceGroup @p } }\n}\nRun", "unchecked")]
        [InlineData("function Run {\n  process {\n    Set-Variable p @{ Name = 'rg'; Location = 'l' }\n    if ($_ -eq 1) { $p = @{ Name = 'rg' }; $run = { New-AzResourceGroup @p } }\n  }\n  end { & $run }\n}\n1, 2 | Run", "unchecked")]
        [InlineData("Set-Variable p @{ Name = 'rg'; Location = 'l' } -PassThru | ForEach-Object -Process $($p = @{ Name = 'rg' }; { New-AzResourceGroup @p })", "unchecked")]
        [InlineData("Set-Variable p @{ Name = 'rg'; Location = 'l' }\nthrow 'x'\n$p = @{ Name = 'rg' }\ntrap { New-AzResourceGroup @p; continue }", "unchecked")]
        [InlineData("throw 'x'\n$p = @{ Name = 'rg' }\ntrap { New-AzResourceGroup @p; continue }", "unchecked")]
        public void AWriteBeforeTheSplatsAssignmentCountsOnlyIfItMayRunAfterIt(string script, string status)
        {
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(status == "invalid" ? ("invalid", "MissingMandatoryParameter") : ("unchecked", "UnresolvedSplat"), (c.Status, c.Errors.Select(e => e.Code).SingleOrDefault() ?? c.Reason?.Code));
        }

        // A splat whose keys aren't known may give parameters that take positions, so where positional values go isn't
        // known; an explicit parameter's own value is still checked.
        [Theory]
        [InlineData("$p = @{ BackupManagementType = 'AzureVM' }\n$q = $p\nGet-AzRecoveryServicesBackupContainer -ContainerType AzureVM @p vm01")]
        [InlineData("$p = @{ BackupManagementType = 'AzureVM' }\nSet-Variable p @{ BackupManagementType = 'AzureVM' }\nGet-AzRecoveryServicesBackupContainer -ContainerType AzureVM @p vm01")]
        [InlineData("Get-AzRecoveryServicesBackupContainer -ContainerType AzureVM @args vm01")]
        public void AnUnresolvedSplatLeavesPositionalValuesUnchecked(string script)
        {
            var c = Assert.Single(Check(script).Results);
            Assert.Equal(("unchecked", "UnresolvedSplat"), (c.Status, c.Reason?.Code));
            var explicitValue = Assert.Single(Check(script.Replace("-ContainerType AzureVM", "-ContainerType AzureVM -BackupManagementType BogusZq")).Results);
            Assert.Equal(("invalid", "ParameterArgumentValidationError"), (explicitValue.Status, Assert.Single(explicitValue.Errors).Code));
        }

        [Theory]
        [InlineData("$PSDefaultParameterValues['New-AzResourceGroup:Location'] = 'eastus'\nNew-AzResourceGroup -Name rg")]
        [InlineData("$global:PSDefaultParameterValues = @{ '*:Location' = 'eastus' }\nNew-AzResourceGroup -Name rg")]
        [InlineData("New-AzResourceGroup -Name rg\n$PSDefaultParameterValues.Add('New-AzResourceGroup:Location', 'eastus')")]
        [InlineData("Set-Variable PSDefaultParameterValues @{ 'New-AzResourceGroup:Location' = 'eastus' }\nNew-AzResourceGroup -Name rg")]
        [InlineData("Set-Item variable:global:PSDefaultParameterValues @{ '*:Location' = 'eastus' }\nNew-AzResourceGroup -Name rg")]
        [InlineData("Set-Item variable:\\PSDefaultParameterValues @{ '*:Location' = 'eastus' }\nNew-AzResourceGroup -Name rg")]
        public void DefaultParameterValuesMakeMissingParametersUnchecked(string script)
        {
            var c = Assert.Single(Check(script).Results, x => x.CommandName == "New-AzResourceGroup");
            Assert.Equal(("unchecked", "MayComeFromDefaultValues"), (c.Status, c.Reason.Code));
            Assert.Equal("NamedParameterNotFound", Assert.Single(One(script.Replace("-Name rg", "-Name rg -Bogus 1")).Errors).Code);
        }

        [Theory]
        [InlineData("$rg = 'rg'; $app = 'demo'; Get-AzWebAppSlot $rg $app")]
        [InlineData("Restore-AzWebAppSnapshot $v1")]
        [InlineData("New-AzWebAppSSLBinding $v1 $v2")]
        [InlineData("Test-AzIotHubRoute $v1")]
        [InlineData("Set-AzVMDataDisk $v1 $v2")]
        [InlineData("$cluster = Get-AzAksCluster -ResourceGroupName rg -Name aks\nStart-AzAksDashboard $cluster")]
        [InlineData("Get-AzDataFactoryV2PipelineRun -ResourceGroupName rg -DataFactoryName df $after $before")]
        [InlineData("Set-AzVMDataDisk -VM $vm 1")]
        [InlineData("Get-AzDataLakeAnalyticsJob account 42")]
        [InlineData("$p = @{}\nif ($x) { $p.PipelineRunId = 'id' }\nGet-AzDataFactoryV2PipelineRun @p -ResourceGroupName rg -DataFactoryName df $after $before")]
        public void APositionalVariableWhoseTypeDecidesTheSetIsUnchecked(string script)
        {
            // The value binds to the parameters at its position that its type converts to (Get-AzWebAppSlot: a string to
            // -ResourceGroupName, a site to -WebApp), so which set is used is only known at run time. That holds for
            // literals too (1 binds an [int] before a [string]), and StaticParameterBinder may not even list the parameter
            // PowerShell chooses.
            var c = Assert.Single(Check(script).Results, x => x.CommandName != null && x.CommandName.Contains("-Az") && !x.CommandName.StartsWith("Get-AzAksCluster", StringComparison.Ordinal));
            Assert.Equal(("unchecked", "UnresolvedPositional"), (c.Status, c.Reason?.Code));
            Assert.Equal("valid", One("Get-AzWebAppSlot rg demo").Status);
            Assert.Equal("PositionalParameterNotFound", Assert.Single(One("Get-AzVM a b c d e f g").Errors).Code);
        }

        [Theory]
        [InlineData("Set-Alias -Force avm Get-AzVM")]
        [InlineData("Set-Alias -PassThru -Name avm Get-AzVM")]
        [InlineData("sal -Force:$true avm Get-AzVM")]
        [InlineData("Set-Alias -Name $name -Value Get-AzVM")]
        [InlineData("Set-Alias @aliasArgs")]
        [InlineData("Set-Alias -Force -WhatIf Get-AzVM Write-Output")]
        [InlineData("New-Alias -WhatIf:$true -Name Get-AzVM -Value Write-Output")]
        [InlineData("Set-Alias -WhatIf:($true) Get-AzVM Write-Output")]
        [InlineData("Set-Alias -WhatIf:1 Get-AzVM Write-Output")]
        public void AnAliasDefinitionIsReadAsTheBinderReadsIt(string definition)
        {
            // A switch never takes the next argument, an alias name that can't be read makes no command ignored, and
            // -WhatIf defines nothing.
            var c = Assert.Single(Check(definition + "; Get-AzVM -Typo 42").Results, x => x.CommandName == "Get-AzVM");
            Assert.Equal("NamedParameterNotFound", Assert.Single(c.Errors).Code);
        }

        [Theory]
        [InlineData("Set-Alias -Force Get-AzThingZq Write-Output")]
        [InlineData("sal -Force:$true Get-AzThingZq Write-Output")]
        [InlineData("New-Alias -PassThru -Name Get-AzThingZq Write-Output")]
        [InlineData("Microsoft.PowerShell.Utility\\Set-Alias -Value Write-Output Get-AzThingZq")]
        [InlineData("Set-Alias -WhatIf:$false Get-AzThingZq Write-Output")]
        [InlineData("Set-Alias -WhatIf:$preview Get-AzThingZq Write-Output")]
        [InlineData("Set-Alias -WhatIf:0 Get-AzThingZq Write-Output")]
        public void AnAliasTheScriptDefinesIsIgnored(string definition)
        {
            Assert.DoesNotContain(Check(definition + "\nGet-AzThingZq -X 1").Results, x => x.CommandName == "Get-AzThingZq");
        }

        [Theory]
        [InlineData("function Helper { function Get-AzVM { } }")]
        [InlineData("function Helper { function local:Get-AzVM { } }")]
        [InlineData("function Helper { function private:Get-AzVM { } }")]
        [InlineData("function Helper { filter Get-AzVM { } }")]
        [InlineData("function Helper { if ($x) { function Get-AzVM { } } }")]
        [InlineData("function Outer { function Helper { function Get-AzVM { } } }")]
        [InlineData("$sb = { function Helper { function Get-AzVM { } } }")]
        [InlineData("function Helper { Set-Alias Get-AzVM Write-Output }")]
        [InlineData("function Helper { New-Alias -Name Get-AzVM -Value Write-Output -Scope Local }")]
        [InlineData("function Helper { Set-Alias -Scope 0 Get-AzVM Write-Output }")]
        [InlineData("function Helper { function Get-AzVM { } }\nHelper\n& Helper")]
        [InlineData("class Deployer { [void] Deploy() { function Get-AzVM { } } }")]
        public void ANameDefinedInAFunctionHidesNoCallAtTheTopOfTheScript(string definition)
        {
            // The definition exists only while Helper runs. A command at the top of the script runs in the script's scope,
            // which never sees it, so it runs the real cmdlet. Anything that may run while Helper does, which is any function
            // or script block (Other may be called from Helper), still sees it: ignored (C1).
            int line = definition.Split('\n').Length + 1;
            var r = Check(definition + "\nGet-AzVM -Bogus 1\nfunction Other { Get-AzVM -Bogus 2 }\n1 | ForEach-Object { Get-AzVM -Bogus 3 }");
            var c = Assert.Single(r.Results, x => x.CommandName == "Get-AzVM");
            Assert.Equal((line, "invalid"), (c.Line, c.Status));
            Assert.Contains(c.Errors, e => e.Code == "NamedParameterNotFound");
        }

        [Theory]
        [InlineData("function Outer { function Get-AzVM { }; Inner }\nfunction Inner($x = (Get-AzVM -Bogus 1)) { $x }\nOuter")]
        [InlineData("function Outer { function Get-AzVM { }; Inner }\nfunction Inner { param($x = (Get-AzVM -Bogus 1)) $x }\nOuter")]
        [InlineData("class Sample { [string]$Name = (Get-AzVM -Bogus 1) }\nfunction Outer { function Get-AzVM { }; [Sample]::new().Name }\nOuter")]
        [InlineData("class Sample { static [string] Get() { return (Get-AzVM -Bogus 1) } }\nfunction Outer { function Get-AzVM { }; [Sample]::Get() }\nOuter")]
        public void ACallThatMayRunWhileTheDefiningFunctionRunsIsIgnored(string script)
        {
            // Parameter defaults and class members aren't at the top of the script: they run when called, and may be called
            // from Outer, which sees its own Get-AzVM.
            Assert.DoesNotContain(Check(script).Results, x => x.CommandName == "Get-AzVM");
        }

        [Theory]
        [InlineData("function Helper { function global:Get-AzVM { } }")]
        [InlineData("function Helper { function script:Get-AzVM { } }")]
        [InlineData("function Helper { Set-Alias Get-AzVM Write-Output -Scope Global }")]
        [InlineData("function Helper { New-Alias Get-AzVM Write-Output -Scope Script }")]
        [InlineData("function Helper { Set-Alias -Scope 1 Get-AzVM Write-Output }")]
        [InlineData("function Helper { Set-Alias -Scope $scope Get-AzVM Write-Output }")]
        [InlineData("function Helper { function Get-AzVM { } }\nfunction Get-AzVM { }")]
        [InlineData("function Helper { function Get-AzVM { } }\n. Helper")]
        [InlineData("function Helper { function Get-AzVM { } }\nif ($x) { . Helper }")]
        [InlineData("function Helper { function Get-AzVM { } }\nSet-Alias h Helper\n. h")]
        [InlineData("function Helper { function Get-AzVM { } }\n1 | ForEach-Object ${function:Helper}")]
        [InlineData("function Helper { function Get-AzVM { } }\nInvoke-Command -NoNewScope (Get-Command Helper).ScriptBlock")]
        [InlineData("function Helper { function Get-AzVM { } }\n. $sb")]
        [InlineData("function Helper { function Get-AzVM { } }\n. ./other.ps1")]
        [InlineData("function Helper { function Get-AzVM { } }\n& $PSCommandPath")]
        [InlineData("function Helper { function Get-AzVM { } }\n./deploy.ps1")]
        [InlineData("function Helper { function Get-AzVM { } }\nInvoke-Expression $text")]
        [InlineData("function Helper { function Get-AzVM { } }\n1 | ForEach-Object ([scriptblock]::Create($text))")]
        [InlineData("function Helper { 1 | ForEach-Object { function Get-AzVM { } } }")]
        [InlineData("1 | ForEach-Object { function Get-AzVM { } }")]
        [InlineData("@(1).ForEach({ function Get-AzVM { } })")]
        [InlineData("New-Module { function Get-AzVM { } } | Import-Module")]
        [InlineData(". { function Get-AzVM { } }")]
        [InlineData("$PSDefaultParameterValues['*:Scope'] = 'Script'\nfunction Helper { Set-Alias Get-AzVM Write-Output }")]
        [InlineData("function Helper { function Get-AzVM { } }\nInvoke-Command -NoNewScope -ScriptBlock (Get-Command Helpe? -CommandType Function).ScriptBlock")]
        [InlineData("function Helper { function Get-AzVM { } }\n$c = Get-Command Helpe?\n1 | ForEach-Object $c.psobject.Properties['ScriptBlock'].Value")]
        [InlineData("function Helper { function Get-AzVM { } }\n$c = Get-Command Helpe?\n1 | ForEach-Object $c.$member")]
        [InlineData("function Helper {\n function Get-AzVM { }\n Set-Item Function:script:Get-AzVM ${function:Get-AzVM}\n}\nHelper")]
        [InlineData("function Helper { function Get-AzVM { }; Copy-Item Function:Get-AzVM Function:script:Get-AzVM }\nHelper")]
        [InlineData("function Helper { function Get-AzVM { }; ${function:script:Get-AzVM} = ${function:Get-AzVM} }\nHelper")]
        [InlineData("function Helper { function Get-AzVM { }; $ExecutionContext.SessionState.InvokeProvider.Item.Copy($from, $to, $false, 'None') }\nHelper")]
        [InlineData("function Helper { function Get-AzVM { } }\n1 | ForEach-Object ($text -as [scriptblock])")]
        public void ANameThatMayReachTheScriptsScopeHidesCallsEverywhere(string definition)
        {
            // A scope prefix or -Scope that reaches the script, a function that may be dot-sourced or run in the caller's
            // scope, a script block (ForEach-Object, .ForEach() and New-Module run it in the current scope), or code that
            // can't be read: the name may be defined where the call runs, so the call stays ignored.
            Assert.DoesNotContain(Check(definition + "\nGet-AzVM -Bogus 1").Results, x => x.CommandName == "Get-AzVM");
        }

        /// <summary>A module, an older version, and a cmdlet that version has but the newest doesn't, in <see cref="SyntheticMetadata"/>.</summary>
        private static (string Module, string Version, string Cmdlet) RemovedCmdlet() =>
            (SyntheticMetadata.VersionedModule, SyntheticMetadata.OldVersion, SyntheticMetadata.RemovedCmdlet);

        [Theory]
        [InlineData("Import-Module {0} -RequiredVersion {1}")]
        [InlineData("Import-Module {0} -Req {1}")]
        [InlineData("Import-Module -SkipEditionCheck {0} -RequiredVersion {1}")]
        [InlineData("Import-Module -Global -Force {0} -Requ:'{1}'")]
        [InlineData("Microsoft.PowerShell.Core\\Import-Module {0} -RequiredVersion {1}")]
        [InlineData("ipmo {0} -RequiredVersion {1}")]
        [InlineData("Import-Module -FullyQualifiedName @{{ ModuleName = '{0}'; RequiredVersion = '{1}' }}")]
        [InlineData("Import-Module -FullyQualifiedName @{{ ModuleName = '{0}'; RequiredVersion = '{1}' }}, 'Az.Accounts'")]
        [InlineData("Import-Module -Name {0} -RequiredVersion '{1}' -ErrorAction Stop")]
        public void EveryWayImportModulePinsAVersionIsRead(string import)
        {
            var (module, version, cmdlet) = RemovedCmdlet();
            var r = TestSupport.Check(string.Format(import, module, version) + "\n" + cmdlet, TestSupport.NewDirectory(), azVersion: "Latest", store: SyntheticMetadata.Store);
            Assert.Equal(version, r.Versions.Modules[module].Checked);
            Assert.DoesNotContain(Assert.Single(r.Results, x => x.CommandName == cmdlet).Errors, e => e.Code == "CommandNotFoundException");
            Assert.Contains(Assert.Single(TestSupport.Check(cmdlet, TestSupport.NewDirectory(), azVersion: "Latest", store: SyntheticMetadata.Store).Results).Errors, e => e.Code == "CommandNotFoundException");
        }

        [Theory]
        [InlineData("Import-Module {0} -RequiredVersion $version", "MetadataVersionUnavailable")]
        [InlineData("Import-Module {0} -MinimumVersion $version", "MetadataVersionUnavailable")]
        [InlineData("Import-Module {0} -Version $version", "MetadataVersionUnavailable")]
        [InlineData("Import-Module -FullyQualifiedName @{{ ModuleName = '{0}'; ModuleVersion = $version }}", "MetadataVersionUnavailable")]
        [InlineData("'{0}' | Import-Module -MinimumVersion {1}", "MetadataVersionUnavailable")]
        [InlineData("Import-Module {0} -MaximumVersion {1}", "MetadataVersionUnavailable")]
        [InlineData("Import-Module -FullyQualifiedName @{{ ModuleName = '{0}'; MaximumVersion = '{1}' }}", "MetadataVersionUnavailable")]
        [InlineData("#Requires -Modules @{{ ModuleName = '{0}'; ModuleVersion = '0.0.1'; MaximumVersion = '{1}' }}", "MetadataVersionUnavailable")]
        [InlineData("Import-Module Az -RequiredVersion $version", "MetadataVersionUnavailable")]
        [InlineData("'{0}' | Import-Module -RequiredVersion $version", "MetadataVersionUnavailable")]
        [InlineData("'{0}' | Import-Module -RequiredVersion {1}", "MetadataVersionUnavailable")]
        [InlineData("Import-Module $name -RequiredVersion {1}", "MayComeFromOtherModule")]
        [InlineData("Import-Module -FullyQualifiedName $spec", "MayComeFromOtherModule")]
        [InlineData("Import-Module @importArgs", "MayComeFromOtherModule")]
        [InlineData("Import-Module {0} -NoSuchParameterZq {1}", "MayComeFromOtherModule")]
        [InlineData("Import-Module $spec", "MayComeFromOtherModule")]
        [InlineData("ipmo 'Az.Accounts', $spec", "MayComeFromOtherModule")]
        public void AVersionTheScriptPinsInAFormThatCantBeReadIsUnchecked(string import, string unknownReason)
        {
            var (m, version, cmdlet) = RemovedCmdlet();
            var r = TestSupport.Check(string.Format(import, m, version) + "\n" + cmdlet + "\nGet-AzNoSuchThingZq", TestSupport.NewDirectory(), azVersion: "Latest", store: SyntheticMetadata.Store);
            var c = Assert.Single(r.Results, x => x.CommandName == cmdlet);
            Assert.Equal(
                ("unchecked", "MetadataVersionUnavailable", "The validator can't tell which " + m + " version this command runs with, so it wasn't checked."),
                (c.Status, c.Reason.Code, c.Reason.Message));

            // The version that can't be read may export an unknown name; a pin on a module whose name can't be read may be
            // on any module, so the name may come from it.
            var unknown = Assert.Single(r.Results, x => x.CommandName == "Get-AzNoSuchThingZq");
            Assert.Equal(("unchecked", unknownReason), (unknown.Status, unknown.Reason?.Code));
            if (unknownReason == "MetadataVersionUnavailable")
            {
                Assert.Equal("The validator can't tell which module versions this command runs with, so it wasn't checked.", unknown.Reason.Message);
            }
        }

        [Fact]
        public void AModuleQualifiedUnknownNameMayBeInItsVersionThatCantBeRead()
        {
            const string Pin = "Import-Module Az.Compute -RequiredVersion $version\n";
            var c = TestSupport.Single(Check(Pin + "Az.Compute\\Get-AzNewThingZq"), "Az.Compute\\Get-AzNewThingZq");
            Assert.Equal(
                ("unchecked", "MetadataVersionUnavailable", "The validator can't tell which Az.Compute version this command runs with, so it wasn't checked."),
                (c.Status, c.Reason.Code, c.Reason.Message));
            Assert.Equal("unchecked", TestSupport.Single(Check(Pin + "Get-AzNewThingZq"), "Get-AzNewThingZq").Status);

            // Without a pin, or qualified with another module, it can't be in that version.
            Assert.Equal("CommandNotFoundException", Assert.Single(One("Az.Compute\\Get-AzNewThingZq").Errors).Code);
            Assert.Equal("CommandNotFoundException", Assert.Single(TestSupport.Single(Check(Pin + "Az.Storage\\Get-AzNewThingZq"), "Az.Storage\\Get-AzNewThingZq").Errors).Code);
        }

        // A version the data doesn't have, or a minimum above the version checked, may export an unknown name: unqualified,
        // or qualified with that module, but not with another one.
        [Theory]
        [InlineData("Import-Module Az.Compute -RequiredVersion 99.0.0")]
        [InlineData("#Requires -Modules @{ ModuleName = 'Az.Compute'; RequiredVersion = '99.0.0' }")]
        [InlineData("Import-Module Az.Compute -MinimumVersion 99.0.0")]
        [InlineData("#Requires -Modules @{ ModuleName = 'Az.Compute'; ModuleVersion = '99.0.0' }")]
        public void APinCountsForNamesQualifiedWithItsOwnModuleOnly(string pin)
        {
            foreach (string azVersion in new[] { null, "Latest" })
            {
                var r = TestSupport.Check(pin + "\nAz.Storage\\Get-AzDefinitelyMissingZq\nAz.Compute\\Get-AzDefinitelyMissingZq\nGet-AzDefinitelyMissingZq", TestSupport.NewDirectory(), azVersion: azVersion);
                Assert.Equal(
                    new[] { "invalid CommandNotFoundException", "unchecked MetadataVersionUnavailable", "unchecked MetadataVersionUnavailable" },
                    r.Results.OrderBy(c => c.Line).Select(c => c.Status + " " + (c.Reason?.Code ?? Assert.Single(c.Errors).Code)));
            }
        }

        [Theory]
        [InlineData("Get-Az_VM", "Get-AzVM")]
        [InlineData("Get-Az", null)]
        [InlineData("New-Az-StorageAccount", "New-AzStorageAccount")]
        public void AnyVerbAzNameIsChecked(string name, string suggestion)
        {
            foreach (string script in new[] { name + " -Name x", "Get-AzResourceGroup\n" + name + " -Name x" })
            {
                var r = Check(script);
                var e = Assert.Single(TestSupport.Single(r, name).Errors);
                Assert.Equal(("invalid", "CommandNotFoundException"), (r.Status, e.Code));
                Assert.All(e.Suggestions ?? Array.Empty<string>(), s => Assert.NotNull(MetadataStore.Instance.CanonicalName(s)));
                if (suggestion != null)
                {
                    Assert.Equal(suggestion, e.Suggestions[0]);
                }

                Assert.DoesNotContain(r.Notes, n => n.Code == "IgnoredCommands" || n.Code == "NoAzCommands");
            }

            // As for other names: one the script defines isn't reported, one qualified with another module may come from it,
            // and one in a string run as code isn't checked.
            Assert.Empty(Check("function " + name + " { }\n" + name).Results);
            Assert.Equal(("unchecked", "MayComeFromOtherModule"), (One("Contoso\\" + name).Status, One("Contoso\\" + name).Reason.Code));
            Assert.Contains(Check("Invoke-Expression '" + name + "'").Notes, n => n.Code == "AzNotChecked");
        }

        // A minimum version above the version a module would run with leaves that version unknown, as an unreadable pin
        // does, also for an unknown name (qualified with the module or not); a minimum at or below it changes nothing.
        [Theory]
        [InlineData("Import-Module {0} -MinimumVersion {1}")]
        [InlineData("Import-Module {0} -Version {1}")]
        [InlineData("Import-Module {0} -Min '{1}'")]
        [InlineData("ipmo -Name {0} -MinimumV:{1}")]
        [InlineData("#Requires -Modules @{{ ModuleName = '{0}'; ModuleVersion = '{1}' }}")]
        [InlineData("Import-Module -FullyQualifiedName @{{ ModuleName = '{0}'; ModuleVersion = '{1}' }}")]
        public void AMinimumVersionAboveTheVersionCheckedLeavesItUnknown(string form)
        {
            const string module = SyntheticMetadata.VersionedModule;
            const string Commands = SyntheticMetadata.VersionedCmdlet + " -Name x -BogusZq 1\n" + module + "\\Get-AzZqBrandNew\nGet-AzZqBrandNew";

            // With the oldest version installed it runs with that; with Latest, with the newest release's.
            foreach (var (azVersion, modules, runs) in new[]
            {
                ((string)null, InstallFake((module, SyntheticMetadata.OldVersion, null)), Version.Parse(SyntheticMetadata.OldVersion)),
                ("Latest", TestSupport.NewDirectory(), Version.Parse(SyntheticMetadata.NewVersion)),
            })
            {
                string Statuses(Version minimum, bool commandsFirst = false) => string.Join(" ", TestSupport.Check(
                        commandsFirst ? Commands + "\n" + string.Format(form, module, minimum) : string.Format(form, module, minimum) + "\n" + Commands,
                        modules,
                        azVersion: azVersion,
                        store: SyntheticMetadata.Store)
                    .Results.OrderBy(c => c.Line).Select(c => c.Status + "/" + (c.Reason?.Code ?? Assert.Single(c.Errors).Code)));
                var above = new Version(runs.Major, runs.Minor, runs.Build + 1);
                Assert.Equal("unchecked/MetadataVersionUnavailable unchecked/MetadataVersionUnavailable unchecked/MetadataVersionUnavailable", Statuses(above));
                Assert.Equal("invalid/NamedParameterNotFound invalid/CommandNotFoundException invalid/CommandNotFoundException", Statuses(runs));
                Assert.Equal("invalid/NamedParameterNotFound invalid/CommandNotFoundException invalid/CommandNotFoundException", Statuses(new Version(0, 5, 0)));

                // Before an import too: it may run after it (in a function called later, say).
                Assert.Equal("unchecked/MetadataVersionUnavailable unchecked/MetadataVersionUnavailable unchecked/MetadataVersionUnavailable", Statuses(above, commandsFirst: true));
                Assert.Equal("invalid/NamedParameterNotFound invalid/CommandNotFoundException invalid/CommandNotFoundException", Statuses(runs, commandsFirst: true));
            }
        }

        // A minimum on the Az module above the newest release is a release the data doesn't have; within the data, a minimum on
        // each module (its version in the lowest release at or above it); below the oldest release, nothing.
        [Theory]
        [InlineData("#Requires -Modules @{{ ModuleName = 'Az'; ModuleVersion = '{0}' }}")]
        [InlineData("Import-Module Az -MinimumVersion {0}")]
        public void AMinimumAzVersionIsAMinimumOnItsModules(string form)
        {
            var store = SyntheticMetadata.Store;
            const string module = SyntheticMetadata.VersionedModule;
            const string Commands = SyntheticMetadata.VersionedCmdlet + " -Name x -BogusZq 1\nGet-AzZqBrandNew";
            const string Unchecked = "unchecked/MetadataVersionUnavailable unchecked/MetadataVersionUnavailable";
            const string Invalid = "invalid/NamedParameterNotFound invalid/CommandNotFoundException";
            var newest = Version.Parse(store.Releases[0].Version);

            // The module runs with 1.0.0 (installed, or in the oldest release), or with the newest release's 2.0.0.
            foreach (var (azVersion, modules, atNewest) in new[]
            {
                ((string)null, InstallFake((module, SyntheticMetadata.OldVersion, null)), Unchecked),
                (store.Releases.Last().Version, TestSupport.NewDirectory(), Unchecked),
                ("Latest", TestSupport.NewDirectory(), Invalid),
            })
            {
                string Statuses(Version minimum) => string.Join(" ", TestSupport.Check(string.Format(form, minimum) + "\n" + Commands, modules, azVersion: azVersion, store: store)
                    .Results.OrderBy(c => c.Line).Select(c => c.Status + "/" + (c.Reason?.Code ?? Assert.Single(c.Errors).Code)));
                Assert.Equal(Unchecked, Statuses(new Version(newest.Major, newest.Minor, newest.Build + 1)));
                Assert.Equal(atNewest, Statuses(newest));
                Assert.Equal(Invalid, Statuses(new Version(1, 0, 0)));
            }
        }

        [Theory]
        [InlineData("Import-Module Az.Compute -Prefix AzPreview\nGet-AzPreviewAzVM")]
        [InlineData("Import-Module Az.Compute -Pre $prefix\nGet-AzPreviewAzVM")]
        [InlineData("Get-Module -ListAvailable Az.Compute | Import-Module -Prefix AzPreview\nGet-AzPreviewAzVM")]
        [InlineData("Import-Module Az.Compute -Prefix AzPreview\nAz.Compute\\Get-AzPreviewAzVM")]
        [InlineData("$PSDefaultParameterValues = @{ 'Import-Module:Prefix' = 'AzPreview' }\nImport-Module Az.Compute\nGet-AzPreviewAzVM")]
        public void AnImportWithAPrefixMayProvideAnUnknownName(string script)
        {
            // Import-Module -Prefix renames the module's commands (Get-AzVM as Get-AzPreviewAzVM), which isn't modelled.
            var r = Check(script + "\nGet-AzVM -Typo 42");
            var c = Assert.Single(r.Results, x => x.CommandName.EndsWith("Get-AzPreviewAzVM", StringComparison.Ordinal));
            Assert.Equal(("unchecked", "MayComeFromOtherModule"), (c.Status, c.Reason.Code));

            // Known cmdlets are still checked.
            Assert.Equal("NamedParameterNotFound", Assert.Single(TestSupport.Single(r, "Get-AzVM").Errors).Code);
            Assert.Equal("CommandNotFoundException", Assert.Single(One("Get-AzPreviewAzVM").Errors).Code);
        }

        [Theory]
        [InlineData("Import-Module Az.Compute -Prefix AzureRM\nGet-AzureRMAzVM", "unchecked")]
        [InlineData("Import-Module Az.Compute -Prefix $prefix\nGet-AzureRmVM", "unchecked")]
        [InlineData("Import-Module Az.Compute -Prefix AzPreview\nGet-AzureRmVM", "invalid")]
        [InlineData("$PSDefaultParameterValues = @{ 'Import-Module:Prefix' = 'AzureRM' }\nImport-Module Az.Compute\nGet-AzureRmVM", "invalid")]
        public void ANameThatLooksRetiredMayBeAPrefixedCommand(string script, string status)
        {
            // Only a -Prefix written in the import that starts the noun, or one that can't be read, may have made the name.
            var c = Check(script).Results.Last();
            Assert.Equal((status, status == "invalid" ? "RetiredModule" : "MayComeFromOtherModule"), (c.Status, status == "invalid" ? c.Errors.Single().Code : c.Reason.Code));
        }

        [Theory]
        [InlineData("Import-Module \"$PSScriptRoot\\helpers.psm1\"")]
        [InlineData("Import-Module \"Az.$service\", 'Az.Accounts'")]
        [InlineData("Import-Module -Name $name")]
        [InlineData("Install-Module @('Az.Accounts', $other) -Force")]
        [InlineData("Import-Module -Name @('AzureRM' > $null; 'Az.Cdn')")]
        public void ANameThatCantBeReadIsAnotherModuleButPinsNoVersion(string import)
        {
            // A string positional value binds to -Name, which carries no version (a ModuleSpecification there would bind to
            // -FullyQualifiedName instead), so commands are still checked exactly; the module may provide other commands.
            // A redirected value isn't an argument at all.
            var r = Check(import + "\nGet-AzVM -Typo 42\nGet-AzNoSuchThingZq");
            Assert.DoesNotContain(r.Results, x => x.Errors.Any(e => e.Code == "RetiredModule"));
            Assert.Equal("NamedParameterNotFound", Assert.Single(Assert.Single(r.Results, x => x.CommandName == "Get-AzVM").Errors).Code);
            var unknown = Assert.Single(r.Results, x => x.CommandName == "Get-AzNoSuchThingZq");
            Assert.Equal(("unchecked", "MayComeFromOtherModule"), (unknown.Status, unknown.Reason.Code));
        }

        [Fact]
        public void AnImportPinsAVersionFromWhereItIs()
        {
            var (module, version, cmdlet) = RemovedCmdlet();
            const string newest = SyntheticMetadata.NewVersion;
            string installed = InstallFake((module, version, null));
            string pinNewest = "Import-Module " + module + " -RequiredVersion " + newest;
            string pinOld = "Import-Module " + module + " -RequiredVersion " + version;
            CommandResult Run(string script) => Assert.Single(TestSupport.Check(script, installed, store: SyntheticMetadata.Store).Results, x => x.CommandName == cmdlet);
            string Codes(string script) => string.Join(" ", Run(script).Errors.Select(e => e.Code));

            // An unconditional import pins the version from where it is, #Requires everywhere.
            Assert.Contains("CommandNotFoundException", Codes(pinNewest + "\n" + cmdlet));
            Assert.Contains("CommandNotFoundException", Codes(cmdlet + "\n#Requires -Modules @{ ModuleName = '" + module + "'; RequiredVersion = '" + newest + "' }"));

            // Before the import, in a function or branch that may not run, or with two different pins, the command may run
            // with another version: never invalid against the pin.
            foreach (string script in new[]
            {
                cmdlet + "\n" + pinNewest,
                "if ($x) { " + pinNewest + " }\n" + cmdlet,
                "function Load { " + pinNewest + " }\n" + cmdlet + "\nLoad",
                "end { " + pinNewest + " }\nbegin { " + cmdlet + " }",
                pinOld + "\n" + cmdlet + "\n" + pinNewest,
            })
            {
                var c = Run(script);
                Assert.True(c.Status != "invalid", script + ": " + string.Join(", ", c.Errors.Select(e => e.Code)));
            }

            // Before an import of an older version, the command is checked against the version it has without the import (the
            // newest, which doesn't have it), not the pinned one: unchecked, not valid.
            var r = TestSupport.Check(cmdlet + "\n" + pinOld, TestSupport.NewDirectory(), azVersion: "Latest", store: SyntheticMetadata.Store);
            var before = Assert.Single(r.Results, x => x.CommandName == cmdlet);
            Assert.Equal(newest, r.Versions.Modules[module].Checked);
            Assert.Equal(
                ("unchecked", "MetadataVersionUnavailable", "The validator can't tell which " + module + " version this command runs with, so it wasn't checked."),
                (before.Status, before.Reason.Code, before.Reason.Message));
        }

        [Fact]
        public void AnUnknownNameMayBeInAModuleVersionThePinnedDataDoesntHave()
        {
            var c = One("Import-Module Az.Resources -RequiredVersion 0.0.1\nGet-AzNoSuchThingZq");
            Assert.Equal(
                ("unchecked", "MetadataVersionUnavailable", "The validator has no metadata for a module version the script requires, so this command wasn't checked."),
                (c.Status, c.Reason.Code, c.Reason.Message));
        }

        [Fact]
        public void UnknownNameExportedByAnInstalledModuleIsUnchecked()
        {
            var r = TestSupport.Check("Get-AzBrandNewThingZq", InstallFake(("Az.Resources", "99.0.0", "'Get-AzBrandNewThingZq'")));
            var c = Assert.Single(r.Results);
            Assert.Equal(("unchecked", "MetadataVersionUnavailable", "Az.Resources"), (c.Status, c.Reason.Code, c.Source));
        }

        private const string NoOtherExports = "    FunctionsToExport = @()\n    AliasesToExport = @()";

        [Theory]
        [InlineData("    CmdletsToExport = @('Get-AzNewOne', 'Get-AzNewTwo')\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = 'Get-AzNewOne', 'Get-AzNewTwo'\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = @('Get-AzNewTwo'; 'Get-AzNewOne')\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = @(\n        'Get-AzNewTwo'\n        'Get-AzNewOne'\n    )\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = '*'\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = @('Get-AzNew?ne')\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = @('Get-AzNew[O]ne')\n" + NoOtherExports)]
        [InlineData(NoOtherExports)]
        [InlineData("    CmdletsToExport = @($x)\n" + NoOtherExports)]
        [InlineData("    CmdletsToExport = @()\n    FunctionsToExport = @()\n    AliasesToExport = @('Get-AzNewTwo'; 'Get-AzNewOne')")]
        [InlineData("    CmdletsToExport = @()\n    FunctionsToExport = @()\n    AliasesToExport = '*'")]
        [InlineData("    CmdletsToExport = @()\n    FunctionsToExport = @()")]
        [InlineData("    CmdletsToExport = @()\n    FunctionsToExport = @()\n    AliasesToExport = @($x)")]
        [InlineData("    CmdletsToExport = @()\n    AliasesToExport = @()\n    FunctionsToExport = @(\n        'Get-AzNewTwo'\n        'Get-AzNewOne'\n    )")]
        [InlineData("    CmdletsToExport = @()\n    AliasesToExport = @()\n    FunctionsToExport = '*'")]
        [InlineData("    CmdletsToExport = @()\n    AliasesToExport = @()")]
        [InlineData("    CmdletsToExport = @()\n    AliasesToExport = @()\n    FunctionsToExport = @($x)")]
        public void AnUnknownNameANewerInstalledModuleMayExportIsUnchecked(string exportKeys)
        {
            // Az.Compute newer than the data: Get-AzNewOne may be one of its new commands when its manifest lists it
            // (in any of PowerShell's array forms) or when its export lists can't be read exactly.
            var c = Assert.Single(TestSupport.Check("Get-AzNewOne -Name x", InstallManifest("Az.Compute", "99.0.0", exportKeys)).Results);
            Assert.Equal(("unchecked", "MetadataVersionUnavailable", "Az.Compute"), (c.Status, c.Reason?.Code, c.Source));
        }

        [Theory]
        [InlineData("    CmdletsToExport = @('Get-AzNewTwo'; 'Get-AzNewOne')\n" + NoOtherExports, "unchecked")]
        [InlineData("    CmdletsToExport = @(\n        'Get-AzNewTwo'\n        'Get-AzNewOne'\n    )\n" + NoOtherExports, "unchecked")]
        [InlineData("    CmdletsToExport = @()\n    AliasesToExport = @()\n    FunctionsToExport = @(\n        'Get-AzNewTwo'\n        'Get-AzNewOne'\n    )", "unchecked")]
        [InlineData("    CmdletsToExport = '*'\n" + NoOtherExports, "invalid")]
        [InlineData(NoOtherExports, "invalid")]
        [InlineData("    CmdletsToExport = @($x)\n" + NoOtherExports, "invalid")]
        public void AModuleNotNewerThanTheDataCountsOnlyForTheNamesItLists(string exportKeys, string status)
        {
            // Installed in the newest version the data has: a name its manifest lists is still unchecked, as installed, but
            // an export list that can't be read changes nothing.
            var store = MetadataStore.Instance;
            string newest = store.VersionText("Az.Compute", store.Versions("Az.Compute").Last());
            var c = Assert.Single(TestSupport.Check("Get-AzNewOne -Name x", InstallManifest("Az.Compute", newest, exportKeys)).Results);
            Assert.Equal(status, c.Status);
            Assert.Equal(status == "invalid" ? "CommandNotFoundException" : null, c.Errors.SingleOrDefault()?.Code);
        }

        [Fact]
        public void ExportListsThatCantBeReadChangeNothingElse()
        {
            string newer = InstallManifest("Az.Compute", "99.0.0", "    CmdletsToExport = '*'\n" + NoOtherExports);
            CommandResult One(string script, string modules, string azVersion = null) => Assert.Single(TestSupport.Check(script, modules, azVersion: azVersion).Results);

            // Known cmdlets are checked as before.
            Assert.Equal("valid", One("Get-AzVM -ResourceGroupName rg -Name vm", newer).Status);
            Assert.Contains(One("Get-AzResourceGroup -Bogus 1", newer).Errors, e => e.Code == "NamedParameterNotFound");

            // Latest counts the newer installed module, as for the names it lists; a release never looks at installed modules.
            Assert.Equal("unchecked", One("Get-AzNewOne -Name x", newer, "Latest").Status);
            Assert.Equal("invalid", One("Get-AzNewOne -Name x", newer, MetadataStore.Instance.Releases.Last().Version).Status);

            // A module the data doesn't have counts only for the names it lists: Az.Tools.Installer exports '*' functions.
            string tools = InstallManifest("Az.Tools.Installer", "1.0.1", "    CmdletsToExport = @('Install-AzModule')\n    FunctionsToExport = '*'\n    AliasesToExport = '*'");
            Assert.Equal("invalid", One("Get-AzNewOne -Name x", tools).Status);
        }

        private static CommandResult OnlyResult(string script, string modules, string azVersion = null) =>
            Assert.Single(TestSupport.Check(script, modules, azVersion: azVersion).Results);

        [Fact]
        public void AWildcardThatSelectsTheNameListsIt()
        {
            // 'Get-AzCarbonZq*' selects Get-AzCarbonZqReport and not a made-up name, even for a module the data doesn't have;
            // 'Get-Az*' would match any Get-Az name, so it lists nothing.
            string carbon = InstallManifest("Az.CarbonZq", "0.1.0", "    FunctionsToExport = 'Get-AzCarbonZq*'\n    CmdletsToExport = @()\n    AliasesToExport = @()");
            foreach (string target in new[] { null, "Latest" })
            {
                Assert.Equal(("unchecked", "Az.CarbonZq"), (OnlyResult("Get-AzCarbonZqReport", carbon, target).Status, OnlyResult("Get-AzCarbonZqReport", carbon, target).Source));
                Assert.Equal("invalid", OnlyResult("Get-AzOtherZqReport", carbon, target).Status);
            }

            string broad = InstallManifest("Az.CarbonZq", "0.1.0", "    FunctionsToExport = 'Get-Az*'\n    CmdletsToExport = @()\n    AliasesToExport = @()");
            Assert.Equal("invalid", OnlyResult("Get-AzCarbonZqReport", broad).Status);
        }

        [Theory]
        [InlineData("Az.PrefixedZq", "1.0.0", "    DefaultCommandPrefix = 'Az'\n    FunctionsToExport = 'Get-NewOne'\n" + "    CmdletsToExport = @()\n    AliasesToExport = @()")]
        [InlineData("Az.PrefixedZq", "1.0.0", "    DefaultCommandPrefix = 'Az'\n    FunctionsToExport = 'Get-NewO*'\n" + "    CmdletsToExport = @()\n    AliasesToExport = @()")]
        [InlineData("Az.Compute", "99.0.0", "    DefaultCommandPrefix = $prefix\n" + "    CmdletsToExport = @()\n" + NoOtherExports)]
        public void TheDefaultCommandPrefixIsAddedToTheExports(string module, string version, string exportKeys)
        {
            // Import-Module puts DefaultCommandPrefix before each exported noun: Get-NewOne is Get-AzNewOne. One that can't be
            // read makes the exports unknown.
            Assert.Equal(("unchecked", module), (OnlyResult("Get-AzNewOne", InstallManifest(module, version, exportKeys)).Status, OnlyResult("Get-AzNewOne", InstallManifest(module, version, exportKeys)).Source));
        }

        [Fact]
        public void AFlatModuleWithANumericVersionIsInstalled()
        {
            // PowerShell takes ModuleVersion = 99.1; the flat layout (no version folder) reads the version from the manifest.
            string root = TestSupport.NewDirectory();
            Directory.CreateDirectory(Path.Combine(root, "Az.Compute"));
            File.WriteAllText(Path.Combine(root, "Az.Compute", "Az.Compute.psd1"), "@{ ModuleVersion = 99.1; FunctionsToExport = 'Get-AzNewOne'; CmdletsToExport = @(); AliasesToExport = @() }");
            Assert.Equal(("unchecked", "Az.Compute"), (OnlyResult("Get-AzNewOne", root).Status, OnlyResult("Get-AzNewOne", root).Source));
        }

        [Theory]
        [InlineData("    FunctionsToExport = '*'\n    CmdletsToExport = @()\n    AliasesToExport = @()")]
        [InlineData("    FunctionsToExport = 'Get-AzNewOne'\n    CmdletsToExport = @()\n    AliasesToExport = @()")]
        public void AModuleQualifiedNameCanComeOnlyFromThatModule(string exportKeys)
        {
            string compute = InstallManifest("Az.Compute", "99.0.0", exportKeys);
            Assert.Equal(("unchecked", "Az.Compute"), (OnlyResult("Az.Compute\\Get-AzNewOne", compute).Status, OnlyResult("Az.Compute\\Get-AzNewOne", compute).Source));
            var other = OnlyResult("Az.Resources\\Get-AzNewOne", compute);
            Assert.Equal(("invalid", "CommandNotFoundException"), (other.Status, Assert.Single(other.Errors).Code));
        }

        // ------------------------------------------------------------ -AzVersion

        private const string BadResources = "New-AzResourceGroup -Name rg -Location l -Bogus 1";

        [Fact]
        public void AzVersionInstalledIsTheDefault()
        {
            string installed = InstallFake(("Az.Resources", "99.0.0", "'Get-AzBrandNewThingZq'"));
            const string Script = BadResources + "\nGet-AzBrandNewThingZq";
            var byDefault = TestSupport.Check(Script, installed);
            Assert.Equal(TestSupport.Json(byDefault), TestSupport.Json(TestSupport.Check(Script, installed, azVersion: "installed")));
            Assert.All(byDefault.Results, c => Assert.Equal("unchecked", c.Status));
            Assert.Equal(("installed", (string)null, "99.0.0"), (byDefault.Versions.Target, byDefault.Versions.Release, byDefault.Versions.Modules["Az.Resources"].Installed));
            Assert.Contains("],\"target\":\"installed\",\"modules\":", TestSupport.Json(byDefault));
        }

        [Fact]
        public void AzVersionLatestChecksTheNewestReleaseNotAnOlderInstalledOne()
        {
            // Azure Cloud Shell with Az 16.4.0 (Az.Compute 11.10.0), and an Az.Compute version the data doesn't have.
            var newest = MetadataStore.Instance.Releases[0];
            const string Vm = "New-AzVM -ResourceGroupName rg -Name vm -Image Ubuntu2204 -Sizee Standard_B1s";
            foreach (string version in new[] { "11.10.0", "11.9.9" })
            {
                var r = TestSupport.Check(Vm, InstallFake(("Az.Compute", version, null)), azVersion: "Latest");
                var c = Assert.Single(r.Results);
                Assert.Equal("invalid", c.Status);
                Assert.Contains(c.Errors, e => e.Code == "NamedParameterNotFound" && e.Suggestions.Contains("-Size"));
                Assert.Equal(("latest", newest.Version), (r.Versions.Target, r.Versions.Release));
                Assert.Equal((version, newest.Modules["Az.Compute"]), (r.Versions.Modules["Az.Compute"].Installed, r.Versions.Modules["Az.Compute"].Checked));
            }

            // As installed, the version the data doesn't have can't be checked.
            Assert.Equal("MetadataVersionUnavailable", TestSupport.Check(Vm, InstallFake(("Az.Compute", "11.9.9", null))).Results.Single().Reason.Code);
        }

        [Fact]
        public void AzVersionLatestChecksAModuleNewerThanTheDataAsInstalled()
        {
            var store = MetadataStore.Instance;
            string newestResources = store.VersionText("Az.Resources", store.Versions("Az.Resources").Last());
            string oldestResources = store.VersionText("Az.Resources", store.Versions("Az.Resources").First());
            const string Script = BadResources + "\nGet-AzBrandNewThingZq";

            // Newer than any version in the data: what was added since isn't reported.
            var newer = TestSupport.Check(Script, InstallFake(("Az.Resources", "99.0.0", "'Get-AzBrandNewThingZq'")), azVersion: "Latest");
            Assert.All(newer.Results, c => Assert.Equal(("unchecked", "MetadataVersionUnavailable"), (c.Status, c.Reason.Code)));
            Assert.Contains("installed Az.Resources version", newer.Results[0].Reason.Message);
            Assert.Equal(("99.0.0", newestResources), (newer.Versions.Modules["Az.Resources"].Installed, newer.Versions.Modules["Az.Resources"].Checked));

            // Older: the newest release decides, even for a name the installed version exports.
            string older = InstallFake(("Az.Resources", oldestResources, "'Get-AzBrandNewThingZq'"));
            Assert.All(TestSupport.Check(Script, older, azVersion: "Latest").Results, c => Assert.Equal("invalid", c.Status));
            Assert.Equal("unchecked", TestSupport.Check("Get-AzBrandNewThingZq", older).Results.Single().Status);

            // An installed Az module the data doesn't have at all: as installed, too.
            var brandNew = TestSupport.Check("Get-AzBrandNewThingZq", InstallFake(("Az.BrandNewZq", "1.0.0", "'Get-AzBrandNewThingZq'")), azVersion: "Latest");
            Assert.Equal(("unchecked", "Az.BrandNewZq"), (brandNew.Results.Single().Status, brandNew.Results.Single().Source));
        }

        [Fact]
        public void AzVersionReleaseChecksThatReleaseAndNotWhatIsInstalled()
        {
            var oldest = MetadataStore.Instance.Releases.Last();
            var r = TestSupport.Check(BadResources + "\nGet-AzBrandNewThingZq", InstallFake(("Az.Resources", "99.0.0", "'Get-AzBrandNewThingZq'")), azVersion: oldest.Version);
            Assert.All(r.Results, c => Assert.Equal("invalid", c.Status));
            Assert.Equal((oldest.Version, oldest.Version), (r.Versions.Target, r.Versions.Release));
            Assert.Equal(((string)null, oldest.Modules["Az.Resources"]), (r.Versions.Modules["Az.Resources"].Installed, r.Versions.Modules["Az.Resources"].Checked));
            Assert.DoesNotContain(r.Notes, n => n.Code == "AzVersionNotAvailable");
            Assert.DoesNotContain("\"installed\"", TestSupport.Json(r));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void AzVersionReleaseNotInTheDataUsesTheNearestAndReportsNothingThatDependsOnIt(int which)
        {
            // Below every release (the oldest is used), between two (the one below), above every release (the newest). The
            // releases are renumbered 10.0.0, 20.0.0 and so on, so there's an Az version between two of them.
            var store = SyntheticMetadata.SpacedReleases;
            var releases = store.Releases;
            var below = new Version(releases[1].Version);
            var (wanted, used) = which switch
            {
                0 => ("1.0.0", releases.Last()),
                1 => (below.Major + ".5.0", releases[1]),
                _ => ("999.0.0", releases[0]),
            };
            var r = TestSupport.Check(BadResources + "\nGet-AzBrandNewThingZq\nNew-AzResourceGroup -Name rg -Location l", TestSupport.NewDirectory(), azVersion: wanted, store: store);
            Assert.Equal((wanted, used.Version), (r.Versions.Target, r.Versions.Release));
            Assert.Equal(used.Modules["Az.Resources"], r.Versions.Modules["Az.Resources"].Checked);
            Assert.Equal(new[] { "unchecked", "unchecked", "valid" }, r.Results.Select(c => c.Status));
            Assert.All(r.Results.Take(2), c => Assert.Equal(
                ("MetadataVersionUnavailable", "The validator has no metadata for Az " + wanted + ", so this command wasn't checked."),
                (c.Reason.Code, c.Reason.Message)));
            var note = Assert.Single(r.Notes);
            Assert.Equal(("AzVersionNotAvailable", (int?)null), (note.Code, note.Index));
            Assert.Contains("Az " + wanted + ", so commands were checked against Az " + used.Version + ",", note.Message);
            Assert.Equal("unchecked", r.Status);
        }

        [Theory]
        [InlineData("Installed")]
        [InlineData("Latest")]
        [InlineData("newest")]
        [InlineData("missing")]
        public void APinInTheScriptWinsInEveryMode(string mode)
        {
            var store = MetadataStore.Instance;
            string oldest = store.VersionText("Az.Resources", store.Versions("Az.Resources").First());
            string azVersion = mode == "newest" ? store.Releases[0].Version : mode == "missing" ? "999.0.0" : mode;
            var r = TestSupport.Check("#Requires -Modules @{ ModuleName = 'Az.Resources'; RequiredVersion = '" + oldest + "' }\n" + BadResources, InstallFake(("Az.Resources", "99.0.0", null)), azVersion: azVersion);
            Assert.Equal(oldest, r.Versions.Modules["Az.Resources"].Checked);
            Assert.Equal("invalid", r.Results.Single().Status);

            var missing = TestSupport.Check("#Requires -Modules @{ ModuleName = 'Az.Resources'; RequiredVersion = '0.0.1' }\n" + BadResources, TestSupport.NewDirectory(), azVersion: azVersion);
            Assert.Equal(
                ("unchecked", "The validator has no metadata for the Az.Resources version the script requires, so this command wasn't checked."),
                (missing.Results.Single().Status, missing.Results.Single().Reason.Message));

            // A pin on the Az module: a release in the data is exact; one that isn't uses the nearest release, inexactly.
            var oldestRelease = store.Releases.Last();
            var az = TestSupport.Check("#Requires -Modules @{ ModuleName = 'Az'; RequiredVersion = '" + oldestRelease.Version + "' }\n" + BadResources, InstallFake(("Az.Resources", "99.0.0", null)), azVersion: azVersion);
            Assert.Equal((oldestRelease.Modules["Az.Resources"], "invalid"), (az.Versions.Modules["Az.Resources"].Checked, az.Results.Single().Status));

            var azMissing = TestSupport.Check("#Requires -Modules @{ ModuleName = 'Az'; RequiredVersion = '1.0.0' }\n" + BadResources + "\nGet-AzBrandNewThingZq", TestSupport.NewDirectory(), azVersion: azVersion);
            Assert.Equal(oldestRelease.Modules["Az.Resources"], azMissing.Versions.Modules["Az.Resources"].Checked);
            Assert.Equal(
                new[] { ("unchecked", "The validator has no metadata for the Az.Resources version the script requires, so this command wasn't checked."), ("unchecked", "The validator has no metadata for the Az version the script requires, so this command wasn't checked.") },
                azMissing.Results.Select(c => (c.Status, c.Reason.Message)));

            // A module the nearest release doesn't have (added to Az later): whether the release required has it isn't known.
            var later = SyntheticMetadata.Store;
            Assert.DoesNotContain(SyntheticMetadata.LaterModule, later.Releases.Last().Modules.Keys);
            Assert.Equal("valid", TestSupport.Check(SyntheticMetadata.LaterCmdlet + " -Name x", TestSupport.NewDirectory(), azVersion: "Latest", store: later).Results.Single().Status);
            var addedResult = TestSupport.Check("#Requires -Modules @{ ModuleName = 'Az'; RequiredVersion = '1.0.0' }\n" + SyntheticMetadata.LaterCmdlet + " -BogusZq 1", TestSupport.NewDirectory(), azVersion: azVersion, store: later).Results.Single();
            Assert.Equal(("unchecked", "MetadataVersionUnavailable"), (addedResult.Status, addedResult.Reason.Code));

            // A module's own pin overrides an Az pin, in either order.
            foreach (string order in new[] { "#Requires -Modules @{ ModuleName = 'Az'; RequiredVersion = '1.0.0' }\nImport-Module Az.Resources -RequiredVersion " + oldest, "Import-Module Az.Resources -RequiredVersion " + oldest + "\n#Requires -Modules @{ ModuleName = 'Az'; RequiredVersion = '1.0.0' }" })
            {
                var both = TestSupport.Check(order + "\n" + BadResources, TestSupport.NewDirectory(), azVersion: azVersion);
                Assert.Equal((oldest, "invalid"), (both.Versions.Modules["Az.Resources"].Checked, TestSupport.Single(both, "New-AzResourceGroup").Status));
            }
        }

        [Fact]
        public void AModuleOutsideTheTargetReleaseMustBeInstalledSeparately()
        {
            var store = MetadataStore.Instance;
            string preview = store.Modules.Where(m => !store.InRollup(m)).OrderBy(m => m, StringComparer.Ordinal).First();
            var data = store.Load(preview, store.Versions(preview).Last());
            string cmdlet = data.Cmdlets.Keys.OrderBy(k => k, StringComparer.Ordinal).First(k => store.ModulesFor(k).Length == 1);
            string installed = InstallFake((preview, data.Version, null));
            Assert.Null(TestSupport.Check(cmdlet, installed).Results.Single().RequiresModule);
            Assert.Equal(preview, TestSupport.Check(cmdlet, TestSupport.NewDirectory()).Results.Single().RequiresModule);
            Assert.Equal(preview, TestSupport.Check(cmdlet, installed, azVersion: "Latest").Results.Single().RequiresModule);
            Assert.Equal(preview, TestSupport.Check(cmdlet, installed, azVersion: store.Releases[0].Version).Results.Single().RequiresModule);
        }

        // ------------------------------------------------------------ output

        [Fact]
        public void JsonMirrorsTheAzValidateDocument()
        {
            string json = TestSupport.Json(Check("New-AzResourceGroup -Name '<rg>' -Location eastus"));
            Assert.StartsWith(
                "{\"schemaVersion\":\"1.0\",\"status\":\"valid\",\"isValid\":true,\"summary\":{\"commands\":1,\"valid\":1,\"invalid\":0,\"unchecked\":0},"
                + "\"results\":[{\"index\":0,\"line\":1,\"column\":1,\"status\":\"valid\",\"commandName\":\"New-AzResourceGroup\",\"source\":\"Az.Resources\","
                + "\"parameters\":[\"-Name\",\"-Location\"],\"errors\":[],\"warnings\":[],\"placeholders\":[{\"parameter\":\"-Name\",\"placeholder\":\"'<rg>'\"}]}],"
                + "\"versions\":{\"powerShell\":\"7.4.7\",\"validator\":\"" + Engine.ValidatorVersion + "\",\"data\":[",
                json);
        }
    }
}
