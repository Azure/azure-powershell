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

using System.Text;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Parsing
{
    /// <summary>Decodes script bytes: UTF-8 (BOM optional), or UTF-16 and UTF-32 with a BOM.</summary>
    internal static class InputDecoder
    {
        private static readonly Encoding s_strictUtf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
        private static readonly Encoding s_lenientUtf8 = new UTF8Encoding(false, throwOnInvalidBytes: false);

        /// <summary>Decodes; invalid UTF-8 is replaced (U+FFFD) and reported, never thrown (S10).</summary>
        public static string Decode(byte[] bytes, out bool invalidUtf8)
        {
            invalidUtf8 = false;
            if (Starts(bytes, 0xFF, 0xFE, 0x00, 0x00))
            {
                return new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4);
            }

            if (Starts(bytes, 0x00, 0x00, 0xFE, 0xFF))
            {
                return new UTF32Encoding(true, true).GetString(bytes, 4, bytes.Length - 4);
            }

            if (Starts(bytes, 0xFF, 0xFE))
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }

            if (Starts(bytes, 0xFE, 0xFF))
            {
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }

            int start = Starts(bytes, 0xEF, 0xBB, 0xBF) ? 3 : 0;
            try
            {
                return s_strictUtf8.GetString(bytes, start, bytes.Length - start);
            }
            catch (DecoderFallbackException)
            {
                invalidUtf8 = true;
                return s_lenientUtf8.GetString(bytes, start, bytes.Length - start);
            }
        }

        private static bool Starts(byte[] bytes, params byte[] prefix)
        {
            if (bytes.Length < prefix.Length)
            {
                return false;
            }

            for (int i = 0; i < prefix.Length; i++)
            {
                if (bytes[i] != prefix[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
