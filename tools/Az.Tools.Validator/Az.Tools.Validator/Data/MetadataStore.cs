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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Data
{
    /// <summary>
    /// The metadata embedded in this assembly (data/ in the module's source folder, compressed by the build). Nothing is
    /// read from disk. Module data is loaded lazily, per module version, and cached for the process.
    /// </summary>
    internal sealed class MetadataStore
    {
        private const string ModulePrefix = "data/modules/";
        private static readonly Lazy<MetadataStore> s_instance = new Lazy<MetadataStore>(() => new MetadataStore());
        // Names that go into proxy function text (G3). Derived from every shipped module version and the dynamic-parameter
        // survey; the proxy integrity test loads them all, so a real name these reject fails the build. \z, not $, so a
        // trailing line break can't pass.
        private static readonly Regex s_cmdletName = new Regex(@"^[A-Za-z][A-Za-z0-9]*-[A-Za-z][A-Za-z0-9]*\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_parameterName = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_parameterAlias = new Regex(@"^[A-Za-z_][A-Za-z0-9_, ]*\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_setName = new Regex(@"^[A-Za-z_][A-Za-z0-9_ .\-]*\z", RegexOptions.CultureInvariant);
        private static readonly string[] s_templateParameters = { "TemplateFile", "TemplateUri", "TemplateObject", "TemplateSpecId" };

        private readonly Assembly _assembly = typeof(MetadataStore).Assembly;
        private readonly IReadOnlyDictionary<string, byte[]> _extra;
        private readonly Dictionary<string, string[]> _names = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _nameCase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<Version>> _versions = new Dictionary<string, List<Version>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _versionText = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<Release> _releases = new List<Release>();
        private readonly Dictionary<string, string> _preview = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _serviceManagement = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _alwaysDynamic = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<DynamicParameter>> _dynamic = new Dictionary<string, List<DynamicParameter>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Dictionary<string, HashSet<string>>> _remaining = new Dictionary<string, Dictionary<string, HashSet<string>>>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, ModuleData> _modules = new ConcurrentDictionary<string, ModuleData>(StringComparer.OrdinalIgnoreCase);

        internal sealed class Release
        {
            public string Version;
            public Dictionary<string, string> Modules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>A dynamic parameter as the survey of the real modules recorded it (no validation attributes).</summary>
        internal sealed class DynamicParameter
        {
            public string Name;
            public string Type;
            public string[] Aliases = Array.Empty<string>();
            public List<(string Set, int Flags, int Position)> Sets = new List<(string, int, int)>();
        }

        public static MetadataStore Instance => s_instance.Value;

        /// <summary>
        /// For tests: the embedded metadata with these resources (gzipped JSON by resource name, such as
        /// data/modules/Az.Test/1.0.0.json.gz or data/releases.json.gz) added or replaced, read and checked as the embedded
        /// ones are. So tests don't depend on which releases the data has.
        /// </summary>
        internal static MetadataStore WithResources(IReadOnlyDictionary<string, byte[]> resources) => new MetadataStore(resources);

        private MetadataStore(IReadOnlyDictionary<string, byte[]> extra = null)
        {
            _extra = extra ?? new Dictionary<string, byte[]>();
            foreach (string resource in _assembly.GetManifestResourceNames().Union(_extra.Keys, StringComparer.Ordinal))
            {
                if (!resource.StartsWith(ModulePrefix, StringComparison.Ordinal) || !resource.EndsWith(".json.gz", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = resource.Substring(ModulePrefix.Length, resource.Length - ModulePrefix.Length - ".json.gz".Length).Split('/');
                if (parts.Length != 2 || !Version.TryParse(parts[1], out Version v))
                {
                    throw new InvalidDataException("Unexpected metadata resource name.");
                }

                if (!_versions.TryGetValue(parts[0], out var list))
                {
                    _versions[parts[0]] = list = new List<Version>();
                }

                list.Add(v);
                _versionText[parts[0] + "/" + v] = parts[1];
            }

            foreach (var list in _versions.Values)
            {
                list.Sort();
            }

            using (var doc = JsonDocument.Parse(Read("data/names.json.gz")))
            {
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    _names[p.Name] = p.Value.ValueKind == JsonValueKind.Array ? Strings(p.Value) : new[] { p.Value.GetString() };
                    _nameCase[p.Name] = p.Name;
                }
            }

            using (var doc = JsonDocument.Parse(Read("data/releases.json.gz")))
            {
                foreach (var r in doc.RootElement.GetProperty("releases").EnumerateArray())
                {
                    var release = new Release { Version = r.GetProperty("version").GetString() };
                    foreach (var m in r.GetProperty("modules").EnumerateObject())
                    {
                        release.Modules[m.Name] = m.Value.GetString();
                    }

                    _releases.Add(release);
                }

                foreach (var m in doc.RootElement.GetProperty("preview").EnumerateObject())
                {
                    _preview[m.Name] = m.Value.GetString();
                }
            }

            _releases.Sort((a, b) => Version.Parse(b.Version).CompareTo(Version.Parse(a.Version)));

            using (var doc = JsonDocument.Parse(Read("data/retired.json.gz")))
            {
                foreach (var n in doc.RootElement.GetProperty("azureServiceManagement").EnumerateArray())
                {
                    _serviceManagement.Add(n.GetString());
                }
            }

            using (var doc = JsonDocument.Parse(Read("data/dynamic-parameters.json.gz")))
            {
                ParseDynamic(doc.RootElement, _alwaysDynamic, _dynamic, _remaining);
            }
        }

        /// <summary>
        /// The dynamic-parameter survey: names always dynamic, per cmdlet its other dynamic parameters, and (optional) per
        /// cmdlet the parameters that take remaining arguments and in which sets.
        /// </summary>
        internal static void ParseDynamic(
            JsonElement root,
            HashSet<string> alwaysDynamic,
            Dictionary<string, List<DynamicParameter>> dynamic,
            Dictionary<string, Dictionary<string, HashSet<string>>> remaining = null)
        {
            foreach (var n in root.GetProperty("alwaysDynamic").EnumerateArray())
            {
                alwaysDynamic.Add(Checked(n.GetString(), s_parameterName));
            }

            foreach (var c in root.GetProperty("cmdlets").EnumerateObject())
            {
                var list = new List<DynamicParameter>();
                foreach (var p in c.Value.EnumerateArray())
                {
                    var d = new DynamicParameter
                    {
                        Name = Checked(p.GetProperty("name").GetString(), s_parameterName),
                        Type = CheckedType(p.GetProperty("type").GetString()),
                    };
                    if (p.TryGetProperty("aliases", out var a))
                    {
                        d.Aliases = Strings(a).Select(x => Checked(x, s_parameterAlias)).ToArray();
                    }

                    foreach (var s in p.GetProperty("sets").EnumerateArray())
                    {
                        int flags = s[1].GetInt32(), position = s[2].GetInt32();
                        if (flags < 0 || flags > 7 || position < -1)
                        {
                            throw new InvalidDataException("Unexpected parameter set entry in dynamic parameter data.");
                        }

                        d.Sets.Add((Checked(s[0].GetString(), s_setName), flags, position));
                    }

                    list.Add(d);
                }

                dynamic[c.Name] = list;
            }

            if (remaining != null && root.TryGetProperty("remainingArguments", out var r))
            {
                foreach (var c in r.EnumerateObject())
                {
                    var parameters = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var p in c.Value.EnumerateObject())
                    {
                        parameters[Checked(p.Name, s_parameterName)] = new HashSet<string>(Strings(p.Value).Select(s => Checked(s, s_setName)), StringComparer.OrdinalIgnoreCase);
                    }

                    remaining[Checked(c.Name, s_cmdletName)] = parameters;
                }
            }
        }

        /// <summary>Releases covered by the data, newest first.</summary>
        public IReadOnlyList<Release> Releases => _releases;

        /// <summary>The surveyed parameters that take remaining arguments: cmdlet, parameter, sets.</summary>
        internal IReadOnlyDictionary<string, Dictionary<string, HashSet<string>>> RemainingArguments => _remaining;

        public IEnumerable<string> AllNames => _names.Keys;

        public IEnumerable<string> Modules => _versions.Keys;

        public bool IsServiceManagementName(string name) => _serviceManagement.Contains(name);

        /// <summary>Modules defining a command or alias name, in any version of the data.</summary>
        public string[] ModulesFor(string name) => _names.TryGetValue(name, out var m) ? m : Array.Empty<string>();

        public bool IsKnownModule(string module) => _versions.ContainsKey(module);

        /// <summary>True when the newest release's Az module includes this module.</summary>
        public bool InRollup(string module) => _releases[0].Modules.ContainsKey(module);

        /// <summary>A command or alias name as the metadata spells it, or null.</summary>
        public string CanonicalName(string name) => _nameCase.TryGetValue(name, out var n) ? n : null;

        public IReadOnlyList<Version> Versions(string module) =>
            _versions.TryGetValue(module, out var list) ? list : (IReadOnlyList<Version>)Array.Empty<Version>();

        public string VersionText(string module, Version version) =>
            _versionText.TryGetValue(module + "/" + version, out var t) ? t : version.ToString();

        public ModuleData Load(string module, Version version) =>
            _modules.GetOrAdd(module + "/" + version, _ => Parse(Read(ModulePrefix + module + "/" + VersionText(module, version) + ".json.gz")));

        /// <summary>One module version's metadata, with every name that goes into proxy text checked (G3).</summary>
        internal ModuleData Parse(byte[] json)
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = new ModuleData { Module = root.GetProperty("module").GetString(), Version = root.GetProperty("version").GetString() };
            string[] types = Strings(root.GetProperty("types")).Select(CheckedType).ToArray();
            foreach (var c in root.GetProperty("cmdlets").EnumerateArray())
            {
                var cmdlet = new CmdletData { Module = data.Module, Version = data.Version, Name = Checked(c.GetProperty("name").GetString(), s_cmdletName) };
                if (c.TryGetProperty("aliases", out var a))
                {
                    cmdlet.Aliases = Strings(a).Select(x => Checked(x, s_cmdletName)).ToArray();
                }

                if (c.TryGetProperty("defaultSet", out var d))
                {
                    cmdlet.DefaultSet = Checked(d.GetString(), s_setName);
                }

                cmdlet.ShouldProcess = c.TryGetProperty("shouldProcess", out _);
                cmdlet.Paging = c.TryGetProperty("paging", out _);
                _dynamic.TryGetValue(cmdlet.Name, out var extraDynamic);
                foreach (var p in c.GetProperty("parameters").EnumerateArray())
                {
                    var parameter = new ParameterData
                    {
                        Name = Checked(p.GetProperty("name").GetString(), s_parameterName),
                        Type = types[p.GetProperty("type").GetInt32()],
                    };
                    if (p.TryGetProperty("aliases", out var pa))
                    {
                        parameter.Aliases = Strings(pa).Select(x => Checked(x, s_parameterAlias)).ToArray();
                    }

                    if (p.TryGetProperty("validateSet", out var vs))
                    {
                        parameter.ValidateSet = Strings(vs);
                    }

                    if (p.TryGetProperty("min", out var min))
                    {
                        parameter.Minimum = min.GetString();
                    }

                    if (p.TryGetProperty("max", out var max))
                    {
                        parameter.Maximum = max.GetString();
                    }

                    parameter.NotNullOrEmpty = p.TryGetProperty("notNullOrEmpty", out _);
                    parameter.Dynamic = _alwaysDynamic.Contains(parameter.Name) ||
                        (extraDynamic?.Exists(x => string.Equals(x.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)) ?? false);
                    cmdlet.Parameters.Add(parameter);
                }

                foreach (var s in c.GetProperty("sets").EnumerateArray())
                {
                    var set = new SetData { Name = Checked(s.GetProperty("name").GetString(), s_setName) };
                    foreach (var e in s.GetProperty("parameters").EnumerateArray())
                    {
                        int index = e[0].GetInt32();
                        if (index < 0 || index >= cmdlet.Parameters.Count)
                        {
                            throw new InvalidDataException("Parameter index out of range in metadata.");
                        }

                        set.Entries.Add(new SetEntry(index, e[1].GetInt32(), e[2].GetInt32()));
                    }

                    cmdlet.Sets.Add(set);
                }

                AddMissingDynamic(cmdlet, extraDynamic);
                if (_remaining.TryGetValue(cmdlet.Name, out var remaining))
                {
                    MarkRemaining(cmdlet, remaining);
                }

                cmdlet.Template = s_templateParameters.Count(t => cmdlet.Find(t) != null) >= 3;
                data.Cmdlets[cmdlet.Name] = cmdlet;
                foreach (string alias in cmdlet.Aliases)
                {
                    data.Aliases[alias] = cmdlet.Name;
                }
            }

            return data;
        }

        /// <summary>
        /// Adds the surveyed dynamic parameters that the module file doesn't have, such as those a cmdlet creates only in
        /// some sessions (Select-AzContext's -Name exists once the user has saved contexts). Aliases that would clash with
        /// another parameter's name or alias are dropped.
        /// </summary>
        private static void AddMissingDynamic(CmdletData cmdlet, List<DynamicParameter> surveyed)
        {
            if (surveyed == null)
            {
                return;
            }

            foreach (var d in surveyed)
            {
                if (cmdlet.Find(d.Name) != null)
                {
                    continue;
                }

                var taken = new HashSet<string>(cmdlet.Parameters.SelectMany(p => p.Aliases.Append(p.Name)), StringComparer.OrdinalIgnoreCase);
                int index = cmdlet.Parameters.Count;
                cmdlet.Parameters.Add(new ParameterData
                {
                    Name = d.Name,
                    Type = d.Type,
                    Aliases = d.Aliases.Where(a => !taken.Contains(a)).ToArray(),
                    Dynamic = true,
                });
                foreach (var (setName, flags, position) in d.Sets)
                {
                    var set = cmdlet.Sets.Find(s => string.Equals(s.Name, setName, StringComparison.OrdinalIgnoreCase));
                    if (set == null)
                    {
                        cmdlet.Sets.Add(set = new SetData { Name = setName });
                    }

                    set.Entries.Add(new SetEntry(index, flags, position));
                }
            }
        }

        /// <summary>
        /// Flags the surveyed ValueFromRemainingArguments parameters (flag 8) in the sets the survey found them in. The
        /// survey covers the newest release; a module version without that parameter or set is left as it is.
        /// </summary>
        private static void MarkRemaining(CmdletData cmdlet, Dictionary<string, HashSet<string>> remaining)
        {
            foreach (var set in cmdlet.Sets)
            {
                for (int i = 0; i < set.Entries.Count; i++)
                {
                    var e = set.Entries[i];
                    if (remaining.TryGetValue(cmdlet.Parameters[e.Parameter].Name, out var sets) && sets.Contains(set.Name))
                    {
                        set.Entries[i] = new SetEntry(e.Parameter, e.Flags | 8, e.Position);
                    }
                }
            }
        }

        private static string Checked(string value, Regex pattern)
        {
            if (value == null || !pattern.IsMatch(value))
            {
                throw new InvalidDataException("Unexpected name in metadata.");
            }

            return value;
        }

        /// <summary>
        /// A .NET type name as the data writes it: dotted names with nested (+) and generic arity (`n) parts, generic
        /// arguments in single brackets, and [] suffixes. Never assembly-qualified, so resolving one can't load an assembly.
        /// </summary>
        internal static string CheckedType(string value)
        {
            int i = 0;
            if (value == null || !ReadType(value, ref i) || i != value.Length)
            {
                throw new InvalidDataException("Unexpected type name in metadata.");
            }

            return value;
        }

        private static bool ReadType(string s, ref int i)
        {
            static bool Letter(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_';
            if (i >= s.Length || !Letter(s[i]))
            {
                return false;
            }

            while (i < s.Length && (Letter(s[i]) || (s[i] >= '0' && s[i] <= '9') || s[i] == '.' || s[i] == '+' || s[i] == '`'))
            {
                i++;
            }

            if (i + 1 < s.Length && s[i] == '[' && s[i + 1] != ']')
            {
                i++;
                while (true)
                {
                    if (!ReadType(s, ref i))
                    {
                        return false;
                    }

                    if (i < s.Length && s[i] == ',')
                    {
                        i++;
                        continue;
                    }

                    break;
                }

                if (i >= s.Length || s[i] != ']')
                {
                    return false;
                }

                i++;
            }

            while (i + 1 < s.Length && s[i] == '[' && s[i + 1] == ']')
            {
                i += 2;
            }

            return true;
        }

        private byte[] Read(string resource)
        {
            using var stream = _extra.TryGetValue(resource, out var extra)
                ? new MemoryStream(extra)
                : _assembly.GetManifestResourceStream(resource) ?? throw new InvalidDataException("Missing metadata resource " + resource + ".");
            using var gz = new GZipStream(stream, CompressionMode.Decompress);
            using var ms = new MemoryStream();
            gz.CopyTo(ms);
            return ms.ToArray();
        }

        private static string[] Strings(JsonElement array)
        {
            var result = new string[array.GetArrayLength()];
            int i = 0;
            foreach (var e in array.EnumerateArray())
            {
                result[i++] = e.GetString();
            }

            return result;
        }
    }
}
