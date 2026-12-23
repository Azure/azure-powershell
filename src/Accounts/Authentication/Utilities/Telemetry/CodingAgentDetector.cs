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

namespace Microsoft.Azure.Commands.Common.Authentication.Utilities
{
    /// <summary>
    /// Classifies the process environment by recognized AI coding-agent environment markers.
    /// Only predefined labels are returned; environment variable values are never returned.
    /// </summary>
    public static class CodingAgentDetector
    {
        /// <summary>
        /// Name of the telemetry property that carries the detected labels.
        /// </summary>
        public const string TelemetryPropertyName = "CodingAgent";

        private const string LabelSeparator = ", ";

        internal sealed class Marker
        {
            public Marker(string name, string expectedValue = null, bool allowEmpty = false)
            {
                Name = name;
                ExpectedValue = expectedValue;
                AllowEmpty = allowEmpty;
            }

            public string Name { get; }

            // Null means any non-empty value matches; AllowEmpty also accepts an empty value.
            public string ExpectedValue { get; }

            public bool AllowEmpty { get; }
        }

        // Order matches the Azure CLI and .NET SDK coding-agent detection rules.
        internal static readonly IReadOnlyList<KeyValuePair<string, Marker[]>> Rules = new List<KeyValuePair<string, Marker[]>>
        {
            Rule("cowork", new Marker("CLAUDE_CODE_IS_COWORK")),
            Rule("claude", new Marker("CLAUDECODE"), new Marker("CLAUDE_CODE"), new Marker("CLAUDE_CODE_ENTRYPOINT")),
            Rule("cursor", new Marker("CURSOR_EDITOR"), new Marker("CURSOR_AI"), new Marker("CURSOR_TRACE_ID"), new Marker("CURSOR_AGENT")),
            Rule("gemini", new Marker("GEMINI_CLI")),
            Rule("copilot-cli", new Marker("GITHUB_COPILOT_CLI_MODE"), new Marker("GH_COPILOT_WORKING_DIRECTORY"), new Marker("COPILOT_CLI"),
                new Marker("COPILOT_MODEL"), new Marker("COPILOT_ALLOW_ALL"), new Marker("COPILOT_GITHUB_TOKEN")),
            Rule("copilot-app", new Marker("AI_AGENT", "github_copilot_app_agent")),
            Rule("copilot-vscode", new Marker("AI_AGENT", "github_copilot_vscode_agent"), new Marker("COPILOT_AGENT")),
            Rule("codex", new Marker("CODEX_CLI"), new Marker("CODEX_SANDBOX"), new Marker("CODEX_CI"), new Marker("CODEX_THREAD_ID")),
            Rule("aider", new Marker("OR_APP_NAME", "aider")),
            Rule("plandex", new Marker("OR_APP_NAME", "plandex")),
            Rule("amp", new Marker("AMP_HOME")),
            Rule("qwen", new Marker("QWEN_CODE")),
            Rule("droid", new Marker("DROID_CLI")),
            Rule("opencode", new Marker("OPENCODE", "1"), new Marker("OPENCODE_PID", allowEmpty: true)),
            Rule("zed", new Marker("ZED_ENVIRONMENT"), new Marker("ZED_TERM")),
            Rule("kimi", new Marker("KIMI_CLI")),
            Rule("openhands", new Marker("OR_APP_NAME", "openhands")),
            Rule("goose", new Marker("GOOSE_TERMINAL"), new Marker("GOOSE_PROVIDER")),
            Rule("cline", new Marker("CLINE_TASK_ID")),
            Rule("roo", new Marker("ROO_CODE_TASK_ID")),
            Rule("windsurf", new Marker("WINDSURF_SESSION")),
            Rule("replit", new Marker("REPL_ID")),
            Rule("augment", new Marker("AUGMENT_AGENT")),
            Rule("antigravity", new Marker("ANTIGRAVITY_AGENT")),
            Rule("generic_agent", new Marker("AGENT_CLI")),
        };

        /// <summary>
        /// Detects coding-agent labels from the current process environment.
        /// </summary>
        /// <returns>Matching labels in a stable order separated by ", ", or an empty string.</returns>
        public static string Detect()
        {
            return Detect(null);
        }

        /// <summary>
        /// Detects coding-agent labels using the given environment variable lookup.
        /// </summary>
        /// <param name="getEnvironmentVariable">Lookup returning the value of an environment variable, or null when unset.
        /// Uses the process environment when null.</param>
        /// <returns>Matching labels in a stable order separated by ", ", or an empty string.</returns>
        public static string Detect(Func<string, string> getEnvironmentVariable)
        {
            var lookup = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;
            var labels = new List<string>();
            foreach (var rule in Rules)
            {
                foreach (var marker in rule.Value)
                {
                    if (IsMatch(lookup(marker.Name), marker.ExpectedValue, marker.AllowEmpty))
                    {
                        labels.Add(rule.Key);
                        break;
                    }
                }
            }

            return string.Join(LabelSeparator, labels);
        }

        private static bool IsMatch(string value, string expectedValue, bool allowEmpty)
        {
            if (value == null || (value.Length == 0 && !allowEmpty))
            {
                return false;
            }

            if (expectedValue == null)
            {
                return true;
            }

            // Check ASCII first: OrdinalIgnoreCase folds some non-ASCII characters to ASCII letters.
            return IsAscii(value) && string.Equals(value, expectedValue, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAscii(string value)
        {
            foreach (var c in value)
            {
                if (c > '\x7f')
                {
                    return false;
                }
            }

            return true;
        }

        private static KeyValuePair<string, Marker[]> Rule(string label, params Marker[] markers)
        {
            return new KeyValuePair<string, Marker[]>(label, markers);
        }
    }
}
