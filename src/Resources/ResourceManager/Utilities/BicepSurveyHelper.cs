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

namespace Microsoft.Azure.Commands.ResourceManager.Cmdlets.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Management.Automation;
    using System.Text;
    using Microsoft.Azure.Commands.Common.Authentication;
    using Microsoft.Azure.Commands.Shared.Config;
    using Microsoft.Azure.PowerShell.Common.Config;
    using Microsoft.Azure.PowerShell.Common.Share.Survey;
    using Microsoft.WindowsAzure.Commands.Common;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    internal class BicepSurveyHelper
    {
        internal const string AnsiBlueBannerPrefix = "\u001b[97;48;2;0;120;212m";
        internal const string AnsiResetSuffix = "\u001b[K\u001b[0m";
        internal const string SurveyFileName = "bicep_survey.json";
        internal const string AzureRmSurveyFileName = "AzureRmSurvey.json";
        internal const string LastPromptTimeProperty = "last_prompt_time";
        internal const string NextPromptTimeProperty = "next_prompt_time";
        internal const string TimestampFormat = "yyyy-MM-ddTHH:mm:ssZ";
        internal const string DisplaySurveyMessageConfigKey = ConfigKeys.EnableInterceptSurvey;

        internal static readonly TimeSpan FirstRunGracePeriod = TimeSpan.FromDays(3);
        internal static readonly TimeSpan PromptCooldown = TimeSpan.FromDays(180);
        internal static readonly TimeSpan AzSurveyBackoffWindow = TimeSpan.FromDays(30);

        private static readonly string[] CiEnvironmentVariables =
        {
            "TF_BUILD",
            "GITHUB_ACTIONS",
            "CI",
            "JENKINS_URL",
            "SYSTEM_TEAMFOUNDATIONCOLLECTIONURI"
        };

        private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        internal static BicepSurveyHelper Default { get; } = new BicepSurveyHelper();

        private readonly Func<DateTimeOffset> utcNowProvider;
        private readonly Func<string, string> getEnvironmentVariable;
        private readonly Func<string> getUserProfilePath;
        private readonly Func<PSCmdlet, bool> isInteractiveHost;
        private readonly Func<bool> isCalledByUser;
        private readonly Func<IConfigManager> getConfigManager;
        private readonly Func<ScheduleInfo> getAzSurveyScheduleInfo;

        internal BicepSurveyHelper(
            Func<DateTimeOffset> utcNowProvider = null,
            Func<string, string> getEnvironmentVariable = null,
            Func<string> getUserProfilePath = null,
            Func<PSCmdlet, bool> isInteractiveHost = null,
            Func<bool> isCalledByUser = null,
            Func<IConfigManager> getConfigManager = null,
            Func<ScheduleInfo> getAzSurveyScheduleInfo = null)
        {
            this.utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
            this.getEnvironmentVariable = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;
            this.getUserProfilePath = getUserProfilePath ?? (() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            this.isInteractiveHost = isInteractiveHost ?? DefaultIsInteractiveHost;
            this.isCalledByUser = isCalledByUser ?? MetricHelper.IsCalledByUser;
            this.getConfigManager = getConfigManager ?? DefaultGetConfigManager;
            this.getAzSurveyScheduleInfo = getAzSurveyScheduleInfo ?? (() => SurveyHelper.GetInstance().GetScheduleInfo());
        }

        internal bool TryPromptSurvey(
            PSCmdlet cmdlet,
            bool isBicepInvoked,
            bool hasError,
            Action<string, bool?> writeInformation)
        {
            try
            {
                if (!isBicepInvoked || hasError || writeInformation == null)
                {
                    return false;
                }

                if (IsAsJobBound(cmdlet?.MyInvocation))
                {
                    return false;
                }

                if (!this.isCalledByUser())
                {
                    return false;
                }

                if (this.IsCiEnvironment())
                {
                    return false;
                }

                if (!this.isInteractiveHost(cmdlet))
                {
                    return false;
                }

                if (!this.IsSurveyConfigEnabled(cmdlet?.MyInvocation))
                {
                    return false;
                }

                var surveyFilePath = this.GetBicepSurveyFilePath();
                if (string.IsNullOrWhiteSpace(surveyFilePath))
                {
                    return false;
                }

                var utcNow = this.utcNowProvider().ToUniversalTime();

                if (!File.Exists(surveyFilePath))
                {
                    var initialState = new JObject
                    {
                        [LastPromptTimeProperty] = string.Empty,
                        [NextPromptTimeProperty] = FormatUtcTimestamp(utcNow.Add(FirstRunGracePeriod))
                    };
                    WriteJsonFile(surveyFilePath, initialState);
                    return false;
                }

                var state = ReadJsonObjectOrNull(surveyFilePath);
                if (state == null)
                {
                    var resetState = new JObject
                    {
                        [LastPromptTimeProperty] = string.Empty,
                        [NextPromptTimeProperty] = FormatUtcTimestamp(utcNow.Add(FirstRunGracePeriod))
                    };
                    WriteJsonFile(surveyFilePath, resetState);
                    return false;
                }

                if (!TryResolveNextPromptTime(state, out var nextPromptTime))
                {
                    if (state[LastPromptTimeProperty] == null)
                    {
                        state[LastPromptTimeProperty] = string.Empty;
                    }

                    state[NextPromptTimeProperty] = FormatUtcTimestamp(utcNow.Add(FirstRunGracePeriod));
                    WriteJsonFile(surveyFilePath, state);
                    return false;
                }

                if (utcNow < nextPromptTime)
                {
                    return false;
                }

                if (this.ShouldBackOffForAzSurvey(utcNow))
                {
                    return false;
                }

                state[LastPromptTimeProperty] = FormatUtcTimestamp(utcNow);
                state[NextPromptTimeProperty] = FormatUtcTimestamp(utcNow.Add(PromptCooldown));
                WriteJsonFile(surveyFilePath, state);

                var banner = string.Concat(AnsiBlueBannerPrefix, Properties.Resources.BicepSurveyMessage, AnsiResetSuffix);
                writeInformation(Environment.NewLine, null);
                writeInformation(banner, false);
                return true;
            }
            catch
            {
                // Survey checks or file I/O must never fail a cmdlet.
                return false;
            }
        }

        internal string GetBicepSurveyFilePath()
        {
            var azureConfigDir = this.getEnvironmentVariable("AZURE_CONFIG_DIR");
            if (!string.IsNullOrWhiteSpace(azureConfigDir))
            {
                return Path.Combine(azureConfigDir, SurveyFileName);
            }

            var userProfile = this.getUserProfilePath();
            if (string.IsNullOrWhiteSpace(userProfile))
            {
                return null;
            }

            return Path.Combine(userProfile, ".azure", SurveyFileName);
        }

        internal static bool TryParseUtcTimestamp(string value, out DateTimeOffset result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            if (!DateTimeOffset.TryParse(
                value.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
            {
                return false;
            }

            if (parsed.UtcDateTime.Year <= 1)
            {
                return false;
            }

            result = parsed;
            return true;
        }

        internal static string FormatUtcTimestamp(DateTimeOffset timestamp) =>
            timestamp.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);

        internal static bool DefaultIsInteractiveHost(PSCmdlet cmdlet)
        {
            try
            {
                if (cmdlet?.Host?.UI?.RawUI == null)
                {
                    return false;
                }

                var commandLineArgs = Environment.GetCommandLineArgs();
                if (commandLineArgs != null && commandLineArgs.Any(arg =>
                    arg != null &&
                    (arg.Equals("-NonInteractive", StringComparison.OrdinalIgnoreCase) ||
                     arg.StartsWith("-noni", StringComparison.OrdinalIgnoreCase))))
                {
                    return false;
                }

                if (Console.IsOutputRedirected || Console.IsErrorRedirected)
                {
                    return false;
                }

                var _ = cmdlet.Host.UI.RawUI.KeyAvailable;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static IConfigManager DefaultGetConfigManager()
        {
            try
            {
                if (AzureSession.Instance != null &&
                    AzureSession.Instance.TryGetComponent<IConfigManager>(nameof(IConfigManager), out var configManager))
                {
                    return configManager;
                }
            }
            catch
            {
                // AzureSession.Instance throws InvalidOperationException if the session is not initialized.
            }

            return null;
        }

        private bool IsCiEnvironment()
        {
            foreach (var envVar in CiEnvironmentVariables)
            {
                var value = this.getEnvironmentVariable(envVar);
                if (!string.IsNullOrWhiteSpace(value) &&
                    !string.Equals(value.Trim(), "false", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(value.Trim(), "0", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsSurveyConfigEnabled(InvocationInfo invocation)
        {
            var legacyInterceptVar = this.getEnvironmentVariable("Azure_PS_Intercept_Survey");
            var azSurveyMessageVar = this.getEnvironmentVariable("AzSurveyMessage");
            if (string.Equals(bool.FalseString, legacyInterceptVar, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(bool.FalseString, azSurveyMessageVar, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var configManager = this.getConfigManager();
            if (configManager != null)
            {
                return configManager.GetConfigValue<bool>(ConfigKeys.EnableInterceptSurvey, invocation);
            }

            return true;
        }

        private bool ShouldBackOffForAzSurvey(DateTimeOffset utcNow)
        {
            var scheduleInfo = this.getAzSurveyScheduleInfo?.Invoke();
            if (scheduleInfo != null &&
                IsAzSurveyDueOrRecent(scheduleInfo.LastPromptDate, scheduleInfo.ExpectedDate, utcNow))
            {
                return true;
            }

            foreach (var candidatePath in this.GetAzSurveyCandidatePaths())
            {
                if (!File.Exists(candidatePath))
                {
                    continue;
                }

                var azSurveyJson = ReadJsonObjectOrNull(candidatePath);
                if (azSurveyJson == null)
                {
                    continue;
                }

                var lastPromptDate = GetStringIgnoreCase(azSurveyJson, "LastPromptDate");
                var expectedDate = GetStringIgnoreCase(azSurveyJson, "ExpectedDate");
                if (IsAzSurveyDueOrRecent(lastPromptDate, expectedDate, utcNow))
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerable<string> GetAzSurveyCandidatePaths()
        {
            var userProfile = this.getUserProfilePath();
            if (!string.IsNullOrWhiteSpace(userProfile))
            {
                yield return Path.Combine(userProfile, ".Azure", AzureRmSurveyFileName);
                yield return Path.Combine(userProfile, ".azure", AzureRmSurveyFileName);
            }

            var azureConfigDir = this.getEnvironmentVariable("AZURE_CONFIG_DIR");
            if (!string.IsNullOrWhiteSpace(azureConfigDir))
            {
                yield return Path.Combine(azureConfigDir, AzureRmSurveyFileName);
            }
        }

        private static bool IsAzSurveyDueOrRecent(string lastPromptDateStr, string expectedDateStr, DateTimeOffset utcNow)
        {
            if (TryParseUtcTimestamp(lastPromptDateStr, out var lastPromptTime))
            {
                if ((utcNow - lastPromptTime) < AzSurveyBackoffWindow)
                {
                    return true;
                }
            }

            if (TryParseUtcTimestamp(expectedDateStr, out var expectedTime))
            {
                if (expectedTime.UtcDateTime.Date <= utcNow.UtcDateTime.Date)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryResolveNextPromptTime(JObject state, out DateTimeOffset nextPromptTime)
        {
            var nextPromptStr = GetStringIgnoreCase(state, NextPromptTimeProperty);
            if (TryParseUtcTimestamp(nextPromptStr, out nextPromptTime))
            {
                return true;
            }

            var lastPromptStr = GetStringIgnoreCase(state, LastPromptTimeProperty);
            if (TryParseUtcTimestamp(lastPromptStr, out var lastPromptTime))
            {
                nextPromptTime = lastPromptTime.Add(PromptCooldown);
                return true;
            }

            nextPromptTime = default;
            return false;
        }

        private static string GetStringIgnoreCase(JObject obj, string propertyName)
        {
            var token = obj.GetValue(propertyName, StringComparison.OrdinalIgnoreCase);
            return token?.Type == JTokenType.String ? token.Value<string>() : token?.ToString();
        }

        private static bool IsAsJobBound(InvocationInfo invocation)
        {
            if (invocation?.BoundParameters != null &&
                invocation.BoundParameters.TryGetValue("AsJob", out var asJobValue))
            {
                if (asJobValue is SwitchParameter switchParam)
                {
                    return switchParam.IsPresent;
                }

                if (asJobValue is bool boolVal)
                {
                    return boolVal;
                }
            }

            return false;
        }

        private static JObject ReadJsonObjectOrNull(string filePath)
        {
            var content = File.ReadAllText(filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            using (var stringReader = new StringReader(content))
            using (var jsonReader = new JsonTextReader(stringReader) { DateParseHandling = DateParseHandling.None })
            {
                var token = JToken.Load(jsonReader);
                return token as JObject;
            }
        }

        private static void WriteJsonFile(string filePath, JObject content)
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var serialized = content.ToString(Formatting.Indented);
            File.WriteAllText(filePath, serialized, Utf8WithoutBom);
        }
    }
}
