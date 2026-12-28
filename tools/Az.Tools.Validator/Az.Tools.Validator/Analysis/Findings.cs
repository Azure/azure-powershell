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

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>Builds findings. Messages come from fixed templates, names and metadata only (S8).</summary>
    internal static class Findings
    {
        public static Finding Make(string code, string message) => new Finding { Code = code, Message = message };

        public static Finding Names(string code, string message, IEnumerable<string> parameters, IEnumerable<string> suggestions = null) =>
            new Finding
            {
                Code = code,
                Message = message,
                Parameters = parameters?.ToList(),
                Suggestions = suggestions?.ToList(),
            };

        public static Finding Value(string code, string message, string parameter) =>
            new Finding { Code = code, Message = message, Parameter = parameter };

        public static Finding At(string code, string message, int line, int column) =>
            new Finding { Code = code, Message = message, Line = line, Column = column };

        public static string List(IEnumerable<string> names)
        {
            var list = names.ToList();
            return list.Count switch
            {
                0 => string.Empty,
                1 => list[0],
                2 => list[0] + " and " + list[1],
                _ => string.Join(", ", list.Take(list.Count - 1)) + " and " + list[list.Count - 1],
            };
        }
    }
}
