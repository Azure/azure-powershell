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
using Microsoft.Azure.Commands.Batch.Track2;
using Microsoft.Azure.Management.Batch.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using Xunit;
using Xunit.Abstractions;
using AzureNamedKeyCredential = Azure.AzureNamedKeyCredential;
using Track2BatchClient = Azure.Compute.Batch.BatchClient;
using Track2BatchClientOptions = Azure.Compute.Batch.BatchClientOptions;

namespace Microsoft.Azure.Commands.Batch.Test.Track2
{
    public class Track2ClientTests
    {
        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RetriesAndTimeOutsAreTheSameAsTrack1()
        {
            Track2BatchClientOptions options = new DefaultOptionsContext().DefaultOptions();

            Assert.Equal(RetryMode.Exponential, options.Retry.Mode);
            Assert.Equal(TimeSpan.FromSeconds(1), options.Retry.Delay);
            Assert.Equal(6, options.Retry.MaxRetries);
            Assert.Equal(TimeSpan.FromMinutes(1), options.Retry.NetworkTimeout);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void DerivedContextOptionsKeepSdkLogging()
        {
            // As in custom .NET code: a class derived from the context uses these options for a client of its own.
            Track2BatchClientOptions options = new DefaultOptionsContext().DefaultOptions();
            RecordingHandler service = new RecordingHandler().On("GET /pools/pool1", HttpStatusCode.OK, "{\"id\":\"pool1\",\"vmSize\":\"standard_d2s_v3\",\"state\":\"active\"}");
            options.Transport = new HttpClientTransport(new HttpClient(service));
            Track2BatchClient client = new Track2BatchClient(
                new Uri(FakeBatchService.AccountUrl), new AzureNamedKeyCredential(FakeBatchService.AccountName, FakeBatchService.AccountKey), options);

            // The text of the module's own client goes to such a listener.
            Mock<IServiceClientTracingInterceptor> listener = new Mock<IServiceClientTracingInterceptor>();
            bool wasEnabled = ServiceClientTracing.IsEnabled;
            ServiceClientTracing.IsEnabled = true;
            ServiceClientTracing.AddTracingInterceptor(listener.Object);
            try
            {
                client.GetPool("pool1");
            }
            finally
            {
                ServiceClientTracing.RemoveTracingInterceptor(listener.Object);
                ServiceClientTracing.IsEnabled = wasEnabled;
            }

            Assert.Single(service.Requests);
            Assert.Empty(listener.Invocations);
            Assert.Equal(new Track2BatchClientOptions().Diagnostics.IsLoggingEnabled, options.Diagnostics.IsLoggingEnabled);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("GET", "/jobs/job1/tasks/task1/files/stdout.txt", true)]
        [InlineData("GET", "/pools/pool1/nodes/node1/files/startup/stdout.txt", true)]
        [InlineData("POST", "/jobs/job1/tasks", true)]
        [InlineData("GET", "/jobs/job1/tasks/task1/files", false)]
        [InlineData("HEAD", "/jobs/job1/tasks/task1/files/stdout.txt", false)]
        [InlineData("DELETE", "/pools/pool1/nodes/node1/files/startup/stdout.txt", false)]
        [InlineData("POST", "/jobs/job1/addtaskcollection", false)]
        [InlineData("GET", "/jobs/job1/tasks", false)]
        [InlineData("GET", "/jobs/files/tasks", false)]
        [InlineData("GET", "/pools/pool1", false)]
        [InlineData("POST", "/pools", false)]
        public void ReadingAFileAndAddingATaskGetTheLongTimeOut(string method, string path, bool longRequest)
        {
            HttpMessage message = HttpPipelineBuilder.Build(new Track2BatchClientOptions()).CreateMessage();
            message.Request.Method = RequestMethod.Parse(method);
            message.Request.Uri.Reset(new Uri("https://account.westus.batch.azure.com" + path + "?api-version=2025-06-01"));

            new BatchRequestTimeoutPolicy().OnSendingRequest(message);

            Assert.Equal(longRequest ? TimeSpan.FromMinutes(3) : (TimeSpan?)null, message.NetworkTimeout);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SwitchingKeysGivesANewTrack2ClientAndClosesTheOldOne()
        {
            string primary = Convert.ToBase64String(Encoding.UTF8.GetBytes("primary-key-not-a-real-key-00000"));
            string secondary = Convert.ToBase64String(Encoding.UTF8.GetBytes("secondary-key-not-a-real-key-000"));
            RecordingHandler service = new RecordingHandler();
            Track2TestContext context = new Track2TestContext(null, "account", "https://account.westus.batch.azure.com", service, primary);
            context.SecondaryAccountKey = secondary;

            Microsoft.Azure.Batch.BatchClient track1 = context.BatchOMClient;
            Track2BatchClient first = context.Track2Client;
            Assert.Same(first, context.Track2Client);
            context.KeyInUse = AccountKeyType.Primary;
            Assert.Same(first, context.Track2Client);

            context.KeyInUse = AccountKeyType.Secondary;

            Assert.NotSame(first, context.Track2Client);
            InvalidOperationException error1 = Assert.Throws<InvalidOperationException>(() => track1.JobOperations.GetJob("job1"));
            InvalidOperationException error2 = Assert.Throws<InvalidOperationException>(() => first.GetJob("job1"));
            Assert.Equal(error1.Message, error2.Message);
            Assert.Empty(service.Requests);
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AKeySwitchOnAnotherThreadWaitsUntilAnOwnerHasBothClients()
        {
            using (FakeBatchService service = new FakeBatchService(Mock.Of<ITestOutputHelper>()))
            {
                Thread keySwitch = new Thread(service.SwitchKey);
                // This runs when the owner has only its Track 1 client. A switch that doesn't wait would close just that one.
                service.Context.ConfigureTrack2 = options =>
                {
                    keySwitch.Start();
                    Assert.False(keySwitch.Join(TimeSpan.FromMilliseconds(100)));
                };

                Track2Owner owner = new Track2Owner(service.Context);

                Assert.True(keySwitch.Join(TimeSpan.FromSeconds(30)));
                Assert.True(owner.IsClosed);
            }
        }

        private class DefaultOptionsContext : BatchAccountContext
        {
            public DefaultOptionsContext() : base(null)
            {
            }

            public Track2BatchClientOptions DefaultOptions()
            {
                return this.CreateTrack2ClientOptions();
            }
        }
    }
}
