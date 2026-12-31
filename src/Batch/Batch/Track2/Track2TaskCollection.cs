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
using Microsoft.Azure.Batch.Common;
using Microsoft.Rest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using T1 = Microsoft.Azure.Batch;
using T1P = Microsoft.Azure.Batch.Protocol.Models;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// Adds many tasks to a job through Track 2, by the rules of Track 1 (AddTasksWorkflowManager). Track 2's own method for this
    /// (CreateTasks) has other rules: when the service refuses a whole request, such as for a job that doesn't exist, it hides
    /// the error. Track 1's rules:
    /// - Up to 100 tasks in a request, and one request after the other. If a request is too large, its tasks go to the end of
    ///   the queue, and from then on a request has at most half as many tasks.
    /// - A task that hit an error inside the service goes to the end of the queue, without a wait and without a limit.
    /// - A task that exists already counts as added.
    /// - Any other error ends it, also an answer without results. The tasks that were added before stay.
    /// </summary>
    internal static class Track2TaskCollection
    {
        // Only these internal constructors make Track 1's own errors. A script can look into them, so they have to be the same.
        private static readonly ConstructorInfo AddTaskResultFromProtocol = typeof(T1.AddTaskResult).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(T1.CloudTask), typeof(int), typeof(T1P.TaskAddResult) }, null);

        private static readonly ConstructorInfo ParallelOperationsExceptionWithMessage = typeof(T1.ParallelOperationsException).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(IEnumerable<Exception>) }, null);

        internal static void Add(T2.BatchClient client, string jobId, IEnumerable<T1.CloudTask> tasks, CancellationToken stopToken)
        {
            // As with Track 1, enumeration errors stop the call before sending; IDs and conversions are checked one request at a time.
            Queue<TaskToAdd> remaining = new Queue<TaskToAdd>(tasks.Select(task => new TaskToAdd(task)));
            int maxCount = T1.Constants.MaxTasksInSingleAddTaskCollectionRequest;
            while (remaining.Count > 0)
            {
                // Tasks that always hit an error inside the service would go on forever.
                stopToken.ThrowIfCancellationRequested();

                // The service's results have only the ID of their task. If a request would have an ID twice, or a task without
                // an ID, it ends here, and this error isn't put in another one as those below.
                Dictionary<string, TaskToAdd> request = new Dictionary<string, TaskToAdd>();
                while (request.Count < maxCount && remaining.Count > 0)
                {
                    TaskToAdd next = remaining.Dequeue();
                    request.Add(next.Task.Id, next);
                }

                try
                {
                    IEnumerable<TaskToAdd> again;
                    var response = Send(client, jobId, request.Values, stopToken);
                    if (response == null)
                    {
                        maxCount = Math.Min(maxCount, request.Count / 2);
                        again = request.Values;
                    }
                    else
                    {
                        // As in Track 1, a missing results list fails on enumeration. Never resend an accepted request.
                        var results = Track2ModelMapper.ToList(response.Value.Results, Track2ModelMapper.ToProtocol);
                        again = TasksToTryAgain(results, request, stopToken);
                    }

                    foreach (TaskToAdd task in again)
                    {
                        remaining.Enqueue(task);
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    throw (Exception)ParallelOperationsExceptionWithMessage.Invoke(
                        new object[] { "One or more requests to the Azure Batch service failed.", new[] { e } });
                }
            }
        }

        /// <summary>
        /// Sends one request and returns the service's result for each task, or null if the request was too large.
        /// </summary>
        private static Response<T2.BatchCreateTaskCollectionResult> Send(T2.BatchClient client, string jobId, ICollection<TaskToAdd> tasks, CancellationToken stopToken)
        {
            T2.BatchTaskGroup taskGroup = new T2.BatchTaskGroup(tasks.Select(task => task.ToRequest()));
            if (jobId == null)
            {
                // The ID of a job that was read without it, with -Select. This is Track 1's own error for that.
                throw new ValidationException(ValidationRules.CannotBeNull, "jobId");
            }

            try
            {
                return Track2Errors.Call(() => client.CreateTaskCollection(jobId, taskGroup, cancellationToken: stopToken));
            }
            catch (RequestFailedException e)
            {
                BatchException error = Track2Errors.ToBatchException(e);
                if (error == null)
                {
                    throw;
                }

                if (tasks.Count > 1 && error.RequestInformation?.BatchError?.Code == BatchErrorCodeStrings.RequestBodyTooLarge)
                {
                    return null;
                }

                throw error;
            }
        }

        /// <summary>
        /// The tasks that go into a later request. Track 1's own method decides that for each result. For a task that the service
        /// refused, it throws the error that the customer gets.
        /// </summary>
        private static List<TaskToAdd> TasksToTryAgain(List<T1P.TaskAddResult> results, Dictionary<string, TaskToAdd> tasks, CancellationToken stopToken)
        {
            List<TaskToAdd> again = new List<TaskToAdd>();
            foreach (T1P.TaskAddResult result in results)
            {
                TaskToAdd task = tasks[result.TaskId];
                T1.AddTaskResult track1Result = (T1.AddTaskResult)AddTaskResultFromProtocol.Invoke(new object[] { task.Task, task.RetryCount, result });
                if (T1.AddTaskCollectionResultHandler.DefaultAddTaskCollectionResultHandler(track1Result, stopToken) == T1.AddTaskResultStatus.Retry)
                {
                    task.RetryCount++;
                    again.Add(task);
                }
            }

            return again;
        }

        private sealed class TaskToAdd
        {
            private T2.BatchTaskCreateOptions request;

            internal TaskToAdd(T1.CloudTask task)
            {
                this.Task = task;
            }

            internal T1.CloudTask Task { get; }

            internal int RetryCount { get; set; }

            /// <summary>
            /// The task for a request. As with Track 1, it's made once, and the customer's task is read-only from then on.
            /// </summary>
            internal T2.BatchTaskCreateOptions ToRequest()
            {
                if (this.request == null)
                {
                    this.request = Track2ModelMapper.ToTrack2(this.Task);
                    Track2ModelMapper.FreezeTrack1Settings(this.Task);
                }

                return this.request;
            }
        }
    }
}
