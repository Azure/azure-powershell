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

namespace Microsoft.Azure.PowerShell.Tools.Validator.Parsing
{
    /// <summary>
    /// G1. Keeps PowerShell's parser from acting on the constructs whose parsing has side effects: <c>using module</c>
    /// and <c>using assembly</c> (module discovery and file checks) and <c>configuration</c> (DSC keyword and resource
    /// loading). It never decides by itself what is a comment, a string or code; PowerShell's own parse does:
    /// <list type="number">
    /// <item>Find every candidate: <c>using</c> followed by <c>module</c> or <c>assembly</c> on the same line, and every
    /// <c>configuration</c> in a keyword position, whatever follows. Mask only their keyword letters (x's, never quotes
    /// or names, so no comment or string boundary can move) and parse that text: with no keyword left, it can't have
    /// side effects.</item>
    /// <item>Restore a candidate only if that parse puts it where PowerShell never reads a keyword: a comment (but not a
    /// #requires comment, whose text PowerShell parses again), a string's literal text (not an expression nested in an
    /// expandable string), a bare word that is a command argument, a later pipeline element's command name or a
    /// hashtable key followed by =, a member's name, or the rest of a longer token. Everything else is blanked.</item>
    /// <item>For each blanked one, also blank a configuration's name, or a using statement's bare item, so no word is left
    /// to read as a command (in a #requires comment, only the keyword). A blanked configuration that isn't followed by a
    /// simple name and a body makes the input unchecked.</item>
    /// </list>
    /// The result is checked before it is parsed: its candidates must be exactly the restored ones, and with those masked
    /// again, a parse must still put each in such a place. The masked and restored texts differ only in letters inside
    /// those tokens, which don't move where any token ends, so the result's parse can't see a keyword either. Every parse
    /// is checked for a surviving construct (the tripwire). The text keeps its length and line breaks, so line and column
    /// stay exact.
    /// </summary>
    internal static class Neutralizer
    {
        internal sealed class Hit
        {
            public int Offset;
            public int End;
            public string Kind;

            /// <summary>
            /// For a blanked <c>using module</c> statement: the module it names, read from the tokens (a bare or quoted
            /// name or path, or a constant ModuleName in a <c>@{…}</c> specification); empty when it can't be read. Null for
            /// other hits.
            /// </summary>
            public string Module;
        }

        internal sealed class Result
        {
            /// <summary>The text that was parsed last, and its parse.</summary>
            public string Text;
            public ScriptBlockAst Ast;
            public Token[] Tokens;
            public ParseError[] Errors;

            /// <summary>The constructs that were blanked.</summary>
            public List<Hit> Hits = new List<Hit>();

            /// <summary>
            /// A blanked construct whose extent couldn't be found exactly (a configuration without a simple name and body,
            /// or a using statement whose item isn't a name, path or hashtable): the input can't be checked.
            /// </summary>
            public Hit Unchecked;

            /// <summary>A parse saw a side-effecting construct, or a check failed: nothing parsed can be trusted.</summary>
            public bool Unsafe;
        }

        private sealed class Candidate
        {
            public int Start;
            public string Kind;
            public List<(int Start, int End)> Keyword = new List<(int Start, int End)>();
            public bool Restore;
        }

