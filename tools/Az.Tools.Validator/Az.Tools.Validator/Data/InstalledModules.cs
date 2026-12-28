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
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Text.RegularExpressions;
using Microsoft.Azure.PowerShell.Tools.Validator.Parsing;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Data
{
    /// <summary>
    /// Az module versions installed on PSModulePath, from folder names and, for a flat layout or to see what a
    /// module exports, its manifest parsed as data. Never imports, never calls Get-Module.
    /// </summary>
    internal sealed class InstalledModules
    {
        private static readonly Regex s_azModule = new Regex(@"^Az(\.[A-Za-z0-9]+)*$", RegexOptions.CultureInvariant);
        private readonly string[] _roots;
        private readonly Dictionary<string, Installed> _cache = new Dictionary<string, Installed>(StringComparer.OrdinalIgnoreCase);
        private List<Installed> _all;

        internal sealed class Installed
        {
            public string Module;
            public Version Version;
            public string Manifest;
            private ManifestReader.Manifest _read;

            /// <summary>
            /// Whether the manifest lists the name: by name, or by a wildcard that selects it rather than any name. A pattern
            /// that also matches a made-up name with the same verb ('*', 'Get-Az*') says nothing about this one.
            /// </summary>
            public bool Lists(string name)
            {
                var read = Read();
                if (read.Exports.Contains(name))
                {
                    return true;
                }

                int dash = name.IndexOf('-');
                string probe = (dash > 0 ? name.Substring(0, dash) : "Get") + "-AzZqUnlistedProbeName";
                foreach (string p in read.Patterns)
                {
                    try
                    {
                        var pattern = WildcardPattern.Get(p, WildcardOptions.IgnoreCase | WildcardOptions.CultureInvariant);
                        if (pattern.IsMatch(name) && !pattern.IsMatch(probe))
                        {
                            return true;
                        }
                    }
                    catch (WildcardPatternException)
                    {
                    }
                }

                return false;
            }

            /// <summary>The manifest's export lists can't be read exactly: the module may export any name.</summary>
            public bool ExportsUnknown => Read().ExportsUnknown;

            private ManifestReader.Manifest Read() => _read ??= ManifestReader.Read(Manifest);
        }

        public InstalledModules(string psModulePath)
        {
            _roots = (psModulePath ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(Path.IsPathFullyQualified)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>The highest installed version of an Az module, or null.</summary>
        public Installed Find(string module)
        {
            if (!s_azModule.IsMatch(module))
            {
                return null;
            }

            if (_cache.TryGetValue(module, out var hit))
            {
                return hit;
            }

            Installed best = null;
            foreach (string root in _roots)
            {
                string dir = Path.Combine(root, module);
                if (!FileGate.DirectoryExists(dir))
                {
                    continue;
                }

                foreach (string sub in FileGate.Directories(dir, "*"))
                {
                    string manifest = Path.Combine(sub, module + ".psd1");
                    if (Version.TryParse(Path.GetFileName(sub), out Version v) && (best == null || v > best.Version) && FileGate.FileExists(manifest))
                    {
                        best = new Installed { Module = module, Version = v, Manifest = manifest };
                    }
                }

                string flat = Path.Combine(dir, module + ".psd1");
                if (FileGate.FileExists(flat) && Version.TryParse(ManifestReader.Read(flat).ModuleVersion, out Version fv) && (best == null || fv > best.Version))
                {
                    best = new Installed { Module = module, Version = fv, Manifest = flat };
                }
            }

            _cache[module] = best;
            return best;
        }

        /// <summary>Every installed Az module (highest version each). Read only when an unknown Verb-Az name needs it.</summary>
        public IReadOnlyList<Installed> All()
        {
            if (_all != null)
            {
                return _all;
            }

            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string root in _roots)
            {
                if (FileGate.DirectoryExists(root))
                {
                    foreach (string d in FileGate.Directories(root, "Az.*"))
                    {
                        names.Add(Path.GetFileName(d));
                    }
                }
            }

            _all = names.Select(Find).Where(i => i != null).ToList();
            return _all;
        }
    }
}
