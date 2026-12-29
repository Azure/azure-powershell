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
using System.Text.RegularExpressions;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>
    /// scripts/Update-ValidatorData.ps1, run in a child pwsh in a small repository of its own, with tiny modules. Nothing
    /// here depends on the shipped data or on the validator's version, so a refresh can't break these tests.
    /// </summary>
    public class RefreshTests
    {
        // A cmdlet and functions with every property the data records. Parameters called Keys, Values and Count, because
        // PowerShell returns the entry, not the property, when a table of parameters has one with that name.
        private const string MainModule = """
            Add-Type -PassThru -TypeDefinition @'
            using System.Management.Automation;
            [Cmdlet("New", "AzMainZq", SupportsShouldProcess = true, DefaultParameterSetName = "ByName")]
            public class NewAzMainZqCommand : PSCmdlet
            {
                [Parameter(ParameterSetName = "ByName", Mandatory = true, Position = 0, ValueFromPipelineByPropertyName = true)]
                [Alias("ResourceName", "N"), ValidateNotNullOrEmpty]
                public string Name { get; set; }

                [Parameter(ParameterSetName = "ById", Mandatory = true, ValueFromPipeline = true)]
                public string[] Keys { get; set; }

                [Parameter, Parameter(ParameterSetName = "ById"), Parameter(ParameterSetName = "ByName", Position = 1)]
                [ValidateSet("Small", "Large")]
                public string Size { get; set; }

                [Parameter, ValidateRange(1, 10)]
                public int? Count { get; set; }
            }
            '@ | ForEach-Object Assembly | Select-Object -First 1 | Import-Module
            function New-DynamicZq([string] $Name, [string] $ValidValue, [bool] $Rest) {
                $a = [Collections.ObjectModel.Collection[Attribute]]::new()
                $a.Add([Management.Automation.ParameterAttribute]@{ Mandatory = $true; ValueFromRemainingArguments = $Rest })
                $a.Add([Management.Automation.AliasAttribute]::new("${Name}Alias"))
                $a.Add([Management.Automation.ValidateSetAttribute]::new($ValidValue))
                [Management.Automation.RuntimeDefinedParameter]::new($Name, [string], $a)
            }
            function Get-AzMainZq {
                [CmdletBinding()] param([string[]] $Values)
                dynamicparam {
                    $table = [Management.Automation.RuntimeDefinedParameterDictionary]::new()
                    $table.Add('EverywhereZq', (New-DynamicZq EverywhereZq any))
                    if ($env:AZV_SIGNED_IN) { $table.Add('ContextZq', (New-DynamicZq ContextZq 'my private context' $true)) }
                    if ($command -or $p) { $table.Add('LeakZq', (New-DynamicZq LeakZq any)) } # never set here, but the script has them
                    $table
                }
            }
            function Set-AzMainZq {
                [CmdletBinding(SupportsPaging)] param()
                dynamicparam {
                    $table = [Management.Automation.RuntimeDefinedParameterDictionary]::new()
                    $table.Add('EverywhereZq', (New-DynamicZq EverywhereZq any))
                    $table
                }
            }
            function Clear-AzMainZq { [CmdletBinding()] param() }
            function Move-AzMainZq { [CmdletBinding()] param([Parameter(ParameterSetName = 'ByPath')] [string] $Path) }
            function Copy-AzMainZq {
                [CmdletBinding(PositionalBinding = $false)] param([Parameter()] [Parameter(ParameterSetName = 'Rest', ValueFromRemainingArguments)] [string[]] $Extra)
            }
            Set-Alias Get-AzOldZq Get-AzMainZq
            Export-ModuleMember -Cmdlet New-AzMainZq -Function *-AzMainZq -Alias *
            """;

        private const string MainData = """
            {"module":"Az.MainZq","version":"1.1.0","types":["System.String[]","System.String","System.Nullable`1[System.Int32]","System.Management.Automation.SwitchParameter","System.UInt64"],"cmdlets":[
            {"name":"Clear-AzMainZq","parameters":[],"sets":[{"name":"__AllParameterSets","parameters":[]}]},
            {"name":"Copy-AzMainZq","parameters":[{"name":"Extra","type":0}],"sets":[{"name":"Rest","parameters":[[0,0,-1]]},{"name":"__AllParameterSets","parameters":[[0,0,-1]]}]},
            {"name":"Get-AzMainZq","aliases":["Get-AzOldZq"],"parameters":[{"name":"Values","type":0},{"name":"EverywhereZq","type":1,"aliases":["EverywhereZqAlias"]},{"name":"ContextZq","type":1,"aliases":["ContextZqAlias"]}],"sets":[{"name":"__AllParameterSets","parameters":[[0,0,0],[1,1,-1],[2,1,-1]]}]},
            {"name":"Move-AzMainZq","parameters":[{"name":"Path","type":1}],"sets":[{"name":"ByPath","parameters":[[0,0,-1]]},{"name":"__AllParameterSets","parameters":[]}]},
            {"name":"New-AzMainZq","defaultSet":"ByName","shouldProcess":true,"parameters":[{"name":"Name","type":1,"aliases":["ResourceName","N"],"notNullOrEmpty":true},{"name":"Keys","type":0},{"name":"Size","type":1,"validateSet":["Small","Large"]},{"name":"Count","type":2,"min":"1","max":"10"}],"sets":[{"name":"ByName","parameters":[[0,5,0],[2,0,1]]},{"name":"ById","parameters":[[1,3,-1]]},{"name":"__AllParameterSets","parameters":[[2,0,-1],[3,0,-1]]}]},
            {"name":"Set-AzMainZq","paging":true,"parameters":[{"name":"IncludeTotalCount","type":3},{"name":"Skip","type":4},{"name":"First","type":4},{"name":"EverywhereZq","type":1,"aliases":["EverywhereZqAlias"]}],"sets":[{"name":"__AllParameterSets","parameters":[[0,0,-1],[1,0,-1],[2,0,-1],[3,1,-1]]}]}
            ]}

            """;

        private const string EdgeModule = """
            function Enter-AzEdgeZq { [CmdletBinding()] param([Parameter(ValueFromRemainingArguments)] [string[]] $Rest) }
            """;

        private sealed class Repository
        {
            private static readonly string s_here = Path.GetDirectoryName(typeof(RefreshTests).Assembly.Location);

            public string Root { get; } = TestSupport.NewDirectory();

            public string Modules => Path.Combine(Root, "artifacts", "Release");

            public string Data => Path.Combine(Validator, "data");

            public string Manifest => Path.Combine(Validator, "Az.Tools.Validator", "Az.Tools.Validator.psd1");

            public string Props => Path.Combine(Validator, "Directory.Build.props");

            public string ChangeLog => Path.Combine(Validator, "Az.Tools.Validator", "ChangeLog.md");

            public string Script => Path.Combine(Validator, "scripts", "Update-ValidatorData.ps1");

            private string Validator => Path.Combine(Root, "tools", "Az.Tools.Validator");

            /// <summary>The real script, manifest and project file, and Az 1.1.0 with a rollup and a preview module.</summary>
            public Repository()
            {
                Write(ChangeLog, "<!--\n    ## Upcoming Release\n    * Overview of change #1\n-->\n## Upcoming Release\n* Someone else's change\n    - With details\n\n## 0.0.1\n* Older\n");
                Copy(Path.Combine(s_here, "scripts", "Update-ValidatorData.ps1"), Script);
                Copy(Path.Combine(s_here, "version", "Az.Tools.Validator.psd1"), Manifest);
                Copy(Path.Combine(s_here, "version", "Directory.Build.props"), Props);
                Release("1.1.0", "Az.MainZq 1.1.0", "Az.EdgeZq 0.2.0");
                Module("Az.MainZq", "1.0.0", MainModule);
                Module("Az.EdgeZq", "0.2.0", EdgeModule);
            }

            /// <summary>A copy of a repository.</summary>
            public Repository(Repository other)
            {
                foreach (string f in Directory.GetFiles(other.Root, "*", SearchOption.AllDirectories))
                {
                    Copy(f, Path.Combine(Root, Path.GetRelativePath(other.Root, f)));
                }
            }

            /// <summary>The two manifests: Az pins the first module, and AzPreview lists them all.</summary>
            public void Release(string version, params string[] modules)
            {
                var entries = modules.Select(m => "@{ ModuleName = '" + m.Split(' ')[0] + "'; RequiredVersion = '" + m.Split(' ')[1] + "' }").ToList();
                Write(Path.Combine(Root, "tools", "Az", "Az.psd1"), "@{ ModuleVersion = '" + version + "'; RequiredModules = @(" + entries[0] + ") }");
                Write(Path.Combine(Root, "tools", "AzPreview", "AzPreview.psd1"), "@{ ModuleVersion = '" + version + "'; RequiredModules = @(" + string.Join(", ", entries) + ") }");
            }

            public void Module(string name, string version, string code, string folder = null, string required = "")
            {
                string d = Path.Combine(folder ?? Modules, name);
                Write(Path.Combine(d, name + ".psd1"), "@{ RootModule = '" + name + ".psm1'; ModuleVersion = '" + version + "'; RequiredModules = @(" + required + "); FunctionsToExport = '*'; CmdletsToExport = '*'; AliasesToExport = '*' }");
                Write(Path.Combine(d, name + ".psm1"), code);
            }

            /// <summary>Runs the script as a person would, with pwsh -File.</summary>
            public (int Code, string Output) Refresh(string arguments = "", bool signedIn = false)
            {
                var env = new Dictionary<string, string> { ["AZV_SIGNED_IN"] = signedIn ? "1" : string.Empty };
                var (code, stdout, stderr) = TestSupport.RunPwshRaw(Root, string.Empty, env, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + Script + "\" -MinCommon 2 " + arguments);
                return (code, stdout + "\n" + stderr);
            }

            public string RefreshOrFail(string arguments = "", bool signedIn = false)
            {
                var (code, output) = Refresh(arguments, signedIn);
                Assert.True(code == 0, output);
                return output;
            }

            /// <summary>
            /// Runs the script as a release would: called by a script that has its own preferences and PSModulePath, catches a
            /// failure and goes on, and so needs its session left as it was.
            /// </summary>
            public string RefreshFromAScript(string arguments, string modulePath)
            {
                string output = TestSupport.RunPwsh(Root, Lines($$"""
                    $ErrorActionPreference = 'Stop'; $DebugPreference = 'Continue'; $global:LASTEXITCODE = 57
                    $env:PSModulePath = {{TestSupport.Quote(modulePath)}} + [IO.Path]::PathSeparator + (Join-Path $PSHOME Modules)
                    function Get-State { "$PWD|$ErrorActionPreference|$DebugPreference|$WarningPreference|$LASTEXITCODE|" + ((Get-ChildItem env: | ForEach-Object { "$($_.Name)=$($_.Value)" }) -join '|') }
                    $state = Get-State
                    try { & {{TestSupport.Quote(Script)}} -MinCommon 2 {{arguments}}; 'succeeded' } catch { "caught: $_" }
                    'same state: ' + ($state -ceq (Get-State))
                    """));
                Assert.Contains("same state: True", output);
                return output;
            }

            public string ReadData(params string[] path) => Lines(File.ReadAllText(Path.Combine(path.Prepend(Data).ToArray())));

            public JsonElement ReadJson(string file) => JsonDocument.Parse(ReadData(file)).RootElement;

            public string[] ModuleFiles() => Directory.Exists(Data)
                ? Directory.GetFiles(Path.Combine(Data, "modules"), "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Path.Combine(Data, "modules"), f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();

            /// <summary>Every file under tools/ and its bytes: what a commit would pick up.</summary>
            public Dictionary<string, string> Snapshot() => Directory.GetFiles(Path.Combine(Root, "tools"), "*", SearchOption.AllDirectories)
                .ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));

            private static void Write(string path, string text)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, Lines(text));
            }

            private static void Copy(string from, string to)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(from, to);
            }
        }

        // Az 1.1.0 already recorded.
        private static readonly Lazy<Repository> s_refreshed = new Lazy<Repository>(() =>
        {
            var repo = new Repository();
            repo.RefreshOrFail();
            return repo;
        });

        private static string Lines(string text) => text.Replace("\r\n", "\n");

        private static string VersionIn(string file, string pattern) => Regex.Match(File.ReadAllText(file), pattern, RegexOptions.Multiline).Groups[1].Value;

        [Fact]
        public void RecordsWhatEachCommandHas()
        {
            // The build's manifest still has 1.0.0: the version recorded is the release's.
            var repo = new Repository();
            repo.RefreshOrFail(signedIn: true);

            Assert.Equal(new[] { "Az.EdgeZq/0.2.0.json", "Az.MainZq/1.1.0.json" }, repo.ModuleFiles());
            Assert.Equal(Lines(MainData), repo.ReadData("modules", "Az.MainZq", "1.1.0.json"));
            Assert.Equal("""{"releases":[{"version":"1.1.0","modules":{"Az.MainZq":"1.1.0"}}],"preview":{"Az.EdgeZq":"0.2.0"}}""", Compact(repo.ReadJson("releases.json")));
            Assert.Equal(
                """{"Clear-AzMainZq":"Az.MainZq","Copy-AzMainZq":"Az.MainZq","Enter-AzEdgeZq":"Az.EdgeZq","Get-AzMainZq":"Az.MainZq","Get-AzOldZq":"Az.MainZq","Move-AzMainZq":"Az.MainZq","New-AzMainZq":"Az.MainZq","Set-AzMainZq":"Az.MainZq"}""",
                Compact(repo.ReadJson("names.json")));
            Assert.Equal(
                """{"az":"1.1.0","modules":1,"commands":6,"alwaysDynamic":["EverywhereZq"],"""
                + """ "cmdlets":{"Get-AzMainZq":[{"name":"ContextZq","type":"System.String","aliases":["ContextZqAlias"],"sets":[["__AllParameterSets",1,-1]]}]},""".TrimStart()
                + """ "remainingArguments":{"Copy-AzMainZq":{"Extra":["Rest"]},"Enter-AzEdgeZq":{"Rest":["__AllParameterSets"]},"Get-AzMainZq":{"ContextZq":["__AllParameterSets"]}}}""".TrimStart(),
                Compact(repo.ReadJson("dynamic-parameters.json")));

            // The values of a dynamic parameter are the user's own.
            Assert.All(repo.Snapshot().Keys.Where(f => f.EndsWith(".json", StringComparison.Ordinal)), f => Assert.DoesNotContain("private", File.ReadAllText(f)));
        }

        private static string Compact(JsonElement e) => JsonSerializer.Serialize(e, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        [Fact]
        public void SavedPackagesGiveTheSameDataAndNeedTheExactVersion()
        {
            var repo = new Repository(s_refreshed.Value);
            var expected = repo.Snapshot();

            // The same modules, as <Name>/<Version>/.
            foreach (string module in new[] { "Az.MainZq", "Az.EdgeZq" })
            {
                string flat = Path.Combine(repo.Modules, module), version = module == "Az.MainZq" ? "1.1.0" : "0.2.0";
                Directory.Move(flat, flat + "-temp");
                Directory.CreateDirectory(flat);
                Directory.Move(flat + "-temp", Path.Combine(flat, version));
            }

            Directory.Delete(repo.Data, true);
            string manifest = Path.Combine(repo.Modules, "Az.MainZq", "1.1.0", "Az.MainZq.psd1");
            Assert.Contains("has version 1.0.0, but the release has 1.1.0", repo.RefreshFromAScript(string.Empty, repo.Modules));
            Assert.False(Directory.Exists(repo.Data));

            File.WriteAllText(manifest, File.ReadAllText(manifest).Replace("'1.0.0'", "'1.1.0'"));
            repo.RefreshOrFail();
            Assert.Equal(expected, repo.Snapshot());
        }

        [Theory]
        [InlineData("rollup module missing", "Release: Az.MainZq 1.2.0.")]
        [InlineData("rollup module fails to load", "Az.MainZq")]
        [InlineData("preview module fails to load", "Az.EdgeZq")]
        [InlineData("dynamicparam block fails", "Get-AzMainZq")]
        [InlineData("parameter type the validator can't read", "System.Int32[,]")]
        [InlineData("build newer than the release", "9.0.0")]
        [InlineData("needs a module that's only elsewhere on this machine", "Az.OtherZq")]
        [InlineData("manifests disagree", "AzPreview.psd1")]
        [InlineData("recorded release has other versions", "never changes")]
        [InlineData("a file can't be written", "ChangeLog.md")]
        public void AFailureChangesNothing(string how, string message)
        {
            var repo = new Repository(s_refreshed.Value);
            repo.Release("1.2.0", "Az.MainZq 1.2.0", "Az.EdgeZq 0.2.0");
            string elsewhere = Path.Combine(repo.Root, "elsewhere");
            FileStream locked = null;
            switch (how)
            {
                case "rollup module missing":
                    Directory.Delete(Path.Combine(repo.Modules, "Az.MainZq"), true);
                    break;
                case "rollup module fails to load":
                    repo.Module("Az.MainZq", "1.1.0", MainModule + "\nthrow 'broken'");
                    break;
                case "preview module fails to load":
                    repo.Module("Az.EdgeZq", "0.2.0", "throw 'broken'");
                    break;
                case "dynamicparam block fails":
                    repo.Module("Az.MainZq", "1.1.0", MainModule.Replace("if ($env:AZV_SIGNED_IN)", "Get-Item /no/such/path; if ($env:AZV_SIGNED_IN)"));
                    break;
                case "parameter type the validator can't read":
                    repo.Module("Az.MainZq", "1.1.0", MainModule.Replace("[string[]] $Values", "[int[,]] $Values"));
                    break;
                case "build newer than the release":
                    repo.Module("Az.MainZq", "9.0.0", MainModule);
                    break;
                case "needs a module that's only elsewhere on this machine":
                    repo.Module("Az.OtherZq", "1.0.0", "function Get-AzOtherZq { }", elsewhere);
                    repo.Module("Az.MainZq", "1.1.0", MainModule, required: "'Az.OtherZq'");
                    break;
                case "manifests disagree":
                    string preview = Path.Combine(repo.Root, "tools", "AzPreview", "AzPreview.psd1");
                    File.WriteAllText(preview, File.ReadAllText(preview).Replace("RequiredVersion = '1.2.0'", "RequiredVersion = '1.1.0'"));
                    break;
                case "recorded release has other versions":
                    repo.Release("1.1.0", "Az.MainZq 1.2.0", "Az.EdgeZq 0.2.0");
                    break;
                case "a file can't be written":
                    // The last file to be written, so everything else has to be put back.
                    locked = new FileStream(repo.ChangeLog, FileMode.Open, FileAccess.Read, FileShare.Read);
                    break;
            }

            var before = repo.Snapshot();

            string output;
            using (locked)
            {
                // Warnings that end the script mustn't stop it from putting files back.
                output = repo.RefreshFromAScript("-BumpVersion -WarningAction Stop", elsewhere);
            }

            Assert.Contains("caught: ", output);
            Assert.Contains(message, output);
            Assert.Equal(before, repo.Snapshot());

            // Run on its own, it ends with an exit code.
            if (how == "rollup module fails to load")
            {
                Assert.NotEqual(0, repo.Refresh("-BumpVersion").Code);
            }
        }

        [Fact]
        public void KeepsWhatThisRunCannotSee()
        {
            var repo = new Repository();
            repo.Release("1.1.0", "Az.MainZq 1.1.0", "Az.EdgeZq 0.2.0", "Az.GoneZq 0.3.0", "Az.LateZq 0.4.0", "Az.RisingZq 0.5.0");
            repo.Module("Az.GoneZq", "0.3.0", EdgeModule.Replace("Edge", "Gone"));
            repo.Module("Az.LateZq", "0.4.0", EdgeModule.Replace("Edge", "Late"));
            repo.Module("Az.RisingZq", "0.5.0", EdgeModule.Replace("Edge", "Rising"));
            repo.RefreshOrFail(signedIn: true);
            string main = repo.ReadData("modules", "Az.MainZq", "1.1.0.json");

            // Next release: GoneZq has left the repository, LateZq has a version that isn't in the build, NewZq isn't either
            // and was never recorded, RisingZq is now the rollup's only module, and nobody is signed in.
            repo.Release("1.2.0", "Az.RisingZq 1.0.0", "Az.MainZq 1.1.0", "Az.EdgeZq 0.2.0", "Az.LateZq 0.4.1", "Az.NewZq 0.1.0");
            File.WriteAllText(Path.Combine(repo.Root, "tools", "Az", "Az.psd1"), "@{ ModuleVersion = '1.2.0'; RequiredModules = @(@{ ModuleName = 'Az.MainZq'; ModuleVersion = '1.1.0' }, @{ ModuleName = 'Az.RisingZq'; RequiredVersion = '1.0.0' }) }");
            Directory.Delete(Path.Combine(repo.Modules, "Az.GoneZq"), true);
            Directory.Delete(Path.Combine(repo.Modules, "Az.LateZq"), true);
            string output = repo.RefreshOrFail();

            Assert.Equal(new[] { "Az.EdgeZq/0.2.0.json", "Az.GoneZq/0.3.0.json", "Az.LateZq/0.4.0.json", "Az.MainZq/1.1.0.json", "Az.RisingZq/1.0.0.json" }, repo.ModuleFiles());
            Assert.Equal(
                """{"releases":[{"version":"1.2.0","modules":{"Az.MainZq":"1.1.0","Az.RisingZq":"1.0.0"}},{"version":"1.1.0","modules":{"Az.MainZq":"1.1.0"}}],"preview":{"Az.EdgeZq":"0.2.0","Az.GoneZq":"0.3.0","Az.LateZq":"0.4.0"}}""",
                Compact(repo.ReadJson("releases.json")));
            Assert.Equal("Az.GoneZq", repo.ReadJson("names.json").GetProperty("Enter-AzGoneZq").GetString());
            var dynamic = repo.ReadJson("dynamic-parameters.json");
            Assert.Equal("ContextZq", dynamic.GetProperty("cmdlets").GetProperty("Get-AzMainZq")[0].GetProperty("name").GetString());
            Assert.Equal(
                new[] { "Copy-AzMainZq", "Enter-AzEdgeZq", "Enter-AzGoneZq", "Enter-AzLateZq", "Enter-AzRisingZq", "Get-AzMainZq" },
                dynamic.GetProperty("remainingArguments").EnumerateObject().Select(p => p.Name));
            Assert.Contains("Az.GoneZq is no longer in AzPreview.psd1", output);
            Assert.Matches("Az.LateZq 0.4.1 isn't in [^\n]* Kept its recorded version, 0.4.0", output);
            Assert.Matches("Az.NewZq 0.1.0 isn't in [^\n]* Skipped it", output);
            Assert.Contains("which this run didn't see: Get-AzMainZq -ContextZq.", output);

            // A module file never changes once written, although this build's has fewer parameters.
            Assert.Equal(main, repo.ReadData("modules", "Az.MainZq", "1.1.0.json"));

            // Only the newest releases are kept. And a dynamic parameter that is now an ordinary one isn't kept as dynamic.
            repo.Release("1.3.0", "Az.MainZq 1.3.0", "Az.EdgeZq 0.2.0");
            repo.Module("Az.MainZq", "1.3.0", MainModule.Replace("param([string[]] $Values)", "param([string[]] $Values, [string] $ContextZq)"));
            repo.RefreshOrFail("-Keep 2");
            Assert.Empty(repo.ReadJson("dynamic-parameters.json").GetProperty("cmdlets").EnumerateObject());
            Assert.Equal(new[] { "1.3.0", "1.2.0" }, repo.ReadJson("releases.json").GetProperty("releases").EnumerateArray().Select(r => r.GetProperty("version").GetString()));
            repo.RefreshOrFail("-Keep 1");
            Assert.Equal(new[] { "Az.EdgeZq/0.2.0.json", "Az.GoneZq/0.3.0.json", "Az.LateZq/0.4.0.json", "Az.MainZq/1.3.0.json" }, repo.ModuleFiles());
            Assert.False(Directory.Exists(Path.Combine(repo.Data, "modules", "Az.RisingZq")));
        }

        [Fact]
        public void BumpsTheVersionOnlyWhenTheDataChanges()
        {
            var repo = new Repository();
            const string manifestVersion = @"^ModuleVersion = '([\d.]+)'", projectVersion = "<Version>([^<]*)</Version>", notes = "ReleaseNotes = '((?:[^']|'')*)'";
            string version = VersionIn(repo.Manifest, manifestVersion);
            string manifest = File.ReadAllText(repo.Manifest), props = File.ReadAllText(repo.Props);
            string Next(int n) => string.Join(".", version.Split('.').SkipLast(1).Append((int.Parse(version.Split('.').Last()) + n).ToString()));

            repo.RefreshOrFail("-BumpVersion");
            Assert.Equal(Next(1), VersionIn(repo.Manifest, manifestVersion));
            Assert.Equal(Next(1), VersionIn(repo.Props, projectVersion));
            Assert.Equal("* Updated the cmdlet metadata to Az 1.1.0", VersionIn(repo.Manifest, notes));
            Assert.Equal(
                "<!--\n    ## Upcoming Release\n    * Overview of change #1\n-->\n## Upcoming Release\n* Updated the cmdlet metadata to Az 1.1.0\n* Someone else's change\n    - With details\n\n## 0.0.1\n* Older\n",
                File.ReadAllText(repo.ChangeLog));

            // Nothing else in either file, down to the line endings.
            Assert.Equal(props.Replace("<Version>" + version, "<Version>" + Next(1)), File.ReadAllText(repo.Props));
            Assert.Equal(
                manifest.Replace("ModuleVersion = '" + version, "ModuleVersion = '" + Next(1)).Replace(Regex.Match(manifest, notes).Value, "ReleaseNotes = '* Updated the cmdlet metadata to Az 1.1.0'"),
                File.ReadAllText(repo.Manifest));

            // Again, with the line endings git gives a Windows working tree: no change at all.
            foreach (string f in Directory.GetFiles(repo.Data, "*.json"))
            {
                File.WriteAllText(f, File.ReadAllText(f).Replace("\n", "\r\n"));
            }

            var before = repo.Snapshot();
            Assert.Contains("succeeded", repo.RefreshFromAScript("-BumpVersion", repo.Modules));
            Assert.Equal(before, repo.Snapshot());

            // The same release, with one more preview module: a new version, but the same line isn't added twice.
            repo.Release("1.1.0", "Az.MainZq 1.1.0", "Az.EdgeZq 0.2.0", "Az.NewZq 0.1.0");
            repo.Module("Az.NewZq", "0.1.0", EdgeModule.Replace("Edge", "New"));
            string changeLog = File.ReadAllText(repo.ChangeLog);
            string output = repo.RefreshOrFail("-BumpVersion");
            Assert.Contains("Az.NewZq (none) -> 0.1.0\n  added: Enter-AzNewZq", output);
            Assert.Equal(Next(2), VersionIn(repo.Manifest, manifestVersion));
            Assert.Equal(Next(2), VersionIn(repo.Props, projectVersion));
            Assert.Equal(changeLog, File.ReadAllText(repo.ChangeLog));
        }
    }
}