        /// <summary>Steps 1 to 3, the checks, and the parse of the result. Runs on the sandbox's worker thread.</summary>
        public static Result Neutralize(string text)
        {
            var candidates = Find(text);
            if (candidates.Count == 0)
            {
                return ParseOnly(text);
            }

            var result = new Result();

            // 1. Every candidate's keyword letters masked (x's: no keyword is left, but a word stays where one was, so
            // the parse still shows whether it's a command, an argument or a hashtable key).
            var first = Parse(Mask(text, candidates.SelectMany(c => c.Keyword)), out var firstTokens, out _);
            result.Unsafe |= Tripwire(first);
            var tokens = Flatten(firstTokens);

            // 2. Restore only what PowerShell puts in a comment, a string's literal text, a command argument or a hashtable key.
            foreach (var c in candidates)
            {
                c.Restore = c.Keyword.All(k => IsInert(first, tokens, k));
            }

            // 3. Blank the rest, with their names and bare items.
            char[] chars = text.ToCharArray();
            foreach (var c in candidates.Where(c => !c.Restore))
            {
                foreach (var k in c.Keyword)
                {
                    BlankRange(chars, k.Start, k.End);
                }

                var hit = new Hit { Offset = c.Start, End = c.Keyword.Max(k => k.End), Kind = c.Kind };
                if (tokens.Any(t => t.Kind == TokenKind.Comment && Contains(t.Extent, c.Start)))
                {
                    // In a #requires comment, which PowerShell parses again: the keyword is blanked there, and nothing
                    // past the comment is touched. (Such a #requires is a parse error to PowerShell anyway.)
                }
                else if (c.Kind == "configuration")
                {
                    var name = Next(tokens, hit.End, acrossLines: true);
                    var body = name == null ? null : Next(tokens, name.Extent.EndOffset, acrossLines: true);
                    if (IsSimpleName(name) && body?.Kind == TokenKind.LCurly)
                    {
                        BlankRange(chars, name.Extent.StartOffset, name.Extent.EndOffset);
                        hit.End = name.Extent.EndOffset;
                    }
                    else
                    {
                        result.Unchecked ??= hit;
                    }
                }
                else
                {
                    // The item, blanked whole: a bare or quoted name or path, or a module specification hashtable. If its
                    // end can't be found exactly, the input can't be checked.
                    var item = Next(tokens, hit.End, acrossLines: false);
                    int end = ItemEnd(tokens, item);
                    if (end < 0)
                    {
                        result.Unchecked ??= hit;
                    }
                    else
                    {
                        BlankRange(chars, item.Extent.StartOffset, end);
                        hit.End = end;
                        if (c.Kind == "using module")
                        {
                            hit.Module = ModuleName(tokens, item, end);
                        }

                        // ';' separators after it go too (on its line or later ones): left alone, they're empty statements
                        // before a param block.
                        for (var semicolon = Next(tokens, end, acrossLines: true); semicolon?.Kind == TokenKind.Semi; semicolon = Next(tokens, semicolon.Extent.EndOffset, acrossLines: true))
                        {
                            BlankRange(chars, semicolon.Extent.StartOffset, semicolon.Extent.EndOffset);
                            hit.End = semicolon.Extent.EndOffset;
                        }
                    }
                }

                result.Hits.Add(hit);
            }

            string final = new string(chars);
            var restored = candidates.Where(c => c.Restore && c.Keyword.All(k => string.CompareOrdinal(final, k.Start, text, k.Start, k.End - k.Start) == 0)).ToList();

            // The checks: the result's candidates are exactly the restored ones, and they're still in comments or strings.
            if (!Find(final).Select(c => c.Start).SequenceEqual(restored.Select(c => c.Start)))
            {
                return Fail(result, first);
            }

            if (restored.Count > 0 && !string.Equals(final, text, StringComparison.Ordinal))
            {
                var check = Parse(Mask(final, restored.SelectMany(c => c.Keyword)), out var checkTokens, out _);
                result.Unsafe |= Tripwire(check);
                var flat = Flatten(checkTokens);
                if (!restored.All(c => c.Keyword.All(k => IsInert(check, flat, k))))
                {
                    return Fail(result, check);
                }
            }

            result.Text = final;
            result.Ast = Parse(final, out result.Tokens, out result.Errors);
            result.Unsafe |= Tripwire(result.Ast);
            return result;
        }

        /// <summary>A parse with no neutralization: only for tests of the tripwire.</summary>
        public static Result ParseOnly(string text)
        {
            var result = new Result { Text = text };
            result.Ast = Parse(text, out result.Tokens, out result.Errors);
            result.Unsafe = Tripwire(result.Ast);
            return result;
        }

        /// <summary>Step 1 only: every candidate's keyword letters blanked, for data files such as module manifests.</summary>
        public static string BlankAll(string text) => Blank(text, Find(text).SelectMany(c => c.Keyword));

        /// <summary>A side-effecting construct in a parse.</summary>
        public static bool Tripwire(Ast ast) =>
            ast.Find(
                a => (a is UsingStatementAst u && (u.UsingStatementKind == UsingStatementKind.Module || u.UsingStatementKind == UsingStatementKind.Assembly))
                    || a is ConfigurationDefinitionAst,
                true) != null;

        private static Result Fail(Result result, ScriptBlockAst ast)
        {
            result.Unsafe = true;
            result.Ast = ast;
            result.Tokens = Array.Empty<Token>();
            result.Errors = Array.Empty<ParseError>();
            return result;
        }

