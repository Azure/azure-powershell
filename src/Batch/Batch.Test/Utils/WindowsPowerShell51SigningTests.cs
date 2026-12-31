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

using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Commands.TestFx;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Microsoft.Azure.Commands.Batch.Test.UtilsTests
{
    /// <summary>
    /// The other tests run on .NET 8, where the old Batch SDK finds the DLL it needs. This one starts Windows PowerShell 5.1,
    /// loads the built Az.Batch DLL and signs a request in memory: no module import, no sign-in, no network.
    /// </summary>
    public class WindowsPowerShell51SigningTests
    {
        private static readonly string PowerShellPath = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");

        // The handler stands in for Az.Accounts, which accepts newer versions of these two DLLs, but not of
        // Microsoft.Extensions.Primitives.
        private const string Script = @"
            $ErrorActionPreference = 'Stop'
            [AppDomain]::CurrentDomain.add_AssemblyResolve({
                param($s, $e)
                $name = $e.Name.Split(',')[0]
                if ($name -eq 'Azure.Core' -or $name -eq 'Newtonsoft.Json') { [Reflection.Assembly]::LoadFrom($env:TEST_FOLDER + '\' + $name + '.dll') }
            })
            $all = [Reflection.BindingFlags]'Instance, Public, NonPublic'
            $batch = [Reflection.Assembly]::LoadFrom($env:TEST_FOLDER + '\Microsoft.Azure.PowerShell.Cmdlets.Batch.dll')
            $type = $batch.GetType('Microsoft.Azure.Commands.Batch.BatchAccountContext', $true)
            $context = [Activator]::CreateInstance($type, [object[]]@($null))
            $type.GetProperty('AccountName').SetValue($context, 'account')
            $type.GetProperty('TaskTenantUrl').SetValue($context, 'https://account.westus.batch.azure.com')
            $type.GetProperty('PrimaryAccountKey').SetValue($context, $env:TEST_KEY)
            $client = $type.GetProperty('BatchOMClient', $all).GetValue($context)
            $protocol = $client.GetType().GetProperty('ProtocolLayer', $all).GetValue($client)
            $rest = foreach ($field in $protocol.GetType().GetFields($all)) { $value = $field.GetValue($protocol); if ($value -is [Microsoft.Azure.Batch.Protocol.BatchServiceClient]) { $value } }
            $request = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Get, $env:TEST_URL)
            $null = $request.Headers.TryAddWithoutValidation('ocp-date', $env:TEST_DATE)
            $rest.Credentials.ProcessHttpRequestAsync($request, [Threading.CancellationToken]::None).Wait()
            [Console]::Write($request.Headers.Authorization.ToString())";

        [WindowsFact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public async Task ABatchContextWithAKeySignsOnWindowsPowerShell51()
        {
            const string Url = "https://account.westus.batch.azure.com/pools?api-version=2024-07-01.20.0&$filter=state%20eq%20%27active%27&$select=id%2Cstate";
            string key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            string date = DateTime.UtcNow.ToString("R");
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, Url);
            request.Headers.TryAddWithoutValidation("ocp-date", date);
            await new BatchSharedKeyCredential("account", key).ProcessHttpRequestAsync(request, CancellationToken.None);

            ProcessStartInfo start = new ProcessStartInfo(PowerShellPath)
            {
                ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", Script },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.Environment["TEST_FOLDER"] = Path.Combine(EnvironmentSetupHelper.RmDirectory, "Az.Batch");
            start.Environment["TEST_KEY"] = key;
            start.Environment["TEST_URL"] = Url;
            start.Environment["TEST_DATE"] = date;
            start.Environment.Remove("PSModulePath"); // PowerShell 7's modules don't load in Windows PowerShell.

            using (Process process = Process.Start(start))
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> errors = process.StandardError.ReadToEndAsync();
                try
                {
                    await Task.WhenAll(process.WaitForExitAsync(), output, errors).WaitAsync(TimeSpan.FromMinutes(3));
                }
                catch (TimeoutException)
                {
                    process.Kill(entireProcessTree: true);
                    Assert.Fail("Windows PowerShell didn't finish within 3 minutes.");
                }

                string result = await output + await errors;
                Assert.True(result == request.Headers.Authorization.ToString(), result);
            }
        }

        private sealed class WindowsFactAttribute : FactAttribute
        {
            public WindowsFactAttribute()
            {
                if (!OperatingSystem.IsWindows() || !File.Exists(PowerShellPath))
                {
                    this.Skip = "Needs Windows PowerShell.";
                }
            }
        }
    }
}
