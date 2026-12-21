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
using System.Management.Automation.Language;
using System.Text.RegularExpressions;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>A module the script installs, imports or requires.</summary>
    internal sealed class ModuleReference
    {
        /// <summary>
        /// The module, or null: an import that pins a version of a module whose name can't be read, or one that names no
        /// module (piped in) and gives a version or -Prefix.
        /// </summary>
        public string Name;
        public string RequiredVersion;

        /// <summary>
        /// The lowest version the import or #Requires accepts (-MinimumVersion or -Version, ModuleVersion in a module
        /// specification) when no RequiredVersion is given; null when there's none.
        /// </summary>
        public string MinimumVersion;

        /// <summary>The import or #Requires constrains the version in a way that can't be read exactly (MaximumVersion, a variable).</summary>
        public bool VersionUnknown;

        /// <summary>The command names a module whose name can't be read (a variable, an expandable path), which may be any module.</summary>
        public bool NameUnknown;

        /// <summary>An import that always runs, in order: a statement of the script itself, not in a function, script block or branch.</summary>
        public bool Unconditional;

        /// <summary>Import-Module -Prefix (any value): the module's commands get other names, which aren't modelled.</summary>
        public bool Prefixed;

        /// <summary>The -Prefix value when it's a constant; null when it can't be read.</summary>
        public string Prefix;

        /// <summary>Install-Module, Import-Module, ... as written, or #Requires.</summary>
        public string Command;
        public bool IsRequires;
        public bool IsImport;
        public int Offset;
        public int Line;
        public int Column;
    }

    /// <summary>
    /// The separate pass over <c>Install-Module</c>, <c>Import-Module</c>, <c>Update-Module</c>, <c>Install-PSResource</c>
    /// and <c>#Requires -Modules</c> : retired modules, other modules and version pins. Arguments are read as the binder
    /// reads them (KnownCommand); a command whose arguments can't be read names no module, and an import that can't be
    /// read may pin any module.
    /// </summary>
    internal static class Directives
    {
        private static readonly Regex s_retired = new Regex(@"^(AzureRM(\..+)?|AzureAD|AzureADPreview|MSOnline|Azure|Azure\.Storage)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_az = new Regex(@"^Az(\.[A-Za-z0-9]+)*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex s_builtIn = new Regex(
            @"^(Microsoft\.PowerShell\..+|PowerShellGet|PackageManagement|Microsoft\.PowerShell\.PSResourceGet|Pester|PSReadLine|ThreadJob|PSScriptAnalyzer|Microsoft\.Graph(\..+)?|Microsoft\.Entra(\..+)?)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool IsRetired(string module) => module != null && s_retired.IsMatch(module);

        public static bool IsAz(string module) => module != null && s_az.IsMatch(module);

        /// <summary>
        /// A module that isn't Az, retired or a well-known module without Az-like command names; or a path (a module file
        /// or folder the script names), whatever its name looks like.
        /// </summary>
        public static bool IsOther(string module) => module != null && (IsPath(module) || (!IsAz(module) && !IsRetired(module) && !s_builtIn.IsMatch(module)));

        private static readonly Regex s_moduleFile = new Regex(@"\.(psm1|psd1|ps1|dll|cdxml|xaml)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static bool IsPath(string module) => module.IndexOfAny(new[] { '/', '\\' }) >= 0 || s_moduleFile.IsMatch(module);

        /// <summary>The retired family, for messages built from our own names rather than the script's text.</summary>
        public static string RetiredFamily(string module) =>
            module.StartsWith("AzureRM", StringComparison.OrdinalIgnoreCase) ? "AzureRM"
            : module.StartsWith("AzureAD", StringComparison.OrdinalIgnoreCase) ? "AzureAD"
            : module.Equals("MSOnline", StringComparison.OrdinalIgnoreCase) ? "MSOnline"
            : "Azure";

        public static List<ModuleReference> Find(ParsedInput parsed)
        {
            var result = new List<ModuleReference>();
            var requires = parsed.Ast.ScriptRequirements?.RequiredModules;
            if (requires != null && requires.Count > 0)
            {
                var tokens = parsed.Tokens
                    .Where(t => t.Kind == TokenKind.Comment && t.Text.StartsWith("#requires", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var spec in requires)
                {
                    var token = tokens.FirstOrDefault(t => t.Text.IndexOf(spec.Name, StringComparison.OrdinalIgnoreCase) >= 0) ?? tokens.FirstOrDefault();
                    result.Add(new ModuleReference
                    {
                        Name = spec.Name,
                        RequiredVersion = spec.RequiredVersion?.ToString(),
                        MinimumVersion = spec.RequiredVersion == null ? spec.Version?.ToString() : null,
                        VersionUnknown = spec.RequiredVersion == null && spec.MaximumVersion != null,
                        Command = "#Requires",
                        IsRequires = true,
                        Offset = token?.Extent.StartOffset ?? 0,
                        Line = token?.Extent.StartLineNumber ?? 1,
                        Column = token?.Extent.StartColumnNumber ?? 1,
                    });
                }
            }

            foreach (CommandAst c in parsed.Ast.FindAll(a => a is CommandAst, true))
            {
                var known = KnownCommand.For(c);
                if (known == null || known.DefinesAlias)
                {
                    continue;
                }

                var references = References(known, known.Bind(c, out var fromPosition), fromPosition);
                bool unconditional = IsUnconditional(c, parsed.Ast);
                foreach (var r in references)
                {
                    r.Command = c.GetCommandName();
                    r.IsImport = known.IsImport;
                    r.Unconditional = unconditional;
                    r.Offset = c.Extent.StartOffset;
                    r.Line = c.Extent.StartLineNumber;
                    r.Column = c.Extent.StartColumnNumber;
                    result.Add(r);
                }
            }

            return result.OrderBy(r => r.Offset).ToList();
        }

        /// <summary>
        /// The modules a command names. For Import-Module also the version: -RequiredVersion, or RequiredVersion in a
        /// literal -FullyQualifiedName hashtable, and the lowest version accepted (-MinimumVersion or -Version, or
        /// ModuleVersion in the hashtable). A version given another way (a variable, MaximumVersion) is unknown, and
        /// arguments that can't be read at all may pin any module. So may a positional value that isn't a constant name:
        /// a ModuleSpecification there binds to -FullyQualifiedName, with its version.
        /// </summary>
        private static List<ModuleReference> References(KnownCommand known, Dictionary<string, Ast> args, HashSet<string> fromPosition)
        {
            var result = new List<ModuleReference>();
            if (args == null)
            {
                result.Add(new ModuleReference { NameUnknown = true, VersionUnknown = known.IsImport });
                return result;
            }

            bool namesKnown = true;
            var names = new List<string>();
            if (args.TryGetValue("Name", out var nameValue))
            {
                namesKnown &= TryStrings(nameValue, names);
            }

            if (!known.IsImport)
            {
                result.AddRange(names.Select(n => new ModuleReference { Name = n }));
                if (!namesKnown)
                {
                    result.Add(new ModuleReference { NameUnknown = true });
                }

                return result;
            }

            string version = null;
            bool versionUnknown = args.ContainsKey("MaximumVersion") || (fromPosition.Contains("Name") && MaybeSpecification(args["Name"]));
            if (args.TryGetValue("RequiredVersion", out var rv))
            {
                version = VersionText(rv);
                versionUnknown |= version == null;
            }

            string minimum = null;
            if (args.TryGetValue("MinimumVersion", out var mv))
            {
                minimum = VersionText(mv);
                versionUnknown |= minimum == null;
            }

            var specs = new List<ModuleReference>();
            if (args.TryGetValue("FullyQualifiedName", out var fqn))
            {
                foreach (var e in Elements(fqn))
                {
                    var spec = Specification(e);
                    if (spec == null)
                    {
                        namesKnown = false;
                        versionUnknown = true;
                    }
                    else
                    {
                        specs.Add(spec);
                    }
                }
            }

            if (!namesKnown)
            {
                result.Add(new ModuleReference { NameUnknown = true, VersionUnknown = versionUnknown || version != null || minimum != null });
            }

            result.AddRange(names.Select(n => new ModuleReference { Name = n, RequiredVersion = version, MinimumVersion = version == null ? minimum : null, VersionUnknown = versionUnknown }));
            result.AddRange(specs);

            // A module piped in (or given by -ModuleInfo) isn't named: a version given for it may be any module's, and a
            // prefix applies to it.
            bool prefixed = args.TryGetValue("Prefix", out var prefix);
            if (result.Count == 0 && (prefixed || version != null || minimum != null || versionUnknown))
            {
                result.Add(new ModuleReference { VersionUnknown = version != null || minimum != null || versionUnknown });
            }

            if (prefixed)
            {
                string text = (Unwrap(prefix) as StringConstantExpressionAst)?.Value;
                result.ForEach(r =>
                {
                    r.Prefixed = true;
                    r.Prefix = text;
                });
            }

            return result;
        }

        /// <summary>A literal module specification: a name, or a hashtable of constants with ModuleName. Null otherwise.</summary>
        private static ModuleReference Specification(Ast value)
        {
            if (value is StringConstantExpressionAst s)
            {
                return new ModuleReference { Name = s.Value };
            }

            if (value is not HashtableAst table)
            {
                return null;
            }

            var spec = new ModuleReference();
            foreach (var pair in table.KeyValuePairs)
            {
                string key = (pair.Item1 as StringConstantExpressionAst)?.Value;
                var item = Unwrap(pair.Item2);
                if (key == null)
                {
                    return null;
                }

                if (key.Equals("ModuleName", StringComparison.OrdinalIgnoreCase))
                {
                    spec.Name = (item as StringConstantExpressionAst)?.Value;
                    if (spec.Name == null)
                    {
                        return null;
                    }
                }
                else if (key.Equals("RequiredVersion", StringComparison.OrdinalIgnoreCase))
                {
                    spec.RequiredVersion = VersionText(item);
                    spec.VersionUnknown |= spec.RequiredVersion == null;
                }
                else if (key.Equals("ModuleVersion", StringComparison.OrdinalIgnoreCase))
                {
                    spec.MinimumVersion = VersionText(item);
                    spec.VersionUnknown |= spec.MinimumVersion == null;
                }
                else if (key.Equals("MaximumVersion", StringComparison.OrdinalIgnoreCase))
                {
                    spec.VersionUnknown = true;
                }
            }

            if (spec.RequiredVersion != null)
            {
                spec.MinimumVersion = null;
            }

            return spec.Name == null ? null : spec;
        }

        private static Ast Unwrap(Ast a) => a switch
        {
            // A redirected value goes elsewhere (> $null), so it's left as is: not a constant.
            PipelineAst p when p.PipelineElements.Count == 1 && p.PipelineElements[0] is CommandExpressionAst ce && ce.Redirections.Count == 0 => Unwrap(ce.Expression),
            CommandExpressionAst ce when ce.Redirections.Count == 0 => Unwrap(ce.Expression),
            ArrayExpressionAst ae when ae.SubExpression.Statements.Count == 1 => Unwrap(ae.SubExpression.Statements[0]),
            ParenExpressionAst pe => Unwrap(pe.Pipeline),
            _ => a,
        };

        /// <summary>A version written as a constant (6.2.0, '6.2.0', 6.2), or null.</summary>
        private static string VersionText(Ast value) => Unwrap(value) switch
        {
            StringConstantExpressionAst s => s.Value,
            ConstantExpressionAst c when c.Value is not bool => c.Extent.Text,
            _ => null,
        };

        /// <summary>A value that may not be a string, which the binder may then give to -FullyQualifiedName instead.</summary>
        private static bool MaybeSpecification(Ast value) =>
            Elements(value).Any(e => e is not StringConstantExpressionAst && e is not ExpandableStringExpressionAst);

        /// <summary>Adds the constant names in the value (a name, or an array); false when it has anything else too.</summary>
        private static bool TryStrings(Ast value, List<string> names)
        {
            var elements = Elements(value);
            names.AddRange(elements.OfType<StringConstantExpressionAst>().Select(e => e.Value));
            return elements.All(e => e is StringConstantExpressionAst);
        }

        /// <summary>
        /// The elements a value gives a parameter: those of an array (a, b), of @(...) with one or more statements (whose
        /// arrays it flattens), or the value itself.
        /// </summary>
        internal static List<Ast> Elements(Ast value)
        {
            var result = new List<Ast>();
            var unwrapped = Unwrap(value);
            var parts = unwrapped is ArrayExpressionAst ae ? ae.SubExpression.Statements.Select(Unwrap).ToList() : new List<Ast> { unwrapped };
            foreach (var part in parts)
            {
                if (part is ArrayLiteralAst a)
                {
                    result.AddRange(a.Elements.Select(Unwrap));
                }
                else
                {
                    result.Add(part);
                }
            }

            return result;
        }

        /// <summary>
        /// A command that's a statement of the script itself (alone, piped or assigned), so it always runs, in order. Only
        /// in a script without named blocks: begin runs before end wherever they are, and process runs once per input.
        /// </summary>
        internal static bool IsUnconditional(CommandAst command, ScriptBlockAst root)
        {
            Ast current = command.Parent;
            if (current is not PipelineAst)
            {
                return false;
            }

            while (current.Parent is AssignmentStatementAst assign && assign.Right == current)
            {
                current = assign;
            }

            return current.Parent is NamedBlockAst block && block.Parent == root && block.Unnamed;
        }
    }
}
