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

namespace Microsoft.Azure.PowerShell.Tools.Validator.Data
{
    /// <summary>
    /// The only way the validator touches the file system (S4, S7): the -Path inputs, module folder names and
    /// manifests on PSModulePath (read as data), and the -OutFile result. Its metadata is embedded in the assembly.
    /// </summary>
    internal static class FileGate
    {
        /// <summary>Test hook: called with the operation and the full path of every access.</summary>
        internal static Action<string, string> Observer;

        public static bool DirectoryExists(string path)
        {
            Observer?.Invoke("exists", path);
            return Directory.Exists(path);
        }

        public static IReadOnlyList<string> Directories(string path, string pattern)
        {
            Observer?.Invoke("list", path);
            try
            {
                return Directory.EnumerateDirectories(path, pattern).OrderBy(d => d, StringComparer.Ordinal).ToList();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                return Array.Empty<string>();
            }
        }

        public static bool FileExists(string path)
        {
            Observer?.Invoke("exists", path);
            return File.Exists(path);
        }

        public static byte[] ReadAllBytes(string path)
        {
            Observer?.Invoke("read", path);
            return File.ReadAllBytes(path);
        }

        /// <summary>Writes through a temporary file in the same folder, then renames it over the target.</summary>
        public static void WriteAtomically(string path, byte[] bytes)
        {
            Observer?.Invoke("write", path);
            string temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temp, bytes);
                File.Move(temp, path, overwrite: true);
            }
            finally
            {
                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }
            }
        }
    }
}