        private static ScriptBlockAst Parse(string text, out Token[] tokens, out ParseError[] errors)
        {
            ParseObserver?.Invoke(text);
            var ast = Parser.ParseInput(text, out tokens, out errors);
            ParsedObserver?.Invoke(text, ast, errors);
            return ast;
        }

        /// <summary>Test hook: sees every text this class gives PowerShell's parser.</summary>
        internal static Action<string> ParseObserver;

        /// <summary>Test hook: sees what PowerShell's parser returned for each of those texts.</summary>
        internal static Action<string, ScriptBlockAst, ParseError[]> ParsedObserver;

        private static List<Candidate> Find(string text)
        {
            var list = new List<Candidate>();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != 'u' && c != 'U' && c != 'c' && c != 'C' && c < 128)
                {
                    continue;
                }

                if (IsKeywordAt(text, i, "using"))
                {
                    // PowerShell builds a using statement only with its kind and item on the same line (probed on 7.6.10).
                    int j = SkipSeparators(text, i + 5);
                    string kind = ReadWord(text, j);
                    int item = SkipSeparators(text, j + kind.Length);
                    bool hasItem = item < text.Length && text[item] != '\r' && text[item] != '\n' && text[item] != '#' && text[item] != ';' && text[item] != '}' && text[item] != ')';
                    if (hasItem && (kind.Equals("module", StringComparison.OrdinalIgnoreCase) || kind.Equals("assembly", StringComparison.OrdinalIgnoreCase)))
                    {
                        var candidate = new Candidate { Start = i, Kind = "using " + kind.ToLowerInvariant() };
                        candidate.Keyword.Add((i, i + 5));
                        candidate.Keyword.Add((j, j + kind.Length));
                        list.Add(candidate);
                        i = j + kind.Length - 1;
                    }
                }
                else if (IsKeywordAt(text, i, "configuration"))
                {
                    var candidate = new Candidate { Start = i, Kind = "configuration" };
                    candidate.Keyword.Add((i, i + 13));
                    list.Add(candidate);
                    i += 12;
                }
            }

