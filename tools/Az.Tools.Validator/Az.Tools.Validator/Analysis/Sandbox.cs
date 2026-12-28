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
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Runtime.ExceptionServices;
using System.Threading;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>
    /// The isolated runspace (S2, S3): empty initial session state, module autoloading off, and nothing in its command
    /// table but the proxies. Parsing and binding run on a dedicated thread whose default runspace is this one, so the
    /// caller's thread and runspace are never touched.
    /// </summary>
    internal sealed class Sandbox : IDisposable
    {
        private static readonly object s_gate = new object();
        private static Sandbox s_shared;
        private readonly Dictionary<string, string> _defined = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Sandbox()
        {
            var iss = InitialSessionState.Create();
            iss.LanguageMode = PSLanguageMode.FullLanguage;
            iss.Variables.Add(new SessionStateVariableEntry("PSModuleAutoloadingPreference", PSModuleAutoLoadingPreference.None, string.Empty));
            Runspace = RunspaceFactory.CreateRunspace(iss);

            // Opening a runspace adds the user, shared and $PSHOME module folders to the process's PSModulePath. Put it
            // back, so the caller's environment is unchanged (S3) and later calls see what the caller set (S9).
            string modulePath = Environment.GetEnvironmentVariable("PSModulePath");
            try
            {
                Runspace.Open();
            }
            finally
            {
                Environment.SetEnvironmentVariable("PSModulePath", modulePath);
            }
        }

        public Runspace Runspace { get; }

        /// <summary>Test hook: proxies get SupportsPaging (the unsafe variant G3 must catch).</summary>
        internal bool UnsafePaging { get; set; }

        /// <summary>Runs <paramref name="work"/> with the process's shared sandbox, one call at a time.</summary>
        public static T Run<T>(Func<Sandbox, T> work)
        {
            lock (s_gate)
            {
                s_shared ??= new Sandbox();
                var sandbox = s_shared;
                return OnWorker(sandbox.Runspace, () => work(sandbox));
            }
        }

        /// <summary>Runs <paramref name="work"/> on a new thread whose default runspace is <paramref name="runspace"/>.</summary>
        internal static T OnWorker<T>(Runspace runspace, Func<T> work)
        {
            T result = default;
            ExceptionDispatchInfo error = null;
            var thread = new Thread(
                () =>
                {
                    Runspace.DefaultRunspace = runspace;
                    try
                    {
                        result = work();
                    }
                    catch (Exception e)
                    {
                        error = ExceptionDispatchInfo.Capture(e);
                    }
                    finally
                    {
                        Runspace.DefaultRunspace = null;
                    }
                },
                16 * 1024 * 1024);
            thread.Start();
            thread.Join();
            error?.Throw();
            return result;
        }

        /// <summary>Defines (or redefines, for another version) the proxies these cmdlets need.</summary>
        public void Ensure(IEnumerable<CmdletData> cmdlets)
        {
            var todo = cmdlets.Where(c => !_defined.TryGetValue(c.Name, out var k) || k != Key(c)).GroupBy(c => c.Name).Select(g => g.First()).ToList();
            if (todo.Count == 0)
            {
                return;
            }

            using var ps = System.Management.Automation.PowerShell.Create();
            ps.Runspace = Runspace;
            ps.AddScript(string.Concat(todo.Select(c => ProxyBuilder.Build(c, UnsafePaging)))).Invoke();
            if (ps.HadErrors)
            {
                throw new InvalidOperationException("A proxy function could not be defined.");
            }

            foreach (var c in todo)
            {
                _defined[c.Name] = Key(c);
            }
        }

        /// <summary>True when the proxy for exactly this cmdlet version is defined.</summary>
        public bool IsDefined(CmdletData c) => _defined.TryGetValue(c.Name, out var k) && k == Key(c);

        public FunctionInfo Function(string name) =>
            Runspace.SessionStateProxy.InvokeCommand.GetCommand(name, CommandTypes.Function) as FunctionInfo;

        public void Dispose() => Runspace.Dispose();

        private static string Key(CmdletData c) => c.Module + "|" + c.Version;
    }
}
