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
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Runtime.InteropServices;
using Microsoft.Azure.Commands.Common.Exceptions;

namespace Microsoft.Azure.Commands.Aks.Commands
{
    internal static class Utilities
    {
        internal static string ResolveApplication(SessionState session, string name)
        {
            var fileName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? name + ".exe" : name;
            var applications = session.InvokeCommand.GetCommands(fileName, CommandTypes.Application, false)
                .OfType<ApplicationInfo>().Select(application => application.Path);

            return SelectApplication(fileName, applications, Environment.GetEnvironmentVariable("PATH"),
                Environment.CurrentDirectory, session.Path.CurrentFileSystemLocation.ProviderPath);
        }

        internal static string SelectApplication(string fileName, IEnumerable<string> applications, string searchPath,
            string processDirectory, string shellDirectory)
        {
            string NormalizeDirectory(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);

            var windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            var comparer = windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var directories = new HashSet<string>(comparer);
            foreach (var entry in (searchPath ?? string.Empty).Split(Path.PathSeparator))
            {
                var directory = windows ? entry.Trim('"').Replace('/', '\\') : entry;
                // On Windows, rooted paths such as C:tools and \tools still depend on the working directory.
                if (!Path.IsPathRooted(directory) || (windows && Path.GetPathRoot(directory).Length < 3))
                {
                    continue;
                }
                directories.Add(NormalizeDirectory(directory));
            }

            // Set-Location need not change the process working directory.
            directories.Remove(NormalizeDirectory(processDirectory));
            directories.Remove(NormalizeDirectory(shellDirectory));
            foreach (var application in applications)
            {
                if (!Path.IsPathRooted(application))
                {
                    continue;
                }
                var fullPath = Path.GetFullPath(application);
                if (comparer.Equals(Path.GetFileName(fullPath), fileName) &&
                    directories.Contains(Path.GetDirectoryName(fullPath).TrimEnd(Path.DirectorySeparatorChar)))
                {
                    return fullPath;
                }
            }

            var message = string.Format(Properties.Resources.AksApplicationNotFound, fileName);
            throw new AzPSApplicationException(message, desensitizedMessage: message);
        }

        public static string GetParentResourceName(string parentResource, string parameterSource)
        {
            if (string.IsNullOrWhiteSpace(parentResource))
                throw new AzPSArgumentNullException(
                    Properties.Resources.ParentResourceMustNotBeEmpty,
                    parameterSource,
                    desensitizedMessage: Properties.Resources.ParentResourceMustNotBeEmpty);

            var items = parentResource.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

            return items.Length > 0 ? items[items.Length - 1] : null;
        }

        public static Dictionary<string, List<string>> HashtableToDictionary(Hashtable table)
        {
            Dictionary<string, List<string>> dict = new Dictionary<string, List<string>>();
            if (table == null)
            {
                return dict;
            }
            foreach (var key in table.Keys)
            {
                List<string> values = new List<string>();
                foreach (var value in (object[])table[key])
                {
                    values.Add(value.ToString());
                }
                dict.Add(key.ToString(), values);
            }
            return dict;
        }
    }
}
