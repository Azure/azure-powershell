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
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Text.RegularExpressions;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>What a parameter value is, as far as the validator can tell without running anything.</summary>
    internal sealed class ValueInfo
    {
        /// <summary>A value known from the text alone (constants, literal strings, arrays of them).</summary>
        public bool Literal;

        /// <summary>For placeholders: what may be echoed (S8): a quoted or bare &lt;…&gt;, a variable, or a fixed form.</summary>
        public string Echo;

        /// <summary>The literal values to check, or null when there's nothing checkable (hashtables, script blocks).</summary>
        public List<object> Values;

        /// <summary>A string, literal or not: passing one to a SecureString parameter fails at run time.</summary>
        public bool IsString;

        /// <summary>A single $null, not in an array: it stays null when converted to an array type.</summary>
        public bool IsNull;
    }

    /// <summary>Classifies values (placeholder or literal) and checks literals against the metadata.</summary>
    internal static class Values
    {
        public const string Subexpression = "$(...)";
        public const string Expandable = "\"...\"";
        public const string Other = "(...)";
        private static readonly Regex s_whole = new Regex(@"^<[^<>\r\n]+>$", RegexOptions.CultureInvariant);
        private static readonly Regex s_embedded = new Regex(@"<[^<>\r\n]+>", RegexOptions.CultureInvariant);

        public static ValueInfo Classify(Ast ast, ParsedInput parsed)
        {
            switch (ast)
            {
                case null:
                    return new ValueInfo { Literal = true };
                case PipelineAst p when p.PipelineElements.Count == 1 && p.PipelineElements[0] is CommandExpressionAst ce && ce.Redirections.Count == 0:
                    return Classify(ce.Expression, parsed);
                case CommandExpressionAst ce when ce.Redirections.Count == 0:
                    return Classify(ce.Expression, parsed);
                case ParenExpressionAst paren when paren.Pipeline is PipelineAst pp && pp.PipelineElements.Count == 1 && pp.PipelineElements[0] is CommandExpressionAst:
                    return Classify(pp, parsed);
                case StringConstantExpressionAst s:
                    return String(s.Value, s.Extent, s.StringConstantType, parsed);
                case ExpandableStringExpressionAst e when e.NestedExpressions.Count == 0:
                    return String(e.Value, e.Extent, e.StringConstantType, parsed);
                case ExpandableStringExpressionAst:
                    return new ValueInfo { Echo = Expandable, IsString = true };
                case ConstantExpressionAst c:
                    return new ValueInfo { Literal = true, Values = new List<object> { c.Value } };
                case VariableExpressionAst v when !v.Splatted:
                    if (v.VariablePath.IsVariable && v.VariablePath.UserPath.Equals("true", StringComparison.OrdinalIgnoreCase))
                    {
                        return new ValueInfo { Literal = true, Values = new List<object> { true } };
                    }

                    if (v.VariablePath.IsVariable && v.VariablePath.UserPath.Equals("false", StringComparison.OrdinalIgnoreCase))
                    {
                        return new ValueInfo { Literal = true, Values = new List<object> { false } };
                    }

                    if (v.VariablePath.IsVariable && v.VariablePath.UserPath.Equals("null", StringComparison.OrdinalIgnoreCase))
                    {
                        return new ValueInfo { Literal = true, Values = new List<object> { null }, IsNull = true };
                    }

                    return new ValueInfo { Echo = v.Extent.Text };
                case UsingExpressionAst u when u.SubExpression is VariableExpressionAst:
                    return new ValueInfo { Echo = u.Extent.Text };
                case MemberExpressionAst m when IsMemberChain(m):
                    return new ValueInfo { Echo = m.Extent.Text };
                case SubExpressionAst:
                    return new ValueInfo { Echo = Subexpression };
                case ArrayLiteralAst a:
                    return Array(a.Elements, parsed);
                case ArrayExpressionAst ae when ae.SubExpression.Statements.Count == 1:
                    var inner = Classify(ae.SubExpression.Statements[0], parsed);
                    return inner.Literal ? new ValueInfo { Literal = true, Values = inner.Values, IsString = inner.IsString } : new ValueInfo { Echo = Other };
                case ArrayExpressionAst ae when ae.SubExpression.Statements.Count == 0:
                    return new ValueInfo { Literal = true, Values = new List<object>() };
                case HashtableAst:
                case ScriptBlockExpressionAst:
                    return new ValueInfo { Literal = true };
                default:
                    return new ValueInfo { Echo = Other };
            }
        }

        private static ValueInfo String(string value, IScriptExtent extent, StringConstantType type, ParsedInput parsed)
        {
            var rewrite = parsed.RewriteAt(extent.StartOffset);
            if (rewrite != null)
            {
                return new ValueInfo { Echo = rewrite.Original, IsString = true };
            }

            if (s_whole.IsMatch(value) && type != StringConstantType.BareWord)
            {
                return new ValueInfo { Echo = extent.Text, IsString = true };
            }

            if (s_embedded.IsMatch(value))
            {
                return new ValueInfo { Echo = Expandable, IsString = true };
            }

            return new ValueInfo { Literal = true, Values = new List<object> { value }, IsString = true };
        }

        private static ValueInfo Array(IEnumerable<ExpressionAst> elements, ParsedInput parsed)
        {
            var values = new List<object>();
            bool isString = false;
            foreach (var e in elements)
            {
                var v = Classify(e, parsed);
                if (!v.Literal)
                {
                    return new ValueInfo { Echo = Other };
                }

                isString |= v.IsString;
                if (v.Values != null)
                {
                    values.AddRange(v.Values);
                }
            }

            return new ValueInfo { Literal = true, Values = values, IsString = isString };
        }

        /// <summary>
        /// A variable and bare member names ($vm.Name), copied as the placeholder: only when the text is exactly those, so
        /// a quoted member ($x.'text') or a comment between them, which are script text, isn't copied.
        /// </summary>
        private static bool IsMemberChain(MemberExpressionAst m)
        {
            var parts = new List<string>();
            Ast current = m;
            while (current is MemberExpressionAst member)
            {
                if (member is InvokeMemberExpressionAst || member.Static || member.Member is not StringConstantExpressionAst { StringConstantType: StringConstantType.BareWord } name)
                {
                    return false;
                }

                parts.Add((member.NullConditional ? "?." : ".") + name.Value);
                current = member.Expression;
            }

            if (current is not VariableExpressionAst v || v.Splatted)
            {
                return false;
            }

            parts.Reverse();
            return string.Equals(m.Extent.Text, v.Extent.Text + string.Concat(parts), StringComparison.Ordinal);
        }

        /// <summary>The checks for one value; null when it's fine (or can't be checked).</summary>
        public static Finding Check(ParameterData p, ValueInfo v)
        {
            string name = "-" + p.Name;
            if (p.IsSecureString && v.IsString)
            {
                return Findings.Value(
                    "ParameterArgumentTransformationError",
                    name + " takes a SecureString, not a string. Use Read-Host -AsSecureString or ConvertTo-SecureString.",
                    name);
            }

            if (!v.Literal || v.Values == null)
            {
                return null;
            }

            if (p.NotNullOrEmpty && v.IsNull && p.Type != null && p.Type.EndsWith("[]", StringComparison.Ordinal))
            {
                // $null converts to a null array of any element type.
                return Findings.Value("ParameterArgumentValidationError", name + " can't be null or empty.", name);
            }

            // PowerShell validates the value after converting it to the parameter's type ('2,048', ' 2048 ' and '2KB' are
            // 2048 to an [int]; $null and '' are 0). Only types whose conversion is known exactly are checked: strings,
            // numbers and booleans, also as arrays or nullable. A number given to a string parameter is skipped: written
            // as a command argument it keeps its text (1.0 is "1.0"), from an expression it doesn't.
            var target = ElementType(p.Type, out bool isArray);
            if (target == null)
            {
                return null;
            }

            var converted = new List<object>();
            foreach (var x in v.Values)
            {
                if (target == typeof(string) && x != null && x is not string && x is not bool)
                {
                    continue;
                }

                if (LanguagePrimitives.TryConvertTo(x, target, CultureInfo.InvariantCulture, out object c))
                {
                    converted.Add(c);
                }
            }

            if (p.NotNullOrEmpty && ((v.Values.Count == 0 && (isArray || target == typeof(string))) || converted.Any(x => x == null || (x is string s && s.Length == 0))))
            {
                return Findings.Value("ParameterArgumentValidationError", name + " can't be null or empty.", name);
            }

            if (p.ValidateSet != null && p.ValidateSet.Length > 0)
            {
                foreach (var x in converted.Where(x => x != null))
                {
                    // ValidateSet compares as the invariant culture does, ignoring case (and characters such as a
                    // zero-width space or soft hyphen).
                    string text = Convert.ToString(x, CultureInfo.InvariantCulture);
                    if (!p.ValidateSet.Any(a => CultureInfo.InvariantCulture.CompareInfo.Compare(text, a, CompareOptions.IgnoreCase) == 0))
                    {
                        var allowed = p.ValidateSet.Length <= 30 ? p.ValidateSet.ToList() : p.ValidateSet.Take(30).Append("...").ToList();
                        var f = Findings.Value("ParameterArgumentValidationError", "The value for " + name + " is not one of the allowed values.", name);
                        f.AllowedValues = allowed;
                        return f;
                    }
                }
            }

            if ((p.Minimum != null || p.Maximum != null) && target != typeof(string))
            {
                bool hasMin = TryNumber(p.Minimum, out decimal min);
                bool hasMax = TryNumber(p.Maximum, out decimal max);
                foreach (var x in converted)
                {
                    if (x is bool || !TryNumber(x, out decimal d))
                    {
                        continue;
                    }

                    if ((hasMin && d < min) || (hasMax && d > max))
                    {
                        var f = Findings.Value("ParameterArgumentValidationError", "The value for " + name + " is out of range.", name);
                        f.Minimum = hasMin ? p.Minimum : null;
                        f.Maximum = hasMax ? p.Maximum : null;
                        return f;
                    }
                }
            }

            return null;
        }

        private static readonly Dictionary<string, Type> s_convertible = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["System.String"] = typeof(string), ["System.Boolean"] = typeof(bool), ["System.Byte"] = typeof(byte),
            ["System.SByte"] = typeof(sbyte), ["System.Int16"] = typeof(short), ["System.UInt16"] = typeof(ushort),
            ["System.Int32"] = typeof(int), ["System.UInt32"] = typeof(uint), ["System.Int64"] = typeof(long),
            ["System.UInt64"] = typeof(ulong), ["System.Single"] = typeof(float), ["System.Double"] = typeof(double),
            ["System.Decimal"] = typeof(decimal),
        };

        /// <summary>
        /// The type each value is converted to (the element type of an array; T? for System.Nullable`1[T]), or null when
        /// it isn't one whose conversion is known exactly.
        /// </summary>
        internal static Type ElementType(string type, out bool isArray)
        {
            isArray = type != null && type.EndsWith("[]", StringComparison.Ordinal);
            string element = isArray ? type.Substring(0, type.Length - 2) : type;
            const string NullablePrefix = "System.Nullable`1[";
            if (element != null && element.StartsWith(NullablePrefix, StringComparison.Ordinal) && element.EndsWith("]", StringComparison.Ordinal))
            {
                return s_convertible.TryGetValue(element.Substring(NullablePrefix.Length, element.Length - NullablePrefix.Length - 1), out var inner) && inner.IsValueType
                    ? typeof(Nullable<>).MakeGenericType(inner)
                    : null;
            }

            return element != null && s_convertible.TryGetValue(element, out var t) ? t : null;
        }

        private static bool TryNumber(object x, out decimal d)
        {
            d = 0;
            switch (x)
            {
                case null:
                    return false;
                case string s:
                    return decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
                case int or long or short or byte or sbyte or uint or ulong or ushort or decimal:
                    d = Convert.ToDecimal(x, CultureInfo.InvariantCulture);
                    return true;
                case double dbl when !double.IsNaN(dbl) && !double.IsInfinity(dbl) && Math.Abs(dbl) < 7.9e28:
                    d = (decimal)dbl;
                    return true;
                case float flt when !float.IsNaN(flt) && !float.IsInfinity(flt) && Math.Abs(flt) < 7.9e28f:
                    d = (decimal)flt;
                    return true;
                default:
                    return false;
            }
        }
    }
}
