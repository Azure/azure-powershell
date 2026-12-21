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
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>What checking one Az command found.</summary>
    internal sealed class CommandOutcome
    {
        public string Status;
        public Finding Reason;
        public List<string> Parameters = new List<string>();
        public List<Finding> Errors = new List<Finding>();
        public List<Finding> Warnings = new List<Finding>();
        public List<Finding> Info = new List<Finding>();
        public List<Placeholder> Placeholders = new List<Placeholder>();
    }

    /// <summary>
    /// Checks one Az command against its proxy: names resolved the way the runtime does (static parameters
    /// first), duplicates and missing arguments found directly, splats resolved, then a detached single-command
    /// pipeline bound with StaticParameterBinder in the sandbox, failing closed, then values and parameter sets.
    /// </summary>
    internal static class CommandChecker
    {
        private sealed class Named
        {
            public string Canonical;
            public CommandParameterAst Parameter;
            public Ast Value;
            public int Offset;
            public int Order;
            public bool Conditional;
        }

        /// <summary>Most conditional splat keys whose combinations are tried for mandatory parameters.</summary>
        private const int MaxConditionalKeys = 6;

        public static CommandOutcome Check(CommandAst cmd, CmdletData data, ParsedInput parsed, Sandbox sandbox, Hooks hooks)
        {
            var o = new CommandOutcome();
            var resolver = new ParameterResolver(data);
            string cmdlet = data.Name;

            // "--" ends the parameters: the parser already makes everything after it a value, and the runtime drops it
            // (so "-Name -- rg" gives -Name the value rg).
            var els = cmd.CommandElements.Where(e => !IsEndOfParameters(e)).ToList();
            bool downstream = cmd.Parent is PipelineAst parent && parent.PipelineElements.IndexOf(cmd) > 0;

            var named = new List<Named>();
            var keep = new HashSet<int>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var switchValues = new Dictionary<Ast, string>();
            var template = new List<string>();
            var splats = new List<VariableExpressionAst>();
            var unknown = new List<(string Written, string Name, int Offset)>();
            var absorbed = new List<Ast>();
            Finding valueAcrossSplat = null;
            for (int i = 1; i < els.Count; i++)
            {
                var e = els[i];
                if (e is VariableExpressionAst sv && sv.Splatted)
                {
                    splats.Add(sv);
                    continue;
                }

                if (e is not CommandParameterAst p)
                {
                    keep.Add(i);
                    continue;
                }

                int at = i;
                string canonical = resolver.Resolve(p.ParameterName, out var ambiguous);

                // A splat after a parameter isn't its value: PowerShell expands it into parameters (-Name @p: MissingArgument).
                bool hasNext = p.Argument == null && i + 1 < els.Count && els[i + 1] is not CommandParameterAst
                    && !(els[i + 1] is VariableExpressionAst { Splatted: true });
                if (canonical == null)
                {
                    string written = "-" + p.ParameterName;
                    if (ambiguous.Count > 0)
                    {
                        o.Errors.Add(Findings.Names(
                            "AmbiguousParameter",
                            written + " matches more than one parameter of " + cmdlet + ": " + Findings.List(ambiguous.Select(a => "-" + a)) + ".",
                            new[] { written },
                            ambiguous.Select(a => "-" + a).Take(Suggestions.Max)));
                    }
                    else if (data.Template)
                    {
                        template.Add(written);
                    }
                    else if (data.TakesRemainingArguments)
                    {
                        unknown.Add((written, p.ParameterName, p.Extent.StartOffset));
                        if (p.Argument != null)
                        {
                            absorbed.Add(p.Argument);
                        }

                        if (hasNext)
                        {
                            absorbed.Add(els[i + 1]);
                        }
                    }
                    else
                    {
                        o.Errors.Add(Findings.Names(
                            "NamedParameterNotFound",
                            cmdlet + " has no parameter " + written + ".",
                            new[] { written },
                            Suggestions.Parameters(p.ParameterName, resolver.Names)));
                    }

                    // PowerShell pairs a name it doesn't know with the value after it.
                    if (hasNext)
                    {
                        i++;
                    }

                    continue;
                }

                bool isSwitch = resolver.IsSwitch(canonical);
                Ast value = p.Argument;
                if (value == null && !isSwitch && !hasNext && i + 1 < els.Count && els[i + 1] is CommandParameterAst { Argument: null } next
                    && resolver.Resolve(next.ParameterName, out var nextAmbiguous) == null && nextAmbiguous.Count == 0)
                {
                    // A name that matches no parameter is this parameter's value, as written (-Name -vvv gives "-vvv").
                    value = new StringConstantExpressionAst(next.Extent, next.Extent.Text, StringConstantType.BareWord);
                    i++;
                }

                if (value == null && !isSwitch)
                {
                    if (!hasNext)
                    {
                        seen.Add(canonical);

                        // Splats next: known hashtables expand to named parameters, so with nothing after them, or a
                        // parameter, the value is missing. Anything else (an array, @args, an unresolved splat, or a value
                        // after the splats, which PowerShell gives to this parameter) may supply it.
                        int after = i + 1;
                        bool knownHashtables = true;
                        while (after < els.Count && els[after] is VariableExpressionAst { Splatted: true } nextSplat)
                        {
                            knownHashtables &= Splats.Resolve(cmd, nextSplat) != null;
                            after++;
                        }

                        if (after > i + 1 && !(knownHashtables && (after == els.Count || els[after] is CommandParameterAst)))
                        {
                            valueAcrossSplat ??= Findings.Make("UnresolvedSplat", "-" + canonical + " may take its value from " + els[i + 1].Extent.Text + " or what follows it, so the command wasn't fully checked.");
                            continue;
                        }

                        o.Errors.Add(Findings.Names("MissingArgument", "-" + canonical + " needs a value.", new[] { "-" + canonical }));
                        continue;
                    }

                    value = els[++i];
                }

                if (!seen.Add(canonical))
                {
                    if (!o.Errors.Any(f => f.Code == "ParameterAlreadyBound" && f.Parameters[0] == "-" + canonical))
                    {
                        o.Errors.Add(Findings.Names("ParameterAlreadyBound", "-" + canonical + " is given more than once.", new[] { "-" + canonical }));
                    }

                    continue;
                }

                if (isSwitch && p.Argument == null && hasNext && els[i + 1] is VariableExpressionAst bv && bv.VariablePath.IsVariable
                    && (bv.VariablePath.UserPath.Equals("true", StringComparison.OrdinalIgnoreCase) || bv.VariablePath.UserPath.Equals("false", StringComparison.OrdinalIgnoreCase)))
                {
                    switchValues[els[i + 1]] = canonical;
                }

                named.Add(new Named { Canonical = canonical, Parameter = p, Value = value, Offset = p.Extent.StartOffset });
                keep.Add(-at - 1);
            }

            // Splats. An explicit parameter wins over a splat key; the same parameter from two keys is bound twice.
            bool unresolved = valueAcrossSplat != null;
            bool remainingUncertain = false;
            o.Reason = valueAcrossSplat;
            Finding partialReason = null;
            var fromSplats = new List<Named>();
            foreach (var splat in splats)
            {
                var entries = Splats.Resolve(cmd, splat);
                if (entries == null)
                {
                    unresolved = true;
                    o.Reason ??= Findings.Make("UnresolvedSplat", splat.Extent.Text + " isn't one literal hashtable in the same scope, so its keys weren't checked.");
                    continue;
                }

                if (entries.Any(e => e.Conditional))
                {
                    partialReason ??= Findings.Make("UnresolvedSplat", splat.Extent.Text + " has keys that are only added in some cases, so its parameter sets and mandatory parameters weren't fully checked.");
                }

                int order = 0;
                foreach (var entry in entries)
                {
                    string canonical = resolver.Resolve(entry.Key, out var ambiguous);
                    string written = "-" + entry.Key;
                    if (canonical == null)
                    {
                        if (ambiguous.Count > 0)
                        {
                            o.Errors.Add(Findings.Names(
                                "AmbiguousParameter",
                                written + " matches more than one parameter of " + cmdlet + ": " + Findings.List(ambiguous.Select(a => "-" + a)) + ".",
                                new[] { written },
                                ambiguous.Select(a => "-" + a).Take(Suggestions.Max)));
                        }
                        else if (data.Template)
                        {
                            template.Add(written);
                        }
                        else if (data.TakesRemainingArguments)
                        {
                            unknown.Add((written, entry.Key, splat.Extent.StartOffset));
                            absorbed.Add(entry.Value);
                        }
                        else
                        {
                            o.Errors.Add(Findings.Names("NamedParameterNotFound", cmdlet + " has no parameter " + written + ".", new[] { written }, Suggestions.Parameters(entry.Key, resolver.Names)));
                        }

                        continue;
                    }

                    if (seen.Contains(canonical))
                    {
                        continue;
                    }

                    var earlier = fromSplats.FirstOrDefault(n => n.Canonical.Equals(canonical, StringComparison.OrdinalIgnoreCase));
                    if (earlier != null)
                    {
                        if (earlier.Conditional || entry.Conditional)
                        {
                            // Given twice only when a key added in some cases is present: not a definite error.
                            unresolved = true;
                            o.Reason ??= Findings.Make("UnresolvedSplat", splat.Extent.Text + " gives -" + canonical + " again when keys added only in some cases are present, so the command wasn't fully checked.");
                        }
                        else if (!o.Errors.Any(f => f.Code == "ParameterAlreadyBound" && f.Parameters[0] == "-" + canonical))
                        {
                            o.Errors.Add(Findings.Names("ParameterAlreadyBound", "-" + canonical + " is given more than once.", new[] { "-" + canonical }));
                        }

                        continue;
                    }

                    fromSplats.Add(new Named { Canonical = canonical, Value = entry.Value, Offset = splat.Extent.StartOffset, Order = ++order, Conditional = entry.Conditional });
                }
            }

            // A parameter that takes the arguments nothing else binds (ValueFromRemainingArguments) takes unknown names, the
            // values PowerShell pairs with them, and values beyond the positional parameters. That's certain when every set
            // still possible has the same such parameter, and none if no set has one; with only some, where they go depends
            // on the set PowerShell chooses. Keys added only in some cases may be absent, so only definite names narrow the sets.
            string remainingTaker = null;
            string maybeGivenTaker = null;
            if (data.TakesRemainingArguments)
            {
                var definite = named.Select(n => n.Canonical).Concat(fromSplats.Where(s => !s.Conditional).Select(s => s.Canonical))
                    .Where(n => data.Find(n) != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var viable = new SetModel(data).Evaluate(definite, false).Viable;
                var takers = viable.Select(data.RemainingIn).ToList();
                var distinct = takers.Where(t => t != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                bool extraValues = keep.Any(k => k >= 0);
                bool every = viable.Count > 0 && takers.All(t => t != null) && distinct.Count == 1;

                // Given by name, the parameter takes nothing more; given by a key added only in some cases, it may not.
                bool takerGiven = every && definite.Contains(distinct[0], StringComparer.OrdinalIgnoreCase);
                if (every && !takerGiven && fromSplats.Any(s => s.Conditional && s.Canonical.Equals(distinct[0], StringComparison.OrdinalIgnoreCase)))
                {
                    maybeGivenTaker = distinct[0];
                }

                if (every && !takerGiven)
                {
                    if (unknown.Count > 0 && maybeGivenTaker != null)
                    {
                        unresolved = true;
                        remainingUncertain = true;
                        o.Reason ??= MaybeGiven(maybeGivenTaker);
                    }
                    else if (unknown.Count > 0 && extraValues && HasFreePosition(data, viable, definite))
                    {
                        // An unknown name takes the next value left unbound after the named parameters, so while positional
                        // parameters are free, which values go to them depends on that pairing.
                        unresolved = true;
                        remainingUncertain = true;
                        o.Reason ??= UnresolvedRemaining(cmdlet, unknown.Select(u => u.Written), "-" + distinct[0]);
                    }
                    else if (unknown.Count > 0)
                    {
                        remainingTaker = distinct[0];
                    }
                }
                else if (!every && distinct.Count > 0 && (unknown.Count > 0 || extraValues))
                {
                    unresolved = true;
                    remainingUncertain = true;
                    o.Reason ??= UnresolvedRemaining(cmdlet, unknown.Select(u => u.Written), null);
                }
                else if (viable.Count > 0)
                {
                    foreach (var u in unknown)
                    {
                        o.Errors.Add(Findings.Names("NamedParameterNotFound", cmdlet + " has no parameter " + u.Written + ".", new[] { u.Written }, Suggestions.Parameters(u.Name, resolver.Names)));
                    }
                }
            }

            // Bind a detached copy: canonical name, full parameter names, our own elements only (G2).
            var origin = new Dictionary<Ast, Ast>();
            var bindElements = new List<CommandElementAst>
            {
                new StringConstantExpressionAst(els[0].Extent, cmdlet, StringConstantType.BareWord),
            };
            for (int i = 1; i < els.Count; i++)
            {
                if (keep.Contains(i))
                {
                    var copy = (CommandElementAst)els[i].Copy();
                    origin[copy] = els[i];
                    bindElements.Add(copy);
                }
                else if (keep.Contains(-i - 1))
                {
                    var n = named.First(x => x.Parameter == els[i]);
                    var argument = n.Value == null ? null : (ExpressionAst)n.Value.Copy();
                    var parameter = new CommandParameterAst(n.Parameter.Extent, n.Canonical, argument, n.Parameter.ErrorPosition);
                    origin[parameter] = n.Parameter;
                    if (argument != null)
                    {
                        origin[argument] = n.Value;
                    }

                    bindElements.Add(parameter);
                }
            }

            // Conditional splat keys are checked by name only; parameter sets are decided below over their combinations.
            foreach (var n in fromSplats.Where(n => !n.Conditional))
            {
                var stand = new VariableExpressionAst(n.Value?.Extent ?? els[0].Extent, "splatValue", false);
                bindElements.Add(new CommandParameterAst(els[0].Extent, n.Canonical, stand, els[0].Extent));
            }

            CommandAst target;
            if (hooks.BindOriginal)
            {
                target = cmd;
            }
            else
            {
                var single = new CommandAst(cmd.Extent, bindElements, cmd.InvocationOperator, null);
                if (hooks.BindWholePipeline && cmd.Parent is PipelineAst whole)
                {
                    var elements = whole.PipelineElements.Select(x => x == cmd ? single : (CommandBaseAst)x.Copy()).ToList();
                    var pipeline = new PipelineAst(whole.Extent, elements, whole.Background);
                    target = (CommandAst)pipeline.PipelineElements[whole.PipelineElements.IndexOf(cmd)];
                }
                else
                {
                    target = (CommandAst)new PipelineAst(cmd.Extent, new CommandBaseAst[] { single }, false).PipelineElements[0];
                }

                if (!hooks.SkipFailClosed && ScriptNames.Defined(target.Parent).Contains(cmdlet))
                {
                    return InternalError(o);
                }
            }

            if (!hooks.CallerRunspace && (sandbox == null || !sandbox.IsDefined(data)))
            {
                return InternalError(o);
            }

            StaticBindingResult binding;
            try
            {
                binding = StaticParameterBinder.BindCommand(target, true);
            }
            catch (Exception)
            {
                // StaticParameterBinder can throw on some argument lists (identical values that no positional parameter
                // takes). Errors found without it still stand; otherwise the command can't be checked.
                if (o.Errors.Count == 0)
                {
                    return InternalError(o);
                }

                o.Parameters = named.Select(n => (n.Canonical, n.Offset, 0)).Concat(fromSplats.Select(s => (s.Canonical, s.Offset, s.Order)))
                    .OrderBy(b => b.Item2).ThenBy(b => b.Item3).Select(b => "-" + b.Canonical).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                o.Status = "invalid";
                o.Reason = null;
                return o;
            }

            Ast Original(Ast a) => a != null && origin.TryGetValue(a, out var x) ? x : a;

            // Named and splatted parameters were resolved against the metadata above (the binder doesn't list switches
            // in BoundParameters); positional ones come from the binder.
            var bound = named.Select(n => (Name: n.Canonical, n.Offset, Order: 0))
                .Concat(fromSplats.Select(s => (Name: s.Canonical, s.Offset, s.Order)))
                .ToList();
            var positional = new List<(string Name, Ast Value)>();
            foreach (var kv in binding.BoundParameters)
            {
                string canonical = resolver.Resolve(kv.Key, out _);
                if (!hooks.SkipFailClosed && (kv.Value.Parameter == null || canonical == null || !canonical.Equals(kv.Key, StringComparison.OrdinalIgnoreCase)))
                {
                    return InternalError(o);
                }

                canonical ??= kv.Key;
                if (bound.Any(b => b.Name.Equals(canonical, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                positional.Add((canonical, Original(kv.Value.Value)));
            }

            // A value the binder put on several parameters (their sets have them at the same position). At run time it binds
            // to each of them its type converts to (first without coercion, then with), and the sets they all belong to
            // remain. Parameters of one type all take it or none do; otherwise the parameters it binds to depend on its
            // type when the script runs, even for a literal (1 binds an [int] parameter rather than a [string] one): they're
            // alternatives.
            var positionalValues = new List<(string Name, Ast Value)>();
            var alternatives = new List<(Ast Value, List<string> Names)>();
            foreach (var g in positional.GroupBy(p => p.Value))
            {
                var names = g.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                int offset = g.Key?.Extent.StartOffset ?? int.MaxValue;
                if (g.Key == null || names.Count == 1
                    || names.Select(n => data.Find(n)?.Type).Distinct(StringComparer.Ordinal).Count() == 1)
                {
                    foreach (var p in g)
                    {
                        bound.Add((p.Name, offset, 0));
                        positionalValues.Add(p);
                    }
                }
                else
                {
                    alternatives.Add((g.Key, names));
                }
            }

            // Unknown names taken as remaining arguments bind that parameter (it may also have taken extra values).
            if (remainingTaker != null && !bound.Any(b => b.Name.Equals(remainingTaker, StringComparison.OrdinalIgnoreCase)))
            {
                bound.Add((remainingTaker, unknown[0].Offset, int.MaxValue));
            }

            // Extra values it took, while a key added only in some cases may give it by name.
            if (maybeGivenTaker != null && binding.BoundParameters.Keys.Any(k => k.Equals(maybeGivenTaker, StringComparison.OrdinalIgnoreCase)))
            {
                unresolved = true;
                remainingUncertain = true;
                o.Reason ??= MaybeGiven(maybeGivenTaker);
            }

            o.Parameters = bound.Concat(alternatives.SelectMany(a => a.Names.Select(n => (Name: n, Offset: a.Value.Extent.StartOffset, Order: 0))))
                .OrderBy(b => b.Offset).ThenBy(b => b.Order).Select(b => "-" + b.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            // $PSDefaultParameterValues may supply parameters (or select a set) that aren't written here.
            Finding setReason = null;
            bool defaults = parsed.UsesDefaultParameterValues;
            var defaultsReason = Findings.Make("MayComeFromDefaultValues", "The script sets $PSDefaultParameterValues, which may supply parameters, so " + cmdlet + "'s parameter sets and mandatory parameters weren't checked.");

            if (!unresolved)
            {
                var reportedSwitches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in binding.BindingExceptions)
                {
                    string id = kv.Value.BindingException?.ErrorId ?? "ParameterBindingError";
                    var element = Original(kv.Value.CommandElement);
                    string name = element is CommandParameterAst ep ? resolver.Resolve(ep.ParameterName, out _) : null;
                    switch (id)
                    {
                        case "AmbiguousParameterSet":
                            if (!downstream && partialReason == null && alternatives.Count == 0 && !RuntimeResolvesSet(data, bound.Select(b => b.Name)))
                            {
                                if (defaults)
                                {
                                    setReason ??= defaultsReason;
                                }
                                else
                                {
                                    AddAmbiguousSet(o, cmdlet);
                                }
                            }

                            break;
                        case "PositionalParameterNotFound":
                            if (element != null && switchValues.TryGetValue(element, out string sw))
                            {
                                reportedSwitches.Add(sw);
                                o.Errors.Add(SwitchValue(sw));
                            }
                            else if (!o.Errors.Any(f => f.Code == id))
                            {
                                o.Errors.Add(Findings.Make(id, cmdlet + " has no positional parameter for one of the values given."));
                            }

                            break;
                        default:
                            if (!o.Errors.Any(f => f.Code == id))
                            {
                                o.Errors.Add(BinderFinding(id, name, cmdlet));
                            }

                            break;
                    }
                }

                foreach (var kv in switchValues)
                {
                    if (!reportedSwitches.Contains(kv.Value))
                    {
                        o.Warnings.Add(SwitchValue(kv.Value));
                    }
                }
            }

            // Values of named, splatted and positional parameters. A value with alternatives is an error only if every
            // alternative rejects it. Remaining arguments are each one element of their parameter's array (the binder
            // gives them as one array it builds), and only plain values among them are checked: PowerShell makes an
            // array or a script block one string.
            bool Gathered((string Name, Ast Value) p) => p.Value is ArrayLiteralAst && !origin.ContainsKey(p.Value) && !origin.ContainsValue(p.Value)
                && data.Sets.Any(s => s.Entries.Any(e => e.FromRemainingArguments && data.Parameters[e.Parameter].Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase)));
            var remainingValues = positionalValues.Where(Gathered)
                .SelectMany(p => ((ArrayLiteralAst)p.Value).Elements.Select(x => (p.Name, Value: Original(x))))
                .Concat(remainingTaker == null ? Enumerable.Empty<(string Name, Ast Value)>() : absorbed.Select(a => (Name: remainingTaker, Value: a)))
                .Where(x => IsPlainValue(x.Value))
                .ToList();
            var values = named.Where(n => n.Value != null).Select(n => (Names: new List<string> { n.Canonical }, n.Value, Positional: false))
                .Concat(fromSplats.Select(n => (Names: new List<string> { n.Canonical }, n.Value, Positional: false)))
                .Concat(positionalValues.Where(p => p.Value != null && p.Value is not CommandParameterAst && !Gathered(p)).Select(p => (Names: new List<string> { p.Name }, p.Value, Positional: true)))
                .Concat(remainingValues.Select(r => (Names: new List<string> { r.Name }, r.Value, Positional: true)))
                .Concat(alternatives.Where(a => a.Value is not CommandParameterAst).Select(a => (a.Names, a.Value, Positional: true)));
            var positionalErrors = new List<Finding>();
            foreach (var (names, value, isPositional) in values)
            {
                var v = Values.Classify(value, parsed);
                var findings = new List<Finding>();
                foreach (var p in names.Select(data.Find).Where(p => p != null))
                {
                    if (!v.Literal)
                    {
                        o.Placeholders.Add(new Placeholder { Parameter = "-" + p.Name, Value = v.Echo });
                    }

                    findings.Add(Values.Check(p, v));
                }

                if (findings.Count > 0 && findings.All(f => f != null))
                {
                    o.Errors.Add(findings[0]);
                    if (isPositional)
                    {
                        positionalErrors.Add(findings[0]);
                    }
                }
            }

            // Parameter sets and mandatory parameters. With conditional splat keys, every combination of them is tried:
            // a parameter is reported missing only if it's missing in all of them. With positional alternatives, each
            // choice of them is tried: if the choice changes the outcome, it depends on types only known at run time.
            bool combinationsClean = true;
            if (!unresolved && o.Errors.Count == 0)
            {
                var model = new SetModel(data);
                var conditional = fromSplats.Where(n => n.Conditional).Select(n => n.Canonical).ToList();
                var definite = bound.Select(b => b.Name).Where(n => data.Find(n) != null && !conditional.Contains(n, StringComparer.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                conditional = conditional.Where(n => data.Find(n) != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var choices = Choices(alternatives.Select(a => a.Names).ToList());
                if (choices == null)
                {
                    combinationsClean = false;
                    setReason ??= UnresolvedPositional(cmdlet);
                }
                else if (conditional.Count <= MaxConditionalKeys)
                {
                    var outcomes = new List<(List<string> Missing, bool Ambiguous, bool Clean)>();
                    foreach (var choice in choices)
                    {
                        List<string> missingInAll = null;
                        bool ambiguousInAll = true;
                        bool clean = true;
                        for (int mask = 0; mask < 1 << conditional.Count; mask++)
                        {
                            var names = definite.Concat(choice).Concat(conditional.Where((_, i) => (mask & (1 << i)) != 0)).ToList();
                            var sets = model.Evaluate(names, downstream);
                            var missing = sets.Viable.Count == 0 ? new List<string>()
                                : sets.ChosenSet != null && sets.ChosenMissing.Count > 0 ? sets.ChosenMissing : sets.Missing;
                            bool ambiguous = sets.Viable.Count == 0 || (missing.Count == 0 && sets.Ambiguous);
                            clean &= missing.Count == 0 && !ambiguous;
                            ambiguousInAll &= ambiguous;
                            missingInAll = missingInAll == null ? missing : missingInAll.Intersect(missing, StringComparer.OrdinalIgnoreCase).ToList();
                        }

                        outcomes.Add((missingInAll, ambiguousInAll, clean));
                    }

                    var first = outcomes[0];
                    if (outcomes.Any(x => x.Clean != first.Clean || x.Ambiguous != first.Ambiguous
                        || !x.Missing.OrderBy(m => m, StringComparer.OrdinalIgnoreCase).SequenceEqual(first.Missing.OrderBy(m => m, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase)))
                    {
                        combinationsClean = false;
                        setReason ??= UnresolvedPositional(cmdlet);
                    }
                    else
                    {
                        combinationsClean = first.Clean;
                        if (first.Missing.Count > 0 || first.Ambiguous)
                        {
                            if (defaults)
                            {
                                setReason ??= defaultsReason;
                            }
                            else if (first.Missing.Count > 0)
                            {
                                var list = first.Missing.Select(m => "-" + m).ToList();
                                o.Errors.Add(Findings.Names(
                                    "MissingMandatoryParameter",
                                    cmdlet + " needs " + Findings.List(list) + (list.Count == 1 ? ", which is mandatory." : ", which are mandatory."),
                                    list));
                            }
                            else
                            {
                                AddAmbiguousSet(o, cmdlet);
                            }
                        }
                    }
                }
                else
                {
                    combinationsClean = false;
                }
            }

            if (template.Count > 0)
            {
                o.Info.Add(Findings.Names(
                    "TemplateParametersNotChecked",
                    "Template parameters aren't checked: " + Findings.List(template) + ".",
                    template.Distinct(StringComparer.OrdinalIgnoreCase)));
            }

            // Where positional values may go to parameters of other types than the binder chose, or a value after splats
            // goes to the parameter before them, or a splat whose keys aren't known may give parameters that take positions,
            // errors that depend on where they go aren't certain. Keys added only in some cases may be absent, so only
            // definite names narrow the sets.
            var namedNames = named.Select(n => n.Canonical).Concat(fromSplats.Where(s => !s.Conditional).Select(s => s.Canonical)).ToList();
            bool positionsUncertain = valueAcrossSplat != null || remainingUncertain || (unresolved && keep.Any(k => k >= 0))
                || PositionalTypesDiffer(data, namedNames, keep.Count(k => k >= 0));
            if (positionsUncertain && o.Errors.RemoveAll(e => s_positionDependent.Contains(e.Code) || positionalErrors.Contains(e)) > 0)
            {
                setReason ??= valueAcrossSplat ?? UnresolvedPositional(cmdlet);
            }

            o.Status = o.Errors.Count > 0 ? "invalid" : unresolved || setReason != null || (partialReason != null && !combinationsClean) ? "unchecked" : "valid";
            o.Reason = o.Status != "unchecked" ? null : o.Reason ?? setReason ?? partialReason;

            return o;
        }

        /// <summary>Most combinations of positional alternatives tried.</summary>
        private const int MaxChoices = 64;

        /// <summary>Errors that depend on which parameters positional values bind to.</summary>
        private static readonly HashSet<string> s_positionDependent = new HashSet<string>(StringComparer.Ordinal)
        {
            "MissingMandatoryParameter", "AmbiguousParameterSet", "PositionalParameterNotFound", "SwitchParameterValue",
        };

        /// <summary>
        /// Whether some positional value could go to parameters of different types in the parameter sets still possible:
        /// then which set PowerShell uses depends on the values' types when the script runs, and StaticParameterBinder may
        /// not even list the parameter PowerShell would choose. For each set, the k-th value goes to its k-th positional
        /// parameter not given by name.
        /// </summary>
        private static bool PositionalTypesDiffer(CmdletData data, ICollection<string> named, int count)
        {
            if (count == 0)
            {
                return false;
            }

            var all = data.Sets.Where(s => s.Name == SetData.AllSets).SelectMany(s => s.Entries).ToList();
            var own = data.Sets.Where(s => s.Name != SetData.AllSets).ToList();
            var inAnySet = new HashSet<string>(data.Sets.SelectMany(s => s.Entries).Select(e => data.Parameters[e.Parameter].Name), StringComparer.OrdinalIgnoreCase);
            var sets = own.Count == 0
                ? new List<List<SetEntry>> { all }
                : own.Select(s => s.Entries.Concat(all.Where(a => s.Entries.All(e => e.Parameter != a.Parameter))).ToList()).ToList();
            var slots = new List<HashSet<string>>();
            int maxSlots = 0;
            bool absorbs = false;
            foreach (var entries in sets)
            {
                var names = new HashSet<string>(entries.Select(e => data.Parameters[e.Parameter].Name), StringComparer.OrdinalIgnoreCase);
                if (named.Any(n => inAnySet.Contains(n) && !names.Contains(n)))
                {
                    continue;
                }

                absorbs |= entries.Any(e => e.FromRemainingArguments);

                var positions = entries.Where(e => e.Position >= 0 && !named.Contains(data.Parameters[e.Parameter].Name))
                    .OrderBy(e => e.Position).Select(e => data.Parameters[e.Parameter].Type).ToList();
                maxSlots = Math.Max(maxSlots, positions.Count);
                var types = positions.Take(count).ToList();
                for (int k = 0; k < types.Count; k++)
                {
                    if (slots.Count <= k)
                    {
                        slots.Add(new HashSet<string>(StringComparer.Ordinal));
                    }

                    slots[k].Add(types[k]);
                }
            }

            // More values than any set has positions fails whichever set is used, unless a set takes the rest of them.
            return (count <= maxSlots || absorbs) && slots.Any(s => s.Count > 1);
        }

        /// <summary>
        /// Every combination of a non-empty subset of each value's alternatives (one empty combination when there are
        /// none); null when there are too many.
        /// </summary>
        private static List<List<string>> Choices(List<List<string>> alternatives)
        {
            var result = new List<List<string>> { new List<string>() };
            foreach (var names in alternatives)
            {
                if (names.Count > 6)
                {
                    return null;
                }

                var subsets = Enumerable.Range(1, (1 << names.Count) - 1).Select(m => names.Where((_, i) => (m & (1 << i)) != 0).ToList()).ToList();
                result = result.SelectMany(c => subsets.Select(s => c.Concat(s).ToList())).ToList();
                if (result.Count > MaxChoices)
                {
                    return null;
                }
            }

            return result;
        }

        private static Finding UnresolvedPositional(string cmdlet) => Findings.Make(
            "UnresolvedPositional",
            "Which parameter of " + cmdlet + " takes a positional value depends on the value's type when the script runs, so its parameter sets and mandatory parameters weren't checked.");

        /// <summary>
        /// Arguments that may go to a parameter taking remaining arguments: taker null when only some of the sets still
        /// possible have one; otherwise the free positional parameters may take some of the values.
        /// </summary>
        private static Finding UnresolvedRemaining(string cmdlet, IEnumerable<string> unknown, string taker)
        {
            var names = unknown.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return Findings.Make(
                "UnresolvedPositional",
                taker == null
                    ? "Only some of " + cmdlet + "'s parameter sets take arguments that match no parameter, so where " + (names.Count == 0 ? "the extra values" : Findings.List(names))
                        + " go depends on the set PowerShell chooses, and the command wasn't fully checked."
                    : "PowerShell gives " + Findings.List(names) + " to " + taker + " with a value after " + (names.Count == 1 ? "it" : "them") + ", so which values go to " + cmdlet
                        + "'s positional parameters depends on their order, and the command wasn't fully checked.");
        }

        /// <summary>Whether a positional parameter not given by name is in one of the sets still possible.</summary>
        private static bool HasFreePosition(CmdletData data, ICollection<string> viable, ICollection<string> named) =>
            data.Sets.Where(s => s.Name == SetData.AllSets || viable.Contains(s.Name, StringComparer.OrdinalIgnoreCase))
                .SelectMany(s => s.Entries)
                .Any(e => e.Position >= 0 && !named.Contains(data.Parameters[e.Parameter].Name, StringComparer.OrdinalIgnoreCase));

        private static Finding MaybeGiven(string taker) => Findings.Make(
            "UnresolvedSplat",
            "-" + taker + " comes from a splat key that's only added in some cases, so whether the arguments that match no parameter can bind to it depends on that key, and the command wasn't fully checked.");

        /// <summary>
        /// A remaining argument PowerShell converts as it is: a string, number or variable other than $null. An array, a
        /// script block, a hashtable or a subexpression becomes something else, so it isn't checked.
        /// </summary>
        private static bool IsPlainValue(Ast value)
        {
            while (true)
            {
                switch (value)
                {
                    case PipelineAst p when p.PipelineElements.Count == 1 && p.PipelineElements[0] is CommandExpressionAst ce && ce.Redirections.Count == 0:
                        value = ce.Expression;
                        continue;
                    case CommandExpressionAst ce when ce.Redirections.Count == 0:
                        value = ce.Expression;
                        continue;
                    case StringConstantExpressionAst:
                    case ConstantExpressionAst:
                        return true;
                    case ExpandableStringExpressionAst e:
                        return e.NestedExpressions.Count == 0;
                    case VariableExpressionAst v:
                        return !v.Splatted && !(v.VariablePath.IsVariable && v.VariablePath.UserPath.Equals("null", StringComparison.OrdinalIgnoreCase));
                    default:
                        return false;
                }
            }
        }

        /// <summary>The <c>--</c> that ends a command's parameters: a parameter named "-".</summary>
        internal static bool IsEndOfParameters(Ast e) => e is CommandParameterAst { ParameterName: "-", Argument: null };

        /// <summary>
        /// A binder error the validator has no specific handling for: PowerShell's error ID is the code, and the message
        /// is built from names only, never from the binder's message (which can quote the script's values).
        /// </summary>
        internal static Finding BinderFinding(string id, string parameter, string cmdlet) =>
            parameter != null
                ? Findings.Names(id, "-" + parameter + " can't be bound (" + id + ").", new[] { "-" + parameter })
                : Findings.Make(id, cmdlet + ": the parameters can't be bound (" + id + ").");

        private static Finding SwitchValue(string name)
        {
            string p = "-" + name;
            return Findings.Names(
                "SwitchParameterValue",
                p + " is a switch; a separate value after it isn't read as its value. Write " + p + ", or " + p + ":$false.",
                new[] { p },
                new[] { p, p + ":$false" });
        }

        private static void AddAmbiguousSet(CommandOutcome o, string cmdlet)
        {
            if (!o.Errors.Any(f => f.Code == "AmbiguousParameterSet"))
            {
                o.Errors.Add(Findings.Make(
                    "AmbiguousParameterSet",
                    "The parameters given don't select exactly one parameter set of " + cmdlet + ". Add or remove parameters so that one set fits."));
            }
        }

        /// <summary>
        /// True when the runtime settles the parameter set although StaticParameterBinder reported AmbiguousParameterSet.
        /// A positional value binds to every parameter at its position in the sets still possible. The runtime then keeps
        /// only the sets all those parameters belong to; StaticParameterBinder keeps the sets any of them belongs to.
        /// </summary>
        private static bool RuntimeResolvesSet(CmdletData data, IEnumerable<string> bound)
        {
            var names = bound.Where(n => data.Find(n) != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var sets = new SetModel(data).Evaluate(names, false);
            return sets.Viable.Count == 1 || sets.ChosenSet != null;
        }

        private static CommandOutcome InternalError(CommandOutcome o)
        {
            return new CommandOutcome
            {
                Status = "unchecked",
                Reason = Findings.Make("InternalError", "The validator couldn't check this command safely."),
            };
        }
    }

    /// <summary>Functions, workflows and aliases a script defines: their calls are ignored, and never bound (G2).</summary>
    internal static class ScriptNames
    {
        /// <summary>Every name defined in <paramref name="ast"/>, whatever its scope.</summary>
        public static HashSet<string> Defined(Ast ast)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ast != null)
            {
                foreach (var d in Definitions(ast))
                {
                    names.Add(d.Name);
                }
            }

            return names;
        }

        /// <summary>
        /// The names a script defines, by which calls they hide. A function or alias defined in a function's body exists in
        /// that call's scope, and PowerShell's dynamic scoping shows it to everything that runs during the call: any
        /// function, its parameter defaults, class member or script block, but never a command at the top of the script,
        /// which runs in the script's scope. Those are <c>InFunctions</c>. Every other definition, and one that may reach
        /// the script's scope (a global: or script: prefix, another -Scope, an alias without -Scope where
        /// $PSDefaultParameterValues may supply one, a function that may be dot-sourced or is named anywhere but in a call,
        /// or a script that may run or publish code it can't read), hides calls everywhere.
        /// </summary>
        public static (HashSet<string> Everywhere, HashSet<string> InFunctions) Scoped(ScriptBlockAst root, bool usesDefaultParameterValues)
        {
            var everywhere = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var inFunctions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool unreadable = RunsUnreadableCode(root);
            List<string> mentions = null;
            foreach (var d in Definitions(root, usesDefaultParameterValues))
            {
                bool local = d.LocalScope && !unreadable && EnclosingFunction(d.Node, root) is { } f
                    && !(mentions ??= Mentions(root)).Any(m => m.IndexOf(Bare(f.Name), StringComparison.OrdinalIgnoreCase) >= 0);
                (local ? inFunctions : everywhere).Add(d.Name);
            }

            inFunctions.ExceptWith(everywhere);
            return (everywhere, inFunctions);
        }

        /// <summary>
        /// Whether <paramref name="ast"/> runs in the script's own scope: outside every function (its body and parameter
        /// defaults), class, script block and trap.
        /// </summary>
        public static bool AtTopLevel(Ast ast, ScriptBlockAst root)
        {
            for (var a = ast.Parent; a != null; a = a.Parent)
            {
                if (a == root)
                {
                    return true;
                }

                if (a is ScriptBlockAst || a is TrapStatementAst || a is FunctionDefinitionAst || a is TypeDefinitionAst)
                {
                    return false;
                }
            }

            return false;
        }

        private static IEnumerable<(string Name, Ast Node, bool LocalScope)> Definitions(Ast ast, bool usesDefaultParameterValues = true)
        {
            foreach (FunctionDefinitionAst f in ast.FindAll(a => a is FunctionDefinitionAst, true))
            {
                int colon = f.Name.IndexOf(':');
                string scope = colon >= 0 ? f.Name.Substring(0, colon) : null;
                yield return (Bare(f.Name), f, scope == null || scope.Equals("local", StringComparison.OrdinalIgnoreCase) || scope.Equals("private", StringComparison.OrdinalIgnoreCase));
            }

            // Set-Alias and New-Alias, read as the binder reads them (a switch never takes the next argument). An alias
            // whose name can't be read exactly makes no command ignored, and nor does one that -WhatIf doesn't define.
            // Without -Scope, $PSDefaultParameterValues may supply one ('Set-Alias:Scope' = 'Script').
            foreach (CommandAst c in ast.FindAll(a => a is CommandAst, true))
            {
                var known = KnownCommand.For(c);
                if (known != null && known.DefinesAlias && known.Bind(c) is { } args
                    && args.TryGetValue("Name", out var value) && value is StringConstantExpressionAst s
                    && !(args.TryGetValue("WhatIf", out var whatIf) && SwitchIsOn(whatIf)))
                {
                    yield return (s.Value, c, args.TryGetValue("Scope", out var scope) ? IsLocalScope(scope) : !usesDefaultParameterValues);
                }
            }
        }

        private static string Bare(string name) => name.Substring(name.IndexOf(':') + 1);

        /// <summary>-Scope Local, Private or 0: the scope the alias is set in.</summary>
        private static bool IsLocalScope(Ast scope) => scope switch
        {
            StringConstantExpressionAst s => s.Value.Equals("Local", StringComparison.OrdinalIgnoreCase) || s.Value.Equals("Private", StringComparison.OrdinalIgnoreCase) || s.Value == "0",
            ConstantExpressionAst c => c.Value is int i && i == 0,
            _ => false,
        };

        /// <summary>
        /// The function whose body holds <paramref name="node"/> directly, not through a script block or the script itself.
        /// A class method counts: the parser wraps its body in a function definition, and each call has its own scope.
        /// </summary>
        private static FunctionDefinitionAst EnclosingFunction(Ast node, ScriptBlockAst root)
        {
            for (var a = node.Parent; a != null; a = a.Parent)
            {
                if (a is ScriptBlockAst body)
                {
                    return body != root ? body.Parent as FunctionDefinitionAst : null;
                }
            }

            return null;
        }

        /// <summary>
        /// The text of every string, variable name and argument that isn't the name of a command it calls: where a function
        /// can be named to dot-source it, alias it or run its body in the caller's scope (<c>${function:Helper}</c>,
        /// <c>Get-Command Helper</c>, <c>Set-Alias h Helper</c>).
        /// </summary>
        private static List<string> Mentions(ScriptBlockAst root)
        {
            var mentions = new List<string>();
            foreach (var a in root.FindAll(a => a is StringConstantExpressionAst || a is ExpandableStringExpressionAst || a is VariableExpressionAst, true))
            {
                switch (a)
                {
                    case StringConstantExpressionAst s when !(s.Parent is CommandAst c && c.CommandElements[0] == s):
                        mentions.Add(s.Value);
                        break;
                    case ExpandableStringExpressionAst e:
                        mentions.Add(e.Value);
                        break;
                    case VariableExpressionAst v:
                        mentions.Add(v.VariablePath.UserPath);
                        break;
                }
            }

            return mentions;
        }

        /// <summary>
        /// Whether the script may run code it can't read, or reach a function's body or the function and alias drives some
        /// other way, any of which may dot-source a function, publish a definition to the script's scope or run the script
        /// again inside a function: a dot-source of anything but a script block written in place, a command named by a
        /// variable or expression, a script by path, Invoke-Expression, a script block built from text or taken from a
        /// command (<c>.ScriptBlock</c>, or a member named by a variable), <c>$ExecutionContext</c>, or the Function: and
        /// Alias: drives (<c>Set-Item Function:script:Name</c>, <c>${function:Name}</c>).
        /// </summary>
        private static bool RunsUnreadableCode(ScriptBlockAst root) =>
            root.Find(
                a => a switch
                {
                    CommandAst c => IsUnreadableCommand(c),
                    // A member's name is a string, so the string case below also sees .ScriptBlock.
                    MemberExpressionAst m => m.Member is not StringConstantExpressionAst member
                        || (m is InvokeMemberExpressionAst && (member.Value.Equals("NewScriptBlock", StringComparison.OrdinalIgnoreCase) || member.Value.Equals("InvokeScript", StringComparison.OrdinalIgnoreCase))),
                    VariableExpressionAst v => IsDrive(v.VariablePath.DriveName) || v.VariablePath.UserPath.Equals("ExecutionContext", StringComparison.OrdinalIgnoreCase),
                    StringConstantExpressionAst s => NamesDrive(s.Value) || s.Value.Equals("ScriptBlock", StringComparison.OrdinalIgnoreCase),
                    ExpandableStringExpressionAst e => NamesDrive(e.Value),
                    TypeExpressionAst t => IsScriptBlock(t.TypeName),
                    TypeConstraintAst t => IsScriptBlock(t.TypeName),
                    _ => false,
                },
                true) != null;

        private static bool IsUnreadableCommand(CommandAst c)
        {
            if (c.CommandElements[0] is ScriptBlockExpressionAst)
            {
                return false;
            }

            string name = c.GetCommandName();
            if (c.InvocationOperator == TokenKind.Dot || name == null)
            {
                return true;
            }

            string bare = name.Substring(name.LastIndexOf('\\') + 1);
            return name.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) || name.StartsWith(".", StringComparison.Ordinal)
                || name.StartsWith("\\", StringComparison.Ordinal) || name.StartsWith("~", StringComparison.Ordinal)
                || name.IndexOf('/') >= 0 || name.IndexOf(':') >= 0
                || bare.Equals("Invoke-Expression", StringComparison.OrdinalIgnoreCase) || bare.Equals("iex", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDrive(string drive) =>
            drive != null && (drive.Equals("function", StringComparison.OrdinalIgnoreCase) || drive.Equals("alias", StringComparison.OrdinalIgnoreCase));

        private static bool NamesDrive(string text) =>
            text.IndexOf("function:", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("alias:", StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool IsScriptBlock(ITypeName type) =>
            type.FullName.Equals("scriptblock", StringComparison.OrdinalIgnoreCase) || type.FullName.Equals("System.Management.Automation.ScriptBlock", StringComparison.OrdinalIgnoreCase);

        /// <summary>A switch given without a value, or with one that's certainly true ($true, a nonzero number, in parentheses or not).</summary>
        private static bool SwitchIsOn(Ast value)
        {
            while (value is ParenExpressionAst paren && paren.Pipeline is PipelineAst p && p.PipelineElements.Count == 1 && p.PipelineElements[0] is CommandExpressionAst ce)
            {
                value = ce.Expression;
            }

            return value switch
            {
                null => true,
                VariableExpressionAst v => v.VariablePath.IsVariable && v.VariablePath.UserPath.Equals("true", StringComparison.OrdinalIgnoreCase),
                ConstantExpressionAst c when c is not StringConstantExpressionAst && c.Value != null && c.Value.GetType().IsPrimitive => System.Management.Automation.LanguagePrimitives.IsTrue(c.Value),
                _ => false,
            };
        }
    }
}
