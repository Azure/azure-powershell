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

using Microsoft.WindowsAzure.Commands.ScenarioTest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using Xunit;

namespace Microsoft.Azure.Commands.Batch.Test
{
    /// <summary>
    /// Checks the parameter sets of every Az.Batch cmdlet the way PowerShell binds a call. The unit tests set a cmdlet's
    /// properties and run it directly, so they never go through this binding. The parameter sets come from the cmdlet
    /// classes' attributes, read by PowerShell's CommandMetadata (the metadata Get-Command shows), so the test needs no
    /// built module, runspace or Azure.
    /// </summary>
    public class ParameterBindingTests
    {
        private const string AllParameterSets = "__AllParameterSets";

        // Get-AzBatchNodeFile -JobId -TaskId matches Task_Id and Task_ODataFilter and neither is the default set
        // (ComputeNode_Id), so PowerShell can't resolve a parameter set. Fixing it changes which set some calls land in, a
        // breaking change left for a major release.
        // New-AzBatchPool -VirtualMachineConfiguration without -TargetDedicatedComputeNodes or -AutoScaleFormula matches
        // VirtualMachineAndAutoScale and VirtualMachineAndTargetDedicated, and -AutoScaleFormula or
        // -AutoScaleEvaluationInterval without -VirtualMachineConfiguration matches both autoscale sets; the default set
        // (CloudServiceAndTargetDedicated) is in neither pair.
        // Remove these when they're fixed.
        private static readonly string[] KnownProblems =
        {
            "Get-AzBatchNodeFile Task_Id: -BatchContext -JobId -TaskId could be Task_Id or Task_ODataFilter",
            "Get-AzBatchNodeFile Task_ODataFilter: -BatchContext -JobId -TaskId could be Task_Id or Task_ODataFilter",
            "New-AzBatchPool CloudServiceAndAutoScale: -AutoScaleEvaluationInterval -BatchContext -Id -VirtualMachineSize could be CloudServiceAndAutoScale or VirtualMachineAndAutoScale",
            "New-AzBatchPool CloudServiceAndAutoScale: -AutoScaleFormula -BatchContext -Id -VirtualMachineSize could be CloudServiceAndAutoScale or VirtualMachineAndAutoScale",
            "New-AzBatchPool VirtualMachineAndAutoScale: -AutoScaleEvaluationInterval -BatchContext -Id -VirtualMachineSize could be CloudServiceAndAutoScale or VirtualMachineAndAutoScale",
            "New-AzBatchPool VirtualMachineAndAutoScale: -AutoScaleFormula -BatchContext -Id -VirtualMachineSize could be CloudServiceAndAutoScale or VirtualMachineAndAutoScale",
            "New-AzBatchPool VirtualMachineAndAutoScale: -BatchContext -Id -VirtualMachineConfiguration -VirtualMachineSize could be VirtualMachineAndAutoScale or VirtualMachineAndTargetDedicated",
            "New-AzBatchPool VirtualMachineAndTargetDedicated: -BatchContext -Id -VirtualMachineConfiguration -VirtualMachineSize could be VirtualMachineAndAutoScale or VirtualMachineAndTargetDedicated",
        };

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void MandatoryParametersAloneOrWithEachOptionalParameterResolveToOneSet()
        {
            List<string> problems = new List<string>();
            foreach (CommandMetadata cmdlet in Cmdlets())
            {
                foreach (string set in ParameterSets(cmdlet))
                {
                    foreach (List<string> call in Calls(cmdlet, set))
                    {
                        List<string> sets = SetsLeft(cmdlet, call);
                        if (sets.Count != 1)
                        {
                            problems.Add(cmdlet.Name + " " + set + ": " + string.Join(" ", call.Select(name => "-" + name))
                                + " could be " + string.Join(", ", sets.Take(sets.Count - 1)) + " or " + sets.Last());
                        }
                    }
                }
            }

            List<string> newProblems = problems.Except(KnownProblems).ToList();
            Assert.True(newProblems.Count == 0, "PowerShell can't resolve a parameter set for these calls:" + Lines(newProblems));
            List<string> fixedProblems = KnownProblems.Except(problems).ToList();
            Assert.True(fixedProblems.Count == 0, "These calls now resolve to one parameter set; remove them from KnownProblems:" + Lines(fixedProblems));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("New-AzBatchPool", "VirtualMachineAndTargetDedicated", "VirtualMachineConfiguration", "TargetDedicatedComputeNodes")]
        [InlineData("New-AzBatchPool", "VirtualMachineAndTargetDedicated", "VirtualMachineConfiguration", "TargetLowPriorityComputeNodes")]
        [InlineData("New-AzBatchPool", "VirtualMachineAndTargetDedicated", "VirtualMachineConfiguration", "ResizeTimeout")]
        [InlineData("New-AzBatchPool", "VirtualMachineAndAutoScale", "VirtualMachineConfiguration", "AutoScaleFormula")]
        [InlineData("New-AzBatchPool", "VirtualMachineAndAutoScale", "VirtualMachineConfiguration", "AutoScaleEvaluationInterval")]
        public void TwoOptionalParametersTogetherResolveToTheirSet(string name, string set, string first, string second)
        {
            // New-AzBatchPool's virtual machine sets are the only sets a call reaches only with two optional parameters
            // together. If one of them were added to another set by mistake, each alone could still resolve as before (to
            // the default set, or to a call in KnownProblems), while the two together went to another set or none.
            CommandMetadata cmdlet = Assert.Single(Cmdlets(), c => c.Name == name);
            List<string> call = Sorted(cmdlet.Parameters.Values.Where(p => IsMandatory(p, set)).Select(p => p.Name).Concat(new[] { first, second }));

            Assert.Equal(new[] { set }, SetsLeft(cmdlet, call));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("Get-AzBatchNodeFile", "Task_Id", "-BatchContext -JobId -TaskId -Path")]
        [InlineData("Get-AzBatchNodeFile", "Task_ODataFilter", "-BatchContext -JobId -TaskId -Filter")]
        [InlineData("Get-AzBatchNodeFile", "Task_ODataFilter", "-BatchContext -JobId -TaskId -MaxCount")]
        [InlineData("Get-AzBatchNodeFile", "Task_ODataFilter", "-BatchContext -JobId -TaskId -Recursive")]
        [InlineData("Get-AzBatchNodeFile", "ComputeNode_Id", "-BatchContext -PoolId -ComputeNodeId -Path")]
        [InlineData("Get-AzBatchNodeFile", "ComputeNode_ODataFilter", "-BatchContext -PoolId -ComputeNodeId -Filter")]
        [InlineData("Get-AzBatchNodeFile", "ComputeNode_ODataFilter", "-BatchContext -PoolId -ComputeNodeId -MaxCount")]
        [InlineData("Get-AzBatchNodeFile", "ComputeNode_ODataFilter", "-BatchContext -PoolId -ComputeNodeId -Recursive")]
        public void PinnedCallsResolveToTheirSet(string name, string set, string call)
        {
            // MandatoryParametersAloneOrWithEachOptionalParameterResolveToOneSet builds its calls from the parameter sets it
            // checks, so if a parameter were taken out of a set by mistake, the call that gives it would no longer be built,
            // and nothing would fail. So these calls are written out: Get-AzBatchNodeFile by task ID and by node ID with each
            // of its optional parameters, whose requests Files\NodeFileRequestTests checks. Without its last parameter, a call
            // by task ID can't be resolved (KnownProblems) and a call by node ID goes to the default set.
            CommandMetadata cmdlet = Assert.Single(Cmdlets(), c => c.Name == name);
            List<string> given = Sorted(call.Split(' ').Select(parameter => parameter.TrimStart('-')));
            Assert.All(given, parameter => Assert.True(cmdlet.Parameters.ContainsKey(parameter), name + " has no -" + parameter));

            Assert.Equal(new[] { set }, SetsLeft(cmdlet, given));
        }

