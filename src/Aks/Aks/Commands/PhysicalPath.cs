// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Microsoft.Azure.Commands.Aks.Commands
{
    // .NET Standard 2.0 has no managed API for resolving all symlink and junction components.
    internal static class PhysicalPath
    {
        // These names are for identity comparisons only, never for launching an application.
        internal static string Resolve(string path)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                const uint fileFlagBackupSemantics = 0x02000000;
                const uint volumeNameNt = 2;
                using (var handle = CreateFileW(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero,
                    FileMode.Open, fileFlagBackupSemantics, IntPtr.Zero))
                {
                    if (handle.IsInvalid)
                    {
                        return null;
                    }

                    var buffer = new StringBuilder(512);
                    var count = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, volumeNameNt);
                    if (count >= buffer.Capacity)
                    {
                        buffer.EnsureCapacity(checked((int)count));
                        count = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, volumeNameNt);
                    }
                    return count > 0 && count < buffer.Capacity ? buffer.ToString().TrimEnd('\\') : null;
                }
            }

            var resolved = RealPath(path, IntPtr.Zero);
            if (resolved == IntPtr.Zero)
            {
                return null;
            }
            try
            {
                return Marshal.PtrToStringAnsi(resolved);
            }
            finally
            {
                Free(resolved);
            }
        }

        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [DllImport("libc", EntryPoint = "realpath", ExactSpelling = true)]
        private static extern IntPtr RealPath(string path, IntPtr buffer);

        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [DllImport("libc", EntryPoint = "free", ExactSpelling = true)]
        private static extern void Free(IntPtr buffer);

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern SafeFileHandle CreateFileW(string name, uint access, FileShare share,
            IntPtr security, FileMode creation, uint flags, IntPtr template);

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder path, uint size, uint flags);
    }
}