            return list;
        }

        /// <summary>
        /// A place where PowerShell never reads a keyword: a comment, except a #requires comment, whose text PowerShell
        /// parses again (any line comment starting with #requires, in any case and even without a space after it, at any
        /// position on the line); a string's literal text (not an expression nested in an expandable string); a bare word
        /// that is a command's argument, a hashtable key followed by =, or the name of a command after the first in a
        /// pipeline; a member's name; or the rest of a longer token ($env:configuration, --configuration).
        /// (Probed on 7.6.10: none of these gives a configuration or a using statement.)
        /// </summary>
        private static bool IsInert(ScriptBlockAst ast, List<Token> tokens, (int Start, int End) keyword) =>
            IsInert(ast, tokens, keyword.Start, keyword.Start) && IsInert(ast, tokens, keyword.Start, keyword.End - 1);

        private static bool IsInert(ScriptBlockAst ast, List<Token> tokens, int start, int offset)
        {
            var comment = tokens.FirstOrDefault(t => t.Kind == TokenKind.Comment && Contains(t.Extent, offset));
            if (comment != null)
            {
                return !comment.Text.StartsWith("#requires", StringComparison.OrdinalIgnoreCase);
            }

            if (tokens.Any(t => IsWordToken(t) && t.Extent.StartOffset < start && Contains(t.Extent, offset)))
            {
                return true;
            }

            Ast innermost = null;
            foreach (var a in ast.FindAll(a => a is StringConstantExpressionAst || a is ExpandableStringExpressionAst, true))
            {
                if (Contains(a.Extent, offset) && (innermost == null || a.Extent.EndOffset - a.Extent.StartOffset < innermost.Extent.EndOffset - innermost.Extent.StartOffset))
                {
                    innermost = a;
                }
            }

            switch (innermost)
            {
                case StringConstantExpressionAst s when s.StringConstantType != StringConstantType.BareWord:
                    return true;
                case StringConstantExpressionAst word:
                    return (word.Parent is CommandAst command
                            && (command.CommandElements.IndexOf(word) > 0 || (command.Parent is PipelineAst pipeline && pipeline.PipelineElements.IndexOf(command) > 0)))
                        || word.Parent is CommandParameterAst
                        || (word.Parent is MemberExpressionAst member && member.Member == word)
                        || (word.Parent is HashtableAst table && table.KeyValuePairs.Any(kv => kv.Item1 == word)
                            && Next(tokens, word.Extent.EndOffset, acrossLines: false)?.Kind == TokenKind.Equals);
                case ExpandableStringExpressionAst e:
                    return !e.NestedExpressions.Any(n => Contains(n.Extent, offset));
                default:
                    return false;
            }
        }

        /// <summary>
        /// A token that is one word or variable, so a keyword can't start inside it. Not a word with nested code (a$(...)).
        /// </summary>
        private static bool IsWordToken(Token t) =>
            t.Kind == TokenKind.Variable || t.Kind == TokenKind.SplattedVariable || t.Kind == TokenKind.Parameter || t.Kind == TokenKind.Label
            || (t.Kind == TokenKind.Generic && t is not StringExpandableToken) || t.Kind == TokenKind.Identifier;

        private static bool Contains(IScriptExtent extent, int offset) => offset >= extent.StartOffset && offset < extent.EndOffset;

        /// <summary>All tokens, including those nested in expandable strings, in source order.</summary>
        private static List<Token> Flatten(IEnumerable<Token> tokens)
        {
            var list = new List<Token>();
            void Add(IEnumerable<Token> ts)
            {
                foreach (var t in ts)
                {
                    list.Add(t);
                    if (t is StringExpandableToken s && s.NestedTokens != null)
                    {
                        Add(s.NestedTokens);
                    }
                }
            }

            Add(tokens);
            return list.OrderBy(t => t.Extent.StartOffset).ToList();
        }

        /// <summary>The next token from <paramref name="offset"/>, past comments and line continuations (and line breaks).</summary>
        private static Token Next(List<Token> tokens, int offset, bool acrossLines)
        {
            foreach (var t in tokens)
            {
                if (t.Extent.StartOffset < offset || t.Kind == TokenKind.Comment || t.Kind == TokenKind.LineContinuation)
                {
                    continue;
                }

                if (t.Kind == TokenKind.NewLine)
                {
                    if (acrossLines)
                    {
                        continue;
                    }

                    return null;
                }

                return t;
            }

            return null;
        }

        private static bool IsSimpleName(Token t) =>
            t != null && (t.Kind == TokenKind.Identifier || t.Kind == TokenKind.Generic || t.Kind == TokenKind.StringLiteral || t.Kind == TokenKind.StringExpandable);

        /// <summary>
        /// Where a using statement's item ends: after a bare or quoted name or path, or after the brace that closes a
        /// <c>@{…}</c> module specification. -1 for anything else, or when the closing brace isn't found.
        /// </summary>
        private static int ItemEnd(List<Token> tokens, Token item)
        {
            if (item == null)
            {
                return -1;
            }

            switch (item.Kind)
            {
                case TokenKind.Generic:
                case TokenKind.Identifier:
                case TokenKind.StringLiteral:
                case TokenKind.StringExpandable:
                case TokenKind.HereStringLiteral:
                case TokenKind.HereStringExpandable:
                    return item.Extent.EndOffset;
                case TokenKind.AtCurly:
                    int depth = 0;
                    foreach (var t in tokens.Where(t => t.Extent.StartOffset >= item.Extent.StartOffset))
                    {
                        if (t.Kind == TokenKind.AtCurly || t.Kind == TokenKind.LCurly)
                        {
                            depth++;
                        }
                        else if (t.Kind == TokenKind.RCurly && --depth == 0)
                        {
                            return t.Extent.EndOffset;
                        }
                    }

                    return -1;
                default:
                    return -1;
            }
        }

        /// <summary>
        /// The module a using statement's item names, from the tokens of the masked parse (nothing is parsed again): a bare
        /// or quoted name or path, or the constant ModuleName of a <c>@{…}</c> specification. Empty when it can't be read
        /// (a variable in it, or no constant ModuleName).
        /// </summary>
        private static string ModuleName(List<Token> tokens, Token item, int end)
        {
            static string Constant(Token t) => t switch
            {
                StringExpandableToken e when e.NestedTokens != null && e.NestedTokens.Count > 0 => null,
                StringToken s => s.Value,
                _ when t?.Kind == TokenKind.Identifier => t.Text,
                _ => null,
            };

            if (item.Kind != TokenKind.AtCurly)
            {
                return Constant(item) ?? string.Empty;
            }

            var inner = tokens.Where(t => t.Extent.StartOffset > item.Extent.StartOffset && t.Extent.EndOffset <= end && t.Kind != TokenKind.NewLine).ToList();
            int depth = 1;
            for (int i = 0; i + 2 < inner.Count; i++)
            {
                var t = inner[i];
                if (t.Kind == TokenKind.AtCurly || t.Kind == TokenKind.LCurly)
                {
                    depth++;
                }
                else if (t.Kind == TokenKind.RCurly)
                {
                    depth--;
                }
                else if (depth == 1 && string.Equals(Constant(t), "ModuleName", StringComparison.OrdinalIgnoreCase) && inner[i + 1].Kind == TokenKind.Equals
                    && inner[i + 2].Kind != TokenKind.Generic && inner[i + 2].Kind != TokenKind.Identifier && Constant(inner[i + 2]) is string name
                    && (i + 3 >= inner.Count || inner[i + 3].Kind == TokenKind.Semi || inner[i + 3].Kind == TokenKind.RCurly
                        || inner[i + 3].Extent.StartLineNumber > inner[i + 2].Extent.EndLineNumber))
                {
                    return name;
                }
            }

            return string.Empty;
        }

        private static string Blank(string text, IEnumerable<(int Start, int End)> ranges)
        {
            char[] chars = text.ToCharArray();
            foreach (var (start, end) in ranges)
            {
                BlankRange(chars, start, end);
            }

            return new string(chars);
        }

        /// <summary>Keyword letters replaced by x's: same length, no keyword, and still one word.</summary>
        private static string Mask(string text, IEnumerable<(int Start, int End)> ranges)
        {
            char[] chars = text.ToCharArray();
            foreach (var (start, end) in ranges)
            {
                for (int x = start; x < end; x++)
                {
                    chars[x] = 'x';
                }
            }

            return new string(chars);
        }

        private static void BlankRange(char[] chars, int start, int end)
        {
            for (int x = start; x < end; x++)
            {
                if (chars[x] != '\r' && chars[x] != '\n')
                {
                    chars[x] = ' ';
                }
            }
        }

        private static bool IsKeywordAt(string text, int i, string word)
        {
            if (i + word.Length > text.Length || string.Compare(text, i, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return false;
            }

            if (i > 0 && IsExcludedBefore(text, i - 1))
            {
                return false;
            }

            int end = i + word.Length;
            return end == text.Length || !IsWordChar(text[end]);
        }

        // After these the word can't be a keyword: part of a longer word, a parameter (-using, with any dash PowerShell
        // accepts) or a member access. A second dot or dash can end an operator (.. or --), a colon can be the ternary's,
        // and a $ can end a variable of its own ($$), so after those the word is a candidate and the parse decides.
        private static bool IsExcludedBefore(string text, int i)
        {
            char c = text[i];
            return IsWordChar(c)
                || (c == '.' && (i == 0 || text[i - 1] != '.'))
                || (IsDash(c) && (i == 0 || !IsDash(text[i - 1])));
        }

        private static bool IsDash(char c) => c == '-' || c == '\u2013' || c == '\u2014' || c == '\u2015';

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

        /// <summary>
        /// Skips whitespace, block comments, backtick line continuations on the same line, and a backtick before other
        /// whitespace (a space or tab), which PowerShell's tokenizer also skips as whitespace.
        /// </summary>
        private static int SkipSeparators(string text, int j)
        {
            while (j < text.Length)
            {
                char c = text[j];
                if (c == '\r' || c == '\n')
                {
                    break;
                }

                if (char.IsWhiteSpace(c))
                {
                    j++;
                    continue;
                }

                if (c == '`' && j + 1 < text.Length && (text[j + 1] == '\n' || text[j + 1] == '\r'))
                {
                    j += text[j + 1] == '\r' && j + 2 < text.Length && text[j + 2] == '\n' ? 3 : 2;
                    continue;
                }

                if (c == '`' && j + 1 < text.Length && char.IsWhiteSpace(text[j + 1]))
                {
                    j++;
                    continue;
                }

                if (c == '<' && j + 1 < text.Length && text[j + 1] == '#')
                {
                    int end = text.IndexOf("#>", j + 2, StringComparison.Ordinal);
                    j = end < 0 ? text.Length : end + 2;
                    continue;
                }

                break;
            }

            return j;
        }

        private static string ReadWord(string text, int j)
        {
            int k = j;
            while (k < text.Length && IsWordChar(text[k]))
            {
                k++;
            }

            return text.Substring(j, k - j);
        }
    }
}
