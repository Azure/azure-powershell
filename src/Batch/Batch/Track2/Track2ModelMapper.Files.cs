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

using Azure.Core;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Rest;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Reflection;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    internal static partial class Track2ModelMapper
    {
        // PSFileProperties wraps a read-only Track 1 object. Only this constructor can fill it.
        private static readonly ConstructorInfo FilePropertiesFromProtocol = typeof(T1.FileProperties).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.FileProperties) }, null);

        internal static PSNodeFile ToPS(NodeFileOperationParameters file, ResponseHeaders headers)
        {
            // Both HEAD operations have the same headers. Use Track 1's RFC 1123 converters and keep the
            // percent-encoded URL as text. In particular, a Linux file has no ocp-creation-time.
            JObject json = new JObject();
            foreach (HttpHeader header in headers)
            {
                json[header.Name] = header.Value;
            }

            T1P.FileGetPropertiesFromTaskHeaders values;
            try
            {
                values = json.ToObject<T1P.FileGetPropertiesFromTaskHeaders>(new JsonSerializer { DateTimeZoneHandling = DateTimeZoneHandling.Utc });
            }
            catch (JsonException ex)
            {
                throw new SerializationException("Unable to deserialize the headers.", json.ToString(), ex);
            }

            var properties = new T1P.FileProperties(values.LastModified.GetValueOrDefault(), values.ContentLength.GetValueOrDefault(),
                values.OcpCreationTime, values.ContentType, values.OcpBatchFileMode);
            return new PSNodeFile(file, values.OcpBatchFileIsdirectory, values.OcpBatchFileUrl, ToPS(properties));
        }

        internal static PSNodeFile ToPS(Track2Owner owner, ListNodeFileOptions lookup, T2.BatchNodeFile file)
        {
            T2.FileProperties values = file.Properties;
            PSFileProperties properties = values == null ? null : ToPS(new T1P.FileProperties(
                values.LastModified.UtcDateTime, values.ContentLength, values.CreationTime?.UtcDateTime, values.ContentType, values.FileMode));
            return new PSNodeFile(new NodeFileOperationParameters(owner, lookup, file.Name),
                file.IsDirectory, ToUrl(file.Uri), properties);
        }

        private static PSFileProperties ToPS(T1P.FileProperties properties)
        {
            return new PSFileProperties((T1.FileProperties)FilePropertiesFromProtocol.Invoke(new object[] { properties }));
        }
    }
}
