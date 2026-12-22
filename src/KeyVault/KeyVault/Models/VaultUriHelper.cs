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
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using KeyVaultProperties = Microsoft.Azure.Commands.KeyVault.Properties;

namespace Microsoft.Azure.Commands.KeyVault.Models
{
    internal class VaultUriHelper
    {
        private static readonly Regex DnsLabel = new Regex(@"\A[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\z");

        public VaultUriHelper(string keyVaultDnsSuffix, string managedHsmDnsSuffix = null)
        {
            KeyVaultDnsSuffix = NormalizeSuffix(keyVaultDnsSuffix);
            ManagedHsmDnsSuffix = NormalizeSuffix(managedHsmDnsSuffix);
        }

        public string GetVaultName(string vaultAddress)
        {
            Uri vaultUri = ValidateVaultUri(vaultAddress);
            return vaultUri.Host.Split('.').First();
        }

        public String CreateVaultAddress(string vaultName)
        {
            return CreateVaultUri(vaultName).ToString();
        }

        public string KeyVaultDnsSuffix { get; private set; }
        public string ManagedHsmDnsSuffix { get; private set; }

        private static string NormalizeSuffix(string suffix) => suffix?.Trim().Trim('.').ToLowerInvariant();

        private static bool IsDnsName(string host) =>
            !string.IsNullOrEmpty(host) && host.Split('.').All(label => DnsLabel.IsMatch(label));

        private static string GetHostWithoutRootDot(Uri uri) =>
            uri.Host.EndsWith(".", StringComparison.Ordinal) ? uri.Host.Substring(0, uri.Host.Length - 1) : uri.Host;

        internal static Uri ParseVaultUri(string vaultAddress)
        {
            if (!Uri.TryCreate(vaultAddress, UriKind.Absolute, out Uri vaultUri) ||
                (vaultUri.Scheme != Uri.UriSchemeHttps && vaultUri.Scheme != Uri.UriSchemeHttp) ||
                vaultUri.HostNameType != UriHostNameType.Dns || !IsDnsName(GetHostWithoutRootDot(vaultUri)) ||
                vaultUri.UserInfo.Length != 0 || vaultAddress.Contains("\\"))
                throw new ArgumentException(KeyVaultProperties.Resources.InvalidVaultUri);

            return vaultUri;
        }

        internal bool MatchesEnvironment(Uri vaultUri) =>
            vaultUri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(KeyVaultDnsSuffix) &&
            GetHostWithoutRootDot(vaultUri).EndsWith("." + KeyVaultDnsSuffix, StringComparison.OrdinalIgnoreCase);

        internal Uri ValidateVaultUri(string vaultAddress)
        {
            Uri vaultUri = ParseVaultUri(vaultAddress);
            if (!MatchesEnvironment(vaultUri))
                throw new ArgumentException(string.Format(KeyVaultProperties.Resources.VaultUriEnvironmentMismatch, KeyVaultDnsSuffix));

            return vaultUri;
        }

        private static Uri CreateServiceUri(string name, string suffix)
        {
            if (string.IsNullOrEmpty(name) || !DnsLabel.IsMatch(name))
                throw new ArgumentException(KeyVaultProperties.Resources.InvalidVaultName);
            if (!IsDnsName(suffix))
                throw new ArgumentException(string.Format(KeyVaultProperties.Resources.VaultUriEnvironmentMismatch, suffix));
            return new UriBuilder(Uri.UriSchemeHttps, name + "." + suffix).Uri;
        }

        public Uri CreateVaultUri(string vaultName) => CreateServiceUri(vaultName, KeyVaultDnsSuffix);

        public Uri CreateManagedHsmUri(string name) => CreateServiceUri(name, ManagedHsmDnsSuffix);

        public Uri CreateaMagedHsmKeyUri(Uri mhsmUri, string keyName, string version)
        {
            if (null == mhsmUri)
                throw new ArgumentNullException("mhsmUri");
            if (string.IsNullOrEmpty(keyName))
                throw new ArgumentNullException("keyName");

            string relativePath = new StringBuilder().Append("keys/").Append(keyName).Append("/").Append(version).ToString();
            return new Uri(mhsmUri, relativePath);
        }
    }
}