        /// <summary>
        /// Every cmdlet of the module (its one assembly), by name.
        /// </summary>
        private static IEnumerable<CommandMetadata> Cmdlets()
        {
            return typeof(BatchObjectModelCmdletBase).Assembly.GetExportedTypes()
                .Where(type => !type.IsAbstract && type.IsDefined(typeof(CmdletAttribute), false))
                .Select(type => new CommandMetadata(type))
                .OrderBy(cmdlet => cmdlet.Name, StringComparer.Ordinal);
        }

        /// <summary>
        /// The parameter sets Get-Command lists: the ones the parameters name, and the default set.
        /// </summary>
        private static List<string> ParameterSets(CommandMetadata cmdlet)
        {
            List<string> sets = cmdlet.Parameters.Values.SelectMany(p => p.ParameterSets.Keys)
                .Concat(new[] { cmdlet.DefaultParameterSetName })
                .Where(set => !string.IsNullOrEmpty(set) && set != AllParameterSets)
                .Distinct().OrderBy(set => set, StringComparer.Ordinal).ToList();
            return sets.Count == 0 ? new List<string> { AllParameterSets } : sets;
        }

        /// <summary>
        /// The calls checked for a parameter set, as the names of the parameters given: its mandatory parameters alone, and
        /// with each of its optional parameters on its own. Where the set has a parameter that takes the piped object, that
        /// parameter is given too, as the pipeline would bind it. A parameter that names no set is in all of them
        /// (-DefaultProfile), so it can't change which set a call resolves to and isn't added.
        /// </summary>
        private static IEnumerable<List<string>> Calls(CommandMetadata cmdlet, string set)
        {
            List<ParameterMetadata> parameters = cmdlet.Parameters.Values.Where(p => IsIn(p, set)).ToList();
            List<string> mandatory = parameters.Where(p => IsMandatory(p, set)).Select(p => p.Name).ToList();
            List<string> piped = parameters.Where(p => !IsMandatory(p, set) && TakesThePipedObject(p, set)).Select(p => p.Name).ToList();
            List<string> optional = parameters
                .Where(p => !IsMandatory(p, set) && !piped.Contains(p.Name) && !p.ParameterSets.Keys.All(s => s == AllParameterSets))
                .Select(p => p.Name).ToList();

            yield return Sorted(mandatory);
            if (piped.Count > 0)
            {
                yield return Sorted(mandatory.Concat(piped));
            }

            foreach (string name in optional)
            {
                yield return Sorted(mandatory.Concat(piped).Concat(new[] { name }));
            }
        }

