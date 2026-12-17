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
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>
    /// Missing mandatory parameters and parameter-set choice. Viable sets contain every bound parameter.
    /// (a) A parameter mandatory in every viable set, not bound and not pipeline-supplied, is missing. (b) For a
    /// standalone command with several viable sets, what PowerShell does at run time: the default set wins if viable;
    /// otherwise it ignores all-sets mandatory parameters and uses the one viable set whose own mandatory parameters are
    /// given; otherwise AmbiguousParameterSet.
    /// </summary>
    internal sealed class SetModel
    {
        private readonly Dictionary<string, Dictionary<string, (bool Mandatory, bool Pipe)>> _sets =
            new Dictionary<string, Dictionary<string, (bool, bool)>>(StringComparer.OrdinalIgnoreCase);

        private readonly List<string> _allSetsMandatory = new List<string>();
        private readonly string _default;

        public SetModel(CmdletData cmdlet)
        {
            var allSets = new Dictionary<string, (bool, bool)>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in cmdlet.Sets)
            {
                var map = s.Name == SetData.AllSets ? allSets : new Dictionary<string, (bool, bool)>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in s.Entries)
                {
                    map[cmdlet.Parameters[e.Parameter].Name] = (e.Mandatory, e.FromPipeline || e.FromPipelineByPropertyName);
                    if (s.Name == SetData.AllSets && e.Mandatory)
                    {
                        _allSetsMandatory.Add(cmdlet.Parameters[e.Parameter].Name);
                    }
                }

                if (s.Name != SetData.AllSets)
                {
                    _sets[s.Name] = map;
                }
            }

            // Parameters in no set at all belong to every set, not mandatory.
            var inAnySet = new HashSet<string>(cmdlet.Sets.SelectMany(s => s.Entries.Select(e => cmdlet.Parameters[e.Parameter].Name)), StringComparer.OrdinalIgnoreCase);
            foreach (var p in cmdlet.Parameters.Where(p => !inAnySet.Contains(p.Name)))
            {
                allSets[p.Name] = (false, false);
            }

            if (_sets.Count == 0)
            {
                _sets[SetData.AllSets] = allSets;
            }
            else
            {
                foreach (var map in _sets.Values)
                {
                    foreach (var kv in allSets)
                    {
                        map.TryAdd(kv.Key, kv.Value);
                    }
                }
            }

            // A default set that declares no parameters of its own isn't in the metadata, but PowerShell still uses it.
            _default = cmdlet.DefaultSet;
            if (_default != null && !_sets.ContainsKey(_default) && _sets.Count > 0 && !_sets.ContainsKey(SetData.AllSets))
            {
                _sets[_default] = new Dictionary<string, (bool, bool)>(allSets, StringComparer.OrdinalIgnoreCase);
            }
        }

        internal sealed class Outcome
        {
            public List<string> Viable = new List<string>();

            /// <summary>Rule (a).</summary>
            public List<string> Missing = new List<string>();

            /// <summary>Rule (b): the set PowerShell would use and what it would still need.</summary>
            public string ChosenSet;
            public List<string> ChosenMissing = new List<string>();
            public bool Ambiguous;
        }

        public Outcome Evaluate(ICollection<string> bound, bool downstream)
        {
            var result = new Outcome();
            result.Viable = _sets.Keys.Where(s => bound.All(b => _sets[s].ContainsKey(b))).OrderBy(s => s, StringComparer.Ordinal).ToList();
            if (result.Viable.Count == 0)
            {
                return result;
            }

            List<string> MissingIn(string set) => _sets[set]
                .Where(kv => kv.Value.Mandatory && !bound.Contains(kv.Key, StringComparer.OrdinalIgnoreCase) && !(downstream && kv.Value.Pipe))
                .Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();

            var perSet = result.Viable.Select(MissingIn).ToList();
            result.Missing = perSet.Skip(1).Aggregate(perSet[0], (acc, m) => acc.Intersect(m, StringComparer.OrdinalIgnoreCase).ToList());
            if (downstream || result.Viable.Count < 2)
            {
                return result;
            }

            if (_default != null && result.Viable.Contains(_default, StringComparer.OrdinalIgnoreCase))
            {
                result.ChosenSet = _default;
                result.ChosenMissing = MissingIn(_default);
                return result;
            }

            var own = result.Viable.Where(s => !MissingIn(s).Except(_allSetsMandatory, StringComparer.OrdinalIgnoreCase).Any()).ToList();
            if (own.Count == 1)
            {
                result.ChosenSet = own[0];
                result.ChosenMissing = MissingIn(own[0]);
            }
            else
            {
                result.Ambiguous = true;
            }

            return result;
        }
    }
}
