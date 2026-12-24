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
using Microsoft.WindowsAzure.Commands.Common.Utilities;
using Rule = Microsoft.WindowsAzure.Commands.Common.Utilities.CodingAgentDetector.Rule;

namespace Microsoft.Azure.Commands.Profile.CommonModule
{
    /// <summary>
    /// Detects coding agents by passing the rules owned by Az.Accounts to the Common detector.
    /// </summary>
    internal static class CodingAgentTelemetry
    {
        // Rules load once per process. Replace the source to change where they come from.
        private static readonly Lazy<Rule[]> Rules = new Lazy<Rule[]>(() => LoadRules(new CodingAgentRuleJsonSource()));

        internal static string Detect(Func<string, string> getEnvironmentVariable = null)
        {
            return CodingAgentDetector.Detect(Rules.Value, getEnvironmentVariable);
        }

        /// <summary>
        /// Loads rules from the source. Returns no rules if the source fails, so no agent is reported.
        /// </summary>
        internal static Rule[] LoadRules(ICodingAgentRuleSource source)
        {
            try
            {
                return source.GetRules();
            }
            catch (Exception)
            {
                return new Rule[0];
            }
        }
    }
}