        /// <summary>
        /// The parameter sets PowerShell can still choose from when the cmdlet is called with only the given parameters, by
        /// name, and no pipeline input, as its binder does it (ValidateParameterSets in CmdletParameterBinderController): the
        /// sets that have every given parameter; if more than one, the default set if it's one of them, else the ones whose
        /// mandatory parameters were all given. The call resolves when one set is left.
        /// </summary>
        private static List<string> SetsLeft(CommandMetadata cmdlet, List<string> given)
        {
            List<string> sets = ParameterSets(cmdlet).Where(set => given.All(name => IsIn(cmdlet.Parameters[name], set))).ToList();
            if (sets.Count <= 1)
            {
                return sets;
            }

            if (sets.Contains(cmdlet.DefaultParameterSetName))
            {
                return new List<string> { cmdlet.DefaultParameterSetName };
            }

            return sets.Where(set => cmdlet.Parameters.Values.Where(p => IsMandatory(p, set)).All(p => given.Contains(p.Name))).ToList();
        }

        private static bool IsIn(ParameterMetadata parameter, string set)
        {
            return parameter.ParameterSets.ContainsKey(set) || parameter.ParameterSets.ContainsKey(AllParameterSets);
        }

        private static bool IsMandatory(ParameterMetadata parameter, string set)
        {
            return (parameter.ParameterSets.TryGetValue(set, out ParameterSetMetadata inSet) && inSet.IsMandatory)
                || (parameter.ParameterSets.TryGetValue(AllParameterSets, out ParameterSetMetadata inAll) && inAll.IsMandatory);
        }

        private static bool TakesThePipedObject(ParameterMetadata parameter, string set)
        {
            return (parameter.ParameterSets.TryGetValue(set, out ParameterSetMetadata inSet) && inSet.ValueFromPipeline)
                || (parameter.ParameterSets.TryGetValue(AllParameterSets, out ParameterSetMetadata inAll) && inAll.ValueFromPipeline);
        }

        private static List<string> Sorted(IEnumerable<string> names)
        {
            return names.OrderBy(name => name, StringComparer.Ordinal).ToList();
        }

        private static string Lines(IEnumerable<string> lines)
        {
            return string.Concat(lines.Select(line => Environment.NewLine + "  " + line));
        }
    }
}
