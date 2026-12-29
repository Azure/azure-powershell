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
using System.Globalization;
using System.Linq;
using System.Management.Automation.Language;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Parsing
{
    /// <summary>Reads a module manifest as data: the top-level hashtable's constant values only. Never evaluates it.</summary>
    internal static class ManifestReader
    {
        private static readonly string[] s_exportKeys = { "CmdletsToExport", "AliasesToExport", "FunctionsToExport" };
        private static readonly char[] s_wildcards = { '*', '?', '[' };

        internal sealed class Manifest
        {
            public string ModuleVersion;
            public HashSet<string> Exports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>Export entries with wildcards (<c>'Get-AzCarbon*'</c>), kept as written.</summary>
            public List<string> Patterns = new List<string>();

            /// <summary>
            /// The export lists can't be read exactly, so the module may export any name: a key is missing (PowerShell then
            /// exports everything of that kind), or holds a wildcard or anything but literal names, the default command
            /// prefix can't be read, or the manifest can't be read.
            /// </summary>
            public bool ExportsUnknown;
        }

        public static Manifest Read(string path)
        {
            var result = new Manifest();
            byte[] bytes;
            try
            {
                bytes = FileGate.ReadAllBytes(path);
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                result.ExportsUnknown = true;
                return result;
            }

            // Step 1 of G1 only (every candidate keyword blanked, nothing restored): a manifest is data, and this parse
            // runs on the caller's thread.
            string text = Neutralizer.BlankAll(InputDecoder.Decode(bytes, out _));
            var ast = Parser.ParseInput(text, out _, out _);
            if (Neutralizer.Tripwire(ast) || ast.Find(a => a is HashtableAst, false) is not HashtableAst table)
            {
                result.ExportsUnknown = true;
                return result;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string prefix = null;
            foreach (var pair in table.KeyValuePairs)
            {
                if (pair.Item1 is not StringConstantExpressionAst key)
                {
                    continue;
                }

                var value = Unwrap(pair.Item2);
                if (key.Value.Equals("ModuleVersion", StringComparison.OrdinalIgnoreCase))
                {
                    // PowerShell also takes a number (ModuleVersion = 2.1).
                    result.ModuleVersion = value switch
                    {
                        StringConstantExpressionAst v => v.Value,
                        ConstantExpressionAst n when n.Value is double or int or long or decimal => Convert.ToString(n.Value, CultureInfo.InvariantCulture),
                        _ => null,
                    };
                }
                else if (key.Value.Equals("DefaultCommandPrefix", StringComparison.OrdinalIgnoreCase))
                {
                    // Import-Module puts it before each exported command's noun (Get-NewOne becomes Get-AzNewOne).
                    prefix = (value as StringConstantExpressionAst)?.Value;
                    result.ExportsUnknown |= prefix == null;
                }
                else if (Array.Exists(s_exportKeys, k => k.Equals(key.Value, StringComparison.OrdinalIgnoreCase)))
                {
                    seen.Add(key.Value);
                    result.ExportsUnknown |= !AddNames(value, result);
                }
            }

            if (!string.IsNullOrEmpty(prefix))
            {
                result.Exports.UnionWith(result.Exports.Select(n => Prefixed(n, prefix)).ToList());
                result.Patterns.AddRange(result.Patterns.Select(p => Prefixed(p, prefix)).ToList());
            }

            result.ExportsUnknown |= seen.Count < s_exportKeys.Length;
            return result;
        }

        /// <summary>The name with the prefix before its noun, or the name itself when it has no verb.</summary>
        private static string Prefixed(string name, string prefix)
        {
            int dash = name.IndexOf('-');
            return dash > 0 ? name.Substring(0, dash + 1) + prefix + name.Substring(dash + 1) : name;
        }

        private static Ast Unwrap(Ast ast)
        {
            while (true)
            {
                switch (ast)
                {
                    case PipelineAst p when p.PipelineElements.Count == 1:
                        ast = p.PipelineElements[0];
                        break;
                    case CommandExpressionAst c:
                        ast = c.Expression;
                        break;
                    case ArrayExpressionAst a when a.SubExpression.Statements.Count == 1:
                        ast = a.SubExpression.Statements[0];
                        break;
                    case ParenExpressionAst pe:
                        ast = pe.Pipeline;
                        break;
                    default:
                        return ast;
                }
            }
        }

        /// <summary>
        /// Adds the names an export list gives, reading <c>@( )</c> statement by statement (<c>@('A'; 'B')</c> and one name
        /// per line count), and keeps entries with wildcards as patterns. False when the list isn't only literal names
        /// without wildcards.
        /// </summary>
        private static bool AddNames(Ast value, Manifest into)
        {
            switch (Unwrap(value))
            {
                case StringConstantExpressionAst s when s.Value.IndexOfAny(s_wildcards) < 0:
                    into.Exports.Add(s.Value);
                    return true;
                case StringConstantExpressionAst s:
                    into.Patterns.Add(s.Value);
                    return false;
                case ArrayLiteralAst list:
                    bool exact = true;
                    foreach (var e in list.Elements)
                    {
                        exact &= AddNames(e, into);
                    }

                    return exact;
                case ArrayExpressionAst array:
                    bool all = true;
                    foreach (var statement in array.SubExpression.Statements)
                    {
                        all &= AddNames(statement, into);
                    }

                    return all;
                default:
                    return false;
            }
        }
    }
}
