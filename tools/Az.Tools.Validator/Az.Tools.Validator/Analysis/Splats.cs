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
using System.Management.Automation;
using System.Management.Automation.Language;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    internal sealed class SplatEntry
    {
        public string Key;

        /// <summary>
        /// The value: a statement from the hashtable, or an expression from <c>.Add()</c> or an assignment; null when a
        /// later assignment may or may not replace it.
        /// </summary>
        public Ast Value;

        /// <summary>The key is only added in some cases (inside an <c>if</c>, a loop or a script block).</summary>
        public bool Conditional;
    }

    /// <summary>
    /// Resolves <c>@name</c> when <c>$name</c> is assigned exactly one literal hashtable in the same scope, in a
    /// block that encloses the call and before it, plus keys added before the call (<c>$p.Key = …</c>,
    /// <c>$p['Key'] = …</c>, <c>$p.Add('Key', …)</c>). Keys added in a block that doesn't enclose the call (an
    /// <c>if</c>, a loop) are conditional: they may or may not be there. Anything else is unresolved.
    /// </summary>
    internal static class Splats
    {
        private static readonly HashSet<string> s_automatic = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "PSBoundParameters", "args", "input", "this", "_", "PSItem", "MyInvocation",
        };

        /// <summary>The keys and values in assignment order, or null when the splat can't be resolved.</summary>
        public static List<SplatEntry> Resolve(CommandAst command, VariableExpressionAst splat)
        {
            var path = splat.VariablePath;
            if (!path.IsUnqualified || s_automatic.Contains(path.UserPath))
            {
                return null;
            }

            string name = path.UserPath;
            Ast scope = Scope(command);
            bool IsTarget(Ast a) => a is VariableExpressionAst v && v.VariablePath.IsUnqualified && v.VariablePath.UserPath.Equals(name, StringComparison.OrdinalIgnoreCase);

            if (scope.Find(a => (a is ParameterAst pa && IsTarget(pa.Name)) || (a is ForEachStatementAst fe && IsTarget(fe.Variable)), true) != null)
            {
                return null;
            }

            // Any other use could change or replace the hashtable out of sight: another variable referring to it, a command,
            // function or method it's passed to, or a change in a function. Functions see their callers' variables, so
            // every function in the script counts, except one that assigns the name itself (it changes its own variable).
            Ast root = command;
            while (root.Parent != null)
            {
                root = root.Parent;
            }

            foreach (VariableExpressionAst use in root.FindAll(a => a is VariableExpressionAst v && BareName(v.VariablePath).Equals(name, StringComparison.OrdinalIgnoreCase), true))
            {
                var function = EnclosingFunction(use);
                bool outside = !IsWithin(use, scope);
                if (outside && function == null && !InScriptBlock(use))
                {
                    // Script-level code, while the splat is in a function: another scope.
                    continue;
                }

                if (function != null && function.Body != scope && !IsWithin(command, function) && use.VariablePath.IsUnqualified && LocalBefore(function, name, use))
                {
                    continue;
                }

                // Outside the splat's scope (a function or script block that may run from it), only reading is tracked.
                if (!IsTrackedUse(use, scope, outside))
                {
                    return null;
                }
            }

            HashtableAst table = null;
            AssignmentStatementAst tableAssignment = null;
            int tableEnd = -1;
            var additions = new List<(int Offset, string Key, Ast Value, bool Conditional)>();
            foreach (var a in scope.FindAll(a => a is AssignmentStatementAst || a is InvokeMemberExpressionAst, true))
            {
                if (InNestedFunction(a, scope))
                {
                    continue;
                }

                if (a is AssignmentStatementAst assign)
                {
                    var left = assign.Left is ConvertExpressionAst conv ? conv.Child : assign.Left;
                    if (IsTarget(left))
                    {
                        if (table != null || assign.Operator != TokenKind.Equals || !Dominates(assign, command)
                            || (table = HashtableOf(assign.Right)) == null)
                        {
                            return null;
                        }

                        tableAssignment = assign;
                        tableEnd = assign.Extent.EndOffset;
                        continue;
                    }

                    string key = left switch
                    {
                        MemberExpressionAst m when m is not InvokeMemberExpressionAst && !m.Static && IsTarget(m.Expression) =>
                            (m.Member as StringConstantExpressionAst)?.Value ?? string.Empty,
                        IndexExpressionAst ix when IsTarget(ix.Target) => (ix.Index as StringConstantExpressionAst)?.Value ?? string.Empty,
                        _ => null,
                    };
                    if (key == null || assign.Extent.StartOffset > command.Extent.StartOffset)
                    {
                        continue;
                    }

                    if (key.Length == 0 || assign.Operator != TokenKind.Equals)
                    {
                        return null;
                    }

                    additions.Add((assign.Extent.StartOffset, key, assign.Right, !Dominates(assign, command)));
                }
                else if (a is InvokeMemberExpressionAst call && !call.Static && IsTarget(call.Expression) && call.Extent.StartOffset < command.Extent.StartOffset)
                {
                    string member = (call.Member as StringConstantExpressionAst)?.Value;
                    if (member == null)
                    {
                        return null;
                    }

                    if (member.Equals("Add", StringComparison.OrdinalIgnoreCase))
                    {
                        var statement = call.Parent;
                        while (statement != null && statement is not PipelineAst)
                        {
                            statement = statement.Parent;
                        }

                        if (call.Arguments == null || call.Arguments.Count != 2 || call.Arguments[0] is not StringConstantExpressionAst k || statement == null)
                        {
                            return null;
                        }

                        additions.Add((call.Extent.StartOffset, k.Value, call.Arguments[1], !Dominates(statement, command)));
                    }
                    else if (member.Equals("Remove", StringComparison.OrdinalIgnoreCase) || member.Equals("Clear", StringComparison.OrdinalIgnoreCase))
                    {
                        return null;
                    }
                }
            }

            if (table == null || tableEnd > command.Extent.StartOffset)
            {
                return null;
            }

            // A trap runs whenever an error occurs in its scope, possibly before the assignment.
            for (Ast current = command.Parent; current != null && current != scope; current = current.Parent)
            {
                if (current is TrapStatementAst trap && !IsWithin(tableAssignment, trap))
                {
                    return null;
                }
            }

            // A command that may set, replace, clear or remove the variable between the assignment and the call.
            bool relativeMayBeVariable = LocationMayBeVariableDrive(root);
            if (root.Find(a => a is CommandAst c && MayWrite(c, name, relativeMayBeVariable) && Reaches(c, command, scope, tableAssignment), true) != null)
            {
                return null;
            }

            var entries = new List<SplatEntry>();
            foreach (var pair in table.KeyValuePairs)
            {
                if (pair.Item1 is not StringConstantExpressionAst key)
                {
                    return null;
                }

                Set(entries, key.Value, pair.Item2, conditional: false);
            }

            foreach (var (offset, key, value, conditional) in additions.OrderBy(x => x.Offset))
            {
                if (offset < tableEnd)
                {
                    return null;
                }

                Set(entries, key, value, conditional);
            }

            return entries;
        }

        private static readonly HashSet<string> s_readOnlyMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ContainsKey", "ContainsValue", "Contains", "GetEnumerator", "Clone",
        };

        private static readonly string[] s_variableDrives = { "Microsoft.PowerShell.Core\\Variable::", "Variable::", "Variable:" };

        private static readonly HashSet<string> s_locationCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Set-Location", "sl", "cd", "chdir", "Push-Location", "pushd",
        };

        /// <summary>
        /// A command that may set, replace, clear or remove the variable: Set-, New-, Clear- or Remove-Variable with its name
        /// (a pattern that matches it, an expandable string whose text before its first variable it starts with, a name that
        /// can't be read, or one taken from the pipeline); or Set-, New-, Clear- or Remove-Item with a path whose text shows
        /// the variable: drive, or a relative path when the script sets its location there. An item path that can't be
        /// read or is piped doesn't count: it's almost always a file.
        /// </summary>
        private static bool MayWrite(CommandAst command, string name, bool relativeMayBeVariable)
        {
            var known = KnownCommand.VariableWriter(command);
            if (known == null)
            {
                return false;
            }

            var args = known.Bind(command);
            if (known.IsVariableCommand)
            {
                bool piped = command.Parent is PipelineAst pipeline && pipeline.PipelineElements.Count > 1 && pipeline.PipelineElements[0] != command;
                return args == null || (args.TryGetValue("Name", out var names) ? Directives.Elements(names).Any(e => NameMayMatch(e, name)) : piped);
            }

            if (args == null)
            {
                return false;
            }

            var paths = new[] { "Path", "LiteralPath" }.Where(args.ContainsKey).SelectMany(p => Directives.Elements(args[p])).ToList();

            // New-Item -Path variable: -Name p, or -Name p alone in the current location.
            if (args.TryGetValue("Name", out var itemName) && known.Name == "New-Item")
            {
                return (paths.Count == 0 ? relativeMayBeVariable : paths.Any(p => PathMayBe(p, string.Empty, relativeMayBeVariable)))
                    && Directives.Elements(itemName).Any(e => NameMayMatch(e, name));
            }

            return paths.Any(p => PathMayBe(p, name, relativeMayBeVariable));
        }

        /// <summary>A Set-Location or Push-Location (or alias) whose path's text is on the variable: drive.</summary>
        private static bool LocationMayBeVariableDrive(Ast root) =>
            root.Find(
                a => a is CommandAst c && c.GetCommandName() is string n && s_locationCommands.Contains(n.Substring(n.LastIndexOf('\\') + 1))
                    && c.CommandElements.Skip(1).Where(e => e is not CommandParameterAst).Concat(c.CommandElements.OfType<CommandParameterAst>().Select(p => p.Argument).Where(x => x != null))
                        .SelectMany(Directives.Elements).Any(e => PathMayBe(e, string.Empty, relative: false)),
                true) != null;

        /// <summary>
        /// A variable name, or pattern, that may be the name: for an expandable string, when the name starts with its text
        /// before the first variable (or that text has a backtick, which may escape what follows); true when it can't be read.
        /// </summary>
        private static bool NameMayMatch(Ast value, string name) => value switch
        {
            StringConstantExpressionAst s => NameMatches(AfterScope(s.Value), name),
            ExpandableStringExpressionAst e => TextBeforeVariable(e) is string prefix && (prefix.IndexOf('`') >= 0 || NameMatches(AfterScope(prefix) + "*", name)),
            _ => true,
        };

        private static string AfterScope(string written) => written.Substring(written.IndexOf(':') + 1);

        /// <summary>
        /// The text of an expandable string before its first variable or subexpression. Escapes are already processed, so an
        /// escaped <c>$</c> ends it early, which only makes more names match.
        /// </summary>
        private static string TextBeforeVariable(ExpandableStringExpressionAst e)
        {
            int dollar = e.Value.IndexOf('$');
            return dollar < 0 ? e.Value : e.Value.Substring(0, dollar);
        }

        private static bool NameMatches(string written, string name)
        {
            if (!WildcardPattern.ContainsWildcardCharacters(written))
            {
                return written.Equals(name, StringComparison.OrdinalIgnoreCase);
            }

            try
            {
                return new WildcardPattern(written, WildcardOptions.IgnoreCase | WildcardOptions.CultureInvariant).IsMatch(name);
            }
            catch (WildcardPatternException)
            {
                // A pattern PowerShell can't read either: it may be meant to match.
                return true;
            }
        }

        /// <summary>
        /// A path whose text shows it may be the variable's item on the variable: drive (any item on the drive when the name
        /// is empty): a literal on that drive, or a relative literal when the location may be there; or an expandable string
        /// whose text before its first variable is already on that drive (what follows may add a separator, so any item).
        /// A path that can't be read doesn't count.
        /// </summary>
        private static bool PathMayBe(Ast value, string name, bool relative)
        {
            switch (value)
            {
                case StringConstantExpressionAst s:
                    string target = s_variableDrives.Where(d => s.Value.StartsWith(d, StringComparison.OrdinalIgnoreCase)).Select(d => s.Value.Substring(d.Length)).FirstOrDefault()
                        ?? (relative && IsRelative(s.Value) ? s.Value : null);
                    if (target == null)
                    {
                        return false;
                    }

                    target = LastSegment(target);
                    return target.Length == 0 || name.Length == 0 || NameMatches(target, name);
                case ExpandableStringExpressionAst e:
                    return s_variableDrives.Any(d => TextBeforeVariable(e).StartsWith(d, StringComparison.OrdinalIgnoreCase));
                default:
                    return false;
            }
        }

        private static bool IsRelative(string path) => path.IndexOf(':') < 0 && !path.StartsWith("\\", StringComparison.Ordinal) && !path.StartsWith("/", StringComparison.Ordinal);

        /// <summary>The item a path on the (flat) variable: drive names: its last segment other than . and ..; empty for the drive.</summary>
        private static string LastSegment(string path) =>
            path.Split('\\', '/').Where(s => s.Length > 0 && s != "." && s != "..").LastOrDefault() ?? string.Empty;

        /// <summary>
        /// Whether a command that writes the variable may run between the splat's assignment and the call: after the
        /// assignment and before the call in the splat's scope, while the call's own arguments are evaluated, later in a loop
        /// (a switch over several values, or a process block) that repeats the call, or at any time when the write is in a
        /// function, script block or trap, or the call is in a script block (which may run later). A write in a statement
        /// that comes before the assignment's statement in the same block, outside any loop that also contains the call,
        /// doesn't count: it runs first, and the assignment replaces whatever it did.
        /// </summary>
        private static bool Reaches(Ast write, Ast command, Ast scope, Ast assignment)
        {
            bool outside = !IsWithin(write, scope);
            if (outside && EnclosingFunction(write) == null && !InScriptBlock(write))
            {
                // Script-level code, while the splat is in a function: another scope.
                return false;
            }

            for (Ast current = write.Parent; current != null && current != scope; current = current.Parent)
            {
                if (current is FunctionDefinitionAst || current is ScriptBlockExpressionAst || current is TrapStatementAst)
                {
                    return true;
                }
            }

            for (Ast current = write.Parent; current != null && current != scope; current = current.Parent)
            {
                if ((current is LoopStatementAst || current is SwitchStatementAst || (current is NamedBlockAst block && block.BlockKind == TokenKind.Process))
                    && IsWithin(command, current))
                {
                    return true;
                }
            }

            if (RunsBefore(write, assignment))
            {
                return false;
            }

            if (outside || write.Extent.StartOffset < command.Extent.StartOffset || IsWithin(write, command))
            {
                return true;
            }

            for (Ast current = command.Parent; current != null && current != scope; current = current.Parent)
            {
                if (current is ScriptBlockExpressionAst)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The first node is in a statement that comes before the second's in the block that holds them both, so it finishes
        /// before the second starts (unlike named blocks, which run in their own order, or parts of one pipeline).
        /// </summary>
        private static bool RunsBefore(Ast first, Ast second)
        {
            var ancestors = new HashSet<Ast>();
            for (Ast current = second; current != null; current = current.Parent)
            {
                ancestors.Add(current);
            }

            Ast firstChild = first;
            while (firstChild.Parent != null && !ancestors.Contains(firstChild.Parent))
            {
                firstChild = firstChild.Parent;
            }

            Ast block = firstChild.Parent;
            if (block is not NamedBlockAst && block is not StatementBlockAst)
            {
                return false;
            }

            Ast secondChild = second;
            while (secondChild.Parent != block)
            {
                secondChild = secondChild.Parent;
            }

            return firstChild is StatementAst && secondChild is StatementAst && firstChild != secondChild
                && firstChild.Extent.EndOffset <= secondChild.Extent.StartOffset;
        }

        /// <summary>Operators whose result never refers to the hashtable itself (unlike -as, or a comma).</summary>
        private static readonly HashSet<TokenKind> s_comparisons = new HashSet<TokenKind>
        {
            TokenKind.Ieq, TokenKind.Ine, TokenKind.Ige, TokenKind.Igt, TokenKind.Ilt, TokenKind.Ile, TokenKind.Ilike, TokenKind.Inotlike,
            TokenKind.Imatch, TokenKind.Inotmatch, TokenKind.Icontains, TokenKind.Inotcontains, TokenKind.Iin, TokenKind.Inotin,
            TokenKind.Ceq, TokenKind.Cne, TokenKind.Cge, TokenKind.Cgt, TokenKind.Clt, TokenKind.Cle, TokenKind.Clike, TokenKind.Cnotlike,
            TokenKind.Cmatch, TokenKind.Cnotmatch, TokenKind.Ccontains, TokenKind.Cnotcontains, TokenKind.Cin, TokenKind.Cnotin,
            TokenKind.Is, TokenKind.IsNot, TokenKind.And, TokenKind.Or, TokenKind.Xor,
        };

        /// <summary>A variable's name without a scope or drive prefix ($script:p is p).</summary>
        internal static string BareName(VariablePath path)
        {
            string user = path.UserPath;
            int colon = user.IndexOf(':');
            return colon >= 0 ? user.Substring(colon + 1) : user;
        }

        /// <summary>
        /// A use of the splatted variable whose effect on its hashtable is known: the splat itself; the one assignment of a
        /// literal hashtable; <c>.Key = …</c>, <c>['Key'] = …</c> and <c>.Add()</c> in the splat's scope, outside nested
        /// functions (tracked by the caller); reading a key, property or read-only method; string interpolation; a
        /// comparison or condition. Outside the scope (<paramref name="outside"/>), a change isn't tracked.
        /// </summary>
        private static bool IsTrackedUse(VariableExpressionAst use, Ast scope, bool outside)
        {
            if (use.Splatted)
            {
                return true;
            }

            if (!use.VariablePath.IsUnqualified)
            {
                return false;
            }

            bool changeTracked = !outside && !InNestedFunction(use, scope);
            Ast parent = use.Parent;
            switch (parent)
            {
                case AssignmentStatementAst assign when assign.Left == use:
                case ConvertExpressionAst conv when conv.Child == use && conv.Parent is AssignmentStatementAst ca && ca.Left == conv:
                case ExpandableStringExpressionAst:
                    return true;
                case InvokeMemberExpressionAst call when call.Expression == use:
                    string method = (call.Member as StringConstantExpressionAst)?.Value;
                    return method != null && (s_readOnlyMethods.Contains(method)
                        || (method.Equals("Add", StringComparison.OrdinalIgnoreCase) && changeTracked));
                case MemberExpressionAst member when member.Expression == use:
                    // A member such as SyncRoot or PSObject gives the hashtable itself.
                    string property = (member.Member as StringConstantExpressionAst)?.Value;
                    return property != null && !property.Equals("SyncRoot", StringComparison.OrdinalIgnoreCase) && !property.StartsWith("PS", StringComparison.OrdinalIgnoreCase)
                        && TrackedTarget(member, changeTracked);
                case IndexExpressionAst index when index.Target == use:
                    return TrackedTarget(index, changeTracked);
                case BinaryExpressionAst binary:
                    return s_comparisons.Contains(binary.Operator);
                case UnaryExpressionAst unary:
                    return unary.TokenKind == TokenKind.Not || unary.TokenKind == TokenKind.Exclaim;
                case CommandExpressionAst ce when ce.Parent is PipelineAst pipeline && pipeline.PipelineElements.Count == 1:
                    return IsCondition(pipeline);
                default:
                    return false;
            }
        }

        /// <summary>
        /// A key read, or a key assigned by a statement of its own (<c>$p.Key = …</c>, tracked by the caller) where changes
        /// are tracked. A key assigned as part of another target (<c>$p.A, $p.B = …</c>) isn't tracked.
        /// </summary>
        private static bool TrackedTarget(Ast target, bool changeTracked)
        {
            Ast current = target;
            while (current.Parent is ArrayLiteralAst || current.Parent is ParenExpressionAst || current.Parent is ConvertExpressionAst || current.Parent is AttributedExpressionAst)
            {
                current = current.Parent;
            }

            if (current.Parent is UnaryExpressionAst unary && s_increments.Contains(unary.TokenKind))
            {
                // $p.Key++ creates or changes the key.
                return false;
            }

            if (current.Parent is not AssignmentStatementAst assign || assign.Left != current)
            {
                return true;
            }

            return current == target && changeTracked;
        }

        private static readonly HashSet<TokenKind> s_increments = new HashSet<TokenKind>
        {
            TokenKind.PlusPlus, TokenKind.MinusMinus, TokenKind.PostfixPlusPlus, TokenKind.PostfixMinusMinus,
        };

        private static bool InScriptBlock(Ast ast)
        {
            for (Ast current = ast.Parent; current != null; current = current.Parent)
            {
                if (current is ScriptBlockExpressionAst)
                {
                    return true;
                }
            }

            return false;
        }

        private static FunctionDefinitionAst EnclosingFunction(Ast ast)
        {
            for (Ast current = ast.Parent; current != null; current = current.Parent)
            {
                if (current is FunctionDefinitionAst f)
                {
                    return f;
                }
            }

            return null;
        }

        private static bool IsWithin(Ast ast, Ast ancestor)
        {
            for (Ast current = ast; current != null; current = current.Parent)
            {
                if (current == ancestor)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The function makes the name its own before the use: a parameter, or an assignment that always runs first (in a
        /// block that encloses the use, not a branch).
        /// </summary>
        private static bool LocalBefore(FunctionDefinitionAst function, string name, Ast use) =>
            function.Find(
                a => ((a is AssignmentStatementAst assign && a.Extent.EndOffset <= use.Extent.StartOffset && Dominates(assign, use)
                        && (assign.Left is ConvertExpressionAst c ? c.Child : assign.Left) is VariableExpressionAst v
                        && v.VariablePath.IsUnqualified && v.VariablePath.UserPath.Equals(name, StringComparison.OrdinalIgnoreCase))
                    || (a is ParameterAst p && p.Name.VariablePath.UserPath.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    && EnclosingFunction(a) == function,
                true) != null;

        private static bool IsCondition(PipelineAst pipeline) => pipeline.Parent switch
        {
            IfStatementAst ifs => ifs.Clauses.Any(c => c.Item1 == pipeline),
            LoopStatementAst loop when loop is not ForEachStatementAst => loop.Condition == pipeline,
            _ => false,
        };

        private static void Set(List<SplatEntry> entries, string key, Ast value, bool conditional)
        {
            var existing = entries.FirstOrDefault(e => e.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                entries.Add(new SplatEntry { Key = key, Value = value, Conditional = conditional });
            }
            else if (conditional)
            {
                // The key stays as it was, but its value may or may not be replaced.
                existing.Value = null;
            }
            else
            {
                existing.Value = value;
                existing.Conditional = false;
            }
        }

        private static HashtableAst HashtableOf(StatementAst right)
        {
            Ast e = right switch
            {
                PipelineAst p when p.PipelineElements.Count == 1 && p.PipelineElements[0] is CommandExpressionAst ce => ce.Expression,
                CommandExpressionAst ce => ce.Expression,
                _ => null,
            };
            if (e is ConvertExpressionAst conv && conv.Type.TypeName.Name.Equals("ordered", StringComparison.OrdinalIgnoreCase))
            {
                e = conv.Child;
            }

            return e as HashtableAst;
        }

        /// <summary>The function body or script the command runs in.</summary>
        private static Ast Scope(Ast ast)
        {
            Ast current = ast.Parent;
            while (current != null)
            {
                if (current is ScriptBlockAst sb && (sb.Parent == null || sb.Parent is FunctionDefinitionAst))
                {
                    return sb;
                }

                current = current.Parent;
            }

            return ast;
        }

        private static bool InNestedFunction(Ast ast, Ast scope)
        {
            for (Ast current = ast.Parent; current != null && current != scope; current = current.Parent)
            {
                if (current is FunctionDefinitionAst)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The statement sits directly in a block that encloses the command, so it runs whenever the command does.</summary>
        private static bool Dominates(Ast statement, Ast command)
        {
            var block = statement.Parent;
            if (block is not NamedBlockAst && block is not StatementBlockAst)
            {
                return false;
            }

            for (Ast current = command.Parent; current != null; current = current.Parent)
            {
                if (current == block)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
