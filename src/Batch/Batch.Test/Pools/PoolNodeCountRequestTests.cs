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

using Microsoft.Azure.Batch.Common;
using Microsoft.Azure.Commands.Batch.Models;
using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.PowerShell.Common.Config;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Microsoft.WindowsAzure.Commands.Test.Utilities.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Net;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.Azure.Commands.Batch.Test.Pools
{
    /// <summary>
    /// What Get-AzBatchPoolNodeCount sends to the Batch service, and what it writes for the answers: on Track 2
    /// (Azure.Compute.Batch) as in normal use, and on Track 1 (Microsoft.Azure.Batch) as with a customer's own context class.
    /// </summary>
    public class PoolNodeCountRequestTests : RMTestBase, IDisposable
    {
        private readonly ITestOutputHelper testOutput;

        private readonly FakeBatchService service;

        public PoolNodeCountRequestTests(ITestOutputHelper testOutput)
        {
            this.testOutput = testOutput;
            service = new FakeBatchService(testOutput);
        }

        // Each SDK sends its own version, so it also shows which SDK sent a request.
        private string ApiVersion => service.Context.OnTrack2 ? FakeBatchService.Track2ApiVersion : FakeBatchService.Track1ApiVersion;

        public void Dispose()
        {
            service.Dispose();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheContextOurCmdletsCreateUsesTrack2()
        {
            service.Handler.OnPages("GET /nodecounts", Page(null, "pool1"));
            // The built-in class itself, with a Track 1 client too, as after Get-AzBatchPool. Both of its clients send to the fake
            // service, so a wrong choice shows in the API version and nothing goes out.
            BatchAccountContext context = BatchTestHelpers.CreateBatchContextWithKeys();
            CreatedClients.Copy(service.Context, context);

            List<object> output = FakeBatchService.RunWithoutRequests(
                new GetBatchPoolNodeCountCommand { PoolId = "pool1", BatchContext = context, BatchClient = new BatchClient() });

            FakeBatchService.AssertSent(Assert.Single(service.Requests), "GET", "/nodecounts",
                query: new Dictionary<string, string> { { "$filter", "(poolId eq 'pool1')" } }, apiVersion: FakeBatchService.Track2ApiVersion);
            Assert.Equal(new[] { "pool1" }, PoolIds(output));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(null, null, false)]
        [InlineData(null, null, true)]
        [InlineData("pool1", "(poolId eq 'pool1')", false)]
        [InlineData("pool1", "(poolId eq 'pool1')", true)]
        [InlineData("a'b", "(poolId eq 'a'b')", false)]
        [InlineData("a'b", "(poolId eq 'a'b')", true)]
        [InlineData("a&b=c+d%20e#f?g h/i", "(poolId eq 'a&b=c+d%20e#f?g h/i')", false)]
        [InlineData("a&b=c+d%20e#f?g h/i", "(poolId eq 'a&b=c+d%20e#f?g h/i')", true)]
        public void ThePoolIdGoesIntoTheFilterAsTyped(string poolId, string filter, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            service.Handler.OnPages("GET /nodecounts", Page(null, "pool1"));

            List<object> output = Run(new GetBatchPoolNodeCountCommand { PoolId = poolId });

            // Everything that means something in a URL is escaped, so the ID can't end the filter.
            Assert.Equal(new[] { FirstRequest(filter) }, Sent());
            Assert.Equal(new[] { "pool1" }, PoolIds(output));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void OnlyTheIdOfAPoolObjectIsUsed(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            using (FakeBatchService otherAccount = new FakeBatchService(testOutput))
            {
                // The second pool has no ID, as after Get-AzBatchPool -Select state.
                otherAccount.Handler.OnPages("GET /pools", FakeBatchService.Json("{ 'value': [ { 'id': 'pool1' }, { 'state': 'active' } ] }"));
                List<object> pools = otherAccount.Run(new GetBatchPoolCommand());
                service.Handler.OnPages("GET /nodecounts", Page(null));
                // This context gets a Track 1 client too, as when Get-AzBatchPool uses the same context.
                _ = service.Context.BatchOMClient;
                GetBatchPoolNodeCountCommand cmdlet = new GetBatchPoolNodeCountCommand();

                // One cmdlet gets both pools, one after the other, as from a pipeline.
                foreach (PSCloudPool pool in pools)
                {
                    cmdlet.Pool = pool;
                    Assert.Empty(Run(cmdlet));
                }

                Assert.Equal(new[] { FirstRequest("(poolId eq 'pool1')"), FirstRequest("(poolId eq '')") }, Sent());
                // The client that read the pools sent nothing else.
                Assert.Single(otherAccount.Requests);
            }
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void PoolsPipedFromAnotherAccountAreCountedInTheContextsAccount(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            const string otherUrl = "https://otheraccount.westus.batch.azure.com";
            RecordingHandler otherAccount = new RecordingHandler()
                .OnPages("GET /pools", FakeBatchService.Json("{ 'value': [ { 'id': 'pool1' }, { 'id': 'pool2' } ] }"));
            BatchAccountContext otherContext = new Track2TestContext(null, "otheraccount", otherUrl, otherAccount, FakeBatchService.AccountKey);
            service.Handler.OnPages("GET /nodecounts",
                FakeBatchService.Json("{ 'value': [ { 'poolId': 'pool1', 'dedicated': { 'idle': 3 } } ] }"),
                FakeBatchService.Json("{ 'value': [ { 'poolId': 'pool2', 'dedicated': { 'idle': 5 } } ] }"));

            (List<object> output, List<string> verbose) = PipePoolsToNodeCounts(otherContext, service.Context);

            Assert.Equal(new[] { FirstRequest("(poolId eq 'pool1')"), FirstRequest("(poolId eq 'pool2')") }, Sent());
            // Track 1 read the pools, and their account got nothing else. Only their IDs are used, so Track 2 can count them.
            Assert.Equal(otherUrl + "/pools?api-version=2024-07-01.20.0", Assert.Single(otherAccount.Requests).Uri.AbsoluteUri);
            Assert.Equal(new[] { "pool1", "pool2" }, PoolIds(output));
            Assert.Equal(new[] { 3, 5 }, output.Cast<PSPoolNodeCounts>().Select(pool => pool.Dedicated.Idle));
            // The sign-in once, and the limit for each pool.
            Assert.Equal(3, verbose.Count);
            Assert.Contains("Using shared key authentication", verbose[0]);
            Assert.All(verbose.Skip(1), line => Assert.EndsWith("A max count of 10 will be returned.", line));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(null, "a b c d e f | g h i j k l | m", 2, "a b c d e f g h i j", false)]
        [InlineData(null, "a b c d e f | g h i j k l | m", 2, "a b c d e f g h i j", true)]
        [InlineData(6, "a b c d e f | g", 1, "a b c d e f", false)]
        [InlineData(6, "a b c d e f | g", 1, "a b c d e f", true)]
        [InlineData(null, "c a | | b", 3, "c a b", false)]
        [InlineData(null, "c a | | b", 3, "c a b", true)]
        public void PagesAreReadOnlyUntilThereAreMaxCountPools(int? maxCount, string pools, int pagesRead, string written, bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // Each letter is a pool, and "|" ends a page. -MaxCount isn't sent. Without it, the limit is 10.
            string[] pages = pools.Split('|');
            service.Handler.OnPages("GET /nodecounts", pages.Select((page, i) =>
                Page(i + 1 < pages.Length ? NextPage(i + 2) : null, page.Split(' ', StringSplitOptions.RemoveEmptyEntries))).ToArray());
            GetBatchPoolNodeCountCommand cmdlet = new GetBatchPoolNodeCountCommand();
            if (maxCount.HasValue)
            {
                cmdlet.MaxCount = maxCount.Value;
            }

            List<object> output = Run(cmdlet);

            Assert.Equal(written, string.Join(" ", PoolIds(output)));
            Assert.Equal(new[] { FirstRequest(null), "GET " + NextPage(2), "GET " + NextPage(3) }.Take(pagesRead), Sent());
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("?$skiptoken=a%2Bb%2Fc%26d%3D%3D", "?$skiptoken=a%2Bb%2Fc%26d%3D%3D", false)]
        [InlineData("?$skiptoken=a%2Bb%2Fc%26d%3D%3D", "?$skiptoken=a%2Bb%2Fc%26d%3D%3D&api-version=2025-06-01", true)]
        [InlineData("?api-version=2023-05-01.17.0&$skiptoken=a%2Bb%2Fc%26d%3D%3D", "?api-version=2023-05-01.17.0&$skiptoken=a%2Bb%2Fc%26d%3D%3D", false)]
        [InlineData("?api-version=2023-05-01.17.0&$skiptoken=a%2Bb%2Fc%26d%3D%3D", "?api-version=2025-06-01&$skiptoken=a%2Bb%2Fc%26d%3D%3D", true)]
        public void TheLinkToTheNextPageKeepsItsToken(string link, string sent, bool onTrack2)
        {
            // Track 1 uses the whole link as it is, even without an API version or with another one than its own. Track 2 puts its
            // own API version in it, and changes nothing else.
            service.Context.OnTrack2 = onTrack2;
            const string url = FakeBatchService.AccountUrl + "/nodecounts";
            service.Handler.OnPages("GET /nodecounts", Page(url + link, "pool2"), Page(null, "pool1"));

            List<object> output = Run(new GetBatchPoolNodeCountCommand());

            Assert.Equal(new[] { FirstRequest(null), "GET " + url + sent }, Sent());
            Assert.Equal(new[] { "pool2", "pool1" }, PoolIds(output));
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void AnErrorOnALaterPageComesAfterThePoolsBeforeIt(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // The second page has its own path here, so that the fake service can answer it with an error.
            string nextPage = FakeBatchService.AccountUrl + "/nodecounts/page2?api-version=" + ApiVersion;
            service.Handler
                .On("GET /nodecounts/page2", HttpStatusCode.Forbidden,
                    FakeBatchService.Json("{ 'code': 'AuthenticationFailed', 'message': { 'lang': 'en-US', 'value': 'Not signed in.' } }"))
                .OnPages("GET /nodecounts", Page(nextPage, "pool2", "pool1"));
            GetBatchPoolNodeCountCommand cmdlet = new GetBatchPoolNodeCountCommand();

            BatchException error = Assert.Throws<BatchException>(() => service.Run(cmdlet));

            Assert.Contains("Error code: AuthenticationFailed", error.Message);
            Assert.Equal(new[] { FirstRequest(null), "GET " + nextPage }, Sent());
            IEnumerable<object> written = Mock.Get(cmdlet.CommandRuntime).Invocations
                .Where(call => call.Method.Name == nameof(ICommandRuntime.WriteObject)).Select(call => call.Arguments[0]);
            Assert.Equal(new[] { "pool2", "pool1" }, PoolIds(written));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void TheListStopsAfterAKeySwitch()
        {
            // -MaxCount goes up to 10 here.
            FakeBatchService.AssertAListStopsAfterAKeySwitch(testOutput, "/nodecounts",
                (account, maxCount) => new GetBatchPoolNodeCountCommand { MaxCount = maxCount == 0 ? 10 : maxCount }, "{ 'poolId': 'pool1' }");
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AnErrorIsTheSameOnBothSdks()
        {
            FakeBatchService.AssertSameError(testOutput, () => new GetBatchPoolNodeCountCommand { PoolId = "pool1" });
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData(false)]
        [InlineData(true)]
        public void EveryCountIsTheOneBatchSent(bool onTrack2)
        {
            service.Context.OnTrack2 = onTrack2;
            // All numbers of the first pool are different, so a mix-up shows, and its totals aren't sums. A missing count is 0,
            // and a missing group is null.
            service.Handler.OnPages("GET /nodecounts", FakeBatchService.Json(@"{ 'value': [
                { 'poolId': 'pool1', 'dedicated': " + Counts(1) + ", 'lowPriority': " + Counts(101) + @" },
                { 'poolId': 'pool2', 'dedicated': { 'aNewState': 3 } },
                { 'poolId': 'pool3', 'dedicated': null, 'lowPriority': { 'total': 4 } } ] }"));

            List<PSPoolNodeCounts> pools = Run(new GetBatchPoolNodeCountCommand()).Cast<PSPoolNodeCounts>().ToList();

            Assert.Equal(new[] { FirstRequest(null) }, Sent());
            Assert.Equal(new[] { "pool1", "pool2", "pool3" }, pools.Select(pool => pool.PoolId));
            Assert.Equal(Enumerable.Range(1, 17), Numbers(pools[0].Dedicated));
            Assert.Equal(Enumerable.Range(101, 17), Numbers(pools[0].LowPriority));
            Assert.Equal(new int[17], Numbers(pools[1].Dedicated));
            Assert.Null(pools[1].LowPriority);
            Assert.Null(pools[2].Dedicated);
            Assert.Equal(4, pools[2].LowPriority.Total);
        }

        // Every run writes one verbose line, with the limit, also when it's for one pool.
        private List<object> Run(GetBatchPoolNodeCountCommand cmdlet)
        {
            List<object> output = service.Run(cmdlet);

            IInvocation verbose = Assert.Single(Mock.Get(cmdlet.CommandRuntime).Invocations, call => call.Method.Name == nameof(ICommandRuntime.WriteVerbose));
            Assert.EndsWith("A max count of " + cmdlet.MaxCount + " will be returned.", (string)verbose.Arguments[0]);
            return output;
        }

        /// <summary>
        /// Runs Get-AzBatchPool | Get-AzBatchPoolNodeCount -Verbose. In the other tests, PowerShell doesn't bind the pools.
        /// </summary>
        private static (List<object> Output, List<string> Verbose) PipePoolsToNodeCounts(BatchAccountContext pools, BatchAccountContext nodeCounts)
        {
            InitialSessionState state = InitialSessionState.CreateDefault2();
            state.Commands.Add(new SessionStateCmdletEntry("Get-AzBatchPool", typeof(GetBatchPoolCommand), null));
            state.Commands.Add(new SessionStateCmdletEntry("Get-AzBatchPoolNodeCount", typeof(GetBatchPoolNodeCountCommand), null));
            // Az.Accounts adds this when it's imported, and a cmdlet needs it at its end.
            AzureSession.Instance.RegisterComponent(AuthenticationTelemetry.Name, () => new AuthenticationTelemetry());
            // Without Az's settings, the cmdlets send no telemetry and don't look for a newer version of Az.
            AzureSession.Instance.TryGetComponent(nameof(IConfigManager), out IConfigManager settings);
            AzureSession.Instance.UnregisterComponent<IConfigManager>(nameof(IConfigManager));
            try
            {
                using (System.Management.Automation.PowerShell powershell = System.Management.Automation.PowerShell.Create(state))
                {
                    powershell.AddCommand("Get-AzBatchPool").AddParameter("BatchContext", pools)
                        .AddCommand("Get-AzBatchPoolNodeCount").AddParameter("BatchContext", nodeCounts).AddParameter("Verbose");

                    List<object> output = powershell.Invoke().Select(o => o.BaseObject).ToList();

                    Assert.Empty(powershell.Streams.Error);
                    return (output, powershell.Streams.Verbose.Select(line => line.Message).ToList());
                }
            }
            finally
            {
                if (settings != null)
                {
                    AzureSession.Instance.RegisterComponent(nameof(IConfigManager), () => settings);
                }
            }
        }

        private IEnumerable<string> Sent()
        {
            return service.Requests.Select(request => request.Method + " " + request.Uri.AbsoluteUri + request.Body);
        }

        private string FirstRequest(string filter)
        {
            return "GET " + FakeBatchService.AccountUrl + "/nodecounts?api-version=" + ApiVersion
                + (filter == null ? string.Empty : "&$filter=" + Uri.EscapeDataString(filter));
        }

        private string NextPage(int page)
        {
            return FakeBatchService.AccountUrl + "/nodecounts?api-version=" + ApiVersion + "&$skiptoken=page" + page;
        }

        private static IEnumerable<string> PoolIds(IEnumerable<object> output)
        {
            return output.Select(o => Assert.IsType<PSPoolNodeCounts>(o).PoolId);
        }

        private static string Page(string nextLink, params string[] poolIds)
        {
            return FakeBatchService.Json("{ 'value': [ " + string.Join(", ", poolIds.Select(id => "{ 'poolId': '" + id + "' }")) + " ]"
                + (nextLink == null ? string.Empty : ", 'odata.nextLink': '" + nextLink + "'") + " }");
        }

        // The counts of one group as Batch sends them, numbered from first. Numbers reads them in the same order.
        private static string Counts(int first)
        {
            string[] names =
            {
                "creating", "deallocated", "deallocating", "idle", "leavingPool", "offline", "preempted", "rebooting", "reimaging",
                "running", "starting", "startTaskFailed", "unknown", "unusable", "upgradingOS", "waitingForStartTask", "total",
            };
            return "{ " + string.Join(", ", names.Select((name, i) => "'" + name + "': " + (first + i))) + " }";
        }

        private static int[] Numbers(PSNodeCounts counts)
        {
            return new[]
            {
                counts.Creating, counts.Deallocated, counts.Deallocating, counts.Idle, counts.LeavingPool, counts.Offline,
                counts.Preempted, counts.Rebooting, counts.Reimaging, counts.Running, counts.Starting, counts.StartTaskFailed,
                counts.Unknown, counts.Unusable, counts.UpgradingOS, counts.WaitingForStartTask, counts.Total,
            };
        }
    }
}
