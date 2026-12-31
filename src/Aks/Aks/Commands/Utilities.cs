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
            var windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            var comparer = windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var message = string.Format(Properties.Resources.AksApplicationNotFound, fileName);
            // Set-Location need not change the process working directory. Neither may be selected through an alias.
            var workingDirectories = new HashSet<string>(comparer)
            {
                PhysicalPath.Resolve(processDirectory),
                PhysicalPath.Resolve(shellDirectory)
            };
            if (workingDirectories.Contains(null))
            {
                throw new AzPSApplicationException(message, desensitizedMessage: message);
            }

            var directories = new HashSet<string>(comparer);
            foreach (var entry in (searchPath ?? string.Empty).Split(Path.PathSeparator))
            {
                var directory = windows ? entry.Trim('"').Replace('/', '\\') : entry;
                if (!IsAbsolute(directory))
                {
                    continue;
                }
                var resolved = PhysicalPath.Resolve(directory);
                if (resolved != null && !workingDirectories.Contains(resolved))
                {
                    directories.Add(resolved);
                }
            }

            foreach (var application in applications)
            {
                if (!IsAbsolute(application) || !comparer.Equals(Path.GetFileName(application), fileName))
                {
                    continue;
                }
                var fullPath = Path.GetFullPath(application);
                var directory = PhysicalPath.Resolve(Path.GetDirectoryName(fullPath));
                if (!directories.Contains(directory))
                {
                    continue;
                }

                // A file link can also redirect an otherwise valid installation into a working directory.
                var target = PhysicalPath.Resolve(fullPath);
                if (target == null || workingDirectories.Contains(Path.GetDirectoryName(target)))
                {
                    continue;
                }

                // On Unix, collapsing ".." before following a directory link can select a different file.
                if (comparer.Equals(application, fullPath) || comparer.Equals(target, PhysicalPath.Resolve(application)))
                {
                    return fullPath;
                }
            }

            throw new AzPSApplicationException(message, desensitizedMessage: message);

            // On Windows, rooted paths such as C:tools and \tools still depend on the working directory.
            bool IsAbsolute(string path) => Path.IsPathRooted(path) && (!windows || Path.GetPathRoot(path).Length >= 3);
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
