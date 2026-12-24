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

using Rule = Microsoft.WindowsAzure.Commands.Common.Utilities.CodingAgentDetector.Rule;

namespace Microsoft.Azure.Commands.Profile.CommonModule
{
    /// <summary>
    /// Supplies coding-agent rules. Each source maps its own format to Common detector rules.
    /// </summary>
    internal interface ICodingAgentRuleSource
    {
        /// <summary>
        /// Returns rules in the order their labels appear in telemetry.
        /// </summary>
        Rule[] GetRules();
    }
}
