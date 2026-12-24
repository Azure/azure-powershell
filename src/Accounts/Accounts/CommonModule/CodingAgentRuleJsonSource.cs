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

using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Rule = Microsoft.WindowsAzure.Commands.Common.Utilities.CodingAgentDetector.Rule;

namespace Microsoft.Azure.Commands.Profile.CommonModule
{
    /// <summary>
    /// Supplies coding-agent rules from CodingAgentRules.json, which is embedded in this assembly.
    /// </summary>
    /// <remarks>
    /// Keep the file in sync with Aspire, including the agent order.
    /// https://github.com/microsoft/aspire/blob/main/src/Aspire.Cli/Telemetry/CodingAgentDetector.cs
    /// </remarks>
    internal sealed class CodingAgentRuleJsonSource : ICodingAgentRuleSource
    {
        internal const string ResourceName = "Microsoft.Azure.Commands.Profile.CommonModule.CodingAgentRules.json";

        public Rule[] GetRules()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            using (var reader = new StreamReader(stream))
            {
                return CodingAgentRuleJsonMapper.ToRules(
                    JsonConvert.DeserializeObject<CodingAgentRuleJsonDocument>(reader.ReadToEnd()));
            }
        }
    }

    internal sealed class CodingAgentRuleJsonDocument
    {
        [JsonProperty("agents")]
        public List<CodingAgentJsonEntry> Agents { get; set; }
    }

    internal sealed class CodingAgentJsonEntry
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("markers")]
        public List<CodingAgentMarkerJsonEntry> Markers { get; set; }
    }

    internal sealed class CodingAgentMarkerJsonEntry
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("value")]
        public string Value { get; set; }

        [JsonProperty("allowEmpty")]
        public bool AllowEmpty { get; set; }
    }
}
