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

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>
    /// Syntax that Windows PowerShell 5.1 doesn't have, found from the AST (the operator's position comes from the
    /// token stream within the node). Information only.
    /// </summary>
    internal static class SyntaxNotes
    {
        public static List<Finding> Find(ScriptBlockAst root, Token[] tokens)
        {
            var notes = new List<Finding>();
            void Add(string construct, IScriptExtent at)
            {
                if (at != null)
                {
                    var f = Findings.At("PowerShell7Syntax", construct + " isn't available in Windows PowerShell 5.1.", at.StartLineNumber, at.StartColumnNumber);
                    f.Construct = construct;
                    notes.Add(f);
                }
            }

            foreach (var a in root.FindAll(_ => true, true))
            {
                switch (a)
                {
                    case PipelineChainAst chain:
                        Add(chain.Operator == TokenKind.AndAnd ? "&&" : "||", TokenBetween(tokens, chain.LhsPipelineChain.Extent.EndOffset, chain.RhsPipeline.Extent.StartOffset, chain.Operator) ?? chain.Extent);
                        break;
                    case TernaryExpressionAst ternary:
                        Add("?:", TokenBetween(tokens, ternary.Condition.Extent.EndOffset, ternary.IfTrue.Extent.StartOffset, TokenKind.QuestionMark) ?? ternary.Extent);
                        break;
                    case BinaryExpressionAst binary when binary.Operator == TokenKind.QuestionQuestion:
                        Add("??", binary.ErrorPosition);
                        break;
                    case AssignmentStatementAst assign when assign.Operator == TokenKind.QuestionQuestionEquals:
                        Add("??=", assign.ErrorPosition);
                        break;
                    case MemberExpressionAst member when member.NullConditional:
                        Add("?.", TokenBetween(tokens, member.Expression.Extent.EndOffset, member.Member.Extent.StartOffset, TokenKind.QuestionDot) ?? member.Extent);
                        break;
                    case IndexExpressionAst index when index.NullConditional:
                        Add("?[]", TokenBetween(tokens, index.Target.Extent.EndOffset, index.Index.Extent.StartOffset, TokenKind.QuestionLBracket) ?? index.Extent);
                        break;
                    case PipelineAst pipeline when pipeline.Background:
                        Add("&", TokenBetween(tokens, pipeline.PipelineElements.Last().Extent.EndOffset, int.MaxValue, TokenKind.Ampersand) ?? pipeline.Extent);
                        break;
                    case ScriptBlockAst block when block.CleanBlock != null:
                        Add("clean", block.CleanBlock.Extent);
                        break;
                }
            }

            return notes;
        }

        private static IScriptExtent TokenBetween(Token[] tokens, int start, int end, TokenKind kind) =>
            tokens.FirstOrDefault(t => t.Kind == kind && t.Extent.StartOffset >= start && t.Extent.StartOffset <= end)?.Extent;
    }
}
