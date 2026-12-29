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

using System.Linq;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>G2: the binder never binds against the script, never fails open, and never sees a null default runspace.</summary>
    public class G2BinderResolution
    {
        // Seven positional values: Get-AzVM has fewer positional parameters, so only binding against its proxy rejects this.
        private const string TooManyPositional = "a b c d e f g";

        private static CmdletData GetAzVM()
        {
            var store = MetadataStore.Instance;
            return store.Load("Az.Compute", store.Versions("Az.Compute").Last()).Resolve("Get-AzVM");
        }

        private static CommandOutcome CheckLast(string script, Hooks hooks, bool defineProxy = true)
        {
            var parsed = ScriptParser.Parse(script);
            var cmd = (CommandAst)parsed.Ast.FindAll(a => a is CommandAst c && c.GetCommandName()?.EndsWith("Get-AzVM") == true, true).Last();
            using var sandbox = new Sandbox();
            return Sandbox.OnWorker(sandbox.Runspace, () =>
            {
                if (defineProxy)
                {
                    sandbox.Ensure(new[] { GetAzVM() });
                }

                return CommandChecker.Check(cmd, GetAzVM(), parsed, sandbox, hooks);
            });
        }

        [Theory]
        [InlineData("Az.Compute\\Get-AzVM -BadParam 1")]
        [InlineData("az.compute\\get-azvm -BadParam 1")]
        [InlineData("Get-AzVM -BadParam 1")]
        [InlineData("& Get-AzVM -BadParam 1")]
        [InlineData("Az.Compute\\Get-AzVM " + TooManyPositional)]
        [InlineData("Get-AzVM " + TooManyPositional)]
        public void BadParametersAreReported(string script)
        {
            var c = Assert.Single(TestSupport.Check(script).Results);
            Assert.Equal("invalid", c.Status);
            Assert.Contains(c.Errors, e => e.Code == "NamedParameterNotFound" || e.Code == "PositionalParameterNotFound");
        }

        [Theory]
        [InlineData("Az.Storage\\Get-AzVM -Name x", "invalid")]
        [InlineData("OtherMod\\Get-AzVM -Bogus 1", "unchecked")]
        [InlineData("OtherMod\\Get-AzNoSuchThing -Bogus 1", "unchecked")]
        public void QualifiedNamesFromOtherModulesAreNeverValid(string script, string status)
        {
            Assert.Equal(status, Assert.Single(TestSupport.Check(script).Results).Status);
        }

        [Fact]
        public void ModuleQualifiedBindingFailsClosed()
        {
            string script = "Az.Compute\\Get-AzVM " + TooManyPositional;
            Assert.Equal("invalid", CheckLast(script, Hooks.None).Status);

            // Broken variants: bound where it's written, the qualified name doesn't resolve to the proxy. Without the
            // fail-closed check that's a silent pass; with it, unchecked.
            Assert.Equal("valid", CheckLast(script, new Hooks { BindOriginal = true, SkipFailClosed = true }).Status);
            var guarded = CheckLast(script, new Hooks { BindOriginal = true });
            Assert.Equal("unchecked", guarded.Status);
            Assert.Equal("InternalError", guarded.Reason.Code);
        }

        [Fact]
        public void ScriptFunctionWithTheSameNameIsNeverUsedForBinding()
        {
            string script = "function Get-AzVM { param($A, $B, $C, $D, $E, $F, $G) }\nGet-AzVM " + TooManyPositional;

            // The engine ignores calls to functions the script defines...
            Assert.DoesNotContain(TestSupport.Check(script).Results, r => r.CommandName == "Get-AzVM");

            // ...and binding never sees the script's function: detached, it's checked against the proxy.
            Assert.Equal("invalid", CheckLast(script, Hooks.None).Status);
            Assert.Equal("unchecked", CheckLast(script, new Hooks { BindOriginal = true }).Status); // fail closed catches it
            Assert.Equal("valid", CheckLast(script, new Hooks { BindOriginal = true, SkipFailClosed = true }).Status); // what G2 prevents
        }

        [Fact]
        public void ShadowingElsewhereInThePipelineIsNeverSeen()
        {
            string script = "Get-AzVM " + TooManyPositional + " | ForEach-Object { function Get-AzVM { param($A, $B, $C, $D, $E, $F, $G) } }";
            Assert.Equal("invalid", CheckLast(script, Hooks.None).Status);
            Assert.Equal("unchecked", CheckLast(script, new Hooks { BindWholePipeline = true }).Status); // fail closed refuses what the binder could see
        }

        [Theory]
        [InlineData("Get-AzContainerApp -Name a -ResourceGroupName b | Get-AzContainerAppRevision")]
        [InlineData("$app | Get-AzContainerAppRevision")]
        public void DownstreamCommandIsNotFalselyInvalid(string script)
        {
            var parsed = ScriptParser.Parse(script);
            var cmd = (CommandAst)parsed.Ast.FindAll(a => a is CommandAst c && c.GetCommandName() == "Get-AzContainerAppRevision", true).Single();
            var store = MetadataStore.Instance;
            var data = store.Load("Az.App", store.Versions("Az.App").Last()).Resolve("Get-AzContainerAppRevision");
            using var sandbox = new Sandbox();
            var (alone, whole) = Sandbox.OnWorker(sandbox.Runspace, () =>
            {
                sandbox.Ensure(new[] { data });
                return (CommandChecker.Check(cmd, data, parsed, sandbox, Hooks.None), CommandChecker.Check(cmd, data, parsed, sandbox, new Hooks { BindWholePipeline = true }));
            });
            Assert.Equal("valid", alone.Status);
            Assert.Equal("invalid", whole.Status); // StaticParameterBinder on the whole pipeline reports MissingArgument
            Assert.Equal("valid", TestSupport.Check(script).Results.Last().Status);
        }

        [Fact]
        public void UndefinedProxyFailsClosed()
        {
            string script = "Get-AzVM " + TooManyPositional;
            var guarded = CheckLast(script, Hooks.None, defineProxy: false);
            Assert.Equal("unchecked", guarded.Status);
            Assert.Equal("InternalError", guarded.Reason.Code);
        }

        [Fact]
        public void WorkerAlwaysHasTheSandboxAsDefaultRunspace()
        {
            using var sandbox = new Sandbox();
            Assert.Same(sandbox.Runspace, Sandbox.OnWorker(sandbox.Runspace, () => Runspace.DefaultRunspace));
            Assert.NotSame(sandbox.Runspace, Runspace.DefaultRunspace);
        }

        [Fact]
        public void CallerDefaultRunspaceIsRestored()
        {
            using var mine = RunspaceFactory.CreateRunspace(InitialSessionState.Create());
            mine.Open();
            var saved = Runspace.DefaultRunspace;
            Runspace.DefaultRunspace = mine;
            try
            {
                TestSupport.Check("Get-AzVM -Name x");
                Assert.Same(mine, Runspace.DefaultRunspace);

                // Broken variant: binding on the caller's thread, Predictor-style, leaves it null.
                TestSupport.Check("Get-AzVM -Name x", hooks: new Hooks { CallerRunspace = true });
                Assert.Null(Runspace.DefaultRunspace);
            }
            finally
            {
                Runspace.DefaultRunspace = saved;
            }
        }
    }
}
