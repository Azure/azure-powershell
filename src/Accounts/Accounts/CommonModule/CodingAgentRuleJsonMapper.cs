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
using Marker = Microsoft.WindowsAzure.Commands.Common.Utilities.CodingAgentDetector.Marker;
using Rule = Microsoft.WindowsAzure.Commands.Common.Utilities.CodingAgentDetector.Rule;

namespace Microsoft.Azure.Commands.Profile.CommonModule
{
    /// <summary>
    /// Maps CodingAgentRules.json content to Common detector rules.
    /// </summary>
    internal static class CodingAgentRuleJsonMapper
    {
        /// <summary>
        /// Maps agents in file order. An invalid agent is skipped so one bad entry cannot disable the rest.
        /// </summary>
        internal static Rule[] ToRules(CodingAgentRuleJsonDocument document)
        {
            var rules = new List<Rule>();
            if (document?.Agents == null)
            {
                return rules.ToArray();
            }

            foreach (var agent in document.Agents)
            {
                if (agent?.Markers == null)
                {
                    continue;
                }

                try
                {
                    var markers = new List<Marker>();
                    foreach (var marker in agent.Markers)
                    {
                        markers.Add(marker == null ? null : new Marker(marker.Name, marker.Value, marker.AllowEmpty));
                    }

                    rules.Add(new Rule(agent.Name, markers.ToArray()));
                }
                catch (ArgumentException)
                {
                    // Skip the agent. The Common detector rejects invalid names and markers.
                }
            }

            return rules.ToArray();
        }
    }
}
