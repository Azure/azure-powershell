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
using System.Reflection;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// The result of Test-AzBatchAutoScale.
    /// </summary>
    internal static partial class Track2ModelMapper
    {
        // PSAutoScaleRun shows a Track 1 object, and only this internal constructor makes one, as with the images.
        private static readonly ConstructorInfo AutoScaleRunFromProtocol = typeof(T1.AutoScaleRun).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1P.AutoScaleRun) }, null);

        internal static PSAutoScaleRun ToPS(T2.AutoScaleRun run)
        {
            T1P.AutoScaleRun protocolRun = new T1P.AutoScaleRun(
                timestamp: ToDateTime(run.Timestamp),
                results: run.Results,
                error: ToProtocol(run.Error));

            return new PSAutoScaleRun((T1.AutoScaleRun)AutoScaleRunFromProtocol.Invoke(new object[] { protocolRun }));
        }

        private static T1P.AutoScaleRunError ToProtocol(T2.AutoScaleRunError error)
        {
            return error == null ? null : new T1P.AutoScaleRunError(
                code: error.Code,
                message: error.Message,
                // A null in the list stays there, as with Track 1.
                values: ToList(error.Values, value => value == null ? null : new T1P.NameValuePair(value.Name, value.Value)));
        }
    }
}
