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
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>
    /// Resolves a written parameter name the way PowerShell's runtime binder does: an exact name or alias, else a
    /// unique prefix (preferring the cmdlet's own parameter over common ones), among static parameters including common
    /// ones; only if nothing matches, the same among dynamic parameters. StaticParameterBinder doesn't apply the
    /// static-first rule, so the validator resolves names itself and binds full names.
    /// </summary>
    internal sealed class ParameterResolver
    {
        internal static readonly string[] CommonParameters =
        {
            "Verbose", "Debug", "ErrorAction", "WarningAction", "InformationAction", "ProgressAction", "ErrorVariable",
            "WarningVariable", "InformationVariable", "OutVariable", "OutBuffer", "PipelineVariable",
        };

        private static readonly Dictionary<string, string[]> s_commonAliases = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Verbose"] = new[] { "vb" }, ["Debug"] = new[] { "db" }, ["ErrorAction"] = new[] { "ea" }, ["WarningAction"] = new[] { "wa" },
            ["InformationAction"] = new[] { "infa" }, ["ProgressAction"] = new[] { "proga" }, ["ErrorVariable"] = new[] { "ev" },
            ["WarningVariable"] = new[] { "wv" }, ["InformationVariable"] = new[] { "iv" }, ["OutVariable"] = new[] { "ov" },
            ["OutBuffer"] = new[] { "ob" }, ["PipelineVariable"] = new[] { "pv" }, ["WhatIf"] = new[] { "wi" }, ["Confirm"] = new[] { "cf" },
        };

        private readonly List<(string Parameter, string Name, bool Dynamic)> _entries = new List<(string, string, bool)>();
        private readonly HashSet<string> _common = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public ParameterResolver(CmdletData cmdlet)
        {
            Cmdlet = cmdlet;
            foreach (var p in cmdlet.Parameters)
            {
                _entries.Add((p.Name, p.Name, p.Dynamic));
                foreach (var a in p.Aliases)
                {
                    _entries.Add((p.Name, a, p.Dynamic));
                }
            }

            var common = CommonParameters.AsEnumerable();
            if (cmdlet.ShouldProcess)
            {
                common = common.Concat(new[] { "WhatIf", "Confirm" });
            }

            foreach (var c in common)
            {
                if (cmdlet.Find(c) != null)
                {
                    continue;
                }

                _common.Add(c);
                _entries.Add((c, c, false));
                foreach (var a in s_commonAliases[c])
                {
                    _entries.Add((c, a, false));
                }
            }
        }

        public CmdletData Cmdlet { get; }

        public bool IsCommon(string canonical) => _common.Contains(canonical);

        public bool IsSwitch(string canonical) =>
            canonical.Equals("Verbose", StringComparison.OrdinalIgnoreCase) || canonical.Equals("Debug", StringComparison.OrdinalIgnoreCase)
            || canonical.Equals("WhatIf", StringComparison.OrdinalIgnoreCase) || canonical.Equals("Confirm", StringComparison.OrdinalIgnoreCase)
            || (Cmdlet.Find(canonical)?.IsSwitch ?? false);

        /// <summary>The canonical name, or null with the candidates when ambiguous, or null and empty when unknown.</summary>
        /// <remarks>
        /// As PowerShell's binder (MergedCommandParameterMetadata.GetMatchingParameter): an exact name or alias wins; a
        /// prefix matching several parameters binds the cmdlet's own parameter when exactly one of the matches is one
        /// (the rest being common or ShouldProcess parameters), so <c>-De</c> is <c>-DefaultProfile</c>, not
        /// <c>-Debug</c>. Dynamic parameters are only considered when nothing static or common matches (they're bound in
        /// a second pass), so a dynamic parameter never wins over a common one. Probed on pwsh 7.6.10.
        /// </remarks>
        public string Resolve(string written, out IReadOnlyList<string> ambiguous)
        {
            ambiguous = Array.Empty<string>();
            foreach (bool dynamic in new[] { false, true })
            {
                var candidates = _entries.Where(e => e.Dynamic == dynamic).ToList();
                var exact = candidates.FirstOrDefault(e => e.Name.Equals(written, StringComparison.OrdinalIgnoreCase));
                if (exact.Parameter != null)
                {
                    return exact.Parameter;
                }

                var prefix = candidates.Where(e => e.Name.StartsWith(written, StringComparison.OrdinalIgnoreCase))
                    .Select(e => e.Parameter).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (prefix.Count == 1)
                {
                    return prefix[0];
                }

                if (prefix.Count > 1)
                {
                    var own = prefix.Where(p => !_common.Contains(p)).ToList();
                    if (own.Count == 1)
                    {
                        return own[0];
                    }

                    ambiguous = prefix.OrderBy(x => x, StringComparer.Ordinal).ToList();
                    return null;
                }
            }

            return null;
        }

        /// <summary>Every parameter name and alias (for suggestions).</summary>
        public IEnumerable<(string Parameter, string Name)> Names => _entries.Select(e => (e.Parameter, e.Name));
    }
}
