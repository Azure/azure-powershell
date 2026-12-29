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

namespace Microsoft.Azure.PowerShell.Tools.Validator.Data
{
    /// <summary>A cmdlet parameter, as the module files in data/ record it.</summary>
    internal sealed class ParameterData
    {
        public string Name;
        public string Type;
        public string[] Aliases = Array.Empty<string>();
        public string[] ValidateSet;
        public string Minimum;
        public string Maximum;
        public bool NotNullOrEmpty;
        public bool Dynamic;

        public bool IsSwitch => Type == "System.Management.Automation.SwitchParameter";

        public bool IsSecureString => Type == "System.Security.SecureString";
    }

    /// <summary>One parameter's attributes in one parameter set.</summary>
    internal readonly struct SetEntry
    {
        public SetEntry(int parameter, int flags, int position)
        {
            Parameter = parameter;
            Flags = flags;
            Position = position;
        }

        public int Parameter { get; }

        public int Flags { get; }

        public int Position { get; }

        public bool Mandatory => (Flags & 1) != 0;

        public bool FromPipeline => (Flags & 2) != 0;

        public bool FromPipelineByPropertyName => (Flags & 4) != 0;

        /// <summary>ValueFromRemainingArguments, from data/dynamic-parameters.json (the module files don't record it).</summary>
        public bool FromRemainingArguments => (Flags & 8) != 0;
    }

    internal sealed class SetData
    {
        public const string AllSets = "__AllParameterSets";

        public string Name;
        public List<SetEntry> Entries = new List<SetEntry>();
    }

    internal sealed class CmdletData
    {
        public string Module;
        public string Version;
        public string Name;
        public string DefaultSet;
        public string[] Aliases = Array.Empty<string>();
        public bool ShouldProcess;
        public bool Paging;
        public List<ParameterData> Parameters = new List<ParameterData>();
        public List<SetData> Sets = new List<SetData>();

        /// <summary>A deployment cmdlet (at least 3 of the 4 template parameters): its unknown parameters come from the template.</summary>
        public bool Template;

        /// <summary>True when a parameter takes the arguments nothing else binds (ValueFromRemainingArguments) in some set.</summary>
        public bool TakesRemainingArguments => Sets.Exists(s => s.Entries.Exists(e => e.FromRemainingArguments));

        /// <summary>The parameter that takes the arguments nothing else binds in a parameter set, or null.</summary>
        public string RemainingIn(string set)
        {
            foreach (var s in Sets)
            {
                if (s.Name == SetData.AllSets || string.Equals(s.Name, set, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var e in s.Entries)
                    {
                        if (e.FromRemainingArguments)
                        {
                            return Parameters[e.Parameter].Name;
                        }
                    }
                }
            }

            return null;
        }

        public ParameterData Find(string name)
        {
            foreach (var p in Parameters)
            {
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }
            }

            return null;
        }
    }

    internal sealed class ModuleData
    {
        public string Module;
        public string Version;
        public Dictionary<string, CmdletData> Cmdlets = new Dictionary<string, CmdletData>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public CmdletData Resolve(string name)
        {
            if (Cmdlets.TryGetValue(name, out var c))
            {
                return c;
            }

            return Aliases.TryGetValue(name, out var target) ? Cmdlets[target] : null;
        }
    }
}
