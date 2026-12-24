// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Commands.Aks;
using Microsoft.Azure.Commands.Common.Exceptions;
using Microsoft.Azure.Management.Internal.Resources;
using Microsoft.Azure.Management.Internal.Resources.Models;
using Microsoft.Rest;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Moq;
using Newtonsoft.Json;
using Xunit;

namespace Commands.Aks.Test
{
    public class AksInputTests
    {
        // Exercise the same helpers in unsigned Debug and signed Release builds without exposing them as public APIs.
        private delegate string RegistryResolver(IResourcesOperations resources, string subscriptionId, string group,
            string nameOrId, string parameterName);
        private delegate string ApplicationSelector(string fileName, IEnumerable<string> applications, string path,
            string processDirectory, string shellDirectory);
        private static readonly RegistryResolver ResolveRegistry = typeof(CreateOrUpdateKubeBase)
            .GetMethod("ResolveAcrResourceId", BindingFlags.NonPublic | BindingFlags.Static)
            .CreateDelegate<RegistryResolver>();
        private static readonly ApplicationSelector SelectApplication = typeof(KubeCmdletBase).Assembly
            .GetType("Microsoft.Azure.Commands.Aks.Commands.Utilities", throwOnError: true)
            .GetMethod("SelectApplication", BindingFlags.NonPublic | BindingFlags.Static)
            .CreateDelegate<ApplicationSelector>();

        private const string RegistryType = "Microsoft.ContainerRegistry/registries";
        private readonly string _subscription = Guid.NewGuid().ToString();

