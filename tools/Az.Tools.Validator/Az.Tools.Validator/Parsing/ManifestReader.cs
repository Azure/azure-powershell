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
using System.Management.Automation.Language;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Parsing
{
    /// <summary>Reads a module manifest as data: the top-level hashtable's constant values only. Never evaluates it.</summary>
    internal static class ManifestReader
    {
        internal sealed class Manifest
        {
            public string ModuleVersion;
            public HashSet<string> Exports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
                return result;
            }

            // Step 1 of G1 only (every candidate keyword blanked, nothing restored): a manifest is data, and this parse
            // runs on the caller's thread.
            string text = Neutralizer.BlankAll(InputDecoder.Decode(bytes, out _));
            var ast = Parser.ParseInput(text, out _, out _);
            if (ast.Find(a => a is HashtableAst, false) is not HashtableAst table)
            {
                return result;
            }

            foreach (var pair in table.KeyValuePairs)
            {
                if (pair.Item1 is not StringConstantExpressionAst key)
                {
                    continue;
                }

                var value = Unwrap(pair.Item2);
                if (key.Value.Equals("ModuleVersion", StringComparison.OrdinalIgnoreCase) && value is StringConstantExpressionAst v)
                {
                    result.ModuleVersion = v.Value;
                }
                else if (key.Value.Equals("CmdletsToExport", StringComparison.OrdinalIgnoreCase)
                    || key.Value.Equals("AliasesToExport", StringComparison.OrdinalIgnoreCase)
                    || key.Value.Equals("FunctionsToExport", StringComparison.OrdinalIgnoreCase))
                {
                    AddStrings(value, result.Exports);
                }
            }

            return result;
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

        private static void AddStrings(Ast value, HashSet<string> into)
        {
            switch (value)
            {
                case StringConstantExpressionAst s:
                    into.Add(s.Value);
                    break;
                case ArrayLiteralAst list:
                    foreach (var e in list.Elements)
                    {
                        AddStrings(Unwrap(e), into);
                    }

                    break;
            }
        }
    }
}
