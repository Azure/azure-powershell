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

using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>The cmdlet's inputs and outputs, in process.</summary>
    [Collection(Sequential.Name)]
    public class CmdletTests
    {
        [Fact]
        public void OutputForms()
        {
            string dir = TestSupport.NewDirectory();
            string file = Path.Combine(dir, "r.json");
            string script = string.Join("\n",
                "$o = Test-AzScript 'Get-AzVM -Bogus 1'",
                "$j = Test-AzScript 'Get-AzVM -Bogus 1' -AsJson",
                "$f = @(Test-AzScript 'Get-AzVM -Bogus 1' -OutFile " + TestSupport.Quote(file) + ")",
                "$p = Test-AzScript 'Get-AzVM -Bogus 1' -OutFile " + TestSupport.Quote(file) + " -PassThru",
                "$pj = Test-AzScript 'Get-AzVM -Bogus 1' -OutFile " + TestSupport.Quote(file) + " -PassThru -AsJson",
                "$o.GetType().Name; $j.GetType().Name; $f.Count; $p.GetType().Name; $pj.GetType().Name; $j -ceq $pj; $o.Results[0].Errors[0].Code");
            var output = TestSupport.RunInProcess(script, out var ps);
            using (ps)
            {
                Assert.False(ps.HadErrors);
                Assert.Equal(new[] { "ValidationResult", "String", "0", "ValidationResult", "String", "True", "NamedParameterNotFound" }, output.Select(o => o.ToString()));
            }

            byte[] bytes = File.ReadAllBytes(file);
            Assert.NotEqual(0xEF, bytes[0]);
            Assert.Contains("\"status\":\"invalid\"", Encoding.UTF8.GetString(bytes));
        }

        [Fact]
        public void InputsAreNumberedInOrder()
        {
            string dir = TestSupport.NewDirectory();
            File.WriteAllText(Path.Combine(dir, "b.ps1"), "Get-AzVM -Bogus 1", new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(dir, "a.ps1"), "\r\nGet-AzVM", Encoding.Unicode);
            File.WriteAllText(Path.Combine(dir, "c.txt"), "Get-AzVM");
            string script = string.Join("\n",
                "$w = Test-AzScript -Path " + TestSupport.Quote(Path.Combine(dir, "*.ps1")),
                "$w.Results | ForEach-Object { '' + $_.Index + ':' + $_.Line + ':' + $_.Status }",
                "$p = 'Get-AzVM', 'Get-AzVM -Bogus 1' | Test-AzScript",
                "$p.Results | ForEach-Object { '' + $_.Index + ':' + $_.Status }",
                "$l = Get-ChildItem " + TestSupport.Quote(Path.Combine(dir, "c.txt")) + " | Test-AzScript",
                "$l.Status");
            var output = TestSupport.RunInProcess(script, out var ps);
            using (ps)
            {
                Assert.False(ps.HadErrors, string.Join("; ", ps.Streams.Error));
                Assert.Equal(new[] { "0:2:valid", "1:1:invalid", "0:valid", "1:invalid", "valid" }, output.Select(o => o.ToString()));
            }
        }

        [Fact]
        public void MissingInputIsAnError()
        {
            var output = TestSupport.RunInProcess("Test-AzScript -LiteralPath " + TestSupport.Quote(Path.Combine(TestSupport.NewDirectory(), "nope.ps1")) + "; 'after'", out var ps);
            using (ps)
            {
                Assert.True(ps.HadErrors);
                Assert.DoesNotContain(output, o => o.BaseObject is ValidationResult);
            }
        }

        [Fact]
        public void AzVersionIsInstalledLatestOrARelease()
        {
            string script = string.Join("\n",
                "(Test-AzScript 'Get-AzVM').Versions.Target",
                "(Test-AzScript 'Get-AzVM' -AzVersion latest).Versions.Target",
                "(Test-AzScript 'Get-AzVM' -AzVersion 017.0.0).Versions.Target",
                "foreach ($v in '17', 'newest', '17.0.0.1', '1.2.3 ', '9999999999.0.0', '\u0661\u0667.\u0660.\u0660') { try { Test-AzScript 'Get-AzVM' -AzVersion $v } catch { $_.FullyQualifiedErrorId.Split(',')[0] } }");
            var output = TestSupport.RunInProcess(script, out var ps);
            using (ps)
            {
                Assert.Equal(
                    new[] { "installed", "latest", "17.0.0" }.Concat(Enumerable.Repeat("ParameterArgumentValidationError", 6)),
                    output.Select(o => o.ToString()));
            }
        }
    }
}
