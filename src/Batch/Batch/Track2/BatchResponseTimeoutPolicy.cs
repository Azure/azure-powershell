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
using Azure.Core.Pipeline;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Reads the whole answer within the time limit of its try, as Track 1 (Microsoft.Azure.Batch 16.3.1) does. Azure.Core
    /// 1.64.0 stops the limit once the headers are there. Its synchronous calls start it again only after the first part of the
    /// body, and then for each part. So a cmdlet could wait without an end for an answer that stops after its headers. Added
    /// before the transport, where the limit still runs.
    /// </summary>
    internal sealed class BatchResponseTimeoutPolicy : HttpPipelinePolicy
    {
        public override void Process(HttpMessage message, ReadOnlyMemory<HttpPipelinePolicy> pipeline)
        {
            // Canceled when the try's time is over, or by the caller. If the caller ends the wait between two tries, Azure.Core
            // still starts the next one.
            CancellationToken limit = message.CancellationToken;
            ThrowIfCanceled(limit);
            ProcessNext(message, pipeline);
            ReadBody(message, limit);

            // On Windows PowerShell a broken connection can look like EOF. Throw here so the SDK can retry.
            if (message.Request.Method != RequestMethod.Head && message.Response.Status != 204 && message.Response.Status != 304
                && (message.Response.ContentStream?.Length ?? 0) < message.Response.Headers.ContentLengthLong)
            {
                throw new IOException("Unable to read data from the transport connection: The connection was closed.");
            }
        }

        private static void ReadBody(HttpMessage message, CancellationToken limit)
        {
            // Out of the answer, so that only Close closes it. Azure.Core would close a failed body again before the next try, and
            // an error from that would end the call.
            Stream body = message.Response.ContentStream;
            message.Response.ContentStream = null;
            if (body == null || body.CanSeek)
            {
                // It's in memory already.
                if (limit.IsCancellationRequested)
                {
                    Close(body);
                    throw new TaskCanceledException();
                }

                message.Response.ContentStream = body;
                return;
            }

            MemoryStream buffer = new MemoryStream();
            try
            {
                // Closing the stream is the only way to end a read that waits. Azure.Core does the same.
                using (limit.Register(() => Close(body)))
                {
                    body.CopyTo(buffer);
                }
            }
            catch (Exception ex) when (limit.IsCancellationRequested
                && (ex is IOException || ex is ObjectDisposedException || ex is OperationCanceledException || ex is NotSupportedException))
            {
                // Only says that the stream was closed. The error below says why.
            }
            finally
            {
                // After an error too: nobody else has the stream now.
                Close(body);
            }

            // Without an error too: a closed stream can look like the end of the body.
            ThrowIfCanceled(limit);
            buffer.Position = 0;
            message.Response.ContentStream = buffer;
        }

        /// <summary>
        /// Changes nothing. The cmdlets make no asynchronous calls, and Azure.Core limits each part of the body in those.
        /// </summary>
        public override ValueTask ProcessAsync(HttpMessage message, ReadOnlyMemory<HttpPipelinePolicy> pipeline)
        {
            return ProcessNextAsync(message, pipeline);
        }

        // Never throws. HttpClient ignores such an error too, for Track 1. And when the time is over, this runs on a timer's
        // thread, where an error would end PowerShell.
        private static void Close(Stream body)
        {
            try
            {
                body?.Dispose();
            }
            catch (Exception)
            {
                // Nobody needs the stream any more.
            }
        }

        private static void ThrowIfCanceled(CancellationToken limit)
        {
            if (limit.IsCancellationRequested)
            {
                throw new TaskCanceledException();
            }
        }
    }
}
