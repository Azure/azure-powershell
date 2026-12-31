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

using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Rest;
using Microsoft.Rest.Serialization;
using Newtonsoft.Json;
using System.Reflection;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// The images of Get-AzBatchSupportedImage.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        // PSImageInformation shows a Track 1 image, and Track 1 makes one only in this internal constructor, from the class
        // it reads the service's answer into. Calling it gives the same object as today by construction: its image
        // reference is read-only, and New-AzBatchPool can use it.
        private static readonly ConstructorInfo ImageFromProtocolImage = typeof(T1.ImageInformation).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.ImageInformation) }, null);

        internal static PSImageInformation ToPS(T2.BatchSupportedImage image)
        {
            T1P.ImageInformation protocolImage = new T1P.ImageInformation(
                nodeAgentSKUId: image.NodeAgentSkuId,
                imageReference: ToProtocol(image.ImageReference),
                osType: ToProtocolEnum<T1P.OSType>(image.OsType),
                verificationType: ToProtocolEnum<T1P.VerificationType>(image.VerificationType),
                capabilities: ToList(image.Capabilities, capability => capability),
                batchSupportEndOfLife: image.BatchSupportEndOfLife?.UtcDateTime);

            return new PSImageInformation((T1.ImageInformation)ImageFromProtocolImage.Invoke(new object[] { protocolImage }));
        }

        private static T1P.ImageReference ToProtocol(T2.BatchVmImageReference reference)
        {
            return reference == null ? null : new T1P.ImageReference(
                publisher: reference.Publisher,
                offer: reference.Offer,
                sku: reference.Sku,
                version: reference.Version,
                virtualMachineImageId: reference.VirtualMachineImageId?.ToString(),
                exactVersion: reference.ExactVersion,
                sharedGalleryImageId: reference.SharedGalleryImageId,
                communityGalleryImageId: reference.CommunityGalleryImageId);
        }

        /// <summary>
        /// An enum value of the answer, read with Track 1's own converter. So both SDKs accept the same text, and any other text is
        /// today's error, never another value. A value that the service didn't send is null for a nullable enum, and the first value
        /// of any other one.
        /// </summary>
        private static T ToProtocolEnum<T>(object track2Value)
        {
            string value = track2Value?.ToString();
            if (value == null)
            {
                return default(T);
            }

            try
            {
                return SafeJsonConvert.DeserializeObject<T>(JsonConvert.ToString(value));
            }
            catch (JsonException ex)
            {
                throw new SerializationException("Unable to deserialize the response.", ex);
            }
        }
    }
}
