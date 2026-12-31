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

using Azure;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Track2.Workarounds;
using Microsoft.Rest;
using Microsoft.Rest.Serialization;
using Newtonsoft.Json;
using System.Linq;
using System.Reflection;
using System.Text;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// The objects of the compute node cmdlets. Each one shows a Track 1 object, and Track 1 makes that from the class it reads
    /// the service's answer into. So the answer of a Track 2 call is read into the same class, with the same settings. Then
    /// every value is the same as today by construction. The classes of Azure.Compute.Batch can't give all of them: an address
    /// that isn't an IP address is an error there, for example, and the time of an extension's status isn't the text that the
    /// service sent.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        // Track 1 makes its objects only in internal constructors like this one, as with the images.
        private static readonly ConstructorInfo LoginSettingsFromProtocol = typeof(T1.RemoteLoginSettings).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.ComputeNodeGetRemoteLoginSettingsResult) }, null);

        private static readonly ConstructorInfo NodeExtensionFromProtocol = typeof(T1.NodeVMExtension).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.NodeVMExtension) }, null);

        private static readonly ConstructorInfo LogUploadFromProtocol = typeof(T1.UploadBatchServiceLogsResult).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.UploadBatchServiceLogsResult) }, null);

        /// <summary>
        /// Reads an answer as Track 1 does, with its error for an answer that it can't read. The SDK's methods with a
        /// RequestContext give the answer as it is. The others read it into their own class first, which can fail.
        /// </summary>
        /// <param name="answer">The answer from the service.</param>
        /// <param name="hasExtensionSettings">
        /// Whether it can have extension settings. They can be any JSON, so BatchWorkaroundsPolicy has changed them for the SDK's
        /// classes, and the step for requests changes them back. That step also turns our stand-in URLs into their text. Any
        /// other answer has nothing of ours, so it's read as the service sent it.
        /// </param>
        internal static T ReadAsTrack1<T>(Response answer, bool hasExtensionSettings = false)
        {
            byte[] changedBack = hasExtensionSettings ? Track2Workarounds.FixRequest(answer.Content.ToArray()) : null;
            string content = changedBack == null ? answer.Content.ToString() : Encoding.UTF8.GetString(changedBack);
            try
            {
                return SafeJsonConvert.DeserializeObject<T>(content, Track2Errors.Track1AnswerSettings);
            }
            catch (JsonException ex)
            {
                throw new SerializationException("Unable to deserialize the response.", content, ex);
            }
        }

        /// <summary>
        /// The items of a list, with each page read as Track 1 does. So one value that Track 1 can't read fails its whole page, as
        /// today.
        /// </summary>
        internal static Pageable<T> ReadAsTrack1<TItem, T>(Pageable<TItem> items, bool hasExtensionSettings = false)
        {
            return Pageable<T>.FromPages(items.AsPages().Select(page =>
            {
                Response answer = page.GetRawResponse();
                return Page<T>.FromValues(ReadAsTrack1<T1P.Page<T>>(answer, hasExtensionSettings).ToList(), page.ContinuationToken, answer);
            }));
        }

        internal static PSRemoteLoginSettings ToPS(T1P.ComputeNodeGetRemoteLoginSettingsResult settings)
        {
            return new PSRemoteLoginSettings((T1.RemoteLoginSettings)LoginSettingsFromProtocol.Invoke(new object[] { settings }));
        }

        internal static PSNodeVMExtension ToPS(T1P.NodeVMExtension extension)
        {
            return new PSNodeVMExtension((T1.NodeVMExtension)NodeExtensionFromProtocol.Invoke(new object[] { extension }));
        }

        internal static PSStartComputeNodeServiceLogUploadResult ToPS(T2.UploadBatchServiceLogsResult result)
        {
            // A text and a number. The new SDK's class has both as they were sent.
            T1P.UploadBatchServiceLogsResult protocolResult = new T1P.UploadBatchServiceLogsResult(result.VirtualDirectoryName, result.NumberOfFilesUploaded);
            return new PSStartComputeNodeServiceLogUploadResult(
                (T1.UploadBatchServiceLogsResult)LogUploadFromProtocol.Invoke(new object[] { protocolResult }));
        }
    }
}
