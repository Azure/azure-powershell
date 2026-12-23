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
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>
    /// The embedded metadata plus three synthetic modules, for tests that need a module Az added after its oldest release, a
    /// cmdlet or parameter that changed between module versions, or a parameter set whose abbreviations a new parameter
    /// can't change: the real data has those only by chance, and a data refresh can take them away.
    /// </summary>
    internal static class SyntheticMetadata
    {
        /// <summary>In the newest release only.</summary>
        public const string LaterModule = "Az.ZqLater";
        public const string LaterCmdlet = "Get-AzZqLaterThing";

        /// <summary>
        /// 1.0.0 in every release but the newest, which has 2.0.0: there <see cref="VersionedCmdlet"/> gains a string
        /// parameter, <see cref="AddedParameter"/>, and <see cref="RemovedCmdlet"/> is gone.
        /// </summary>
        public const string VersionedModule = "Az.ZqVersioned";
        public const string OldVersion = "1.0.0";
        public const string NewVersion = "2.0.0";
        public const string VersionedCmdlet = "Get-AzZqVersioned";
        public const string AddedParameter = "Tier";
        public const string RemovedCmdlet = "Get-AzZqRetired";

        /// <summary>
        /// In every release: <see cref="RemoteCmdlet"/> has a string parameter <c>LocalUser</c> and a string array
        /// parameter, <see cref="RemainingParameter"/>, that the survey records as taking remaining arguments.
        /// </summary>
        public const string RemoteModule = "Az.ZqRemote";
        public const string RemoteCmdlet = "Enter-AzZqRemote";
        public const string RemainingParameter = "Argument";

        private static readonly Lazy<MetadataStore> s_store = new Lazy<MetadataStore>(() => Build(spaced: false));
        private static readonly Lazy<MetadataStore> s_spaced = new Lazy<MetadataStore>(() => Build(spaced: true));

        public static MetadataStore Store => s_store.Value;

        /// <summary>
        /// <see cref="Store"/> with the releases renumbered 10.0.0, 20.0.0 and so on, oldest first, so there are always Az
        /// versions between two releases (the real ones can be 17.1.0 and 17.1.1).
        /// </summary>
        public static MetadataStore SpacedReleases => s_spaced.Value;

        private static MetadataStore Build(bool spaced)
        {
            var resources = new Dictionary<string, byte[]>(StringComparer.Ordinal)
            {
                [Resource(LaterModule, "1.0.0")] = Gzip(Module(LaterModule, "1.0.0", (LaterCmdlet, new[] { "Name" }))),
                [Resource(VersionedModule, OldVersion)] = Gzip(Module(VersionedModule, OldVersion, (VersionedCmdlet, new[] { "Name" }), (RemovedCmdlet, new[] { "Name" }))),
                [Resource(VersionedModule, NewVersion)] = Gzip(Module(VersionedModule, NewVersion, (VersionedCmdlet, new[] { "Name", AddedParameter }))),
                [Resource(RemoteModule, "1.0.0")] = Gzip(Module(RemoteModule, "1.0.0", (RemoteCmdlet, new[] { "Name", "LocalUser", RemainingParameter + "[]" }))),
            };

            var names = JsonNode.Parse(Embedded("data/names.json.gz")).AsObject();
            names[LaterCmdlet] = LaterModule;
            names[VersionedCmdlet] = VersionedModule;
            names[RemovedCmdlet] = VersionedModule;
            names[RemoteCmdlet] = RemoteModule;
            resources["data/names.json.gz"] = Gzip(names.ToJsonString());

            var dynamic = JsonNode.Parse(Embedded("data/dynamic-parameters.json.gz")).AsObject();
            dynamic["remainingArguments"][RemoteCmdlet] = new JsonObject { [RemainingParameter] = new JsonArray("__AllParameterSets") };
            resources["data/dynamic-parameters.json.gz"] = Gzip(dynamic.ToJsonString());

            var releases = JsonNode.Parse(Embedded("data/releases.json.gz")).AsObject();
            var list = releases["releases"].AsArray().Select(r => r.AsObject()).OrderBy(r => Version.Parse(r["version"].GetValue<string>())).ToList();
            var newest = list.Last();
            for (int i = 0; i < list.Count; i++)
            {
                var release = list[i];
                var modules = release["modules"].AsObject();
                modules[VersionedModule] = release == newest ? NewVersion : OldVersion;
                modules[RemoteModule] = "1.0.0";
                if (release == newest)
                {
                    modules[LaterModule] = "1.0.0";
                }

                if (spaced)
                {
                    release["version"] = (10 * (i + 1)) + ".0.0";
                }
            }

            resources["data/releases.json.gz"] = Gzip(releases.ToJsonString());
            return MetadataStore.WithResources(resources);
        }

        private static string Resource(string module, string version) => "data/modules/" + module + "/" + version + ".json.gz";

        /// <summary>
        /// A module version in the data's format: string parameters (string arrays when the name ends in <c>[]</c>), in
        /// every parameter set, none mandatory.
        /// </summary>
        private static string Module(string module, string version, params (string Name, string[] Parameters)[] cmdlets) =>
            JsonSerializer.Serialize(new
            {
                module,
                version,
                types = new[] { "System.String", "System.String[]" },
                cmdlets = cmdlets.Select(c => new
                {
                    name = c.Name,
                    parameters = c.Parameters.Select(p => new { name = p.EndsWith("[]", StringComparison.Ordinal) ? p.Substring(0, p.Length - 2) : p, type = p.EndsWith("[]", StringComparison.Ordinal) ? 1 : 0 }),
                    sets = new[] { new { name = "__AllParameterSets", parameters = c.Parameters.Select((_, i) => new[] { i, 0, -1 }) } },
                }),
            });

        /// <summary>An embedded data resource, decompressed.</summary>
        internal static string Embedded(string resource)
        {
            using var stream = typeof(MetadataStore).Assembly.GetManifestResourceStream(resource);
            using var gz = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gz, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private static byte[] Gzip(string json)
        {
            using var ms = new MemoryStream();
            using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                gz.Write(bytes, 0, bytes.Length);
            }

            return ms.ToArray();
        }
    }
}
