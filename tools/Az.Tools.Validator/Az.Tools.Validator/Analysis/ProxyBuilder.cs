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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Text;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.PowerShell;

namespace Microsoft.Azure.PowerShell.Tools.Validator
{
    /// <summary>
    /// Stands in for Az model types in the validator's proxy functions: like them, a string can't be converted to it,
    /// so a positional string doesn't bind to such a parameter. Not for other use.
    /// </summary>
    public sealed class AzModelPlaceholder
    {
        private AzModelPlaceholder()
        {
        }
    }
}

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>
    /// Builds a proxy function with a cmdlet's parameters, aliases and parameter sets, from metadata only. Names were
    /// checked against strict patterns when the metadata was loaded; set names and aliases are quoted. No
    /// SupportsPaging: the paging parameters are already in the metadata (G3).
    /// </summary>
    internal static class ProxyBuilder
    {
        private const string Opaque = "Microsoft.Azure.PowerShell.Tools.Validator.AzModelPlaceholder";
        private static readonly ConcurrentDictionary<string, string> s_types = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The proxy's type for a parameter: switch, a System type PowerShell resolves, or the opaque stand-in.</summary>
        /// <remarks>Runs on the worker thread, whose default runspace is the sandbox.</remarks>
        internal static string ProxyType(string typeName)
        {
            if (typeName == "System.Management.Automation.SwitchParameter")
            {
                return "switch";
            }

            return s_types.GetOrAdd(typeName, n =>
            {
                if (n.StartsWith("System.", StringComparison.Ordinal) && LanguagePrimitives.TryConvertTo(n, out Type t) && t != null)
                {
                    return ToStringCodeMethods.Type(PSObject.AsPSObject(t));
                }

                return n.EndsWith("[]", StringComparison.Ordinal) ? Opaque + "[]" : Opaque;
            });
        }

        /// <summary>
        /// A single-quoted PowerShell string. PowerShell ends single-quoted strings at any of ' and U+2018 to U+201B, and
        /// reads each of them doubled as one, so all are doubled. Names are also pattern-checked when loaded (G3).
        /// </summary>
        internal static string Quote(string s)
        {
            var sb = new StringBuilder(s.Length + 2).Append('\'');
            foreach (char c in s)
            {
                sb.Append(c);
                if (c == '\'' || (c >= '\u2018' && c <= '\u201B'))
                {
                    sb.Append(c);
                }
            }

            return sb.Append('\'').ToString();
        }

        internal static string Build(CmdletData c, bool unsafePaging = false)
        {
            var perParameter = new List<(string Set, SetEntry Entry)>[c.Parameters.Count];
            for (int i = 0; i < perParameter.Length; i++)
            {
                perParameter[i] = new List<(string, SetEntry)>();
            }

            foreach (var s in c.Sets)
            {
                foreach (var e in s.Entries)
                {
                    perParameter[e.Parameter].Add((s.Name, e));
                }
            }

            var binding = new List<string> { "PositionalBinding=$false" };
            if (!string.IsNullOrEmpty(c.DefaultSet))
            {
                binding.Add("DefaultParameterSetName=" + Quote(c.DefaultSet));
            }

            if (c.ShouldProcess)
            {
                binding.Add("SupportsShouldProcess=$true");
            }

            if (unsafePaging && c.Paging)
            {
                binding.Add("SupportsPaging=$true");
            }

            var sb = new StringBuilder();
            sb.Append("function global:").Append(c.Name).Append(" {\n    [CmdletBinding(").Append(string.Join(", ", binding)).Append(")]\n    param(\n");
            for (int i = 0; i < c.Parameters.Count; i++)
            {
                var p = c.Parameters[i];
                if (perParameter[i].Count == 0)
                {
                    sb.Append("        [Parameter()]\n");
                }

                foreach (var (set, e) in perParameter[i])
                {
                    var a = new List<string>();
                    if (set != SetData.AllSets)
                    {
                        a.Add("ParameterSetName=" + Quote(set));
                    }

                    if (e.Mandatory)
                    {
                        a.Add("Mandatory=$true");
                    }

                    if (e.Position >= 0)
                    {
                        a.Add("Position=" + e.Position);
                    }

                    if (e.FromPipeline)
                    {
                        a.Add("ValueFromPipeline=$true");
                    }

                    if (e.FromPipelineByPropertyName)
                    {
                        a.Add("ValueFromPipelineByPropertyName=$true");
                    }

                    if (e.FromRemainingArguments)
                    {
                        a.Add("ValueFromRemainingArguments=$true");
                    }

                    sb.Append("        [Parameter(").Append(string.Join(", ", a)).Append(")]\n");
                }

                if (p.Aliases.Length > 0)
                {
                    sb.Append("        [Alias(").Append(string.Join(", ", p.Aliases.Select(Quote))).Append(")]\n");
                }

                sb.Append("        [").Append(ProxyType(p.Type)).Append("] $").Append(p.Name);
                sb.Append(i < c.Parameters.Count - 1 ? ",\n" : "\n");
            }

            sb.Append("    )\n}\n");
            return sb.ToString();
        }
    }
}
