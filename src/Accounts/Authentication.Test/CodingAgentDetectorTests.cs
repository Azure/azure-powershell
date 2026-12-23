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

using Microsoft.Azure.Commands.Common.Authentication.Utilities;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;

namespace Common.Authentication.Test
{
    public class CodingAgentDetectorTests
    {
        private static readonly (string Label, string[] Markers)[] PresenceRules =
        {
            ("cowork", new[] { "CLAUDE_CODE_IS_COWORK" }),
            ("claude", new[] { "CLAUDECODE", "CLAUDE_CODE", "CLAUDE_CODE_ENTRYPOINT" }),
            ("cursor", new[] { "CURSOR_EDITOR", "CURSOR_AI", "CURSOR_TRACE_ID", "CURSOR_AGENT" }),
            ("gemini", new[] { "GEMINI_CLI" }),
            ("copilot-cli", new[] { "GITHUB_COPILOT_CLI_MODE", "GH_COPILOT_WORKING_DIRECTORY", "COPILOT_CLI", "COPILOT_MODEL", "COPILOT_ALLOW_ALL", "COPILOT_GITHUB_TOKEN" }),
            ("copilot-vscode", new[] { "COPILOT_AGENT" }),
            ("codex", new[] { "CODEX_CLI", "CODEX_SANDBOX", "CODEX_CI", "CODEX_THREAD_ID" }),
            ("amp", new[] { "AMP_HOME" }),
            ("qwen", new[] { "QWEN_CODE" }),
            ("droid", new[] { "DROID_CLI" }),
            ("zed", new[] { "ZED_ENVIRONMENT", "ZED_TERM" }),
            ("kimi", new[] { "KIMI_CLI" }),
            ("goose", new[] { "GOOSE_TERMINAL", "GOOSE_PROVIDER" }),
            ("cline", new[] { "CLINE_TASK_ID" }),
            ("roo", new[] { "ROO_CODE_TASK_ID" }),
            ("windsurf", new[] { "WINDSURF_SESSION" }),
            ("replit", new[] { "REPL_ID" }),
            ("augment", new[] { "AUGMENT_AGENT" }),
            ("antigravity", new[] { "ANTIGRAVITY_AGENT" }),
            ("generic_agent", new[] { "AGENT_CLI" }),
        };

        private static readonly (string Label, string Marker, string Value)[] ExactRules =
        {
            ("copilot-app", "AI_AGENT", "github_copilot_app_agent"),
            ("copilot-vscode", "AI_AGENT", "github_copilot_vscode_agent"),
            ("aider", "OR_APP_NAME", "aider"),
            ("plandex", "OR_APP_NAME", "plandex"),
            ("openhands", "OR_APP_NAME", "openhands"),
            ("opencode", "OPENCODE", "1"),
        };

        private static readonly string[] LabelOrder =
        {
            "cowork", "claude", "cursor", "gemini", "copilot-cli", "copilot-app", "copilot-vscode", "codex",
            "aider", "plandex", "amp", "qwen", "droid", "opencode", "zed", "kimi", "openhands", "goose", "cline",
            "roo", "windsurf", "replit", "augment", "antigravity", "generic_agent",
        };

