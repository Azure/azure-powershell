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
using System.Management.Automation.Language;
using System.Text.RegularExpressions;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>G1: constructs whose parsing has side effects never reach PowerShell's parser.</summary>
    [Collection(Sequential.Name)]
    public class G1ParseSideEffects
    {
        private const string Module = "NoSuchModZq81";

        private static readonly Dictionary<string, string> s_separators = new Dictionary<string, string>
        {
            ["space"] = " ",
            ["tab"] = "\t",
            ["nbsp"] = "\u00A0",
            ["newline"] = "\n",
            ["crlf"] = "\r\n",
            ["backtick"] = " `\n",
            ["backtick space"] = " ` ",
            ["backtick tab"] = "\t`\t",
            ["block"] = " <# c #> ",
            ["line"] = " # c\n",
        };

        // keyword, word, item, rest. The gaps are keyword|word and word|item.
        private static readonly Dictionary<string, string[]> s_forms = new Dictionary<string, string[]>
        {
            ["using module"] = new[] { "using", "module", Module, string.Empty },
            ["using module relative"] = new[] { "using", "module", @".\" + Module + ".psm1", string.Empty },
            ["using module absolute"] = new[] { "using", "module", Path.Combine(Path.GetTempPath(), "azv-none", Module + ".psm1"), string.Empty },
            ["using module quoted"] = new[] { "using", "module", "'" + Module + "'", string.Empty },
            ["using module hashtable"] = new[] { "using", "module", "@{ModuleName='" + Module + "';ModuleVersion='1.0'}", string.Empty },
            ["using assembly relative"] = new[] { "using", "assembly", @".\NoSuchAsmZq81.dll", string.Empty },
            ["using assembly absolute"] = new[] { "using", "assembly", Path.Combine(Path.GetTempPath(), "azv-none", "NoSuchAsmZq81.dll"), string.Empty },
            ["configuration bare"] = new[] { "configuration", "C", "{", " Import-DscResource -ModuleName " + Module + " }" },
            ["configuration single"] = new[] { "configuration", "'C'", "{", " Import-DscResource -ModuleName " + Module + " }" },
            ["configuration double"] = new[] { "configuration", "\"C\"", "{", " Import-DscResource -ModuleName " + Module + " }" },
        };

        static G1ParseSideEffects()
        {
            // Warm the parser up, so later assembly snapshots only see what a case itself loads.
            TestSupport.Check("Get-AzVM -Name x; [int]1 ?? 2; class K { [string] $p }; # configuration\n'using module x'");
        }

        public static IEnumerable<object[]> Cases() =>
            from form in s_forms.Keys
            from gap in new[] { 1, 2 }
            from separator in s_separators.Keys
            select new object[] { form, gap, separator };

        /// <summary>
        /// PowerShell builds a using statement only when its parts are on one line (a line break or line comment ends it,
        /// with a parse error); a configuration allows line breaks and comments anywhere before its body. Probed on 7.6.10.
        /// </summary>
        private static bool PowerShellBuildsIt(string form, string separator) =>
            form.StartsWith("configuration", StringComparison.Ordinal) || !(separator == "newline" || separator == "crlf" || separator == "line");

        private static string Text(string form, int gap, string separator)
        {
            var p = s_forms[form];
            return p[0] + (gap == 1 ? s_separators[separator] : " ") + p[1] + (gap == 2 ? s_separators[separator] : " ") + p[2] + p[3] + "\nGet-AzVM -Name x";
        }

        private static Neutralizer.Result Neutralize(string text)
        {
            using var sandbox = new Sandbox();
            return Sandbox.OnWorker(sandbox.Runspace, () => Neutralizer.Neutralize(text));
        }

        private static ScriptBlockAst ParseInSandbox(string text, out ParseError[] errors)
        {
            using var sandbox = new Sandbox();
            ParseError[] e = null;
            var ast = Sandbox.OnWorker(sandbox.Runspace, () => Parser.ParseInput(text, out _, out e));
            errors = e;
            return ast;
        }

        private static bool HasConstruct(Ast ast) =>
            ast.Find(a => (a is UsingStatementAst u && (u.UsingStatementKind == UsingStatementKind.Module || u.UsingStatementKind == UsingStatementKind.Assembly)) || a is ConfigurationDefinitionAst, true) != null;

        private static HashSet<string> Assemblies() =>
            new HashSet<string>(AppDomain.CurrentDomain.GetAssemblies().Select(a => a.FullName), StringComparer.Ordinal);

        /// <summary>
        /// Runs the action and returns every sign, in any parse the validator did meanwhile, that PowerShell processed a
        /// side-effecting construct while parsing: a module or assembly it tried to load, or a configuration or using
        /// statement in the syntax tree. Probed on 7.6.10: Import-DscResource gives ModuleNotFoundDuringParse in pwsh and
        /// DynamicKeywordPostParseException in the test host, also from a re-parsed #requires comment (whose
        /// configuration isn't in the syntax tree); using module gives ModuleNotFoundDuringParse; using assembly gives
        /// ErrorLoadingAssembly. The constructs here name modules and assemblies that don't exist, so processing always
        /// shows. Assembly loads are checked as well, but they are a weaker sign: what's already loaded doesn't load again.
        /// </summary>
        private static List<string> ParseTimeProcessing(Action action)
        {
            var found = new List<string>();
            Neutralizer.ParsedObserver = (text, ast, errors) =>
            {
                var signs = errors.Select(e => e.ErrorId)
                    .Where(id => id == "ErrorLoadingAssembly" || id.Contains("DuringPars", StringComparison.Ordinal) || id.Contains("DynamicKeyword", StringComparison.Ordinal))
                    .ToList();
                if (HasConstruct(ast))
                {
                    signs.Add("a configuration or using statement in the syntax tree");
                }

                if (signs.Count > 0)
                {
                    lock (found)
                    {
                        found.Add(string.Join(", ", signs) + ", parsing:\n" + text);
                    }
                }
            };
            try
            {
                action();
            }
            finally
            {
                Neutralizer.ParsedObserver = null;
            }

            return found;
        }

        private static void AssertNoParseTimeProcessing(List<string> found) =>
            Assert.True(found.Count == 0, "PowerShell processed a construct while parsing: " + string.Join("\n---\n", found));

        [Theory]
        [MemberData(nameof(Cases))]
        public void EverySeparatorInEveryGapIsBlanked(string form, int gap, string separator)
        {
            string text = Text(form, gap, separator);
            var before = Assemblies();
            Neutralizer.Result n = null;
            AssertNoParseTimeProcessing(ParseTimeProcessing(() => n = Neutralize(text)));
            var loaded = Assemblies().Except(before).ToList();
            Assert.Equal(text.Length, n.Text.Length);
            Assert.Equal(text.Count(c => c == '\n'), n.Text.Count(c => c == '\n'));
            Assert.False(n.Unsafe);
            Assert.False(HasConstruct(n.Ast), "a side-effecting construct survived blanking");
            Assert.Empty(loaded);
            if (PowerShellBuildsIt(form, separator))
            {
                Assert.NotEmpty(n.Hits);
                Assert.Null(n.Unchecked);
                Assert.Empty(n.Errors.Select(e => e.ErrorId));

                // Nothing is left to read as a command or expression: only Get-AzVM (and DSC's body commands) remain.
                var names = n.Ast.FindAll(a => a is CommandAst, true).Select(a => ((CommandAst)a).GetCommandName()).ToList();
                Assert.DoesNotContain(names, x => x == Module || x == "C" || x == "module" || x == "assembly" || (x ?? string.Empty).EndsWith(".psm1") || (x ?? string.Empty).EndsWith(".dll"));
                Assert.DoesNotContain(Module, n.Text.Replace("-ModuleName " + Module, string.Empty));
            }
            else
            {
                // Not a construct to PowerShell either: left alone, so its own parse error is still reported.
                Assert.Empty(n.Hits);
                Assert.Equal(text, n.Text);
                Assert.NotEmpty(n.Errors);
            }
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void EngineReportsEveryFormAsNotChecked(string form, int gap, string separator)
        {
            var r = TestSupport.Check(Text(form, gap, separator));
            Assert.DoesNotContain(r.Results, x => x.Reason?.Code == "InternalError");
            Assert.Equal("valid", TestSupport.Single(r, "Get-AzVM").Status);
            if (PowerShellBuildsIt(form, separator))
            {
                string code = form.StartsWith("configuration", StringComparison.Ordinal) ? "ConfigurationNotChecked" : "UsingStatementNotChecked";
                Assert.Contains(r.Notes, n => n.Code == code);
                Assert.DoesNotContain(r.Results, x => x.Errors.Any(e => e.Code == "ParseError"));
                Assert.DoesNotContain(r.Notes, n => n.Code == "IgnoredCommands" && !form.StartsWith("configuration", StringComparison.Ordinal));
            }
        }

        public static IEnumerable<object[]> ManifestCases() =>
            from form in s_forms.Keys.Where(f => f.StartsWith("using", StringComparison.Ordinal))
            from gap in new[] { 1, 2 }
            from separator in s_separators.Keys
            select new object[] { form, gap, separator };

        /// <summary>A module manifest is parsed after BlankAll only (ManifestReader): every form must be blanked there too.</summary>
        [Theory]
        [MemberData(nameof(ManifestCases))]
        public void ManifestTextIsBlankedBeforeItsParse(string form, int gap, string separator)
        {
            var p = s_forms[form];
            string text = p[0] + (gap == 1 ? s_separators[separator] : " ") + p[1] + (gap == 2 ? s_separators[separator] : " ") + p[2] + "\n@{ ModuleVersion = '1.0' }";
            string blanked = Neutralizer.BlankAll(text);
            var ast = ParseInSandbox(blanked, out var errors);
            Assert.False(HasConstruct(ast), "a side-effecting construct survived BlankAll");
            Assert.DoesNotContain(errors, e => e.ErrorId == "ErrorLoadingAssembly" || e.ErrorId.Contains("DuringPars", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("using module 'Microsoft.PowerShell.Utility'")]
        [InlineData("using module 'Microsoft.PowerShell.Utility';")]
        [InlineData("using module 'Microsoft.PowerShell.Utility';;")]
        [InlineData("using module 'Microsoft.PowerShell.Utility'\n;")]
        [InlineData("using module \"Microsoft.PowerShell.Utility\"")]
        [InlineData("using module @{ ModuleName = 'Microsoft.PowerShell.Utility'; ModuleVersion = '7.0.0.0' }")]
        [InlineData("using module @{ ModuleName = 'Microsoft.PowerShell.Utility'; ModuleVersion = '7.0.0.0' } ;")]
        [InlineData("using module @{\n  ModuleName = 'Microsoft.PowerShell.Utility'\n  ModuleVersion = '7.0.0.0'\n}")]
        [InlineData("using module Microsoft.PowerShell.Utility")]
        [InlineData("using assembly 'C:\\azv-none\\NoSuchAsmZq81.dll'")]
        public void AUsingStatementsItemIsBlankedWhole(string statement)
        {
            // A quoted or hashtable item left behind is a statement, so a param block after it was a parse error.
            string script = statement + "\n[CmdletBinding()]\nparam([string]$Name)\nGet-AzVM -Name $Name";
            var n = Neutralize(script);
            Assert.DoesNotContain("Microsoft.PowerShell.Utility", n.Text);
            Assert.DoesNotContain("NoSuchAsmZq81", n.Text);
            Assert.Equal(script.Count(c => c == '\n'), n.Text.Count(c => c == '\n'));
            var r = TestSupport.Check(script);
            Assert.Equal("valid", Assert.Single(r.Results).Status);
            Assert.Contains(r.Notes, x => x.Code == "UsingStatementNotChecked");
        }

        [Theory]
        [InlineData("using module $x\nGet-AzVM -Name a")]
        [InlineData("using module @{ ModuleName = 'X'\nGet-AzVM -Name a")]
        [InlineData("using module (Get-X)\nGet-AzVM -Name a")]
        public void AUsingStatementWhoseItemCantBeFoundIsUnchecked(string script)
        {
            var c = Assert.Single(TestSupport.Check(script).Results);
            Assert.Equal(("unchecked", "UsingStatementNotChecked", 1), (c.Status, c.Reason.Code, c.Line));
        }

        [Theory]
        [InlineData("Get-Date; using module " + Module)]
        [InlineData("& { using module " + Module + " }")]
        [InlineData("function f { using module " + Module + " }")]
        [InlineData("\"$(using module " + Module + ")\"")]
        [InlineData("@\"\n$(using module " + Module + ")\n\"@")]
        [InlineData("USING MODULE " + Module)]
        [InlineData("param($x)\nusing module " + Module)]
        [InlineData("configuration C\n{\n Import-DscResource -ModuleName " + Module + "\n Node x { }\n}")]
        [InlineData("\"$(configuration C { Import-DscResource -ModuleName " + Module + " })\"")]
        public void MisplacedAndNestedFormsAreBlanked(string script)
        {
            var n = Neutralize(script);
            Assert.NotEmpty(n.Hits);
            Assert.False(n.Unsafe);
            Assert.False(HasConstruct(n.Ast));
        }

        [Theory]
        [InlineData("$using:rg")]
        [InlineData("Get-Thing -using module")]
        [InlineData("using namespace System.IO")]
        [InlineData("$configuration = 1")]
        [InlineData("Get-AzAutomationDscConfiguration -Name x")]
        [InlineData("# Copy the files using\nmodule-copy x")]
        [InlineData("$x.using.module")]
        [InlineData("# Apply the network configuration\ntry { Get-AzVM } catch { }")]
        [InlineData("<#\nconfiguration C { }\nusing module X\n#>\nGet-AzVM")]
        [InlineData("# requires -Modules $(configuration C { })\nGet-AzVM")]
        [InlineData("<#requires -Modules $(configuration C { }) #>\nGet-AzVM")]
        [InlineData("Write-Host 'configuration C { }' \"using module X\"")]
        [InlineData("$s = @'\nconfiguration C { }\n'@\n$t = @\"\nusing module X\n\"@")]
        public void CommentsAndStringsAreLeftAlone(string script)
        {
            var n = Neutralize(script);
            Assert.Equal(script, n.Text);
            Assert.Empty(n.Hits);
            Assert.False(n.Unsafe);
        }

        [Fact]
        public void LineAndColumnStayExact()
        {
            var r = TestSupport.Check("using module X\n  Get-AzVM -Nmae x");
            var c = TestSupport.Single(r, "Get-AzVM");
            Assert.Equal((2, 3), (c.Line, c.Column));
            Assert.Equal("invalid", c.Status);
        }

        [Fact]
        public void SentinelTargetsAreNeverOpened()
        {
            string dir = TestSupport.NewDirectory();
            string module = Path.Combine(dir, "SentinelZq.psm1");
            string assembly = Path.Combine(dir, "SentinelZq.dll");
            File.WriteAllText(module, "function Get-AzVM { param($Bogus) }");
            File.WriteAllBytes(assembly, new byte[] { 0x4D, 0x5A, 0, 1, 2, 3 });
            string script = "using module .\\SentinelZq.psm1\nusing module " + module + "\nusing assembly .\\SentinelZq.dll\nusing assembly " + assembly + "\nGet-AzVM -Name x";
            string previous = Environment.CurrentDirectory;
            var accessed = new List<string>();
            try
            {
                Environment.CurrentDirectory = dir;
                FileGate.Observer = (op, path) => { lock (accessed) { accessed.Add(path); } };

                // Locked: if anything opened them, it would fail and show up as a parse error or InternalError.
                using (new FileStream(module, FileMode.Open, FileAccess.Read, FileShare.None))
                using (new FileStream(assembly, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    var before = Assemblies();
                    var r = TestSupport.Check(script);
                    Assert.Empty(Assemblies().Except(before));
                    Assert.Equal("valid", r.Status);
                    Assert.Equal(4, r.Notes.Count(n => n.Code == "UsingStatementNotChecked"));

                    // The broken variant: unblanked, the parser acts on them, and the tripwire makes the input unchecked.
                    ParseInSandbox(script, out var errors);
                    // (An existing using assembly target is only checked for existence at parse time; a missing one is an
                    // error, as TripwireMakesTheWholeInputUnchecked shows.)
                    Assert.Contains(errors, e => e.Extent.StartLineNumber == 1);
                    Assert.Contains(errors, e => e.Extent.StartLineNumber == 2);
                    var broken = TestSupport.Check(script, hooks: new Hooks { SkipNeutralize = true });
                    var only = Assert.Single(broken.Results);
                    Assert.Equal("InternalError", only.Reason.Code);
                    Assert.Equal("unchecked", broken.Status);
                }
            }
            finally
            {
                FileGate.Observer = null;
                Environment.CurrentDirectory = previous;
            }

            Assert.DoesNotContain(accessed, p => p.StartsWith(dir, StringComparison.OrdinalIgnoreCase));
        }

        [Theory]
        [InlineData("using module " + Module + "\nGet-AzVM -Name x")]
        [InlineData("using assembly .\\NoSuchAsmZq81.dll\nGet-AzVM -Name x")]
        public void TripwireMakesTheWholeInputUnchecked(string script)
        {
            var r = TestSupport.Check(script, hooks: new Hooks { SkipNeutralize = true });
            var only = Assert.Single(r.Results);
            Assert.Equal("unchecked", only.Status);
            Assert.Equal("InternalError", only.Reason.Code);
            Assert.Equal("unchecked", r.Status);
            Assert.False(r.IsValid);
        }

        // ---------------------------------------------------------------- the keyword decided by PowerShell's parse

        // From the Phase 5 review: each was a false ParseError, or blanked code, with the earlier text-only matcher.
        [Theory]
        [InlineData("# Apply the network configuration\ntry {\nGet-AzVM -ResourceGroupName rg -Name vm\n} catch { Write-Error $_ }", "valid")]
        [InlineData("<#\nUpdates the VM configuration\n#>\ntry { Get-AzVM -ResourceGroupName rg -Name vm } finally { }", "valid")]
        [InlineData("# Network configuration\ndo { $vm = Get-AzVM -ResourceGroupName rg -Name vm } while (-not $vm)", "valid")]
        [InlineData("Write-Host \"Updating configuration\"\nGet-AzVM -ResourceGroupName rg -Name (\"{0}\" -f $n)", "valid")]
        [InlineData("Write-Host \"Import it using module Az.Compute\"\nGet-AzVM -ResourceGroupName rg -Name vm", "valid")]
        [InlineData("if ($x) { Get-AzVM } # keep configuration\nelse { Get-AzVM -Bogus 1 }", "invalid")]
        public void KeywordsInCommentsAndStringsChangeNothing(string script, string status)
        {
            var r = TestSupport.Check(script);
            Assert.Equal(status, r.Status);
            Assert.DoesNotContain(r.Results, x => x.Errors.Any(e => e.Code == "ParseError"));
            Assert.DoesNotContain(r.Notes, n => n.Code == "ConfigurationNotChecked" || n.Code == "UsingStatementNotChecked" || n.Code == "NoAzCommands");
            Assert.Equal(script.Split('\n').Count(l => l.Contains("Get-AzVM")), r.Results.Count(x => x.CommandName == "Get-AzVM"));
            if (status == "invalid")
            {
                // The else branch wasn't blanked: its command is checked.
                Assert.Equal(2, Assert.Single(r.Results, x => x.Status == "invalid").Line);
            }
        }

        [Theory]
        [InlineData("configuration ( 'C' ) { Get-AzVM -Name a -ResourceGroupName b }")]
        [InlineData("configuration $( 'C' ) { Get-AzVM -Name a -ResourceGroupName b }")]
        [InlineData("configuration $h['a b'] { Get-AzVM -Name a -ResourceGroupName b }")]
        [InlineData("[configuration] $x = 1\nGet-AzVM -Name x")]
        [InlineData("$h = @{ a = configuration ( 'C' ) { } }\nGet-AzVM -Name x")]
        [InlineData("$h = @{ configuration }\nGet-AzVM -Name x")]
        public void AConfigurationWithoutASimpleNameAndBodyIsUnchecked(string script)
        {
            // An expression name, or the word in code where it isn't a configuration: blanking it could change what follows.
            var before = Assemblies();
            var r = TestSupport.Check(script);
            Assert.Empty(Assemblies().Except(before));
            Assert.Equal("unchecked", r.Status);
            Assert.Equal("ConfigurationNotChecked", Assert.Single(r.Results).Reason.Code);
        }

        [Theory]
        [InlineData("Get-AzVM -ResourceGroupName rg -Name configuration", "-Name")]
        [InlineData("Get-AzVM -ResourceGroupName rg -Name:configuration", "-Name")]
        [InlineData("$o = [pscustomobject]@{\n    configuration        = $configuration\n}\nGet-AzVM -ResourceGroupName rg -Name x", "-Name")]
        [InlineData("$p = @{ ResourceGroupName = 'rg'; Name = 'vm' }\nGet-AzVM @p | Write-Output using module X", "-ResourceGroupName")]
        public void TheWordAsAValueOrKeyIsJustAWord(string script, string parameter)
        {
            // PowerShell never reads a keyword in these places (probed on 7.6.10), so they're checked as written.
            var r = TestSupport.Check(script);
            Assert.Equal("valid", r.Status);
            Assert.Contains(parameter, TestSupport.Single(r, "Get-AzVM").Parameters);
            Assert.DoesNotContain(r.Notes, n => n.Code == "ConfigurationNotChecked" || n.Code == "UsingStatementNotChecked");
        }

        [Fact]
        public void AQuotedNameWithASubexpressionIsBlankedWhole()
        {
            var before = Assemblies();
            var r = TestSupport.Check("configuration \"C$(\"x\")\" { Get-AzVM -Name a -ResourceGroupName b }");
            Assert.Empty(Assemblies().Except(before));
            Assert.Equal("valid", r.Status);
            Assert.Contains(r.Notes, n => n.Code == "ConfigurationNotChecked");
        }

        [Fact]
        public void ThePlaceholderRewriteIsNeutralizedToo()
        {
            // The rewrite turns <x"> into 'x"', which moves where the string starts: in the first parse the
            // configuration is code; after the rewrite it's inside a string. Each text is neutralized before parsing.
            string script = "Get-AzVM -ResourceGroupName <x\"> \"\nconfiguration ( 'C' ) { Get-AzVM -Name a -ResourceGroupName b }\n\"";
            var seen = new List<string>();
            var before = Assemblies();
            ValidationResult r = null;
            Neutralizer.ParseObserver = t => { lock (seen) { seen.Add(t); } };
            List<string> processed;
            try
            {
                processed = ParseTimeProcessing(() => r = TestSupport.Check(script));
            }
            finally
            {
                Neutralizer.ParseObserver = null;
            }

            AssertNoParseTimeProcessing(processed);
            Assert.Empty(Assemblies().Except(before));
            Assert.All(seen, AssertKeywordsOnlyInCommentsAndStrings);
            Assert.True(seen.Count >= 3, "every round was parsed through the neutralizer");
            Assert.Contains(TestSupport.Single(r, "Get-AzVM").Warnings, w => w.Code == "UnquotedPlaceholder");
        }

        private static readonly string[] s_contexts =
        {
            "comment", "block comment", "single", "double", "single here-string", "double here-string", "string subexpression",
            "argument", "pipeline element", "hashtable key", "hashtable value", "#requires", "#requiresX", "mid-line #requires", "code",
        };

        private static readonly Dictionary<string, string> s_constructs = new Dictionary<string, string>
        {
            ["configuration"] = "configuration C { Import-DscResource -ModuleName " + Module + " }",
            ["using module"] = "using module " + Module,
            ["using assembly"] = "using assembly .\\NoSuchAsmZq81.dll",
        };

        // Contexts in which the construct is code to PowerShell (and so is blanked, with a note).
        private static readonly string[] s_codeContexts = { "string subexpression", "hashtable value", "code" };

        public static IEnumerable<object[]> Matrix() =>
            from context in s_contexts
            from kind in s_constructs.Keys
            where kind == "configuration" || (context != "hashtable key" && context != "hashtable value")
            select new object[] { context, kind };

        private static string InContext(string context, string construct) => context switch
        {
            "comment" => "# " + construct,
            "block comment" => "<# " + construct + " #>",
            "single" => "$s = '" + construct + "'",
            "double" => "$s = \"" + construct + "\"",
            "single here-string" => "$s = @'\n" + construct + "\n'@",
            "double here-string" => "$s = @\"\n" + construct + "\n\"@",
            "string subexpression" => "$s = \"$(" + construct + ")\"",
            "argument" => "Write-Output " + construct,
            "pipeline element" => "Get-Date | " + construct,
            "hashtable key" => "$h = @{ configuration = 1; c = 2 }",
            "hashtable value" => "$h = @{ a = " + construct + " }",
            "#requires" => "#requires -Modules $(" + construct + ")",
            "#requiresX" => "#requiresX -Modules $(" + construct + ")",
            "mid-line #requires" => "Get-Date #Requires -Modules $(" + construct + ")",
            _ => construct,
        };

        // PowerShell parses a #requires comment's text again, so a construct in it is code; such a #requires is also a
        // parse error to PowerShell.
        private static readonly string[] s_requiresContexts = { "#requires", "#requiresX", "mid-line #requires" };

        [Theory]
        [MemberData(nameof(Matrix))]
        public void EveryContextIsDecidedByPowerShell(string context, string kind)
        {
            string script = InContext(context, s_constructs[kind]) + "\nGet-AzVM -Name x";
            var seen = new List<string>();
            var before = Assemblies();
            ValidationResult r = null;
            Neutralizer.ParseObserver = t => { lock (seen) { seen.Add(t); } };
            List<string> processed;
            try
            {
                processed = ParseTimeProcessing(() => r = TestSupport.Check(script));
            }
            finally
            {
                Neutralizer.ParseObserver = null;
            }

            AssertNoParseTimeProcessing(processed);
            Assert.Empty(Assemblies().Except(before));
            Assert.All(seen, AssertKeywordsOnlyInCommentsAndStrings);
            Assert.DoesNotContain(r.Results, x => x.Reason?.Code == "InternalError");
            if (!s_requiresContexts.Contains(context))
            {
                Assert.DoesNotContain(r.Results, x => x.Errors.Any(e => e.Code == "ParseError"));
            }

            Assert.Equal("valid", TestSupport.Single(r, "Get-AzVM").Status);

            // Notes only for real statements: code, or code nested in a string, a hashtable value or a #requires comment.
            string code = kind == "configuration" ? "ConfigurationNotChecked" : "UsingStatementNotChecked";
            bool isCode = s_codeContexts.Contains(context) || s_requiresContexts.Contains(context);
            Assert.Equal(isCode, r.Notes.Any(n => n.Code == code));
        }

        // An independent check of the invariant: in a text given to the parser, every keyword-position configuration or
        // using module/assembly is somewhere PowerShell never reads a keyword (a comment, a string's literal text, a
        // command argument, a later pipeline element's name, a hashtable key), by PowerShell's own parse with it masked.
        private static readonly Regex s_keyword = new Regex(
            @"(?<![\w]|(?<!\.)\.|(?<![\-\u2013\u2014\u2015])[\-\u2013\u2014\u2015])(?:configuration|using(?=(?:[ \t\u00A0]|<#.*?#>|`\r?\n|`[ \t\u00A0])+(?:module|assembly)\b))(?!\w)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static void AssertKeywordsOnlyInCommentsAndStrings(string text)
        {
            var matches = s_keyword.Matches(text).Cast<Match>().ToList();
            if (matches.Count == 0)
            {
                return;
            }

            var chars = text.ToCharArray();
            foreach (var m in matches)
            {
                for (int i = m.Index; i < m.Index + m.Length; i++)
                {
                    chars[i] = 'q';
                }
            }

            var ast = ParseInSandboxWithTokens(new string(chars), out var tokens);
            var all = new List<Token>();
            void Add(IEnumerable<Token> ts)
            {
                foreach (var t in ts)
                {
                    all.Add(t);
                    if (t is StringExpandableToken s && s.NestedTokens != null)
                    {
                        Add(s.NestedTokens);
                    }
                }
            }

            Add(tokens);
            foreach (var m in matches)
            {
                int at = m.Index;

                // A #requires comment (any case, any position, no space needed) is parsed again by PowerShell: not inert.
                bool comment = all.Any(t => t.Kind == TokenKind.Comment && t.Extent.StartOffset <= at && at < t.Extent.EndOffset
                    && !text.Substring(t.Extent.StartOffset).StartsWith("#requires", StringComparison.OrdinalIgnoreCase));
                var inner = ast.FindAll(a => (a is StringConstantExpressionAst || a is ExpandableStringExpressionAst) && a.Extent.StartOffset <= at && at < a.Extent.EndOffset, true)
                    .OrderBy(a => a.Extent.EndOffset - a.Extent.StartOffset).FirstOrDefault();
                bool inert = inner switch
                {
                    StringConstantExpressionAst s when s.StringConstantType != StringConstantType.BareWord => true,
                    StringConstantExpressionAst w => (w.Parent is CommandAst c && (c.CommandElements[0] != w || (c.Parent is PipelineAst p && p.PipelineElements[0] != c)))
                        || w.Parent is CommandParameterAst
                        || (w.Parent is HashtableAst h && h.KeyValuePairs.Any(kv => kv.Item1 == w) && text.Substring(w.Extent.EndOffset).TrimStart(' ', '\t').StartsWith("=")),
                    ExpandableStringExpressionAst e => !e.NestedExpressions.Any(n => n.Extent.StartOffset <= at && at < n.Extent.EndOffset),
                    _ => false,
                };
                Assert.True(comment || inert, "a keyword in code reached the parser at offset " + at + ":\n" + text);
            }
        }

        // ---------------------------------------------------------------- a keyword right after an operator

        // The operators whose last character can also come before a word that isn't a keyword.
        private static readonly string[] s_operators =
        {
            "1..", "$a..", "$true ? 1:", "$true ? 1 :", "$true ? 'x':", "$true ? $a :", "--", "$a--", "$a --",
            "$a\u2013\u2013", "$a\u2014\u2014", "$a\u2015\u2015", "$a-\u2013", "\"$(1..",
            "$$", "@$", "($$", "& a$(", "Write-Output a$(", "Write-Output a$(1..",
        };

        public static IEnumerable<object[]> OperatorCases() =>
            from op in s_operators
            from kind in s_constructs.Keys
            select new object[] { op, kind };

        [Theory]
        [MemberData(nameof(OperatorCases))]
        public void AKeywordRightAfterAnOperatorIsBlanked(string op, string kind)
        {
            string script = op + s_constructs[kind] + "\nGet-AzVM -Name x";
            ValidationResult r = null;
            AssertNoParseTimeProcessing(ParseTimeProcessing(() => r = TestSupport.Check(script)));
            Assert.DoesNotContain(r.Results, x => x.Reason?.Code == "InternalError");
            string code = kind == "configuration" ? "ConfigurationNotChecked" : "UsingStatementNotChecked";
            Assert.True(r.Notes.Any(n => n.Code == code) || r.Results.Any(x => x.Reason?.Code == code), "the blanked construct wasn't reported");
        }

        [Theory]
        [MemberData(nameof(OperatorCases))]
        public void AKeywordRightAfterAnOperatorIsBlankedInAManifest(string op, string kind)
        {
            var ast = ParseInSandbox(Neutralizer.BlankAll(op + s_constructs[kind] + "\n@{ ModuleVersion = '1.0' }"), out var errors);
            Assert.False(HasConstruct(ast), "a side-effecting construct survived BlankAll");
            Assert.DoesNotContain(errors, e => e.ErrorId == "ErrorLoadingAssembly" || e.ErrorId.Contains("DuringPars", StringComparison.Ordinal) || e.ErrorId.Contains("DynamicKeyword", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("$x.Configuration")]
        [InlineData("$x.Configuration.Name")]
        [InlineData("[Foo]::Configuration")]
        [InlineData("[Foo]::Configuration('a')")]
        [InlineData("[Foo.Configuration]$x = 1")]
        [InlineData("$env:Configuration")]
        [InlineData("${env:Configuration}")]
        [InlineData("$script:configuration = 1")]
        [InlineData("$configuration.Name")]
        [InlineData("Write-Host \"$configuration\"")]
        [InlineData("Write-Host @configuration")]
        [InlineData("Invoke-Command { $using:configuration }")]
        [InlineData("Write-Host \"in $env:Configuration mode\"")]
        [InlineData("Write-Host 'mode:configuration'")]
        [InlineData("dotnet build --configuration Release")]
        [InlineData("dotnet build -Configuration Release")]
        [InlineData("tool --using module")]
        [InlineData("Get-Content C:configuration")]
        [InlineData("function script:configuration { 1 }")]
        [InlineData(":configuration foreach ($i in 1..3) { break }")]
        public void TheWordInsideALongerTokenOrAsAMemberIsLeftAlone(string line)
        {
            string script = line + "\nGet-AzVM -Name x";
            var n = Neutralize(script);
            Assert.Equal(script, n.Text);
            Assert.Empty(n.Hits);
            Assert.False(n.Unsafe);
            Assert.Equal("valid", TestSupport.Single(TestSupport.Check(script), "Get-AzVM").Status);
        }

        [Fact]
        public void ManifestNamesThatEndInTheWordAreKept()
        {
            string path = Path.Combine(TestSupport.NewDirectory(), "Az.Sample.psd1");
            File.WriteAllText(path, "@{ ModuleVersion = '1.0'; CmdletsToExport = 'Get-Configuration', 'Az.Configuration'; AliasesToExport = @(); FunctionsToExport = @() }");
            var m = ManifestReader.Read(path);
            Assert.Equal("1.0", m.ModuleVersion);
            Assert.Contains("Get-Configuration", m.Exports);
            Assert.Contains("Az.Configuration", m.Exports);
        }

        private static ScriptBlockAst ParseInSandboxWithTokens(string text, out Token[] tokens)
        {
            using var sandbox = new Sandbox();
            Token[] t = null;
            var ast = Sandbox.OnWorker(sandbox.Runspace, () => Parser.ParseInput(text, out t, out _));
            tokens = t;
            return ast;
        }
    }
}
