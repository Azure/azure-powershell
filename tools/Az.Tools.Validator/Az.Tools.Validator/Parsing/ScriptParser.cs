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

using System.Collections.Generic;
using System.Linq;
using System.Management.Automation.Language;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Parsing
{
    /// <summary>A bare <c>&lt;placeholder&gt;</c> rewritten to a quoted string of the same length.</summary>
    internal sealed class Rewrite
    {
        public int Offset;
        public int Length;
        public string Original;
        public int Line;
        public int Column;
    }

    internal sealed class ParsedInput
    {
        public string Text;
        public ScriptBlockAst Ast;
        public Token[] Tokens;
        public ParseError[] Errors;
        public List<Neutralizer.Hit> Hits = new List<Neutralizer.Hit>();
        public List<Rewrite> Rewrites = new List<Rewrite>();

        /// <summary>A side-effecting construct reached a parse, or a G1 check failed: the parse results can't be trusted.</summary>
        public bool Tripwire;

        /// <summary>
        /// A construct whose extent couldn't be found exactly: the input is unchecked (ConfigurationNotChecked or
        /// UsingStatementNotChecked).
        /// </summary>
        public Neutralizer.Hit UncheckedConstruct;

        public bool InHit(int offset) => Hits.Any(h => offset >= h.Offset && offset < h.End);

        public Rewrite RewriteAt(int offset) => Rewrites.FirstOrDefault(r => r.Offset == offset);

        private bool? _defaults;

        /// <summary>
        /// The script uses $PSDefaultParameterValues (in any scope), which can supply parameters that aren't written, or
        /// names it in a string (Set-Variable PSDefaultParameterValues, variable:PSDefaultParameterValues, ...).
        /// </summary>
        public bool UsesDefaultParameterValues => _defaults ??= Ast?.Find(
            a => (a is VariableExpressionAst v && IsDefaults(Analysis.Splats.BareName(v.VariablePath)))
                || (a is StringConstantExpressionAst s && IsDefaults(s.Value.Substring(s.Value.LastIndexOf(':') + 1).Trim('\\', '/'))),
            true) != null;

        private static bool IsDefaults(string name) => name.Trim().Equals("PSDefaultParameterValues", System.StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Parses script text safely, on the caller's worker thread (whose default runspace is the isolated one). Every
    /// text given to PowerShell's parser goes through G1 neutralization first, including each text the bare-placeholder
    /// rewrite produces: a rewritten quote can move string boundaries, so the whole procedure runs again on it.
    /// </summary>
    internal static class ScriptParser
    {
        public static ParsedInput Parse(string text, bool neutralize = true)
        {
            var result = new ParsedInput();
            string source = text;
            for (int round = 0; round < 4; round++)
            {
                var n = neutralize ? Neutralizer.Neutralize(source) : Neutralizer.ParseOnly(source);
                result.Text = n.Text;
                result.Ast = n.Ast;
                result.Tokens = n.Tokens;
                result.Errors = n.Errors;
                result.Hits = n.Hits;
                result.UncheckedConstruct = n.Unchecked;
                if (n.Unsafe)
                {
                    result.Tripwire = true;
                    break;
                }

                var candidates = new SortedSet<int>();
                foreach (var e in n.Errors)
                {
                    if (e.ErrorId == "RedirectionNotSupported" && e.Extent.Text == "<")
                    {
                        candidates.Add(e.Extent.StartOffset);
                    }
                }

                // After '=', '<x>' parses as a command named '<' with no error.
                foreach (CommandAst c in n.Ast.FindAll(a => a is CommandAst, true))
                {
                    if (c.GetCommandName() == "<")
                    {
                        candidates.Add(c.Extent.StartOffset);
                    }
                }

                // The rewrite works on the source text, not the neutralized one, and the next round neutralizes it again.
                char[] buffer = null;
                foreach (int offset in candidates)
                {
                    if (result.RewriteAt(offset) == null && TryRewrite(source, offset, ref buffer, out var rewrite))
                    {
                        result.Rewrites.Add(rewrite);
                    }
                }

                if (buffer == null)
                {
                    break;
                }

                source = new string(buffer);
            }

            foreach (var r in result.Rewrites)
            {
                (r.Line, r.Column) = Position(text, r.Offset);
            }

            return result;
        }

        /// <summary>
        /// From '&lt;' to the matching '&gt;' on the same line: quote it with ' (or " if the text contains '). Refused when
        /// quoting is unsafe: both quote kinds, a trailing backtick, $ or a backtick inside double quotes, no '&gt;' on the
        /// line, or something other than a separator after it.
        /// </summary>
        private static bool TryRewrite(string text, int offset, ref char[] buffer, out Rewrite rewrite)
        {
            rewrite = null;
            if (offset >= text.Length || text[offset] != '<')
            {
                return false;
            }

            int end = offset + 1;
            while (end < text.Length && text[end] != '>' && text[end] != '<' && text[end] != '\n' && text[end] != '\r')
            {
                end++;
            }

            if (end >= text.Length || text[end] != '>' || end == offset + 1 || end - offset > 128)
            {
                return false;
            }

            if (end + 1 < text.Length && !IsSeparator(text[end + 1]))
            {
                return false;
            }

            string inner = text.Substring(offset + 1, end - offset - 1);
            bool single = inner.Contains('\'');
            bool dbl = inner.Contains('"');
            if ((single && dbl) || inner.EndsWith("`") || (single && (inner.Contains('$') || inner.Contains('`'))))
            {
                return false;
            }

            char quote = single ? '"' : '\'';
            buffer ??= text.ToCharArray();
            buffer[offset] = quote;
            buffer[end] = quote;
            rewrite = new Rewrite { Offset = offset, Length = end - offset + 1, Original = "<" + inner + ">" };
            return true;
        }

        private static bool IsSeparator(char c) =>
            char.IsWhiteSpace(c) || c == ';' || c == ')' || c == '}' || c == '|' || c == ',';

        public static (int Line, int Column) Position(string text, int offset)
        {
            int line = 1, column = 1;
            for (int i = 0; i < offset && i < text.Length; i++)
            {
                if (text[i] == '\n' || (text[i] == '\r' && (i + 1 >= text.Length || text[i + 1] != '\n')))
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }

            return (line, column);
        }
    }
}
