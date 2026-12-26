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
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>
    /// A built-in command whose arguments the validator reads: Import-Module, Install-Module, Update-Module and
    /// Install-PSResource (modules and versions), Set-Alias and New-Alias (alias names), and the commands that may write a
    /// variable (names and paths, for splats). Their parameters (names, aliases, switches, positions) are as in pwsh 7.4,
    /// 7.6 and 7.7 with PowerShellGet 2.2 and PSResourceGet 1.1 to 1.3, which all have the same ones (probed). Arguments
    /// are read with the same name rules as Az cmdlets' (ParameterResolver), so a switch never takes the next argument and
    /// an abbreviation means what it means to PowerShell.
    /// </summary>
    internal sealed class KnownCommand
    {
        private static readonly List<KnownCommand> s_all = new List<KnownCommand>
        {
            new KnownCommand(
                "Import-Module", "Microsoft.PowerShell.Core", new[] { "ipmo" }, shouldProcess: false, positions: new[] { "Name" },
                switches: "AsCustomObject DisableNameChecking Force Global NoClobber:NoOverwrite PassThru SkipEditionCheck UseWindowsPowerShell:UseWinPS",
                values: "Alias ArgumentList:Args Assembly CimNamespace CimResourceUri CimSession Cmdlet FullyQualifiedName Function MaximumVersion MinimumVersion:Version ModuleInfo Name Prefix PSSession RequiredVersion Scope Variable"),
            new KnownCommand(
                "Install-Module", "PowerShellGet", Array.Empty<string>(), shouldProcess: true, positions: new[] { "Name" },
                switches: "AcceptLicense AllowClobber AllowPrerelease Force PassThru SkipPublisherCheck",
                values: "Credential InputObject MaximumVersion MinimumVersion Name Proxy ProxyCredential Repository RequiredVersion Scope"),
            new KnownCommand(
                "Update-Module", "PowerShellGet", Array.Empty<string>(), shouldProcess: true, positions: new[] { "Name" },
                switches: "AcceptLicense AllowPrerelease Force PassThru",
                values: "Credential MaximumVersion Name Proxy ProxyCredential RequiredVersion Scope"),
            new KnownCommand(
                "Install-PSResource", "Microsoft.PowerShell.PSResourceGet", Array.Empty<string>(), shouldProcess: true, positions: new[] { "Name" },
                switches: "AcceptLicense AuthenticodeCheck NoClobber PassThru Prerelease:IsPrerelease Quiet Reinstall SkipDependencyCheck TrustRepository",
                values: "Credential InputObject:ParentResource Name Repository RequiredResource RequiredResourceFile Scope TemporaryPath Version"),
            new KnownCommand(
                "Set-Alias", "Microsoft.PowerShell.Utility", new[] { "sal" }, shouldProcess: true, positions: new[] { "Name", "Value" },
                switches: "Force PassThru",
                values: "Description Name Option Scope Value"),
            new KnownCommand(
                "New-Alias", "Microsoft.PowerShell.Utility", new[] { "nal" }, shouldProcess: true, positions: new[] { "Name", "Value" },
                switches: "Force PassThru",
                values: "Description Name Option Scope Value"),
        };

        /// <summary>
        /// Commands that may set, replace, clear or remove a variable: by name, or as an item on the variable: drive. Their
        /// parameters are as in pwsh 7.4, 7.6 and 7.7 (probed; Set-Variable's -Append is new in 7.6). Remove-Item's aliases
        /// include the Windows-only ones.
        /// </summary>
        private static readonly List<KnownCommand> s_variableWriters = new List<KnownCommand>
        {
            new KnownCommand(
                "Set-Variable", "Microsoft.PowerShell.Utility", new[] { "set", "sv" }, shouldProcess: true, positions: new[] { "Name", "Value" },
                switches: "Append Force PassThru",
                values: "Description Exclude Include Name Option Scope Value Visibility"),
            new KnownCommand(
                "New-Variable", "Microsoft.PowerShell.Utility", new[] { "nv" }, shouldProcess: true, positions: new[] { "Name", "Value" },
                switches: "Force PassThru",
                values: "Description Name Option Scope Value Visibility"),
            new KnownCommand(
                "Clear-Variable", "Microsoft.PowerShell.Utility", new[] { "clv" }, shouldProcess: true, positions: new[] { "Name" },
                switches: "Force PassThru",
                values: "Exclude Include Name Scope"),
            new KnownCommand(
                "Remove-Variable", "Microsoft.PowerShell.Utility", new[] { "rv" }, shouldProcess: true, positions: new[] { "Name" },
                switches: "Force",
                values: "Exclude Include Name Scope"),
            new KnownCommand(
                "Set-Item", "Microsoft.PowerShell.Management", new[] { "si" }, shouldProcess: true, positions: new[] { "Path", "Value" },
                switches: "Force PassThru",
                values: "Credential Exclude Filter Include LiteralPath:PSPath:LP Path Value"),
            new KnownCommand(
                "New-Item", "Microsoft.PowerShell.Management", new[] { "ni" }, shouldProcess: true, positions: new[] { "Path" },
                switches: "Force",
                values: "Credential ItemType:Type Name Path Value:Target"),
            new KnownCommand(
                "Clear-Item", "Microsoft.PowerShell.Management", new[] { "cli" }, shouldProcess: true, positions: new[] { "Path" },
                switches: "Force",
                values: "Credential Exclude Filter Include LiteralPath:PSPath:LP Path"),
            new KnownCommand(
                "Remove-Item", "Microsoft.PowerShell.Management", new[] { "del", "erase", "rd", "ri", "rm", "rmdir" }, shouldProcess: true, positions: new[] { "Path" },
                switches: "Force Recurse",
                values: "Credential Exclude Filter Include LiteralPath:PSPath:LP Path Stream"),
        };

        private readonly string _module;
        private readonly string[] _aliases;
        private readonly string[] _positions;
        private readonly ParameterResolver _resolver;

        private KnownCommand(string name, string module, string[] aliases, bool shouldProcess, string[] positions, string switches, string values)
        {
            Name = name;
            _module = module;
            _aliases = aliases;
            _positions = positions;
            var data = new CmdletData { Name = name, ShouldProcess = shouldProcess };
            foreach (var (list, type) in new[] { (switches, "System.Management.Automation.SwitchParameter"), (values, "System.Object") })
            {
                foreach (string spec in list.Split(' '))
                {
                    var parts = spec.Split(':');
                    data.Parameters.Add(new ParameterData { Name = parts[0], Type = type, Aliases = parts.Skip(1).ToArray() });
                }
            }

            _resolver = new ParameterResolver(data);
        }

        /// <summary>The command's name (not an alias).</summary>
        public string Name { get; }

        public bool IsImport => Name == "Import-Module";

        public bool DefinesAlias => Name == "Set-Alias" || Name == "New-Alias";

        /// <summary>Set-, New-, Clear- or Remove-Variable (rather than an item command).</summary>
        public bool IsVariableCommand => Name.EndsWith("-Variable", StringComparison.Ordinal);

        /// <summary>The command this is a call to, by name, alias or module-qualified name; null for any other.</summary>
        public static KnownCommand For(CommandAst command) => Find(s_all, command);

        /// <summary>A call to a command that may set, replace, clear or remove a variable (<see cref="s_variableWriters"/>); null for any other.</summary>
        public static KnownCommand VariableWriter(CommandAst command) => Find(s_variableWriters, command);

        private static KnownCommand Find(List<KnownCommand> commands, CommandAst command)
        {
            string written = command.GetCommandName();
            if (string.IsNullOrEmpty(written))
            {
                return null;
            }

            int slash = written.LastIndexOf('\\');
            string qualifier = slash > 0 ? written.Substring(0, slash) : null;
            string bare = slash >= 0 ? written.Substring(slash + 1) : written;
            return commands.FirstOrDefault(k => qualifier == null
                ? k.Name.Equals(bare, StringComparison.OrdinalIgnoreCase) || k._aliases.Contains(bare, StringComparer.OrdinalIgnoreCase)
                : k.Name.Equals(bare, StringComparison.OrdinalIgnoreCase) && k._module.Equals(qualifier, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The arguments by full parameter name (a switch without a value maps to null), with positional ones assigned as the
        /// binder does. Null when they can't be read exactly: a splat, a parameter the command doesn't have or an ambiguous
        /// abbreviation, a parameter given twice or without a value, more values than positions, or a positional
        /// hashtable (which the binder may give to a parameter of another set), except a variable writer's value.
        /// </summary>
        public Dictionary<string, Ast> Bind(CommandAst command) => Bind(command, out _);

        /// <summary>As <see cref="Bind(CommandAst)"/>, also giving the parameters that got positional values.</summary>
        public Dictionary<string, Ast> Bind(CommandAst command, out HashSet<string> fromPosition)
        {
            fromPosition = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var values = new Dictionary<string, Ast>(StringComparer.OrdinalIgnoreCase);
            var positional = new List<Ast>();
            var els = command.CommandElements.Where(e => !CommandChecker.IsEndOfParameters(e)).ToList();
            for (int i = 1; i < els.Count; i++)
            {
                var e = els[i];
                if (e is VariableExpressionAst { Splatted: true })
                {
                    return null;
                }

                if (e is not CommandParameterAst p)
                {
                    // A hashtable may bind to a parameter of another set (Import-Module's -FullyQualifiedName); for a
                    // variable writer it can only be the value.
                    if (e is HashtableAst && !s_variableWriters.Contains(this))
                    {
                        return null;
                    }

                    positional.Add(e);
                    continue;
                }

                string canonical = _resolver.Resolve(p.ParameterName, out _);
                if (canonical == null || values.ContainsKey(canonical))
                {
                    return null;
                }

                Ast value = p.Argument;
                if (value == null && !_resolver.IsSwitch(canonical))
                {
                    if (i + 1 >= els.Count || els[i + 1] is CommandParameterAst || els[i + 1] is VariableExpressionAst { Splatted: true })
                    {
                        return null;
                    }

                    value = els[++i];
                }

                values[canonical] = value;
            }

            int next = 0;
            foreach (string name in _positions)
            {
                if (next < positional.Count && !values.ContainsKey(name))
                {
                    values[name] = positional[next++];
                    fromPosition.Add(name);
                }
            }

            return next < positional.Count ? null : values;
        }
    }
}
