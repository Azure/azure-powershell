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
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Text;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Output;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>Tests that change process-wide state (current directory, environment, hooks) or measure assembly loads.</summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class Sequential
    {
        public const string Name = "Sequential";
    }

    internal static class TestSupport
    {
        public const string Version = "7.4.7";

        /// <summary>The built module: artifacts/Tools/Az.Tools.Validator, next to this test assembly's folder.</summary>
        public static string ModuleManifest
        {
            get
            {
                string fromEnv = Environment.GetEnvironmentVariable("AZV_MODULE");
                if (!string.IsNullOrEmpty(fromEnv))
                {
                    return fromEnv;
                }

                string here = Path.GetDirectoryName(typeof(TestSupport).Assembly.Location);
                return Path.GetFullPath(Path.Combine(here, "..", "Az.Tools.Validator", "Az.Tools.Validator.psd1"));
            }
        }

        /// <summary>pwsh for child-process tests: AZV_PWSH, else pwsh on PATH.</summary>
        public static string Pwsh
        {
            get
            {
                string fromEnv = Environment.GetEnvironmentVariable("AZV_PWSH");
                if (!string.IsNullOrEmpty(fromEnv))
                {
                    return fromEnv;
                }

                string exe = OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh";
                foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                {
                    string candidate = Path.Combine(dir.Trim(), exe);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }

                throw new InvalidOperationException("pwsh wasn't found on PATH; set AZV_PWSH.");
            }
        }

        public static ValidationResult Check(string script, string psModulePath = "", Hooks hooks = null, string azVersion = null, MetadataStore store = null) =>
            Engine.Check(new[] { new ScriptInput { Text = script } }, psModulePath, Version, hooks, azVersion, store);

        public static ValidationResult Check(IEnumerable<string> scripts, string psModulePath = "") =>
            Engine.Check(scripts.Select(s => new ScriptInput { Text = s }).ToList(), psModulePath, Version);

        public static string Json(ValidationResult r) => Encoding.UTF8.GetString(ResultWriter.ToUtf8(r));

        /// <summary>The only result for a command with this name.</summary>
        public static CommandResult Single(ValidationResult r, string commandName) =>
            Assert.Single(r.Results, x => string.Equals(x.CommandName, commandName, StringComparison.OrdinalIgnoreCase));

        public static IEnumerable<string> Codes(CommandResult r) => r.Errors.Select(e => e.Code);

        public static string NewDirectory()
        {
            string d = Path.Combine(Path.GetTempPath(), "azv-test-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            Directory.CreateDirectory(d);
            return d;
        }

        /// <summary>
        /// Runs a script in a new in-process runspace with the validator imported: this test's own copy of the assembly,
        /// so static test hooks are shared. Child-process tests cover the built module and its manifest.
        /// </summary>
        public static Collection<PSObject> RunInProcess(string script, out System.Management.Automation.PowerShell ps)
        {
            var iss = InitialSessionState.CreateDefault2();
            if (OperatingSystem.IsWindows())
            {
                iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            }

            iss.ImportPSModule(new[] { typeof(TestAzScriptCommand).Assembly.Location });
            string formats = Path.Combine(Path.GetDirectoryName(typeof(TestAzScriptCommand).Assembly.Location), "Az.Tools.Validator.format.ps1xml");
            iss.Formats.Add(new SessionStateFormatEntry(formats));
            ps = System.Management.Automation.PowerShell.Create(iss);

            // The cmdlet reads PSModulePath from the process environment, and opening this test runspace adds the user and
            // shared module paths to it. Pin it to an empty folder before every call so this machine's installed Az
            // modules don't change the results. Tests using this run sequentially.
            string empty = NewDirectory();
            ps.AddScript(
                "$global:AzvModulePath = " + Quote(empty) + "\n"
                + "function global:Test-AzScript { $env:PSModulePath = $global:AzvModulePath; $items = @($input); "
                + "if ($items.Count) { $items | Microsoft.Azure.PowerShell.Tools.Validator\\Test-AzScript @args } else { Microsoft.Azure.PowerShell.Tools.Validator\\Test-AzScript @args } }\n"
                + script);
            string saved = Environment.GetEnvironmentVariable("PSModulePath");
            try
            {
                return ps.Invoke();
            }
            finally
            {
                Environment.SetEnvironmentVariable("PSModulePath", saved);
            }
        }

        /// <summary>Runs a driver script in a child pwsh with stdin closed; returns stdout. Fails on a non-zero exit.</summary>
        public static string RunPwsh(string dir, string script, IDictionary<string, string> env = null, bool expectSuccess = true)
        {
            var (code, stdout, stderr) = RunPwshRaw(dir, script, env);
            if (expectSuccess)
            {
                Assert.True(code == 0, "child pwsh exited " + code + ": " + stderr + stdout);
            }

            return stdout;
        }

        public static (int Code, string Stdout, string Stderr) RunPwshRaw(string dir, string script, IDictionary<string, string> env = null, string arguments = null)
        {
            string file = Path.Combine(dir, "driver-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".ps1");
            File.WriteAllText(file, script, new UTF8Encoding(true));
            var psi = new ProcessStartInfo(Pwsh, arguments ?? "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + file + "\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                WorkingDirectory = dir,
            };
            psi.Environment["AZV_MODULE"] = ModuleManifest;
            if (env != null)
            {
                foreach (var kv in env)
                {
                    psi.Environment[kv.Key] = kv.Value;
                }
            }

            using var p = Process.Start(psi);
            p.StandardInput.Close();
            var stdoutTask = p.StandardOutput.ReadToEndAsync();
            var stderrTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(180_000))
            {
                p.Kill(entireProcessTree: true);
                Assert.Fail("child pwsh timed out");
            }

            return (p.ExitCode, stdoutTask.Result.Replace("\r\n", "\n").Trim(), stderrTask.Result);
        }

        public static string Quote(string s) => "'" + s.Replace("'", "''") + "'";
    }
}