        private static string Detect(IDictionary<string, string> environment)
        {
            return CodingAgentDetector.Detect(name => environment.TryGetValue(name, out var value) ? value : null);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void EachPresenceMarkerAcceptsNonEmptyValues()
        {
            foreach (var (label, markers) in PresenceRules)
            {
                foreach (var marker in markers)
                {
                    foreach (var value in new[] { "1", "0", "false", " \t" })
                    {
                        Assert.Equal(label, Detect(new Dictionary<string, string> { [marker] = value }));
                    }
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ExactMarkersAcceptAsciiCaseChanges()
        {
            foreach (var (label, marker, value) in ExactRules)
            {
                foreach (var candidate in new[] { value, value.ToUpperInvariant(), SwapCase(value) })
                {
                    Assert.Equal(label, Detect(new Dictionary<string, string> { [marker] = candidate }));
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ExactMarkersRejectOtherPaddedAndNonAsciiValues()
        {
            foreach (var (_, marker, value) in ExactRules)
            {
                var candidates = new[]
                {
                    "", "0", "false", " \t", "unrelated", " " + value, value + " ", "\t" + value + "\n",
                    value + "\u200b", value + "\0", "\uff21" + value.Substring(1),
                };
                foreach (var candidate in candidates)
                {
                    Assert.Equal(string.Empty, Detect(new Dictionary<string, string> { [marker] = candidate }));
                }
            }

            var lookAlikes = new[]
            {
                ("AI_AGENT", "github_copilot_v\u017fcode_agent"),
                ("AI_AGENT", "github_cop\u0131lot_app_agent"),
                ("OR_APP_NAME", "A\u0131der"),
                ("OR_APP_NAME", "OpenHand\u017f"),
                ("OR_APP_NAME", "plande\u212a"),
            };
            foreach (var (marker, candidate) in lookAlikes)
            {
                Assert.Equal(string.Empty, Detect(new Dictionary<string, string> { [marker] = candidate }));
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ExactMarkersUseOrdinalComparisonRegardlessOfCulture()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                Assert.Equal("aider", Detect(new Dictionary<string, string> { ["OR_APP_NAME"] = "AIDER" }));
                Assert.Equal("copilot-app", Detect(new Dictionary<string, string> { ["AI_AGENT"] = "GITHUB_COPILOT_APP_AGENT" }));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void MissingEmptyAndUnrecognizedMarkersReturnEmpty()
        {
            var emptyMarkers = PresenceRules.SelectMany(rule => rule.Markers)
                .Concat(ExactRules.Select(rule => rule.Marker))
                .Distinct()
                .ToDictionary(marker => marker, marker => string.Empty);

            foreach (var environment in new[]
            {
                new Dictionary<string, string>(),
                emptyMarkers,
                new Dictionary<string, string> { ["UNRECOGNIZED_AGENT"] = "1" },
                new Dictionary<string, string> { ["COPILOT_AGENT_SESSION_ID"] = "synthetic-auth-session" },
                new Dictionary<string, string> { ["OPENCODE_AI"] = "1" },
            })
            {
                Assert.Equal(string.Empty, Detect(environment));
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OpenCodePidMatchesWhenEmptyOrNonEmpty()
        {
            Assert.Equal("opencode", Detect(new Dictionary<string, string> { ["OPENCODE_PID"] = string.Empty }));
            Assert.Equal("opencode", Detect(new Dictionary<string, string> { ["OPENCODE_PID"] = "123" }));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AllMatchesAreUniqueAndInStableOrder()
        {
            foreach (var (exactLabel, marker, value) in ExactRules)
            {
                var environment = PresenceRules.Reverse()
                    .SelectMany(rule => rule.Markers.Reverse())
                    .ToDictionary(name => name, name => "1");
                environment[marker] = value;

                var labels = new HashSet<string>(PresenceRules.Select(rule => rule.Label)) { exactLabel };
                var expected = string.Join(", ", LabelOrder.Where(labels.Contains));
                Assert.Equal(expected, Detect(environment));
            }

            Assert.Equal("copilot-vscode", Detect(new Dictionary<string, string>
            {
                ["AI_AGENT"] = "github_copilot_vscode_agent",
                ["COPILOT_AGENT"] = "1",
            }));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ResultContainsOnlyLabelsAndNeverMarkerValues()
        {
            var environment = new Dictionary<string, string>
            {
                ["COPILOT_GITHUB_TOKEN"] = "synthetic-secret-token",
                ["GH_COPILOT_WORKING_DIRECTORY"] = @"C:\synthetic-private-worktree",
                ["CODEX_THREAD_ID"] = "synthetic-private-thread",
                ["COPILOT_AGENT_SESSION_ID"] = "synthetic-private-auth-session",
            };

            var result = Detect(environment);

            Assert.Equal("copilot-cli, codex", result);
            Assert.DoesNotContain("synthetic", result);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NullLookupReadsProcessEnvironment()
        {
            const string name = "AGENT_CLI";
            var original = Environment.GetEnvironmentVariable(name);
            try
            {
                Environment.SetEnvironmentVariable(name, "1");
                Assert.Contains("generic_agent", CodingAgentDetector.Detect(null));
            }
            finally
            {
                Environment.SetEnvironmentVariable(name, original);
            }
        }

        private static string SwapCase(string value)
        {
            return new string(value.Select(c => char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c)).ToArray());
        }
    }
}
