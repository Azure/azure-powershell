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
using System.Collections.Generic;
using System.Reflection;
using T1 = Microsoft.Azure.Batch;
using T2 = Azure.Compute.Batch;

namespace Microsoft.Azure.Commands.Batch.Track2
{
    /// <summary>
    /// The owner of an object that Track 2 (Azure.Compute.Batch) read: the account, and the clients that the context had then. The
    /// calls for the object go there, whatever context a cmdlet has. An object from Track 1 (Microsoft.Azure.Batch) brings its
    /// client in the same way. All objects of one read have the same owner.
    /// </summary>
    internal sealed class Track2Owner
    {
        private readonly T1.BatchClient track1Client;
        private readonly IEnumerable<T1.BatchClientBehavior> track1Behaviors;

        /// <param name="context">The context for the read.</param>
        /// <param name="withTrack1Objects">Whether the objects have a Track 1 object inside. Only node files don't.</param>
        internal Track2Owner(BatchAccountContext context, bool withTrack1Objects = true)
        {
            this.Context = context;
            lock (context.ClientLock)
            {
                if (withTrack1Objects)
                {
                    // This opens the client, but sends nothing.
                    this.track1Client = context.BatchOMClient;
                    this.track1Behaviors = this.track1Client.CustomBehaviors;
                }

                this.Client = context.Track2Client;
            }
        }

        internal BatchAccountContext Context { get; }

        /// <summary>
        /// The client for the calls to Track 2, also for the read itself.
        /// </summary>
        internal T2.BatchClient Client { get; }

        /// <summary>
        /// Whether KeyInUse of the context was changed after the read. That closes both clients, so nothing more can be sent for the
        /// objects. The Track 1 object inside has the error for that.
        /// </summary>
        internal bool IsClosed => !this.Context.IsTrack2Client(this.Client);

        /// <summary>
        /// Makes the object that Track 1 makes from the same answer, with its client inside. The client makes the body of a save, and
        /// it's for .NET code and the calls that stay on Track 1. For the calls to Track 2 it sends nothing.
        /// </summary>
        /// <typeparam name="TAnswer">Track 1's class for the service's answer.</typeparam>
        /// <typeparam name="T">Track 1's class for the object. Only an internal constructor makes one from an answer.</typeparam>
        internal T ToTrack1<TAnswer, T>(TAnswer answer)
        {
            return (T)Constructor(typeof(T), typeof(T1.BatchClient), typeof(TAnswer), typeof(IEnumerable<T1.BatchClientBehavior>))
                .Invoke(new object[] { this.track1Client, answer, this.track1Behaviors });
        }

        /// <summary>
        /// The same for a task or a compute node. The service doesn't return the ID of its job or its pool.
        /// </summary>
        internal T ToTrack1<TAnswer, T>(string parentId, TAnswer answer)
        {
            return (T)Constructor(typeof(T), typeof(T1.BatchClient), typeof(string), typeof(TAnswer), typeof(IEnumerable<T1.BatchClientBehavior>))
                .Invoke(new object[] { this.track1Client, parentId, answer, this.track1Behaviors });
        }

        private static ConstructorInfo Constructor(Type type, params Type[] parameters)
        {
            return type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, parameters, null);
        }
    }
}