        private sealed class RegistryHandler : HttpClientHandler
        {
            public GenericResource Result { get; set; }
            public List<string> Paths { get; } = new List<string>();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Paths.Add(request.RequestUri.AbsolutePath);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent(JsonConvert.SerializeObject(Result), Encoding.UTF8, "application/json")
                });
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ResolvesRegistryNameInClusterGroupOrUsesExplicitId(bool explicitId)
        {
            var group = explicitId ? "other" : "cluster";
            var subscription = explicitId ? Guid.NewGuid().ToString() : _subscription;
            var id = $"/subscriptions/{subscription}/resourceGroups/{group}/providers/{RegistryType}/myregistry";
            var registry = new GenericResource(id: id.ToLowerInvariant(), type: RegistryType);
            var handler = new RegistryHandler { Result = registry };
            using (var client = new ResourceManagementClient(Mock.Of<ServiceClientCredentials>(), handler))
            {
                client.SubscriptionId = _subscription;
                var result = ResolveRegistry(client.Resources, _subscription, "cluster",
                    explicitId ? id : "myregistry", "AcrNameToAttach");
                Assert.Equal(registry.Id, result);
                Assert.Equal(id, Assert.Single(handler.Paths));
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RejectsNonRegistryInputsBeforeLookup()
        {
            var resources = new Mock<IResourcesOperations>(MockBehavior.Strict);
            var group = $"/subscriptions/{_subscription}/resourceGroups/cluster";
            var registry = $"{group}/providers/{RegistryType}/myregistry";
            foreach (var input in new[]
            {
                null, string.Empty, "not-a-registry", group, registry + "/replications/eastus",
                registry.Replace(RegistryType, "Microsoft.Storage/storageAccounts")
            })
            {
                Assert.Throws<AzPSArgumentException>(() =>
                    ResolveRegistry(resources.Object, _subscription, "cluster", input, "AcrNameToAttach"));
            }
            resources.VerifyNoOtherCalls();
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void RejectsMissingOrMismatchedRegistryWithoutFallingBack()
        {
            var id = $"/subscriptions/{_subscription}/resourceGroups/cluster/providers/{RegistryType}/myregistry";
            foreach (var result in new[]
            {
                null,
                new GenericResource(id: id.Replace("/cluster/", "/other/"), type: RegistryType),
                new GenericResource(id: id, type: "Microsoft.Storage/storageAccounts")
            })
            {
                var handler = new RegistryHandler { Result = result };
                using (var client = new ResourceManagementClient(Mock.Of<ServiceClientCredentials>(), handler))
                {
                    client.SubscriptionId = _subscription;
                    Assert.Throws<AzPSArgumentException>(() =>
                        ResolveRegistry(client.Resources, _subscription, "cluster", "myregistry", "AcrNameToDetach"));
                    Assert.Equal(id, Assert.Single(handler.Paths));
                }
            }
        }

        [Theory]
        [InlineData(true, "-NonInteractive")]
        [InlineData(true, "-NoProfile", "-NoNi", "-File", "example.ps1")]
        [InlineData(true, "--noninter", "-Command", "Get-Date")]
        [InlineData(false, "-noni", "-Interactive")]
        [InlineData(false, "-File", "example.ps1", "-noni")]
        [InlineData(false, "-c", "example", "-NonInteractive")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void OnlyHostOptionsSelectNonInteractiveMode(bool expected, params string[] arguments)
        {
            var isNonInteractiveHost = typeof(NewAzureRmAks)
                .GetMethod("IsNonInteractiveHost", BindingFlags.NonPublic | BindingFlags.Static)
                .CreateDelegate<Func<string[], bool>>();

            Assert.Equal(expected, isNonInteractiveHost(new[] { "pwsh" }.Concat(arguments).ToArray()));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void SshKeygenOnlySpecifiesAnEmptyPassphraseForNonInteractiveRuns(bool nonInteractive)
        {
            var createStartInfo = typeof(NewAzureRmAks)
                .GetMethod("CreateSshKeygenStartInfo", BindingFlags.NonPublic | BindingFlags.Static)
                .CreateDelegate<Func<string, string, bool, ProcessStartInfo>>();
            var keyPath = Path.Combine(Path.GetTempPath(), "test user", "id_rsa");
            var startInfo = createStartInfo("ssh-keygen", keyPath, nonInteractive);

            Assert.Contains($"-f \"{keyPath}\"", startInfo.Arguments);
            Assert.Equal(nonInteractive, startInfo.RedirectStandardInput);
            if (nonInteractive)
            {
                Assert.Contains("-N \"\"", startInfo.Arguments);
            }
            else
            {
                Assert.DoesNotContain("-N", startInfo.Arguments);
            }
        }

        [Theory]
        [InlineData("kubectl")]
        [InlineData("ssh-keygen")]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void ResolvesApplicationsOnlyFromAbsolutePathEntriesOutsideWorkingDirectories(string tool)
        {
            var root = Path.GetFullPath(Path.GetTempPath());
            var process = Path.Combine(root, "process");
            var shell = Path.Combine(root, "shell");
            var relative = Path.Combine(shell, "tools");
            var installed = Path.Combine(root, "installed tools");
            var expected = Path.Combine(installed, tool);
            var path = string.Join(Path.PathSeparator.ToString(), "", ".", "tools", process, shell, installed);
            var candidates = new[] { Path.Combine(process, tool), Path.Combine(shell, tool), Path.Combine(relative, tool), expected };

            Assert.Equal(expected, SelectApplication(tool, candidates, path, process, shell));
            Assert.Throws<AzPSApplicationException>(() => SelectApplication(tool, candidates, null, process, shell));
            Assert.Throws<AzPSApplicationException>(() => SelectApplication(tool, candidates, process, process, shell));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void NormalizesAbsolutePathEntriesBeforeExcludingWorkingDirectories()
        {
            var root = Path.GetFullPath(Path.GetTempPath());
            var process = Path.Combine(root, "process");
            var shell = Path.Combine(root, "shell");
            var installed = Path.Combine(root, "installed tools");
            var path = string.Join(Path.PathSeparator.ToString(),
                Path.Combine(process, "."), Path.Combine(shell, "."), Path.Combine(installed, "."));
            var candidates = new[]
            {
                Path.Combine(process, "kubectl"),
                Path.Combine(shell, "kubectl"),
                Path.Combine(installed, ".", "kubectl")
            };

            Assert.Equal(Path.Combine(installed, "kubectl"), SelectApplication("kubectl", candidates, path, process, shell));
        }
    }
}
