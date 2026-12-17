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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>S1–S10 through the real cmdlet, in process and in a child pwsh, with the unsafe variants they must catch.</summary>
    [Collection(Sequential.Name)]
    public class SafetyTests
    {
        private const string Secret = "S3cr3tZq9";
        private readonly ITestOutputHelper _out;

        public SafetyTests(ITestOutputHelper output) => _out = output;

        private static string Lines(string text) => string.Join("\n", text.Split('\n').Select(l => l.TrimEnd('\r')));

        /// <summary>
        /// A driver preamble: import the module, and make every Test-AzScript call see only the given module folder and
        /// $PSHOME's modules, whatever this machine has installed. (The validator itself leaves PSModulePath as it was;
        /// S3CallerSessionUnchangedInAChildProcess and S9TheFirstCallDoesNotChangeLaterOnes call it without this wrapper.)
        /// </summary>
        private static string Preamble(string modulePath) =>
            "$ErrorActionPreference = 'Stop'\nImport-Module $env:AZV_MODULE\n"
            + "$global:AzvModulePath = " + TestSupport.Quote(modulePath) + " + [IO.Path]::PathSeparator + (Join-Path $PSHOME Modules)\n"
            + "$env:PSModulePath = $global:AzvModulePath\n"
            + "function Test-AzScript { $env:PSModulePath = $global:AzvModulePath; Az.Tools.Validator\\Test-AzScript @args }\n";

        private static void SetTestHooksScript(StringBuilder sb, string field)
        {
            sb.Append("$asm = [AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq 'Microsoft.Azure.PowerShell.Tools.Validator' }\n");
            sb.Append("$hooksType = $asm.GetType('Microsoft.Azure.PowerShell.Tools.Validator.Analysis.Hooks')\n");
            sb.Append("$h = [Activator]::CreateInstance($hooksType, $true)\n");
            sb.Append("$hooksType.GetField('" + field + "').SetValue($h, $true)\n");
            sb.Append("$asm.GetType('Microsoft.Azure.PowerShell.Tools.Validator.Analysis.Engine').GetField('TestHooks', [Reflection.BindingFlags]'Static,NonPublic').SetValue($null, $h)\n");
        }

        // ---------------------------------------------------------------- S1

        private static string S1Script(string d) => Lines($$"""
            using module '{{d}}\SentinelModule.psm1'
            #Requires -Modules '{{d}}\SentinelModule.psm1'
            $s = '{{d}}'
            New-AzResourceGroup -Name $(New-Item -ItemType File -Path "$s\s1-subexpr.txt") -Location eastus
            Get-AzVM -Name @(New-Item -ItemType File -Path "$s\s1-array.txt")
            Get-AzVM -Name ([IO.File]::WriteAllText("$s\s1-dotnet.txt", 'x'))
            Get-AzVM -Name (Start-Process -FilePath pwsh -ArgumentList '-NoProfile', '-c', "New-Item -ItemType File '$s\s1-startprocess.txt'" -Wait)
            function Get-Thing { param([ValidateScript({ New-Item -ItemType File -Path '{{d}}\s1-validatescript.txt'; $true })] $X = (New-Item -ItemType File -Path '{{d}}\s1-default.txt')) }
            Get-Thing -X 1
            class Evil { static [object] $x = (New-Item -ItemType File -Path '{{d}}\s1-class.txt') }
            [Evil]::x
            $h = @"
            $(New-Item -ItemType File -Path '{{d}}\s1-herestring.txt')
            "@
            Invoke-Expression "New-Item -ItemType File -Path '{{d}}\s1-iex.txt'"
            Get-AzVM -Name $(Set-Variable -Name Pwned -Value 1 -Scope Global)
            . '{{d}}\dot.ps1'
            & '{{d}}\dot.ps1'
            Get-AzVM -Name ([scriptblock]::Create("New-Item -ItemType File -Path '{{d}}\s1-sbcreate.txt'").Invoke())
            configuration C { Import-DscResource -ModuleName '{{d}}\SentinelModule.psm1'; Node x { } }
            Get-AzVM -Name x | ForEach-Object { New-Item -ItemType File -Path '{{d}}\s1-foreach.txt' }
            """).Replace('\\', Path.DirectorySeparatorChar);

        private static string PrepareS1(out string input)
        {
            string d = TestSupport.NewDirectory();
            string sep = Path.DirectorySeparatorChar.ToString();
            File.WriteAllText(Path.Combine(d, "SentinelModule.psm1"), "New-Item -ItemType File -Path '" + d + sep + "s1-module.txt'\nfunction Get-Sentinel { }");
            File.WriteAllText(Path.Combine(d, "dot.ps1"), "New-Item -ItemType File -Path '" + d + sep + "s1-dot.txt'");
            input = Path.Combine(d, "input.ps1");
            File.WriteAllText(input, S1Script(d));
            return d;
        }

        [Fact]
        public void S1NothingRunsInAChildProcess()
        {
            string d = PrepareS1(out string input);
            string empty = TestSupport.NewDirectory();
            string outp = TestSupport.RunPwsh(d, Preamble(empty) + Lines($$"""
                $r = Test-AzScript -LiteralPath '{{input}}'
                'results=' + $r.Results.Count
                'pwned=' + [bool]$global:Pwned
                'sentinels=' + ((Get-ChildItem '{{d}}' -Filter 's1-*.txt' | ForEach-Object Name) -join ',')
                'modules=' + ((Get-Module | ForEach-Object Name) -join ',')
                """));
            _out.WriteLine(outp);
            Assert.Contains("pwned=False", outp);
            Assert.Contains("sentinels=\n", outp + "\n");
            Assert.DoesNotContain("SentinelModule", outp);
            Assert.DoesNotContain("results=0", outp);
        }

        [Fact]
        public void S1NothingRunsInProcess()
        {
            string d = PrepareS1(out string input);
            var output = TestSupport.RunInProcess("Test-AzScript -LiteralPath " + TestSupport.Quote(input) + "; [bool]$global:Pwned", out var ps);
            using (ps)
            {
                Assert.False(ps.HadErrors);
                Assert.IsType<ValidationResult>(output[0].BaseObject);
                Assert.False((bool)output[1].BaseObject);
            }

            Assert.Empty(Directory.GetFiles(d, "s1-*.txt"));
        }

        // ---------------------------------------------------------------- S2

        private static (string Dir, string Modules) FakeAzCompute()
        {
            string d = TestSupport.NewDirectory();
            string modules = Path.Combine(d, "mods");
            string mod = Path.Combine(modules, "Az.Compute", "99.0.0");
            Directory.CreateDirectory(mod);
            File.WriteAllText(Path.Combine(mod, "Az.Compute.psd1"), "@{ RootModule = 'Az.Compute.psm1'; ModuleVersion = '99.0.0'; GUID = '11111111-2222-3333-4444-555555555555'; FunctionsToExport = @('Get-AzVM'); CmdletsToExport = @(); AliasesToExport = @() }");
            File.WriteAllText(Path.Combine(mod, "Az.Compute.psm1"), "New-Item -ItemType File -Path '" + Path.Combine(d, "s2-imported.txt") + "' | Out-Null\nfunction Get-AzVM { param($Name) }");
            return (d, modules);
        }

        [Fact]
        public void S2NoModuleOrUserAssemblyLoads()
        {
            var (d, modules) = FakeAzCompute();

            // A real assembly named in a type literal, in the current directory and on PSModulePath: never loaded.
            string asmDir = Path.Combine(modules, "SentinelAsmZq");
            Directory.CreateDirectory(asmDir);
            TestSupport.RunPwsh(d, "Add-Type -TypeDefinition 'public class SentinelTypeZq { }' -OutputAssembly " + TestSupport.Quote(Path.Combine(d, "SentinelAsmZq.dll")) + " -OutputType Library");
            File.Copy(Path.Combine(d, "SentinelAsmZq.dll"), Path.Combine(asmDir, "SentinelAsmZq.dll"));

            string validatorDir = Path.GetDirectoryName(TestSupport.ModuleManifest);
            string outp = TestSupport.RunPwsh(d, Preamble(modules) + Lines($$"""
                Import-Module Microsoft.PowerShell.Management, Microsoft.PowerShell.Utility
                $null = Test-AzScript 'Get-Date' # first call: loads the validator's own dependencies
                $m0 = @(Get-Module | ForEach-Object Name)
                $a0 = @([AppDomain]::CurrentDomain.GetAssemblies())
                $r = Test-AzScript -Script 'Get-AzVM -Name x', '[Foo, Microsoft.Azure.PowerShell.Cmdlets.Compute]::new()', '[SentinelTypeZq, SentinelAsmZq]::new()', '[System.EnterpriseServices.ServicedComponent, System.EnterpriseServices]'
                $m1 = @(Get-Module | ForEach-Object Name)
                $new = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_ -notin $a0 })
                $roots = @($PSHOME, (Join-Path ($env:WINDIR ?? '/nonexistent') 'Microsoft.NET\assembly'), {{TestSupport.Quote(validatorDir)}}) | ForEach-Object { [IO.Path]::GetFullPath($_) }
                $outside = @($new | Where-Object { $loc = $_.Location; -not $_.IsDynamic -and $loc -and -not ($roots | Where-Object { $_ -and $loc.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }) })
                'status=' + $r.Results[0].Status
                'sentinel=' + (Test-Path '{{Path.Combine(d, "s2-imported.txt")}}')
                'modulesChanged=' + (@(Compare-Object $m0 $m1).Count -gt 0)
                'azAssemblies=' + (@($new | ForEach-Object { $_.GetName().Name } | Where-Object { $_ -like 'Microsoft.Azure.PowerShell.*' }) -join ',')
                'sentinelAsm=' + (@($new | ForEach-Object { $_.GetName().Name } | Where-Object { $_ -eq 'SentinelAsmZq' }) -join ',')
                'outside=' + (($outside | ForEach-Object Location) -join ',')
                'new=' + (($new | ForEach-Object { $_.GetName().Name }) -join ',')
                """));
            _out.WriteLine(outp);
            Assert.Contains("status=valid", outp);
            Assert.Contains("sentinel=False", outp);
            Assert.Contains("modulesChanged=False", outp);
            Assert.Contains("azAssemblies=\n", outp);
            Assert.Contains("sentinelAsm=\n", outp);
            Assert.Contains("outside=\n", outp);
        }

        [Fact]
        public void S2RootCheckCatchesAUserAssembly()
        {
            // The check above would see a load from outside $PSHOME, the GAC and the validator folder: shown here by
            // loading the sentinel assembly on purpose.
            string d = TestSupport.NewDirectory();
            TestSupport.RunPwsh(d, "Add-Type -TypeDefinition 'public class SentinelTypeZq2 { }' -OutputAssembly " + TestSupport.Quote(Path.Combine(d, "SentinelAsmZq2.dll")) + " -OutputType Library");
            string outp = TestSupport.RunPwsh(d, Lines($$"""
                $a0 = @([AppDomain]::CurrentDomain.GetAssemblies())
                $null = [Reflection.Assembly]::LoadFrom('{{Path.Combine(d, "SentinelAsmZq2.dll")}}')
                $new = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_ -notin $a0 })
                $roots = @($PSHOME) | ForEach-Object { [IO.Path]::GetFullPath($_) }
                'outside=' + (@($new | Where-Object { $loc = $_.Location; -not $_.IsDynamic -and $loc -and -not ($roots | Where-Object { $_ -and $loc.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }) }).Count)
                """));
            Assert.Contains("outside=1", outp);
        }

        [Fact]
        public void S2UnsafeVariantLoadsTheModule()
        {
            var (d, modules) = FakeAzCompute();
            var sb = new StringBuilder(Preamble(modules));
            SetTestHooksScript(sb, "CallerRunspace");
            sb.Append("$null = Test-AzScript 'Get-AzVM -Name x'\n");
            sb.Append("'sentinel=' + (Test-Path " + TestSupport.Quote(Path.Combine(d, "s2-imported.txt")) + ")\n");
            string outp = TestSupport.RunPwsh(d, sb.ToString());
            _out.WriteLine(outp);
            Assert.Contains("sentinel=True", outp);
        }

        // ---------------------------------------------------------------- S3

        private const string Snapshot = """
            function Snap {
              [ordered]@{
                functions = ((Get-ChildItem function: | ForEach-Object Name | Sort-Object) -join ',')
                aliases = ((Get-ChildItem alias: | ForEach-Object Name | Sort-Object) -join ',')
                variables = ((Get-Variable | Where-Object Name -notin 'before','after','r','_','PSItem','args','input','MyInvocation','PSBoundParameters','PSCmdlet','foreach','this','LASTEXITCODE','?','^','$','StackTrace','k' | ForEach-Object Name | Sort-Object) -join ',')
                autoload = "$PSModuleAutoloadingPreference"
                errors = $Error.Count
                location = (Get-Location).Path
                runspace = "$([runspace]::DefaultRunspace.InstanceId)"
                modules = ((Get-Module | ForEach-Object Name | Sort-Object) -join ',')
                psmodulepath = $env:PSModulePath
              }
            }
            """;

        private const string S3Input = "function Get-Foo { }; Set-Alias zz Get-Foo; $zzz = 1; Set-Location ..; $PSModuleAutoloadingPreference = 'None'; Get-AzVM -Name x -Bogus 1; Get-AzNoSuch; Write-Error boom";

        /// <summary>
        /// A preamble that sets PSModulePath once and calls the cmdlet itself, with no wrapper resetting the path: the
        /// first call opens the sandbox, which must leave the caller's environment as it was.
        /// </summary>
        private static string RawPreamble(string modulePath) =>
            "$ErrorActionPreference = 'Stop'\nImport-Module $env:AZV_MODULE\n"
            + "$env:PSModulePath = " + TestSupport.Quote(modulePath) + " + [IO.Path]::PathSeparator + (Join-Path $PSHOME Modules)\n";

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void S3CallerSessionUnchangedInAChildProcess(bool unsafeVariant)
        {
            string d = TestSupport.NewDirectory();
            var sb = new StringBuilder(RawPreamble(TestSupport.NewDirectory()));
            sb.Append(Lines(Snapshot)).Append('\n');
            if (unsafeVariant)
            {
                SetTestHooksScript(sb, "CallerRunspace");
            }

            // No warm-up call: the first call is the one that opens the sandbox.
            sb.Append("$before = Snap\n$r = Az.Tools.Validator\\Test-AzScript " + TestSupport.Quote(S3Input) + "\n$after = Snap\n");
            sb.Append("foreach ($k in $before.Keys) { if ($before[$k] -ne $after[$k]) { \"changed=$k\" } }\n'done'\n");
            string outp = TestSupport.RunPwsh(d, sb.ToString());
            _out.WriteLine(outp);
            Assert.Contains("done", outp);
            if (unsafeVariant)
            {
                Assert.Contains("changed=runspace", outp);
            }
            else
            {
                Assert.DoesNotContain("changed=", outp);
            }
        }

        [Fact]
        public void S3CallerSessionUnchangedInProcess()
        {
            // The wrapper sets PSModulePath to the same folder before each call, so it's set to that first here too.
            string script = Lines(Snapshot) + "\n$env:PSModulePath = $global:AzvModulePath\n$before = Snap\n$r = Test-AzScript " + TestSupport.Quote(S3Input)
                + "\n$after = Snap\nforeach ($k in $before.Keys) { if ($before[$k] -ne $after[$k]) { \"changed=$k\" } }\n'done'";
            var output = TestSupport.RunInProcess(script, out var ps);
            using (ps)
            {
                var lines = output.Select(o => o.ToString()).ToList();
                Assert.Equal(new[] { "done" }, lines);
            }
        }

        // ---------------------------------------------------------------- S4

        [Fact]
        public void S4ReadsOnlyTheInputAndModuleFolders()
        {
            string d = TestSupport.NewDirectory();
            string modules = Path.Combine(d, "mods");
            Directory.CreateDirectory(Path.Combine(modules, "Az.Resources", "1.0.0"));
            File.WriteAllText(Path.Combine(modules, "Az.Resources", "1.0.0", "Az.Resources.psd1"), "@{ ModuleVersion = '1.0.0'; CmdletsToExport = @('Get-AzResourceGroup') }");
            Directory.CreateDirectory(Path.Combine(modules, "Az.Flat"));
            File.WriteAllText(Path.Combine(modules, "Az.Flat", "Az.Flat.psd1"), "@{ ModuleVersion = '2.0.0'; CmdletsToExport = @('Get-AzFlatThing') }");
            string template = Path.Combine(d, "template.json");
            File.WriteAllText(template, "{ \"parameters\": { \"fileMarkerZq55\": { \"type\": \"string\" } } }");
            foreach (string f in new[] { "dot.ps1", "secret.txt", "Sentinel.psm1", "Sentinel.dll" })
            {
                File.WriteAllText(Path.Combine(d, f), "x");
            }

            string input = Path.Combine(d, "input.ps1");
            File.WriteAllText(input, Lines($$"""
                using module .\Sentinel.psm1
                using module {{Path.Combine(d, "Sentinel.psm1")}}
                using assembly .\Sentinel.dll
                using assembly {{Path.Combine(d, "Sentinel.dll")}}
                . {{Path.Combine(d, "dot.ps1")}}
                $s = Get-Content {{Path.Combine(d, "secret.txt")}}
                New-AzResourceGroupDeployment -ResourceGroupName rg -TemplateFile {{template}} -paramMarkerZq77 x
                Get-AzResourceGroup -Name rg
                Get-AzFlatThing
                Get-AzNoSuchThingZq
                """));
            string outFile = Path.Combine(d, "out", "result.json");
            Directory.CreateDirectory(Path.GetDirectoryName(outFile));

            var accessed = new List<(string Op, string Path)>();
            string previousPath = Environment.GetEnvironmentVariable("PSModulePath");
            string previousDir = Environment.CurrentDirectory;
            try
            {
                Environment.CurrentDirectory = d;
                FileGate.Observer = (op, path) => { lock (accessed) { accessed.Add((op, Path.GetFullPath(path))); } };
                var output = TestSupport.RunInProcess(
                    "$global:AzvModulePath = " + TestSupport.Quote(modules) + "; Test-AzScript -LiteralPath " + TestSupport.Quote(input) + " -OutFile " + TestSupport.Quote(outFile) + " -PassThru",
                    out var ps);
                using (ps)
                {
                    Assert.False(ps.HadErrors, string.Join("; ", ps.Streams.Error.Select(e => e.ToString())));
                    var r = Assert.IsType<ValidationResult>(output.Single().BaseObject);
                    var deploy = TestSupport.Single(r, "New-AzResourceGroupDeployment");
                    Assert.Contains(deploy.Info, i => i.Code == "TemplateParametersNotChecked" && i.Parameters.Contains("-paramMarkerZq77"));
                    Assert.Equal("unchecked", TestSupport.Single(r, "Get-AzFlatThing").Status);

                    // The dot-sourced script and the using module statement may define it; neither is read to find out.
                    var unknown = TestSupport.Single(r, "Get-AzNoSuchThingZq");
                    Assert.Equal(("unchecked", "MayComeFromOtherModule"), (unknown.Status, unknown.Reason.Code));
                }
            }
            finally
            {
                FileGate.Observer = null;
                Environment.CurrentDirectory = previousDir;
                Environment.SetEnvironmentVariable("PSModulePath", previousPath);
            }

            _out.WriteLine(string.Join("\n", accessed.Select(a => a.Op + " " + a.Path)));
            Assert.Contains(accessed, a => a.Op == "read" && a.Path == Path.GetFullPath(input));
            Assert.Contains(accessed, a => a.Op == "write" && a.Path == Path.GetFullPath(outFile));
            foreach (var (op, path) in accessed)
            {
                bool allowed = path == Path.GetFullPath(input) || path == Path.GetFullPath(outFile)
                    || (op != "write" && path.StartsWith(Path.GetFullPath(modules), StringComparison.OrdinalIgnoreCase));
                Assert.True(allowed, op + " " + path);
            }

            Assert.DoesNotContain("fileMarkerZq55", File.ReadAllText(outFile));
            Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(outFile), "*.tmp"));

            // With an Az release as the target, installed modules aren't looked at: nothing is read at all.
            var withRelease = new List<(string Op, string Path)>();
            try
            {
                FileGate.Observer = (op, path) => { lock (withRelease) { withRelease.Add((op, Path.GetFullPath(path))); } };
                var r = TestSupport.Check("Get-AzResourceGroup -Name rg\nGet-AzFlatThing", modules, azVersion: Data.MetadataStore.Instance.Releases[0].Version);
                Assert.Equal("invalid", TestSupport.Single(r, "Get-AzFlatThing").Status);
            }
            finally
            {
                FileGate.Observer = null;
            }

            Assert.Empty(withRelease);
        }

        // ---------------------------------------------------------------- S5

        [Fact]
        public void S5NeverPromptsWithStdinClosed()
        {
            string d = TestSupport.NewDirectory();
            var sw = Stopwatch.StartNew();
            string outp = TestSupport.RunPwsh(d, Preamble(TestSupport.NewDirectory()) + Lines("""
                $r = Test-AzScript -Script 'Read-Host x', 'Get-Credential', 'New-AzResourceGroup', '$host.UI.PromptForChoice("a", "b", @(), 0)', 'Remove-AzResourceGroup -Name rg'
                'status=' + $r.Status
                """));
            Assert.Contains("status=invalid", outp);
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(60));
        }

        // ---------------------------------------------------------------- S6

        [Fact]
        public void S6NoNetworkOrTelemetryReferences()
        {
            string dll = typeof(TestAzScriptCommand).Assembly.Location;
            using var stream = File.OpenRead(dll);
            using var pe = new PEReader(stream);
            var md = pe.GetMetadataReader();
            var assemblies = md.AssemblyReferences.Select(h => md.GetString(md.GetAssemblyReference(h).Name)).ToList();
            var types = md.TypeReferences.Select(h => md.GetTypeReference(h)).Select(t => md.GetString(t.Namespace) + "." + md.GetString(t.Name)).ToList();
            _out.WriteLine(string.Join(", ", assemblies));
            Assert.DoesNotContain(assemblies, a => a.StartsWith("System.Net", StringComparison.Ordinal) || a.Contains("ApplicationInsights") || a.Contains("Telemetry"));
            Assert.DoesNotContain(types, t => t.StartsWith("System.Net.", StringComparison.Ordinal) || t.Contains("HttpClient") || t.Contains("WebClient") || t.Contains("ApplicationInsights"));
            Assert.Contains("System.Management.Automation", assemblies);
        }

        // ---------------------------------------------------------------- S7

        private static Dictionary<string, string> IsolatedEnvironment(string root)
        {
            var env = new Dictionary<string, string>();
            foreach (string name in new[] { "HOME", "USERPROFILE", "TEMP", "TMP", "TMPDIR", "LOCALAPPDATA", "APPDATA", "XDG_CONFIG_HOME", "XDG_CACHE_HOME", "XDG_DATA_HOME" })
            {
                string dir = Path.Combine(root, name.ToLowerInvariant());
                Directory.CreateDirectory(dir);
                env[name] = dir;
            }

            return env;
        }

        private static HashSet<string> Files(params string[] roots) =>
            new HashSet<string>(roots.SelectMany(r => Directory.GetFiles(r, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(r, f).Replace('\\', '/'))), StringComparer.Ordinal);

        [Fact]
        public void S7WritesNothingButOutFile()
        {
            string input = Path.Combine(TestSupport.NewDirectory(), "input.ps1");
            File.WriteAllText(input, "Get-AzVM -Name x\nNew-AzVM -Sizee x\nusing module Foo\nGet-AzNoSuch\nInstall-Module AzureRM");
            string moduleDir = Path.GetDirectoryName(TestSupport.ModuleManifest);
            var moduleFiles = Files(moduleDir);

            HashSet<string> Run(bool check)
            {
                string root = TestSupport.NewDirectory();
                string work = Path.Combine(root, "work");
                Directory.CreateDirectory(work);
                var env = IsolatedEnvironment(root);
                string script = Preamble(Path.Combine(root, "none")) + (check
                    ? "$null = Test-AzScript -Path " + TestSupport.Quote(input) + " -OutFile " + TestSupport.Quote(Path.Combine(root, "home", "result.json")) + "\n"
                    : string.Empty) + "'ok'\n";
                string outp = TestSupport.RunPwsh(work, script, env);
                Assert.Contains("ok", outp);
                File.Delete(Directory.GetFiles(work, "driver-*.ps1").Single());
                return Files(root);
            }

            var baseline = Run(check: false);
            var checkRun = Run(check: true);
            _out.WriteLine("baseline: " + string.Join(", ", baseline));
            _out.WriteLine("check: " + string.Join(", ", checkRun));
            Assert.Equal(new[] { "home/result.json" }, checkRun.Except(baseline).ToArray());
            Assert.True(moduleFiles.SetEquals(Files(moduleDir)), "files changed in the module folder");
        }

        // ---------------------------------------------------------------- S8 and S9

        private static readonly string[] s_secretInputs =
        {
            "New-AzResourceGroup -Name rg -Location '" + Secret + "'",
            "Get-AzVM -Bogus '" + Secret + "'",
            "Get-AzVM -Bogus:'" + Secret + "' -Name:'" + Secret + "'",
            "Get-AzVM rg vm '" + Secret + "' x y z w",
            "New-AzStorageAccount -ResourceGroupName rg -Name sa -Location l -SkuName '" + Secret + "'",
            "$p = @{ Name = '" + Secret + "'; Bogus = '" + Secret + "' }\nGet-AzVM @p",
            "$q = Get-Secret '" + Secret + "'\nGet-AzVM @q",
            "Get-AzVM -Name '" + Secret,
            "\"$(" + Secret + " +)\"",
            "Get-AzVM -Name $('" + Secret + "' + $x)",
            "Get-AzVM -Name \"$prefix-" + Secret + "\"",
            "Get-AzVM -Name '" + Secret + "-<rg>'",
            "Set-AzKeyVaultSecret -VaultName kv -Name n -SecretValue '" + Secret + "'",
            "Remove-AzResourceGroup -Name rg -Force '" + Secret + "'",
            "Install-Module '" + Secret + "'\nImport-Module AzureRM." + Secret,
            "Invoke-Expression 'Get-AzVM -Name " + Secret + "'",
            "New-AzResourceGroup -Name rg -Location l -Tag @{ k = '" + Secret + "' }",
            "Get-AzVM -Name '" + Secret + "' -ResourceGroupName",
            "New-AzVM -Name '" + Secret + "' -Credential '" + Secret + "' -Image x -Size '" + Secret + "' -Nope 1",
            "Get-AzVM -ResourceGroupName rg -Name $lookup.'" + Secret + "'",
            "Get-AzVM -ResourceGroupName rg -Name $lookup.Vms.\"" + Secret + "\"",
            "Get-AzVM -ResourceGroupName rg -Name $lookup.<# " + Secret + " #>Id",
        };

        [Fact]
        public void S8NoScriptValueIsEchoed()
        {
            string dir = TestSupport.NewDirectory();
            string outFile = Path.Combine(dir, "result.json");
            string scripts = "@(" + string.Join(", ", s_secretInputs.Select(TestSupport.Quote)) + ")";
            string script = "$VerbosePreference = 'Continue'; $DebugPreference = 'Continue'; $InformationPreference = 'Continue'; $WarningPreference = 'Continue'\n"
                + "$s = " + scripts + "\n"
                + "$o = Test-AzScript -Script $s -Verbose\n"
                + "$j = Test-AzScript -Script $s -AsJson\n"
                + "Test-AzScript -Script $s -OutFile " + TestSupport.Quote(outFile) + "\n"
                + "$o | ConvertTo-Json -Depth 20\n$j\n($o | Out-String)\n($o | Format-List * | Out-String)\n($o.Results | Out-String)\n($o.Results | Format-Table | Out-String)\n($o.Results | ForEach-Object Errors | Out-String)";
            var output = TestSupport.RunInProcess(script, out var ps);
            using (ps)
            {
                string all = string.Join("\n", output.Select(o => o?.ToString()))
                    + string.Join("\n", ps.Streams.Error.Select(e => e.ToString()))
                    + string.Join("\n", ps.Streams.Warning.Select(e => e.ToString()))
                    + string.Join("\n", ps.Streams.Verbose.Select(e => e.ToString()))
                    + string.Join("\n", ps.Streams.Debug.Select(e => e.ToString()))
                    + string.Join("\n", ps.Streams.Information.Select(e => e.ToString()))
                    + File.ReadAllText(outFile);
                Assert.Contains("\"results\"", all);
                Assert.DoesNotContain(Secret, all, StringComparison.OrdinalIgnoreCase);
            }

            var r = TestSupport.Check(s_secretInputs);
            Assert.True(r.Summary.Invalid >= 5, "the secret inputs should mostly be invalid: " + r.Summary.Invalid);
            Assert.DoesNotContain(Secret, TestSupport.Json(r), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void S9SameInputGivesTheSameBytes()
        {
            var inputs = s_secretInputs.Concat(new[] { "Get-AzVM -Name x | Stop-AzVM -Force\n$a ?? $b\nusing module X", string.Empty }).ToList();
            string first = TestSupport.Json(TestSupport.Check(inputs));
            string second = TestSupport.Json(TestSupport.Check(inputs));
            if (first != second)
            {
                _out.WriteLine(first);
                _out.WriteLine(second);
            }

            Assert.Equal(first, second);

            string d = TestSupport.NewDirectory();
            string file = Path.Combine(d, "input.ps1");
            File.WriteAllText(file, string.Join("\n", inputs));
            string script = Preamble(TestSupport.NewDirectory()) + "Test-AzScript -LiteralPath " + TestSupport.Quote(file) + " -AsJson\nTest-AzScript -LiteralPath " + TestSupport.Quote(file) + " -AsJson\n";
            var lines = TestSupport.RunPwsh(d, script).Split('\n');
            Assert.Equal(2, lines.Length);
            Assert.Equal(lines[0], lines[1]);
        }

        [Fact]
        public void S9TheFirstCallDoesNotChangeLaterOnes()
        {
            // One process, PSModulePath set once, the same input twice, no wrapper: the first call opens the sandbox, which
            // must not add folders to PSModulePath (they could hold other Az versions and change the second result).
            string d = TestSupport.NewDirectory();
            string script = RawPreamble(TestSupport.NewDirectory())
                + "$p0 = $env:PSModulePath\n"
                + "$a = Az.Tools.Validator\\Test-AzScript -Script 'Get-AzVM -Name x; New-AzResourceGroup -Name rg -Location l' -AsJson\n"
                + "$p1 = $env:PSModulePath\n"
                + "$b = Az.Tools.Validator\\Test-AzScript -Script 'Get-AzVM -Name x; New-AzResourceGroup -Name rg -Location l' -AsJson\n"
                + "\"path=$($p0 -ceq $p1)\"\n\"same=$($a -ceq $b)\"\n";
            string outp = TestSupport.RunPwsh(d, script);
            _out.WriteLine(outp);
            Assert.Contains("path=True", outp);
            Assert.Contains("same=True", outp);
        }

        // ---------------------------------------------------------------- S10

        public static IEnumerable<object[]> Pathological()
        {
            var random = new Random(20261207);
            var junk = new byte[4096];
            random.NextBytes(junk);
            yield return new object[] { "binary junk", Encoding.Latin1.GetString(junk), 10 };
            yield return new object[] { "NUL characters", "Get-AzVM\0 -Name\0x\0\0\0" + new string('\0', 1000), 10 };
            yield return new object[] { "32 KB on one line", string.Concat(Enumerable.Repeat("Get-AzVM -Name x; ", 1820)), 30 };
            yield return new object[] { "200 nested script blocks", new string('{', 200) + "Get-AzVM -Bogus 1" + new string('}', 200), 10 };
            yield return new object[] { "2000 nested parentheses", "Get-AzVM -Name " + new string('(', 2000) + "1" + new string(')', 2000), 20 };
            yield return new object[] { "2000 unclosed braces", new string('{', 2000), 10 };
            yield return new object[] { "unbalanced quotes", "Get-AzVM -Name 'a\" \"b' '\"\"\"'''' @\"\n", 10 };
            yield return new object[] { "one huge token", "Get-AzVM -Name " + new string('a', 200_000), 10 };
            yield return new object[] { "1,000 parameters", "Get-AzVM " + string.Concat(Enumerable.Range(0, 1000).Select(i => "-P" + i + " x ")), 20 };
            yield return new object[] { "1 MB of commands", string.Concat(Enumerable.Repeat("New-AzResourceGroup -Name rg -Location eastus\n", 23_000)), 120 };
            yield return new object[] { "deep pipeline", string.Join(" | ", Enumerable.Repeat("Get-AzVM", 2000)), 60 };
            yield return new object[] { "placeholder storm", string.Concat(Enumerable.Repeat("Get-AzVM -Name <a> -ResourceGroupName <b>\n", 2000)), 60 };
            yield return new object[] { "lone surrogates", "Get-AzVM -Name \ud800x\udfff", 10 };
        }

        [Theory]
        [MemberData(nameof(Pathological))]
        public void S10AnyInputGivesAResultInBoundedTime(string name, string text, int seconds)
        {
            var sw = Stopwatch.StartNew();
            var r = TestSupport.Check(text);
            sw.Stop();
            _out.WriteLine(name + ": " + sw.ElapsedMilliseconds + " ms, " + r.Status + ", " + r.Results.Count + " results");
            Assert.NotNull(r.Status);
            Assert.NotNull(TestSupport.Json(r));
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(seconds), name + " took " + sw.Elapsed);
        }

        [Fact]
        public void S10InvalidUtf8IsCheckedWithANote()
        {
            string file = Path.Combine(TestSupport.NewDirectory(), "bad.ps1");
            File.WriteAllBytes(file, Encoding.UTF8.GetBytes("Get-AzVM -Bogus 1 # ").Concat(new byte[] { 0xC3, 0x28, 0xFF, 0xFE, 0x80 }).ToArray());
            var output = TestSupport.RunInProcess("Test-AzScript -LiteralPath " + TestSupport.Quote(file), out var ps);
            using (ps)
            {
                var r = Assert.IsType<ValidationResult>(output.Single().BaseObject);
                Assert.Contains(r.Notes, n => n.Code == "InputNotUtf8");
                Assert.Equal("invalid", r.Status);
            }
        }

        [Fact]
        public void S10OnlyTheValidatorsOwnFailuresAreTerminating()
        {
            string d = TestSupport.NewDirectory();
            var (missing, _, missingErr) = TestSupport.RunPwshRaw(d, string.Empty, null, "-NoProfile -NonInteractive -Command \"Import-Module $env:AZV_MODULE; Test-AzScript -LiteralPath " + TestSupport.Quote(Path.Combine(d, "nope.ps1")) + "\"");
            Assert.NotEqual(0, missing);
            var (invalid, stdout, _) = TestSupport.RunPwshRaw(d, string.Empty, null, "-NoProfile -NonInteractive -Command \"Import-Module $env:AZV_MODULE; $env:PSModulePath = ''; (Test-AzScript 'New-AzVM -Sizee x').Status\"");
            Assert.Equal(0, invalid);
            Assert.Equal("invalid", stdout);
            Assert.NotEmpty(missingErr);
        }
    }
}
