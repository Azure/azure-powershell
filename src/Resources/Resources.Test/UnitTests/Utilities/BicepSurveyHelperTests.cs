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

namespace Microsoft.Azure.Commands.Resources.Test.UnitTests.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Management.Automation;
    using System.Text;
    using FluentAssertions;
    using Microsoft.Azure.Commands.Common.Authentication;
    using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Implementation;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Properties;
    using Microsoft.Azure.Commands.ResourceManager.Cmdlets.Utilities;
    using Microsoft.Azure.Commands.ResourceManager.Common;
    using Microsoft.Azure.PowerShell.Common.Config;
    using Microsoft.Azure.PowerShell.Common.Share.Survey;
    using Microsoft.WindowsAzure.Commands.ScenarioTest;
    using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
    using Moq;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using Xunit;

    public class BicepSurveyHelperTests : RMTestBase, IDisposable
    {
        private readonly string tempDirectory;
        private readonly DateTimeOffset baseUtcNow = new DateTimeOffset(2026, 12, 8, 22, 15, 0, TimeSpan.Zero);

        public BicepSurveyHelperTests()
        {
            this.tempDirectory = Path.Combine(Path.GetTempPath(), "BicepSurveyHelperTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.tempDirectory);
        }

        public void Dispose()
        {
            if (Directory.Exists(this.tempDirectory))
            {
                try
                {
                    Directory.Delete(this.tempDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort cleanup of temp directory.
                }
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void FirstRun_InitializesThreeDayGracePeriod_WithoutPrompting()
        {
            var messages = new List<(string Text, bool? NoNewLine)>();
            var helper = this.CreateHelper(utcNow: this.baseUtcNow);

            var prompted = helper.TryPromptSurvey(
                cmdlet: null,
                isBicepInvoked: true,
                hasError: false,
                writeInformation: (text, noNewLine) => messages.Add((text, noNewLine)));

            prompted.Should().BeFalse();
            messages.Should().BeEmpty();

            var surveyPath = Path.Combine(this.tempDirectory, ".azure", "bicep_survey.json");
            File.Exists(surveyPath).Should().BeTrue();

            var rawBytes = File.ReadAllBytes(surveyPath);
            (rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF)
                .Should().BeFalse("shared bicep_survey.json must not start with a UTF-8 BOM");

            var json = ReadRawJson(surveyPath);
            json["last_prompt_time"].Value<string>().Should().BeEmpty();
            json["next_prompt_time"].Value<string>().Should().Be("2026-12-11T22:15:00Z");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void WithinGracePeriod_DoesNotPrompt_AndEnforces180DayCooldownWhenDue()
        {
            var currentNow = this.baseUtcNow;
            var messages = new List<(string Text, bool? NoNewLine)>();
            var helper = this.CreateHelper(utcNowProvider: () => currentNow);

            // First run: sets 3-day grace period.
            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, n) => messages.Add((t, n)))
                .Should().BeFalse();

            // Day + 2: still inside 3-day grace period.
            currentNow = this.baseUtcNow.AddDays(2);
            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, n) => messages.Add((t, n)))
                .Should().BeFalse();
            messages.Should().BeEmpty();

            // Inject an unknown property to ensure cross-client fields are preserved.
            var surveyPath = Path.Combine(this.tempDirectory, ".azure", "bicep_survey.json");
            var existing = ReadRawJson(surveyPath);
            existing["client_metadata"] = "preserve_me";
            File.WriteAllText(surveyPath, existing.ToString(Formatting.Indented));

            // Day + 3: grace period has elapsed, prompt should emit once and set 180-day cooldown.
            currentNow = this.baseUtcNow.AddDays(3);
            var prompted = helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, n) => messages.Add((t, n)));

            prompted.Should().BeTrue();
            messages.Should().HaveCount(2);
            messages[0].Text.Should().Be(Environment.NewLine);
            messages[0].NoNewLine.Should().BeNull();
            messages[1].Text.Should().Be(
                string.Concat(
                    BicepSurveyHelper.AnsiBlueBannerPrefix,
                    Resources.BicepSurveyMessage,
                    BicepSurveyHelper.AnsiResetSuffix));
            messages[1].Text.Should().Contain("[Survey] Tell us what you think of Bicep. This survey should take about 3 minutes: https://aka.ms/bicep-csat-ps");
            messages[1].NoNewLine.Should().Be(false);

            var updated = ReadRawJson(surveyPath);
            updated["last_prompt_time"].Value<string>().Should().Be("2026-12-11T22:15:00Z");
            updated["next_prompt_time"].Value<string>().Should().Be("2027-06-09T22:15:00Z");
            updated["client_metadata"].Value<string>().Should().Be("preserve_me");

            // Day + 30: still within 180-day cooldown, must not prompt again.
            messages.Clear();
            currentNow = this.baseUtcNow.AddDays(30);
            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, n) => messages.Add((t, n)))
                .Should().BeFalse();
            messages.Should().BeEmpty();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TryParseUtcTimestamp_HandlesMissingZAndFractionalSeconds_AndHonorsAzureConfigDir()
        {
            BicepSurveyHelper.TryParseUtcTimestamp("2026-12-08T22:15:00", out var withoutZ).Should().BeTrue();
            withoutZ.Should().Be(this.baseUtcNow);

            BicepSurveyHelper.TryParseUtcTimestamp("2026-12-08T22:15:00.123456Z", out var fractional).Should().BeTrue();
            fractional.UtcDateTime.Year.Should().Be(2026);
            fractional.Offset.Should().Be(TimeSpan.Zero);

            BicepSurveyHelper.TryParseUtcTimestamp("0001-01-01", out _).Should().BeFalse();
            BicepSurveyHelper.TryParseUtcTimestamp(string.Empty, out _).Should().BeFalse();

            var customConfigDir = Path.Combine(this.tempDirectory, "custom-config");
            Directory.CreateDirectory(customConfigDir);
            File.WriteAllText(
                Path.Combine(customConfigDir, "bicep_survey.json"),
                "{\"last_prompt_time\":\"\",\"next_prompt_time\":\"2026-12-08T22:15:00\"}");

            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["AZURE_CONFIG_DIR"] = customConfigDir
            };
            var messages = new List<string>();
            var helper = this.CreateHelper(utcNow: this.baseUtcNow, envVars: env);

            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeTrue();
            messages.Should().HaveCount(2);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AzSurveyBackoff_SkipsWithin30DaysOrWhenAzSurveyIsDueToday()
        {
            var bicepSurveyDir = Path.Combine(this.tempDirectory, ".azure");
            Directory.CreateDirectory(bicepSurveyDir);
            var bicepSurveyPath = Path.Combine(bicepSurveyDir, "bicep_survey.json");
            File.WriteAllText(
                bicepSurveyPath,
                "{\"last_prompt_time\":\"2026-05-01T00:00:00Z\",\"next_prompt_time\":\"2026-11-01T00:00:00Z\"}");

            // Case 1: AzureRmSurvey.json prompted 10 days ago (< 30 days) -> skip Bicep survey.
            var azDir = Path.Combine(this.tempDirectory, ".Azure");
            Directory.CreateDirectory(azDir);
            var azSurveyPath = Path.Combine(azDir, "AzureRmSurvey.json");
            File.WriteAllText(
                azSurveyPath,
                "{\"LastPromptDate\":\"2026-11-28\",\"ExpectedDate\":\"2027-05-27\",\"ActiveDays\":-1}");

            var messages = new List<string>();
            var helper = this.CreateHelper(utcNow: this.baseUtcNow);

            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();
            messages.Should().BeEmpty();

            // Case 2: LastPromptDate > 30 days ago, but ExpectedDate <= Today (Az survey due on this run) -> skip.
            File.WriteAllText(
                azSurveyPath,
                "{\"LastPromptDate\":\"2026-06-01\",\"ExpectedDate\":\"2026-12-08\",\"ActiveDays\":-1}");

            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();
            messages.Should().BeEmpty();

            // Case 3: In-memory ScheduleInfo indicates ExpectedDate <= Today -> skip.
            File.Delete(azSurveyPath);
            var dueScheduleHelper = this.CreateHelper(
                utcNow: this.baseUtcNow,
                scheduleInfo: new ScheduleInfo
                {
                    LastPromptDate = "2026-06-01",
                    ExpectedDate = "2026-12-08",
                    ActiveDays = -1
                });
            dueScheduleHelper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();

            // Case 4: LastPromptDate > 30 days ago and ExpectedDate is in the future -> prompt allowed.
            File.WriteAllText(
                azSurveyPath,
                "{\"LastPromptDate\":\"2026-10-01\",\"ExpectedDate\":\"2027-04-01\",\"ActiveDays\":-1}");

            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeTrue();
            messages.Should().HaveCount(2);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DisplaySurveyMessageFalse_OptOutSuppressesSurvey()
        {
            var bicepSurveyDir = Path.Combine(this.tempDirectory, ".azure");
            Directory.CreateDirectory(bicepSurveyDir);
            File.WriteAllText(
                Path.Combine(bicepSurveyDir, "bicep_survey.json"),
                "{\"last_prompt_time\":\"\",\"next_prompt_time\":\"2026-12-01T00:00:00Z\"}");

            var configMock = new Mock<IConfigManager>();
            configMock
                .Setup(c => c.GetConfigValue<bool>(BicepSurveyHelper.DisplaySurveyMessageConfigKey, It.IsAny<object>()))
                .Returns(false);

            var messages = new List<string>();
            var helper = this.CreateHelper(utcNow: this.baseUtcNow, configManager: configMock.Object);

            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();
            messages.Should().BeEmpty();
            configMock.Verify(c => c.GetConfigValue<bool>(BicepSurveyHelper.DisplaySurveyMessageConfigKey, It.IsAny<object>()), Times.Once);

            // Also verify environment variable opt-out when AzSurveyMessage=false.
            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["AzSurveyMessage"] = "false"
            };
            var envHelper = this.CreateHelper(utcNow: this.baseUtcNow, envVars: env);
            envHelper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();
        }

        [Theory]
        [InlineData("TF_BUILD", "True")]
        [InlineData("GITHUB_ACTIONS", "true")]
        [InlineData("CI", "1")]
        [InlineData("JENKINS_URL", "https://jenkins.example.com")]
        [InlineData("SYSTEM_TEAMFOUNDATIONCOLLECTIONURI", "https://dev.azure.com/contoso/")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void CiEnvironmentVariables_SuppressSurvey(string envKey, string envValue)
        {
            var bicepSurveyDir = Path.Combine(this.tempDirectory, ".azure");
            Directory.CreateDirectory(bicepSurveyDir);
            File.WriteAllText(
                Path.Combine(bicepSurveyDir, "bicep_survey.json"),
                "{\"last_prompt_time\":\"\",\"next_prompt_time\":\"2026-12-01T00:00:00Z\"}");

            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [envKey] = envValue
            };
            var messages = new List<string>();
            var helper = this.CreateHelper(utcNow: this.baseUtcNow, envVars: env);

            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();
            messages.Should().BeEmpty();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NonBicepOrFailedOrNonInteractiveRuns_DoNotTrigger()
        {
            var messages = new List<string>();
            var helper = this.CreateHelper(utcNow: this.baseUtcNow);

            // Pure ARM JSON run (isBicepInvoked = false): must not prompt or even create bicep_survey.json.
            helper.TryPromptSurvey(null, isBicepInvoked: false, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();
            File.Exists(Path.Combine(this.tempDirectory, ".azure", "bicep_survey.json")).Should().BeFalse();

            // Pre-populate due bicep_survey.json to verify error, non-user, and non-interactive gates.
            Directory.CreateDirectory(Path.Combine(this.tempDirectory, ".azure"));
            File.WriteAllText(
                Path.Combine(this.tempDirectory, ".azure", "bicep_survey.json"),
                "{\"last_prompt_time\":\"\",\"next_prompt_time\":\"2026-12-01T00:00:00Z\"}");

            // Cmdlet error -> must not prompt.
            helper.TryPromptSurvey(null, isBicepInvoked: true, hasError: true, (t, _) => messages.Add(t))
                .Should().BeFalse();

            // Non-interactive host -> must not prompt.
            var nonInteractiveHelper = this.CreateHelper(utcNow: this.baseUtcNow, isInteractive: false);
            nonInteractiveHelper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();

            // Internal (nested) cmdlet invocation -> must not prompt.
            var internalCallerHelper = this.CreateHelper(utcNow: this.baseUtcNow, isCalledByUser: false);
            internalCallerHelper.TryPromptSurvey(null, isBicepInvoked: true, hasError: false, (t, _) => messages.Add(t))
                .Should().BeFalse();

            messages.Should().BeEmpty();

            // Verify BicepUtility.InvokedBicep only flips to true when a Bicep CLI command succeeds.
            var invokerMock = new Mock<IProcessInvoker>();
            invokerMock.Setup(x => x.CheckExecutableExists("bicep")).Returns(true);
            invokerMock.Setup(x => x.Invoke(It.Is<ProcessInput>(p => p.Arguments == "-v")))
                .Returns(new ProcessOutput { ExitCode = 0, Stderr = string.Empty, Stdout = "Bicep CLI version 0.24.24" });
            invokerMock.Setup(x => x.Invoke(It.Is<ProcessInput>(p => p.Arguments.StartsWith("build "))))
                .Returns(new ProcessOutput { ExitCode = 0, Stderr = string.Empty, Stdout = "{}" });

            var dataStoreMock = new Mock<IDataStore>();
            dataStoreMock.Setup(x => x.FileExists("main.bicep")).Returns(true);

            var bicepUtility = new BicepUtility(invokerMock.Object, dataStoreMock.Object);
            bicepUtility.InvokedBicep.Should().BeFalse();
            bicepUtility.BuildBicepFile("main.bicep");
            bicepUtility.InvokedBicep.Should().BeTrue();

            var dummyCmdlet = new DummyResourceManagerCmdlet();
            dummyCmdlet.IsBicepInvoked.Should().BeFalse();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ResourceManagerCmdletBase_EndProcessing_WritesSurveyToInformationStreamOnly()
        {
            AzureSessionInitializer.InitializeAzureSession();
            if (!AzureSession.Instance.TryGetComponent(AuthenticationTelemetry.Name, out AuthenticationTelemetry _))
            {
                AzureSession.Instance.RegisterComponent<AuthenticationTelemetry>(
                    AuthenticationTelemetry.Name,
                    () => new AuthenticationTelemetry());
            }

            Directory.CreateDirectory(Path.Combine(this.tempDirectory, ".azure"));
            File.WriteAllText(
                Path.Combine(this.tempDirectory, ".azure", "bicep_survey.json"),
                "{\"last_prompt_time\":\"\",\"next_prompt_time\":\"2026-12-01T00:00:00Z\"}");

            var helper = this.CreateHelper(utcNow: this.baseUtcNow);

            using (var ps = System.Management.Automation.PowerShell.Create())
            {
                // 1. Non-Bicep cmdlet invocation: no survey emitted on Information stream, pipeline output intact.
                ps.Commands.Clear();
                ps.Streams.ClearStreams();
                ps.AddCommand(new CmdletInfo("Invoke-DummyResourceManager", typeof(DummyResourceManagerCmdlet)))
                    .AddParameter("Helper", helper)
                    .AddParameter("SimulateBicep", false)
                    .AddParameter("ResultValue", "arm-json-result");

                var jsonOutput = ps.Invoke();
                ps.HadErrors.Should().BeFalse();
                jsonOutput.Should().ContainSingle().Which.BaseObject.Should().Be("arm-json-result");
                ps.Streams.Information.Should().BeEmpty();

                // 2. Failed Bicep cmdlet invocation (WriteError): no survey emitted.
                ps.Commands.Clear();
                ps.Streams.ClearStreams();
                ps.AddCommand(new CmdletInfo("Invoke-DummyResourceManager", typeof(DummyResourceManagerCmdlet)))
                    .AddParameter("Helper", helper)
                    .AddParameter("SimulateBicep", true)
                    .AddParameter("SimulateNonTerminatingError", true);

                ps.Invoke();
                ps.HadErrors.Should().BeTrue();
                ps.Streams.Information.Should().BeEmpty();

                // 3. Successful Bicep cmdlet invocation: pipeline output remains 100% intact, survey emitted via Information stream 6.
                ps.Commands.Clear();
                ps.Streams.ClearStreams();
                ps.AddCommand(new CmdletInfo("Invoke-DummyResourceManager", typeof(DummyResourceManagerCmdlet)))
                    .AddParameter("Helper", helper)
                    .AddParameter("SimulateBicep", true)
                    .AddParameter("ResultValue", "bicep-deployment-result");

                var bicepOutput = ps.Invoke();
                ps.HadErrors.Should().BeFalse();
                bicepOutput.Should().ContainSingle().Which.BaseObject.Should().Be("bicep-deployment-result");
                ps.Streams.Information.Should().HaveCount(2);
                ps.Streams.Information[1].Tags.Should().Contain("PSHOST");
                var hostMessage = ps.Streams.Information[1].MessageData.Should().BeOfType<HostInformationMessage>().Subject;
                hostMessage.Message.Should().Contain("https://aka.ms/bicep-csat-ps");
                hostMessage.NoNewLine.Should().Be(false);
            }
        }

        private BicepSurveyHelper CreateHelper(
            DateTimeOffset? utcNow = null,
            Func<DateTimeOffset> utcNowProvider = null,
            IDictionary<string, string> envVars = null,
            bool isInteractive = true,
            bool isCalledByUser = true,
            IConfigManager configManager = null,
            ScheduleInfo scheduleInfo = null)
        {
            var effectiveEnv = envVars ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var effectiveSchedule = scheduleInfo ?? new ScheduleInfo
            {
                LastPromptDate = "0001-01-01",
                ExpectedDate = "0001-01-01",
                LastActiveDay = "0001-01-01",
                ActiveDays = 0
            };

            return new BicepSurveyHelper(
                utcNowProvider: utcNowProvider ?? (() => utcNow ?? this.baseUtcNow),
                getEnvironmentVariable: key => effectiveEnv.TryGetValue(key, out var val) ? val : null,
                getUserProfilePath: () => this.tempDirectory,
                isInteractiveHost: _ => isInteractive,
                isCalledByUser: () => isCalledByUser,
                getConfigManager: () => configManager,
                getAzSurveyScheduleInfo: () => effectiveSchedule);
        }

        private static JObject ReadRawJson(string filePath)
        {
            using (var sr = new StringReader(File.ReadAllText(filePath, Encoding.UTF8)))
            using (var jr = new JsonTextReader(sr) { DateParseHandling = DateParseHandling.None })
            {
                return JObject.Load(jr);
            }
        }

        [Cmdlet(VerbsLifecycle.Invoke, "DummyResourceManager")]
        public sealed class DummyResourceManagerCmdlet : ResourceManagerCmdletBase
        {
            [Parameter(Mandatory = false)]
            public object Helper { get; set; }

            [Parameter(Mandatory = false)]
            public bool SimulateBicep { get; set; }

            [Parameter(Mandatory = false)]
            public bool SimulateNonTerminatingError { get; set; }

            [Parameter(Mandatory = false)]
            public string ResultValue { get; set; }

            protected override IAzureContext DefaultContext => null;

            protected override string DataCollectionWarning => string.Empty;

            protected override void OnProcessRecord()
            {
                this.BicepSurveyHelperInstance = this.Helper as BicepSurveyHelper;
                this.IsBicepInvoked = this.SimulateBicep;
                if (this.SimulateNonTerminatingError)
                {
                    this.WriteExceptionError(new InvalidOperationException("Simulated deployment failure"));
                    return;
                }

                this.WriteObject(this.ResultValue);
            }
        }
    }
}
