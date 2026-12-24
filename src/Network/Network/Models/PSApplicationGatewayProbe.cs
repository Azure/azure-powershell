//
// Copyright (c) Microsoft.  All rights reserved.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//

using Microsoft.WindowsAzure.Commands.Common.Attributes;
using Newtonsoft.Json;

namespace Microsoft.Azure.Commands.Network.Models
{
    public class PSApplicationGatewayProbe : PSChildResource
    {
        [Ps1Xml(Target = ViewControl.Table)]
        public string Protocol { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public string Host { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public string Path { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public int? Interval { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public int? Timeout { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public int? UnhealthyThreshold { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public bool? PickHostNameFromBackendHttpSettings { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public int? MinServers { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public int? Port { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public bool? EnableProbeProxyProtocolHeader { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public string ServerNameIndication { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public bool? PickServerNameIndicationFromBackendSettings { get; set; }
        public PSApplicationGatewayProbeHealthResponseMatch Match { get; set; }
        [Ps1Xml(Target = ViewControl.Table)]
        public string ProvisioningState { get; set; }
        public string Type { get; set; }

        [JsonIgnore]
        public string MatchText
        {
            get { return JsonConvert.SerializeObject(Match, Formatting.Indented, new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }); }
        }
    }
}
