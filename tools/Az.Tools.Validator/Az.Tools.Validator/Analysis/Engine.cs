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
using System.Management.Automation.Runspaces;
using System.Text.RegularExpressions;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>Deliberately unsafe or broken variants, for tests that must catch them. Never set in normal use.</summary>
    internal sealed class Hooks
    {
        public static readonly Hooks None = new Hooks();

        /// <summary>G1: parse the text as given, without blanking side-effecting constructs.</summary>
        public bool SkipNeutralize;

        /// <summary>G2: bind the command where it is in the script's AST.</summary>
        public bool BindOriginal;

        /// <summary>G2: bind the command inside a copy of its whole pipeline.</summary>
        public bool BindWholePipeline;

        /// <summary>G2: accept bindings that didn't resolve to the proxy.</summary>
        public bool SkipFailClosed;

        /// <summary>S2/S3: parse and bind on the caller's thread and runspace, then reset the default runspace to null.</summary>
        public bool CallerRunspace;
    }

    /// <summary>One input: a -Script string or a file's decoded text.</summary>
    internal sealed class ScriptInput
    {
        public string Text;
        public bool InvalidUtf8;
    }

    /// <summary>Checks inputs and builds the result. Parsing and binding run on the sandbox's worker thread.</summary>
    internal static class Engine
    {
        /// <summary>Test hook for checks that go through the cmdlet. Null in normal use.</summary>
        internal static Hooks TestHooks;

        private static readonly Regex s_verbAz = new Regex(@"^[a-z]+-az", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_azInText = new Regex(@"\b[a-z]+-az", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_graph = new Regex(@"^[a-z]+-mg[a-z]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_azureRm = new Regex(@"^[a-z]+-azurerm", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_azureAd = new Regex(@"^[a-z]+-azuread", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_msol = new Regex(@"^[a-z]+-msol", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Dictionary<string, string> s_azTools = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Disable-AzPredictor"] = "Az.Tools.Predictor",
            ["Enable-AzPredictor"] = "Az.Tools.Predictor",
            ["Open-AzPredictorSurvey"] = "Az.Tools.Predictor",
            ["Send-AzPredictorRating"] = "Az.Tools.Predictor",
            ["Install-AzModule"] = "Az.Tools.Installer",
            ["Uninstall-AzModule"] = "Az.Tools.Installer",
            ["Update-AzModule"] = "Az.Tools.Installer",
            ["Disable-AzUpgradeDataCollection"] = "Az.Tools.Migration",
            ["Enable-AzUpgradeDataCollection"] = "Az.Tools.Migration",
            ["Find-AzUpgradeCommandReference"] = "Az.Tools.Migration",
            ["Get-AzUpgradeAliasSpec"] = "Az.Tools.Migration",
            ["Get-AzUpgradeCmdletSpec"] = "Az.Tools.Migration",
            ["Invoke-AzUpgradeModulePlan"] = "Az.Tools.Migration",
            ["New-AzUpgradeModulePlan"] = "Az.Tools.Migration",
            ["Test-AzScript"] = "Az.Tools.Validator",
        };

        private static readonly Dictionary<string, string> s_parseMessages = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["MissingEndCurlyBrace"] = "a closing } is missing.",
            ["MissingEndParenthesisInExpression"] = "a closing ) is missing.",
            ["MissingEndParenthesisInMethodCall"] = "a closing ) is missing.",
            ["MissingEndParenthesisInFunctionParameterList"] = "a closing ) is missing.",
            ["MissingEndParenthesisInSubexpression"] = "a closing ) is missing.",
            ["MissingEndSquareBracket"] = "a closing ] is missing.",
            ["TerminatorExpectedAtEndOfString"] = "a string isn't closed.",
            ["UnexpectedToken"] = "something is out of place.",
            ["ExpectedValueExpression"] = "a value is missing after an operator.",
            ["MissingExpressionAfterOperator"] = "a value is missing after an operator.",
            ["RedirectionNotSupported"] = "< is reserved for future use. Quote a <placeholder>.",
            ["DuplicateKeyInHashLiteral"] = "a hashtable literal has the same key twice.",
            ["MissingExpression"] = "a value is missing.",
            ["EmptyPipeElement"] = "a pipeline has an empty element.",
        };

        private const int MaxParseErrors = 5;

        private static Version Normal(Version v) => new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

        public static string ValidatorVersion
        {
            get
            {
                var v = typeof(Engine).Assembly.GetName().Version;
                return v == null ? "0.0.0" : v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        public static ValidationResult Check(IReadOnlyList<ScriptInput> inputs, string psModulePath, string powerShellVersion, Hooks hooks = null, string azVersion = null, MetadataStore store = null)
        {
            hooks ??= TestHooks ?? Hooks.None;
            store ??= MetadataStore.Instance;
            var call = new CallState(store, new InstalledModules(psModulePath), AzTarget.For(azVersion, store));
            List<InputOutcome> outcomes;
            if (hooks.CallerRunspace)
            {
                try
                {
                    outcomes = inputs.Select((x, i) => CheckInput(i, x, call, null, hooks)).ToList();
                }
                finally
                {
                    Runspace.DefaultRunspace = null;
                }
            }
            else
            {
                outcomes = Sandbox.Run(sandbox => inputs.Select((x, i) => CheckInput(i, x, call, sandbox, hooks)).ToList());
            }

            return Assemble(outcomes, call, store, powerShellVersion);
        }

        internal sealed class InputOutcome
        {
            public List<CommandResult> Results = new List<CommandResult>();
            public List<Finding> Notes = new List<Finding>();
            public bool NothingChecked;
        }

        /// <summary>
        /// What -AzVersion asks for: the installed modules (the default), the newest Az release in the data, or one Az
        /// release. A release the data doesn't have is replaced by the nearest one (the highest below, else the lowest
        /// above), and the check is then inexact.
        /// </summary>
        internal sealed class AzTarget
        {
            /// <summary>versions.target: installed, latest, or the release asked for.</summary>
            public string Name;

            /// <summary>The Az release checked against, or null for the installed modules.</summary>
            public MetadataStore.Release Release;

            public bool Latest;

            /// <summary>False when the release asked for isn't in the data.</summary>
            public bool Exact = true;

            public bool UsesInstalled => Release == null || Latest;

            public static AzTarget For(string azVersion, MetadataStore store)
            {
                if (string.IsNullOrEmpty(azVersion) || azVersion.Equals("Installed", StringComparison.OrdinalIgnoreCase))
                {
                    return new AzTarget { Name = "installed" };
                }

                if (azVersion.Equals("Latest", StringComparison.OrdinalIgnoreCase))
                {
                    return new AzTarget { Name = "latest", Release = store.Releases[0], Latest = true };
                }

                if (!Version.TryParse(azVersion, out var wanted) || wanted.Build < 0 || wanted.Revision >= 0)
                {
                    throw new ArgumentException("-AzVersion must be Installed, Latest or an Az release such as 17.0.0.", nameof(azVersion));
                }

                var used = Nearest(store, wanted, out bool exact);
                return new AzTarget { Name = wanted.ToString(), Release = used, Exact = exact };
            }

            /// <summary>The release with this version, else the nearest: the highest below, else the lowest above.</summary>
            public static MetadataStore.Release Nearest(MetadataStore store, Version wanted, out bool exact)
            {
                var w = Normal(wanted);
                var releases = store.Releases.Select(r => (Release: r, Version: Normal(Version.Parse(r.Version)))).ToList();
                var hit = releases.FirstOrDefault(r => r.Version == w).Release;
                exact = hit != null;
                return hit
                    ?? releases.Where(r => r.Version < w).OrderByDescending(r => r.Version).Select(r => r.Release).FirstOrDefault()
                    ?? releases.Where(r => r.Version > w).OrderBy(r => r.Version).Select(r => r.Release).First();
            }
        }

        /// <summary>
        /// Module versions the script pins. A pin on the Az module to a release the data doesn't have pins its modules to
        /// the nearest release's versions, as approximate: those modules are checked inexactly. So does a minimum version
        /// on the Az module above the newest release. A version the script constrains in a way that can't be read exactly
        /// (a variable, MaximumVersion, an import whose arguments can't be read, two different pins), or a minimum above
        /// the version a module would be checked against, makes that module, or every module, unknown: checked inexactly
        /// too. An import's pin holds from the import on; a command before it may run with either version (in a function
        /// called later, say), so its version is unknown. A #Requires pin holds for the whole script.
        /// </summary>
        internal sealed class ScriptPins
        {
            public readonly Dictionary<string, string> Versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>The offset each pin in <see cref="Versions"/> holds from.</summary>
            public readonly Dictionary<string, int> From = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            /// <summary>Modules pinned by name rather than through the Az module.</summary>
            public readonly HashSet<string> Explicit = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> Approximate = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> Unknown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>A version of a module whose name can't be read is pinned: any module's version may be.</summary>
            public bool AllUnknown;

            /// <summary>Whether the script pins the Az module, whether the data has that release, and where the pin holds from.</summary>
            public bool PinsAz;
            public bool AzExact = true;
            public string AzVersion;
            public int AzFrom;

            /// <summary>Modules pinned by name to a version the data doesn't have.</summary>
            public readonly HashSet<string> InexactModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>A module is pinned by name to a version the data doesn't have.</summary>
            public bool PinsInexact => InexactModules.Count > 0;

            /// <summary>
            /// The lowest versions the script accepts for a module. One above the version the module would run with makes that
            /// version unknown, anywhere in the script: a command before the import may run after it (in a function called
            /// later, say).
            /// </summary>
            public readonly Dictionary<string, List<Version>> Minimums = new Dictionary<string, List<Version>>(StringComparer.OrdinalIgnoreCase);

            public void AddMinimum(string module, Version minimum)
            {
                if (!Minimums.TryGetValue(module, out var list))
                {
                    Minimums[module] = list = new List<Version>();
                }

                list.Add(minimum);
            }
        }

        /// <summary>Why a module version was chosen, for the message when the data doesn't have it.</summary>
        internal enum Basis
        {
            Newest,
            Pinned,
            PinUnknown,
            Installed,
            Release,
        }

        /// <summary>Per call: the target, installed modules, and the module versions used (for versions.modules).</summary>
        internal sealed class CallState
        {
            public readonly MetadataStore Store;
            public readonly InstalledModules Installed;
            public readonly AzTarget Target;
            public readonly SortedDictionary<string, (string Installed, SortedSet<string> Checked)> Used =
                new SortedDictionary<string, (string, SortedSet<string>)>(StringComparer.Ordinal);

            public CallState(MetadataStore store, InstalledModules installed, AzTarget target)
            {
                Store = store;
                Installed = installed;
                Target = target;
            }

            /// <summary>
            /// The data version to check a module against, whether it's exact, and why it was chosen: a pin in the script
            /// first; then, for the installed target, the installed version; then the target release's version; else the
            /// newest data. For latest, a module installed in a newer version than any in the data is checked as installed,
            /// so cmdlets added since the data was generated aren't reported. A release target never looks at installed
            /// modules. When the script accepts only versions above the one the module would run with (a minimum version),
            /// which version it runs with isn't known.
            /// </summary>
            public (Version Version, bool Exact, Basis Basis) Select(string module, ScriptPins pins, int offset)
            {
                var (chosen, runs, exact, basis, installed) = Choose(module, pins, offset);
                if (BelowMinimum(pins, module, runs))
                {
                    exact = false;
                    basis = Basis.PinUnknown;
                }

                string checkedText = Store.VersionText(module, chosen);
                if (!Used.TryGetValue(module, out var entry))
                {
                    entry = (installed?.Version.ToString(), new SortedSet<string>(StringComparer.Ordinal));
                    Used[module] = entry;
                }

                entry.Checked.Add(checkedText);
                return (chosen, exact, basis);
            }

            /// <summary>
            /// Whether the script accepts only versions of the module above the one it would run with here, so that version
            /// isn't known (an unknown name may be in it). For a module the data doesn't have, any minimum counts.
            /// </summary>
            public bool MinimumAbove(string module, ScriptPins pins, int offset)
            {
                if (!pins.Minimums.ContainsKey(module))
                {
                    return false;
                }

                return Store.Versions(module).Count == 0 || BelowMinimum(pins, module, Choose(module, pins, offset).Runs);
            }

            private static bool BelowMinimum(ScriptPins pins, string module, Version runs) =>
                pins.Minimums.TryGetValue(module, out var minimums) && minimums.Any(m => Normal(runs) < Normal(m));

            /// <summary>As <see cref="Select"/>, without minimum versions or recording the version: also the version the module runs with.</summary>
            private (Version Version, Version Runs, bool Exact, Basis Basis, InstalledModules.Installed Installed) Choose(string module, ScriptPins pins, int offset)
            {
                var versions = Store.Versions(module);
                var installed = Target.UsesInstalled ? Installed.Find(module) : null;
                Version wanted = null;
                Basis basis = Basis.Newest;
                bool exactTarget = true;
                bool beforePin = false;
                if (pins.Versions.TryGetValue(module, out string pin) && Version.TryParse(pin, out var pv) && !(beforePin = offset < pins.From[module]))
                {
                    wanted = pv;
                    basis = Basis.Pinned;
                    exactTarget = !pins.Approximate.Contains(module);
                }
                else if (installed != null && (Target.Release == null || Normal(installed.Version) > Normal(versions[versions.Count - 1])))
                {
                    wanted = installed.Version;
                    basis = Basis.Installed;
                }
                else if (Target.Release != null)
                {
                    basis = Basis.Release;
                    exactTarget = Target.Exact;
                    if (Target.Release.Modules.TryGetValue(module, out string rv) && Version.TryParse(rv, out var r))
                    {
                        wanted = r;
                    }
                }

                if (pins.Unknown.Contains(module) || pins.AllUnknown || beforePin || (basis != Basis.Pinned && pins.PinsAz && offset < pins.AzFrom))
                {
                    // The script constrains this module's version (or maybe any module's) in a way that can't be read, or
                    // the command comes before the import that pins it (and is checked against the version it would have
                    // without that import).
                    basis = Basis.PinUnknown;
                    exactTarget = false;
                }
                else if (basis != Basis.Pinned && pins.PinsAz && !pins.AzExact)
                {
                    // The script requires an Az release the data doesn't have, and the nearest one doesn't pin this module:
                    // whether, and in which version, that release has it isn't known.
                    basis = Basis.Pinned;
                    exactTarget = false;
                }

                Version chosen;
                bool exact;
                if (wanted == null)
                {
                    chosen = versions[versions.Count - 1];
                    exact = exactTarget;
                }
                else
                {
                    var hit = versions.FirstOrDefault(v => Normal(v) == Normal(wanted));
                    exact = hit != null && exactTarget;
                    chosen = hit ?? versions.Where(v => Normal(v) < Normal(wanted)).DefaultIfEmpty(null).Last() ?? versions.First(v => Normal(v) > Normal(wanted));
                }

                return (chosen, wanted ?? chosen, exact, basis, installed);
            }

            /// <summary>
            /// An installed module that may export a name the data doesn't have. First one whose manifest lists it (by name,
            /// or by a wildcard that selects it): for the installed target, any; for latest, only one installed in a newer
            /// version than any in the data (or not in the data at all). Else one in the data, installed in a newer version
            /// than any there, whose export lists can't be read exactly (a wildcard, a missing key, a value that isn't a
            /// literal name). For a release, none. A module-qualified name can come only from that module.
            /// </summary>
            /// <remarks>
            /// A module the data doesn't have counts only by the names it lists: tools modules such as Az.Tools.Installer
            /// (FunctionsToExport = '*') and Az.Tools.Predictor (no FunctionsToExport) would otherwise make every unknown
            /// name unchecked.
            /// </remarks>
            public string ExporterOf(string name, string qualifier)
            {
                if (!Target.UsesInstalled)
                {
                    return null;
                }

                var all = Installed.All().Where(m => qualifier == null || m.Module.Equals(qualifier, StringComparison.OrdinalIgnoreCase)).ToList();
                return all.FirstOrDefault(m => m.Lists(name) && (!Target.Latest || Store.Versions(m.Module).Count == 0 || NewerThanData(m)))?.Module
                    ?? all.FirstOrDefault(m => Store.Versions(m.Module).Count > 0 && NewerThanData(m) && m.ExportsUnknown)?.Module;
            }

            private bool NewerThanData(InstalledModules.Installed m) =>
                Normal(m.Version) > Normal(Store.Versions(m.Module)[Store.Versions(m.Module).Count - 1]);

            /// <summary>
            /// Whether a module must be installed separately, outside the Az module: for the installed target, when it isn't
            /// in the newest release and isn't installed; for latest or a release, when it isn't in that release.
            /// </summary>
            public bool RequiresModule(string module) =>
                Target.Release == null
                    ? !Store.InRollup(module) && Installed.Find(module) == null
                    : !Target.Release.Modules.ContainsKey(module);
        }

        private sealed class Planned
        {
            public CommandAst Command;
            public CmdletData Data;
            public bool Exact;
            public Basis Basis;
            public CommandResult Result;
        }

        internal static InputOutcome CheckInput(int index, ScriptInput input, CallState call, Sandbox sandbox, Hooks hooks)
        {
            try
            {
                return CheckInputCore(index, input, call, sandbox, hooks);
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (Exception)
            {
                var o = new InputOutcome();
                o.Results.Add(Unchecked(index, 1, 1, null, null, Findings.Make("InternalError", "The validator couldn't check this input.")));
                return o;
            }
        }

        private static InputOutcome CheckInputCore(int index, ScriptInput input, CallState call, Sandbox sandbox, Hooks hooks)
        {
            var o = new InputOutcome();
            var store = call.Store;
            string text = input.Text ?? string.Empty;
            if (input.InvalidUtf8)
            {
                o.Notes.Add(Note(index, Findings.Make("InputNotUtf8", "The input isn't valid UTF-8; invalid bytes were replaced before checking.")));
            }

            var parsed = ScriptParser.Parse(text, neutralize: !hooks.SkipNeutralize);
            if (parsed.Tripwire)
            {
                // G1: the parser saw a side-effecting construct, so nothing it produced can be trusted.
                o.Results.Add(Unchecked(index, 1, 1, null, null, Findings.Make("InternalError", "The input couldn't be checked safely.")));
                return o;
            }

            if (parsed.UncheckedConstruct != null)
            {
                // A configuration keyword without a simple name and body (an expression name, or the word where it isn't
                // a configuration), or a using statement whose item couldn't be found exactly: blanking it may have changed
                // what follows, so nothing in this input is reported.
                var hit = parsed.UncheckedConstruct;
                var (cl, cc) = ScriptParser.Position(text, hit.Offset);
                o.Results.Add(Unchecked(index, cl, cc, null, null, hit.Kind == "configuration"
                    ? Findings.Make("ConfigurationNotChecked", "A configuration keyword without a simple name and body couldn't be checked safely, so this input wasn't checked.")
                    : Findings.Make("UsingStatementNotChecked", "A " + hit.Kind + " statement whose item isn't a name, path or hashtable couldn't be checked safely, so this input wasn't checked.")));
                return o;
            }

            foreach (var hit in parsed.Hits)
            {
                var (line, column) = ScriptParser.Position(text, hit.Offset);
                o.Notes.Add(Note(index, hit.Kind == "configuration"
                    ? Findings.At("ConfigurationNotChecked", "A DSC configuration isn't checked; commands inside it are checked as ordinary commands.", line, column)
                    : Findings.At("UsingStatementNotChecked", "A " + hit.Kind + " statement isn't checked or loaded.", line, column)));
            }

            var configBodies = parsed.Hits.Where(h => h.Kind == "configuration")
                .Select(h => parsed.Ast.FindAll(a => a is ScriptBlockExpressionAst && a.Extent.StartOffset >= h.End, true).OrderBy(a => a.Extent.StartOffset).FirstOrDefault())
                .Where(a => a != null)
                .Select(a => (a.Extent.StartOffset, a.Extent.EndOffset))
                .ToList();
            bool InConfiguration(int offset) => configBodies.Any(b => offset >= b.StartOffset && offset < b.EndOffset);

            // Workflows are unchecked; parse errors are results; TypeNotFound is a note.
            var workflows = parsed.Ast.FindAll(a => a is FunctionDefinitionAst f && f.IsWorkflow, true).Select(a => a.Extent).ToList();
            bool InWorkflow(int offset) => workflows.Any(w => offset >= w.StartOffset && offset < w.EndOffset);
            foreach (var w in workflows.Where(w => !workflows.Any(x => x != w && w.StartOffset > x.StartOffset && w.StartOffset < x.EndOffset)))
            {
                o.Results.Add(Unchecked(index, w.StartLineNumber, w.StartColumnNumber, null, null, Findings.Make("WorkflowNotChecked", "PowerShell workflows run only in Windows PowerShell 5.1 and aren't checked.")));
            }

            var typeErrors = new List<ParseError>();
            var syntaxErrors = new List<ParseError>();
            foreach (var e in parsed.Errors.OrderBy(e => e.Extent.StartOffset))
            {
                if (e.ErrorId == "WorkflowNotSupportedInPowerShellCore" || InWorkflow(e.Extent.StartOffset))
                {
                    continue;
                }

                if (e.ErrorId == "TypeNotFound" || e.ErrorId == "CustomAttributeTypeNotFound")
                {
                    typeErrors.Add(e);
                    continue;
                }

                syntaxErrors.Add(e);
            }

            // One result per line (pasted table output can give several errors on one line): the first error, and a count.
            foreach (var lineErrors in syntaxErrors.GroupBy(e => e.Extent.StartLineNumber).Take(MaxParseErrors))
            {
                var e = lineErrors.First();
                string message = s_parseMessages.TryGetValue(e.ErrorId, out var m) ? m : "PowerShell reports a syntax error.";
                var f = Findings.Make("ParseError", "The script can't be parsed: " + message);
                f.ErrorId = e.ErrorId;
                int count = lineErrors.Count();
                f.Count = count > 1 ? count : null;
                o.Results.Add(new CommandResult
                {
                    Index = index,
                    Line = e.Extent.StartLineNumber,
                    Column = e.Extent.StartColumnNumber,
                    Status = "invalid",
                    Errors = new List<Finding> { f },
                });
            }

            if (typeErrors.Count > 0)
            {
                var first = typeErrors[0].Extent;
                var note = Findings.At("TypeNotChecked", "Types from modules or assemblies the script loads aren't available to the validator and weren't checked.", first.StartLineNumber, first.StartColumnNumber);
                note.Count = typeErrors.Count;
                o.Notes.Add(Note(index, note));
            }

            // Install, import and #Requires, separately from how commands are classified. A using module statement of a
            // module that isn't Az or well known (or whose name can't be read) applies to the whole script: PowerShell
            // processes it when it parses the script.
            var directives = Directives.Find(parsed);
            bool otherModule = directives.Any(d => Directives.IsOther(d.Name) || d.NameUnknown)
                || parsed.Hits.Any(h => h.Kind == "using module" && h.Module != null && (h.Module.Length == 0 || Directives.IsOther(h.Module)));

            // Import-Module -Prefix renames the module's commands (Get-AzVM as Get-<prefix>AzVM), which isn't modelled; so may
            // a -Prefix from $PSDefaultParameterValues.
            bool prefixedImport = directives.Any(d => d.Prefixed) || (parsed.UsesDefaultParameterValues && directives.Any(d => d.IsImport));
            var dotSources = new DotSources(parsed.Ast);
            var pins = Pins(directives, store);
            var directiveResults = new HashSet<int>();
            foreach (var d in directives.Where(d => Directives.IsRetired(d.Name)))
            {
                string family = Directives.RetiredFamily(d.Name);
                o.Results.Add(new CommandResult
                {
                    Index = index,
                    Line = d.Line,
                    Column = d.Column,
                    Status = "invalid",
                    CommandName = d.Command,
                    Errors = new List<Finding> { Findings.Make("RetiredModule", RetiredMessage(family, "The " + family + " module")) },
                });
                if (!d.IsRequires)
                {
                    directiveResults.Add(d.Offset);
                }
            }

            var (scriptDefined, functionDefined) = ScriptNames.Scoped(parsed.Ast, parsed.UsesDefaultParameterValues);
            int azureRmAliases = FirstCommand(parsed.Ast, "Enable-AzureRmAlias");
            int azureAdAliases = FirstCommand(parsed.Ast, "Enable-EntraAzureADAlias");
            var planned = new List<Planned>();
            int ignored = 0;
            foreach (CommandAst cmd in parsed.Ast.FindAll(a => a is CommandAst, true))
            {
                int offset = cmd.Extent.StartOffset;
                if (parsed.InHit(offset) || InWorkflow(offset) || directiveResults.Contains(offset))
                {
                    continue;
                }

                string name = cmd.GetCommandName();
                int line = cmd.Extent.StartLineNumber, column = cmd.Extent.StartColumnNumber;
                if (string.IsNullOrEmpty(name))
                {
                    ignored += InConfiguration(offset) ? 0 : 1;
                    continue;
                }

                string qualifier = null, bare = name;
                int slash = name.LastIndexOf('\\');
                if (slash > 0 && slash < name.Length - 1)
                {
                    qualifier = name.Substring(0, slash);
                    bare = name.Substring(slash + 1);
                }

                // A name defined only inside a function body is hidden only where it may be in scope (C1).
                if (qualifier == null && (scriptDefined.Contains(bare) || (functionDefined.Contains(bare) && !ScriptNames.AtTopLevel(cmd, parsed.Ast))))
                {
                    ignored++;
                    continue;
                }

                var modules = store.ModulesFor(bare);
                if (modules.Length > 0)
                {
                    string module = modules.OrderBy(x => x, StringComparer.Ordinal).First();
                    if (qualifier != null && !qualifier.Equals(module, StringComparison.OrdinalIgnoreCase))
                    {
                        if (Directives.IsAz(qualifier))
                        {
                            var f = Findings.Names("CommandNotFoundException", name + " doesn't exist: " + bare + " is in " + module + ".", null, new[] { module + "\\" + store.CanonicalName(bare) });
                            o.Results.Add(Invalid(index, line, column, name, null, f));
                        }
                        else
                        {
                            o.Results.Add(Unchecked(index, line, column, name, null, OtherModule(bare)));
                        }

                        continue;
                    }

                    var (version, exact, basis) = call.Select(module, pins, offset);
                    var md = store.Load(module, version);
                    var c = md.Resolve(bare);
                    if (c == null)
                    {
                        o.Results.Add(exact
                            ? Invalid(index, line, column, name, md.Module, Findings.Names(
                                "CommandNotFoundException",
                                bare + " isn't in " + md.Module + " " + md.Version + ".",
                                null,
                                Suggestions.Commands(bare, md.Cmdlets.Keys.Concat(md.Aliases.Keys))))
                            : Unchecked(index, line, column, name, md.Module, VersionUnavailable(md.Module, basis, call.Target)));
                        continue;
                    }

                    var result = new CommandResult { Index = index, Line = line, Column = column, CommandName = name, Source = md.Module };
                    planned.Add(new Planned { Command = cmd, Data = c, Exact = exact, Basis = basis, Result = result });
                    continue;
                }

                if (qualifier != null && !Directives.IsAz(qualifier))
                {
                    if (s_verbAz.IsMatch(bare))
                    {
                        o.Results.Add(Unchecked(index, line, column, name, null, OtherModule(bare)));
                    }
                    else
                    {
                        ignored++;
                    }

                    continue;
                }

                string retired = Retired(bare, store);
                if (retired != null && MayBePrefixed(bare, directives))
                {
                    o.Results.Add(Unchecked(index, line, column, name, null, PrefixedName(bare)));
                    continue;
                }

                if (retired != null)
                {
                    if (retired == "AzureRM" && azureRmAliases >= 0 && offset > azureRmAliases)
                    {
                        o.Results.Add(Unchecked(index, line, column, name, retired, Findings.Make("AzureRmAliasEnabled", "Enable-AzureRmAlias maps AzureRM names to Az cmdlets; this command wasn't checked.")));
                    }
                    else if (retired == "AzureAD" && azureAdAliases >= 0 && offset > azureAdAliases)
                    {
                        o.Results.Add(Unchecked(index, line, column, name, retired, Findings.Make("AzureADAliasEnabled", "Enable-EntraAzureADAlias maps AzureAD names to Microsoft Entra cmdlets; this command wasn't checked.")));
                    }
                    else
                    {
                        string suggestion = retired == "AzureRM" ? AzName(bare, store) : null;
                        var f = Findings.Names("RetiredModule", RetiredMessage(retired, bare + " is from the " + retired + " module, which"), null, suggestion == null ? null : new[] { suggestion });
                        o.Results.Add(Invalid(index, line, column, name, retired, f));
                    }

                    continue;
                }

                if (s_graph.IsMatch(bare))
                {
                    o.Results.Add(Unchecked(index, line, column, name, null, Findings.Make("ModuleNotCovered", "Microsoft Graph PowerShell commands aren't checked in this version.")));
                    continue;
                }

                if (s_azTools.TryGetValue(bare, out string tool))
                {
                    o.Results.Add(Unchecked(index, line, column, name, tool, Findings.Make("ModuleNotCovered", tool + " commands aren't checked.")));
                    continue;
                }

                if (s_verbAz.IsMatch(bare))
                {
                    if (otherModule || dotSources.MayDefine(cmd))
                    {
                        o.Results.Add(Unchecked(index, line, column, name, null, OtherModule(bare)));
                        continue;
                    }

                    if (prefixedImport)
                    {
                        o.Results.Add(Unchecked(index, line, column, name, null, PrefixedName(bare)));
                        continue;
                    }

                    string exporter = call.ExporterOf(bare, qualifier);
                    if (exporter != null)
                    {
                        o.Results.Add(Unchecked(index, line, column, name, exporter, VersionUnavailable(exporter, Basis.Installed, call.Target)));
                        continue;
                    }

                    if (qualifier != null
                        ? pins.Unknown.Contains(qualifier) || call.MinimumAbove(qualifier, pins, offset)
                        : pins.Unknown.Count > 0 || pins.Minimums.Keys.Any(m => call.MinimumAbove(m, pins, offset)))
                    {
                        // The script pins a version of that module (of an Az module, unqualified) that can't be read, or
                        // accepts only versions above the one it would run with here: that version may export the name, as
                        // it may have a known cmdlet's parameters.
                        string pinned = qualifier == null ? null : store.Modules.FirstOrDefault(m => m.Equals(qualifier, StringComparison.OrdinalIgnoreCase));
                        o.Results.Add(Unchecked(index, line, column, name, pinned, VersionUnavailable(pinned, Basis.PinUnknown, call.Target)));
                        continue;
                    }

                    // A module-qualified name can only be in its own module's pinned version.
                    bool pinsInexact = qualifier != null ? pins.InexactModules.Contains(qualifier) : pins.PinsInexact;
                    if (pins.AllUnknown || pinsInexact || (pins.PinsAz && !pins.AzExact) || ((!pins.PinsAz || offset < pins.AzFrom) && !call.Target.Exact))
                    {
                        // The Az release the script requires, a module version it pins, or the release asked for isn't in
                        // the data, or a module version the script pins can't be read: the name may exist in it.
                        o.Results.Add(Unchecked(index, line, column, name, null, pins.AllUnknown
                            ? VersionUnavailable(null, Basis.PinUnknown, call.Target)
                            : pins.PinsAz || pinsInexact
                            ? VersionUnavailable(pinsInexact ? null : "Az", Basis.Pinned, call.Target)
                            : VersionUnavailable(null, Basis.Release, call.Target)));
                        continue;
                    }

                    o.Results.Add(Invalid(index, line, column, name, null, Findings.Names(
                        "CommandNotFoundException",
                        bare + " isn't an Az PowerShell cmdlet or alias.",
                        null,
                        Suggestions.Commands(bare, store.AllNames))));
                    continue;
                }

                ignored += InConfiguration(offset) ? 0 : 1;
            }

            // Bind the Az commands.
            if (planned.Count > 0)
            {
                if (!hooks.CallerRunspace)
                {
                    sandbox.Ensure(planned.Select(p => p.Data));
                }

                foreach (var p in planned)
                {
                    if (!hooks.CallerRunspace)
                    {
                        // Commands before and after an import that pins a version use different versions of the same
                        // cmdlet, and the sandbox holds one proxy per name: define this command's version before binding.
                        sandbox.Ensure(new[] { p.Data });
                    }

                    var outcome = CommandChecker.Check(p.Command, p.Data, parsed, sandbox, hooks);
                    var r = p.Result;
                    if (!p.Exact && outcome.Status == "invalid")
                    {
                        outcome.Status = "unchecked";
                        outcome.Reason = VersionUnavailable(p.Data.Module, p.Basis, call.Target);
                        outcome.Errors.Clear();
                        outcome.Warnings.Clear();
                    }

                    if (call.RequiresModule(p.Data.Module))
                    {
                        r.RequiresModule = p.Data.Module;
                        outcome.Info.Add(Findings.Make("RequiresModule", p.Data.Module + " isn't part of the Az module; install it separately."));
                    }

                    r.Status = outcome.Status;
                    r.Reason = outcome.Reason;
                    r.Parameters = outcome.Parameters;
                    r.Errors = outcome.Errors;
                    r.Warnings = outcome.Warnings;
                    r.Info = outcome.Info;
                    r.Placeholders = outcome.Placeholders;
                    o.Results.Add(r);
                }
            }

            // Bare placeholders: on the innermost Az command that contains them, else as notes.
            foreach (var rw in parsed.Rewrites)
            {
                var warning = Findings.At("UnquotedPlaceholder", rw.Original + " isn't quoted; PowerShell reads < as redirection. Quote it.", rw.Line, rw.Column);
                var owner = planned
                    .Where(p => rw.Offset >= p.Command.Extent.StartOffset && rw.Offset < p.Command.Extent.EndOffset)
                    .OrderBy(p => p.Command.Extent.EndOffset - p.Command.Extent.StartOffset)
                    .FirstOrDefault();
                if (owner != null && owner.Result.Status != "unchecked")
                {
                    ((List<Finding>)owner.Result.Warnings).Add(warning);
                }
                else
                {
                    o.Notes.Add(Note(index, warning));
                }
            }

            o.Notes.AddRange(AzInStrings(parsed).Select(n => Note(index, n)));
            o.Notes.AddRange(SyntaxNotes.Find(parsed.Ast, parsed.Tokens).Select(n => Note(index, n)));
            bool azNotChecked = o.Notes.Any(n => n.Code == "AzNotChecked");
            if (!o.Results.Any(r => r.CommandName != null || r.Reason?.Code == "WorkflowNotChecked"))
            {
                // Nothing was checked: say that, as az validate does, rather than also counting what was ignored.
                o.NothingChecked = true;
                if (!azNotChecked)
                {
                    o.Notes.Add(Note(index, Findings.Make("NoAzCommands", "No Az PowerShell commands were found; nothing was checked.")));
                }
            }
            else if (ignored > 0)
            {
                var n = Findings.Make("IgnoredCommands", ignored == 1 ? "1 command that isn't an Az PowerShell command was ignored." : ignored + " commands that aren't Az PowerShell commands were ignored.");
                n.Count = ignored;
                o.Notes.Add(Note(index, n));
            }

            return o;
        }

        private static ValidationResult Assemble(List<InputOutcome> outcomes, CallState call, MetadataStore store, string powerShellVersion)
        {
            var results = outcomes.SelectMany(x => x.Results).OrderBy(r => r.Index).ThenBy(r => r.Line).ThenBy(r => r.Column).ToList();
            var notes = outcomes.SelectMany(x => x.Notes)
                .OrderBy(n => n.Index ?? 0).ThenBy(n => n.Line ?? 0).ThenBy(n => n.Column ?? 0).ThenBy(n => n.Code, StringComparer.Ordinal)
                .ToList();
            if (!call.Target.Exact)
            {
                notes.Insert(0, Findings.Make("AzVersionNotAvailable", "The validator has no metadata for Az " + call.Target.Name + ", so commands were checked against Az "
                    + call.Target.Release.Version + ", and errors that may depend on the version, except in modules the script pins, are reported as unchecked (MetadataVersionUnavailable)."));
            }
            var summary = new ValidationSummary
            {
                Commands = results.Count,
                Valid = results.Count(r => r.Status == "valid"),
                Invalid = results.Count(r => r.Status == "invalid"),
                Unchecked = results.Count(r => r.Status == "unchecked"),
            };
            // Several inputs (for example, the code blocks of one answer): an input with no Az commands is noted but doesn't
            // make the whole unchecked, as non-Az commands within an input don't. Unchecked when no input had an Az command
            // to check, or when an input's only Az commands are in strings run as code (AzNotChecked).
            string status = summary.Invalid > 0 ? "invalid"
                : summary.Unchecked > 0 || results.Count == 0 || outcomes.All(x => x.NothingChecked)
                    || outcomes.Any(x => x.NothingChecked && x.Notes.Any(n => n.Code == "AzNotChecked")) ? "unchecked"
                : "valid";
            var modules = new SortedDictionary<string, ModuleVersions>(StringComparer.Ordinal);
            foreach (var kv in call.Used)
            {
                modules[kv.Key] = new ModuleVersions { Installed = kv.Value.Installed, Checked = string.Join(", ", kv.Value.Checked) };
            }

            return new ValidationResult
            {
                Status = status,
                IsValid = status == "valid",
                Summary = summary,
                Results = results,
                Notes = notes,
                Versions = new ValidationVersions
                {
                    PowerShell = powerShellVersion,
                    Validator = ValidatorVersion,
                    Data = store.Releases.Select(r => r.Version).Reverse().ToList(),
                    Target = call.Target.Name,
                    Release = call.Target.Release?.Version,
                    Modules = modules,
                },
            };
        }

        private static ScriptPins Pins(List<ModuleReference> directives, MetadataStore store)
        {
            var pins = new ScriptPins();
            foreach (var d in directives.Where(d => d.IsRequires || d.IsImport))
            {
                int from = d.IsRequires ? 0 : d.Offset;
                if (d.Name == null)
                {
                    // An import whose module can't be read pins a version: any module's version may be pinned.
                    pins.AllUnknown |= d.VersionUnknown;
                    continue;
                }

                if (!Directives.IsAz(d.Name))
                {
                    continue;
                }

                bool isAz = d.Name.Equals("Az", StringComparison.OrdinalIgnoreCase);
                bool mayNotRun = !d.IsRequires && !d.Unconditional;
                string required = d.RequiredVersion;
                if (required == null && d.MinimumVersion != null && !d.VersionUnknown)
                {
                    if (!Version.TryParse(d.MinimumVersion, out var minimum))
                    {
                        required = d.MinimumVersion;
                    }
                    else if (!isAz)
                    {
                        pins.AddMinimum(d.Name, minimum);
                        continue;
                    }
                    else if (Normal(minimum) > Normal(Version.Parse(store.Releases[0].Version)))
                    {
                        // Above the newest release: as a pin on a release the data doesn't have.
                        required = d.MinimumVersion;
                    }
                    else
                    {
                        // Within the data: each module needs at least its version in the lowest release at or above the
                        // minimum, as that Az release requires. Below the oldest release, which versions isn't known.
                        var release = store.Releases.LastOrDefault(r => Normal(Version.Parse(r.Version)) >= Normal(minimum));
                        if (release != null && Normal(minimum) >= Normal(Version.Parse(store.Releases[store.Releases.Count - 1].Version)))
                        {
                            foreach (var m in release.Modules)
                            {
                                if (Version.TryParse(m.Value, out var v))
                                {
                                    pins.AddMinimum(m.Key, v);
                                }
                            }
                        }

                        continue;
                    }
                }

                if (required == null && !d.VersionUnknown)
                {
                    continue;
                }

                if (d.VersionUnknown || !Version.TryParse(required, out var wanted) || mayNotRun)
                {
                    // Can't be read, or an import in a function, script block or branch, which may or may not have run.
                    if (isAz)
                    {
                        pins.AllUnknown = true;
                    }
                    else
                    {
                        pins.Unknown.Add(d.Name);
                    }

                    continue;
                }

                if (isAz)
                {
                    if (pins.PinsAz && Normal(Version.Parse(pins.AzVersion)) != Normal(wanted))
                    {
                        // Two Az releases: any module may be in either.
                        pins.AllUnknown = true;
                        continue;
                    }

                    var release = AzTarget.Nearest(store, wanted, out bool exact);
                    pins.AzFrom = pins.PinsAz ? Math.Min(pins.AzFrom, from) : from;
                    pins.PinsAz = true;
                    pins.AzVersion = required;
                    pins.AzExact &= exact;
                    foreach (var m in release.Modules)
                    {
                        if (!pins.Explicit.Contains(m.Key))
                        {
                            pins.Versions[m.Key] = m.Value;
                            pins.From[m.Key] = pins.AzFrom;
                            if (!exact)
                            {
                                pins.Approximate.Add(m.Key);
                            }
                        }
                    }
                }
                else
                {
                    if (pins.Explicit.Contains(d.Name) && Normal(Version.Parse(pins.Versions[d.Name])) != Normal(wanted))
                    {
                        pins.Unknown.Add(d.Name);
                        continue;
                    }

                    pins.From[d.Name] = pins.Explicit.Contains(d.Name) ? Math.Min(pins.From[d.Name], from) : from;
                    pins.Explicit.Add(d.Name);
                    pins.Versions[d.Name] = required;
                    pins.Approximate.Remove(d.Name);
                    if (!store.Versions(d.Name).Any(v => Normal(v) == Normal(wanted)))
                    {
                        pins.InexactModules.Add(d.Name);
                    }
                }
            }

            return pins;
        }

        private static IEnumerable<Finding> AzInStrings(ParsedInput parsed)
        {
            foreach (var a in parsed.Ast.FindAll(a => a is CommandAst || a is InvokeMemberExpressionAst, true))
            {
                IEnumerable<Ast> strings = Array.Empty<Ast>();
                if (a is CommandAst c && c.GetCommandName() is string n
                    && (n.Equals("Invoke-Expression", StringComparison.OrdinalIgnoreCase) || n.Equals("iex", StringComparison.OrdinalIgnoreCase)))
                {
                    strings = c.CommandElements.Skip(1).Concat(c.CommandElements.OfType<CommandParameterAst>().Select(p => (CommandElementAst)p.Argument)).Where(x => x != null);
                }
                else if (a is InvokeMemberExpressionAst call && call.Static && call.Expression is TypeExpressionAst t
                    && (t.TypeName.FullName.Equals("scriptblock", StringComparison.OrdinalIgnoreCase) || t.TypeName.FullName.Equals("System.Management.Automation.ScriptBlock", StringComparison.OrdinalIgnoreCase))
                    && (call.Member as StringConstantExpressionAst)?.Value.Equals("Create", StringComparison.OrdinalIgnoreCase) == true && call.Arguments != null)
                {
                    strings = call.Arguments;
                }

                foreach (var s in strings)
                {
                    string value = s switch
                    {
                        StringConstantExpressionAst sc when sc.StringConstantType != StringConstantType.BareWord => sc.Value,
                        ExpandableStringExpressionAst es => es.Value,
                        _ => null,
                    };
                    if (value != null && s_azInText.IsMatch(value))
                    {
                        yield return Findings.At("AzNotChecked", "A string run as code contains Az PowerShell commands, which weren't checked.", s.Extent.StartLineNumber, s.Extent.StartColumnNumber);
                    }
                }
            }
        }

        private static int FirstCommand(Ast root, string name) =>
            root.FindAll(a => a is CommandAst c && string.Equals(c.GetCommandName(), name, StringComparison.OrdinalIgnoreCase), true)
                .Select(a => a.Extent.StartOffset).DefaultIfEmpty(-1).Min();

        private static string Retired(string name, MetadataStore store) =>
            s_azureRm.IsMatch(name) ? "AzureRM"
            : s_azureAd.IsMatch(name) ? "AzureAD"
            : s_msol.IsMatch(name) ? "MSOnline"
            : store.IsServiceManagementName(name) ? "Azure"
            : null;

        private static string RetiredMessage(string family, string subject) => family switch
        {
            "AzureRM" => subject + " is retired. Use the Az PowerShell module.",
            "AzureAD" or "MSOnline" => subject + " is retired. Use Microsoft Graph PowerShell.",
            _ => subject + " (Azure Service Management) is retired. Use the Az PowerShell module.",
        };

        private static string AzName(string name, MetadataStore store)
        {
            int at = name.IndexOf("AzureRm", StringComparison.OrdinalIgnoreCase);
            return at < 0 ? null : store.CanonicalName(name.Substring(0, at) + "Az" + name.Substring(at + "AzureRm".Length));
        }

        private static Finding OtherModule(string name) =>
            Findings.Make("MayComeFromOtherModule", name + " isn't in Az PowerShell, but the script uses another module or script that may provide it.");

        private static Finding PrefixedName(string name) => Findings.Make(
            "MayComeFromOtherModule",
            name + " isn't an Az PowerShell cmdlet, but the script may import a module with a prefix, which renames its commands, so it may be one of them.");

        /// <summary>
        /// A name that looks retired (Get-AzureRmVM) may be a command an import's -Prefix renamed (prefix AzureRm): when its
        /// noun starts with a constant prefix, or a prefix can't be read. A -Prefix from $PSDefaultParameterValues isn't
        /// counted here, so retired names in scripts that set default values are still reported.
        /// </summary>
        private static bool MayBePrefixed(string name, List<ModuleReference> directives)
        {
            int dash = name.IndexOf('-');
            string noun = dash < 0 ? name : name.Substring(dash + 1);
            return directives.Any(d => d.Prefixed && (d.Prefix == null || (d.Prefix.Length > 0 && noun.StartsWith(d.Prefix, StringComparison.OrdinalIgnoreCase))));
        }

        /// <summary>
        /// Dot-sourced scripts (<c>. ./helpers.ps1</c>, <c>. $path</c>; not script block literals, whose functions the
        /// script defines itself), which may define functions in the script's scope, as an import of a module whose name
        /// can't be read may. A command may come from one unless it certainly runs before it: every dot-source is a
        /// statement of the script itself (Directives.IsUnconditional: no named blocks), and the command is in an earlier
        /// statement, not in a function, script block, class or trap (which may run later). The call operator
        /// (<c>&amp; ./helpers.ps1</c>) defines nothing that lasts.
        /// </summary>
        private sealed class DotSources
        {
            private readonly ScriptBlockAst _root;
            private readonly bool _anywhere;

            /// <summary>Where the statement of the first dot-source starts.</summary>
            private readonly int _first = int.MaxValue;

            public DotSources(ScriptBlockAst root)
            {
                _root = root;
                if (root == null)
                {
                    return;
                }

                foreach (CommandAst c in root.FindAll(a => a is CommandAst c && c.InvocationOperator == TokenKind.Dot && c.CommandElements[0] is not ScriptBlockExpressionAst, true))
                {
                    _anywhere |= !Directives.IsUnconditional(c, root);
                    Ast statement = c;
                    while (statement.Parent != null && !(statement.Parent is NamedBlockAst block && block.Parent == root))
                    {
                        statement = statement.Parent;
                    }

                    _first = Math.Min(_first, statement.Extent.StartOffset);
                }
            }

            public bool MayDefine(CommandAst command)
            {
                if (_first == int.MaxValue)
                {
                    return false;
                }

                if (_anywhere || command.Extent.StartOffset >= _first)
                {
                    return true;
                }

                for (Ast a = command.Parent; a != null && a != _root; a = a.Parent)
                {
                    if (a is ScriptBlockAst || a is TrapStatementAst || a is TypeDefinitionAst)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private static Finding VersionUnavailable(string module, Basis basis, AzTarget target) => Findings.Make(
            "MetadataVersionUnavailable",
            basis switch
            {
                Basis.Release => "The validator has no metadata for Az " + target.Name + ", so this command wasn't checked.",
                Basis.Pinned => module == null
                    ? "The validator has no metadata for a module version the script requires, so this command wasn't checked."
                    : "The validator has no metadata for the " + module + " version the script requires, so this command wasn't checked.",
                Basis.PinUnknown => module == null
                    ? "The validator can't tell which module versions this command runs with, so it wasn't checked."
                    : "The validator can't tell which " + module + " version this command runs with, so it wasn't checked.",
                _ => "The validator has no metadata for the installed " + module + " version, so this command wasn't checked.",
            });

        private static Finding Note(int index, Finding f)
        {
            f.Index = index;
            return f;
        }

        private static CommandResult Invalid(int index, int line, int column, string name, string source, Finding error) => new CommandResult
        {
            Index = index,
            Line = line,
            Column = column,
            Status = "invalid",
            CommandName = name,
            Source = source,
            Errors = new List<Finding> { error },
        };

        private static CommandResult Unchecked(int index, int line, int column, string name, string source, Finding reason) => new CommandResult
        {
            Index = index,
            Line = line,
            Column = column,
            Status = "unchecked",
            CommandName = name,
            Source = source,
            Reason = reason,
        };
    }
}
