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

using Microsoft.Azure.Batch;
using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Batch.Protocol;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.Rest;
using Microsoft.Rest.Serialization;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Newtonsoft.Json;
using System;
using System.ClientModel.Primitives;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;
using BatchSupportedImage = Azure.Compute.Batch.BatchSupportedImage;
using ProxyModels = Microsoft.Azure.Batch.Protocol.Models;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    /// <summary>
    /// The images Get-AzBatchSupportedImage writes must be the same whether Track 1 or Track 2 reads them. Each SDK reads the
    /// same JSON with its own classes here, so no test sends a request.
    /// </summary>
    public class Track2ImageMapperTests
    {
        private const string FullImage = @"{
            'nodeAgentSKUId': 'batch.node.ubuntu 22.04', 'osType': 'windows', 'verificationType': 'unverified',
            'capabilities': [ 'DockerCompatible', null, 'IntelMPIRuntimeInstalled' ], 'batchSupportEndOfLife': '2027-04-30T01:30:00.1234567+02:00',
            'imageReference': {
                'publisher': 'publisher1', 'offer': 'offer1', 'sku': 'sku1', 'version': 'latest', 'exactVersion': '1.2.3',
                'virtualMachineImageId': '/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg1/providers/Microsoft.Compute/galleries/g1/images/i1',
                'sharedGalleryImageId': '/sharedGalleries/g2/images/i2', 'communityGalleryImageId': '/communityGalleries/g3/images/i3'
            }, 'aNewerProperty': 1 }";

        // How Track 1 reads the service's answers. The credentials are never used.
        private static readonly JsonSerializerSettings Track1Settings = new BatchServiceClient(new TokenCredentials("not-used")).DeserializationSettings;

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(FullImage)]
        [InlineData("{}")]
        [InlineData("{ 'capabilities': [], 'imageReference': {} }")]
        [InlineData("{ 'nodeAgentSKUId': null, 'capabilities': null, 'batchSupportEndOfLife': null, 'imageReference': null }")]
        [InlineData("{ 'osType': 'Windows', 'verificationType': 'UNVERIFIED', 'batchSupportEndOfLife': '0001-01-01T00:00:00Z' }")]
        [InlineData("{ 'osType': ' windows ', 'verificationType': '1' }")]
        public void AnImageIsTheSame(string image)
        {
            Assert.Empty(Differences(FakeBatchService.Json(image)));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("osType", "freebsd")]
        [InlineData("osType", "win-dows")]
        [InlineData("osType", "")]
        [InlineData("verificationType", "partly")]
        public void AnUnknownValueIsAnErrorAsToday(string property, string value)
        {
            string image = "{\"" + property + "\":\"" + value + "\"}";

            // Track 1's client puts this error in a SerializationException with this text (AccountOperations).
            JsonSerializationException track1 = Assert.Throws<JsonSerializationException>(() => ReadThroughTrack1(image));
            SerializationException track2 = Assert.Throws<SerializationException>(() => ReadThroughTrack2(image));

            Assert.Equal("Unable to deserialize the response.", track2.Message);
            Assert.Equal(WithoutPosition(track1), WithoutPosition(Assert.IsType<JsonSerializationException>(track2.InnerException)));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheImageReferenceIsReadOnlyAndFitsAPoolAsToday()
        {
            PSImageInformation track1 = ReadThroughTrack1(FakeBatchService.Json(FullImage));
            PSImageInformation track2 = ReadThroughTrack2(FakeBatchService.Json(FullImage));

            Exception today = Record.Exception(() => track1.ImageReference.Sku = "sku2");
            Exception error = Record.Exception(() => track2.ImageReference.Sku = "sku2");
            Assert.IsType<InvalidOperationException>(today);
            Assert.IsType<InvalidOperationException>(error);
            Assert.Equal(today.Message, error.Message);
            Assert.Equal("sku1", track2.ImageReference.Sku);

            // New-AzBatchPool sends what the Track 1 object behind the reference has.
            Assert.Empty(OutputComparer.Compare(
                new PSVirtualMachineConfiguration(track1.ImageReference, track1.NodeAgentSkuId).omObject,
                new PSVirtualMachineConfiguration(track2.ImageReference, track2.NodeAgentSkuId).omObject, "configuration"));
        }

        private static IEnumerable<string> Differences(string image)
        {
            return OutputComparer.Compare(ReadThroughTrack1(image), ReadThroughTrack2(image), "image");
        }

        // Track 1 reads the whole answer, so its error also says where in the answer the value is.
        private static string WithoutPosition(JsonSerializationException error)
        {
            return Regex.Replace(error.Message, " Path '.*", string.Empty);
        }

        private static PSImageInformation ReadThroughTrack1(string image)
        {
            ProxyModels.ImageInformation protocolImage = SafeJsonConvert.DeserializeObject<ProxyModels.ImageInformation>(image, Track1Settings);
            return new PSImageInformation((ImageInformation)Activator.CreateInstance(
                typeof(ImageInformation), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { protocolImage }, null));
        }

        private static PSImageInformation ReadThroughTrack2(string image)
        {
            // "W" is the format of the service's answers.
            return Track2ModelMapper.ToPS(ModelReaderWriter.Read<BatchSupportedImage>(BinaryData.FromString(image), new ModelReaderWriterOptions("W")));
        }
    }
}
