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
using System.Linq;
using Microsoft.Azure.PowerShell.Tools.Validator.Analysis;
using Microsoft.Azure.PowerShell.Tools.Validator.Data;
using Xunit;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Test
{
    /// <summary>Command suggestions: a typo, then another verb for the same noun, then a shorter or longer noun, then edit distance.</summary>
    public class SuggestionsTests
    {
        private static readonly string[] s_widgets =
        {
            "Get-AzWidget", "New-AzWidget", "Remove-AzWidget", "Set-AzWidget",
            "Get-AzWidgetDatabase", "Get-AzWidgetDatabaseAudit", "Get-AzWidgetDatabaseAdvisor",
            "New-AzWidgetPool", "Get-AzWidgetPool", "New-AzWidgetFirewallRule", "New-AzWidgetFireRule", "Get-AzOther",
        };

        [Theory]
        [InlineData("Get-AzWidgte", "Get-AzWidget")] // adjacent swap
        [InlineData("Get-AzWidgetPoool", "Get-AzWidgetPool")] // one letter too many
        [InlineData("New-AzWidgetFirewalRule", "New-AzWidgetFirewallRule")] // one letter missing
        public void ATypoComesFirst(string written, string expected)
        {
            Assert.Equal(expected, Suggestions.Commands(written, s_widgets)[0]);
        }

        [Theory]
        [InlineData("Update-AzWidget", "Set-AzWidget")]
        [InlineData("Delete-AzWidget", "Remove-AzWidget")]
        [InlineData("Create-AzWidget", "New-AzWidget")]
        [InlineData("List-AzWidget", "Get-AzWidget")]
        public void TheSameNounWithTheLikelyVerbComesNext(string written, string expected)
        {
            var s = Suggestions.Commands(written, s_widgets);
            Assert.Equal(expected, s[0]);
            Assert.All(s, x => Assert.EndsWith("-AzWidget", x));
        }

        [Fact]
        public void AnotherVerbOneLetterAwayIsRankedAsAVerb()
        {
            // Get is one letter from Set, but Update is what Set-AzThing usually means.
            var s = Suggestions.Commands("Set-AzThing", new[] { "Get-AzThing", "Update-AzThing", "New-AzThing" });
            Assert.Equal(new[] { "Update-AzThing", "Get-AzThing", "New-AzThing" }, s);
        }

        [Theory]
        [InlineData("Get-AzWidgetDb", "Get-AzWidgetDatabase")] // an abbreviated word
        [InlineData("Get-AzWidgetDatabaseDetails", "Get-AzWidgetDatabase")] // a longer noun
        [InlineData("New-AzWidgetDefaultPool", "New-AzWidgetPool")] // a word too many in the middle
        public void ARelatedNounWithTheSameVerbComesNext(string written, string expected)
        {
            Assert.Equal(expected, Suggestions.Commands(written, s_widgets)[0]);
        }

        [Fact]
        public void ACandidateWordIsNeverTakenAsAnAbbreviationOfTheWrittenOne()
        {
            // "Db2" isn't an abbreviation of "Database", and "Pool" isn't one of "Poolside".
            Assert.Equal(-1, Suggestions.Related("AzWidgetDatabase", "AzWidgetDb2"));
            Assert.True(Suggestions.WordMatch("Db", "Database"));
            Assert.False(Suggestions.WordMatch("Database", "Db"));
            Assert.Equal(-1, Suggestions.Related("AzAksCredential", "AzAs"));

            // A one-word noun (Login-Azure) isn't related to longer nouns that merely contain it.
            Assert.Equal(-1, Suggestions.Related("Azure", "AzureAsAccount"));
        }

        [Fact]
        public void EditDistanceComesBeforeRelatedNounsWithAnotherVerb()
        {
            // Get-AzGadgetPoll is near by edit distance but not a related noun; New-AzGadgetPool is related, with another verb.
            Assert.Equal(new[] { "Get-AzGadgetPoll", "New-AzGadgetPool" }, Suggestions.Commands("Get-AzGadgetPoolSize", new[] { "New-AzGadgetPool", "Get-AzGadgetPoll" }));

            // Related nouns with the same verb come first, by how many words they add or drop.
            Assert.Equal(new[] { "Get-AzWidgetPool", "Get-AzWidget", "New-AzWidgetPool" }, Suggestions.Commands("Get-AzWidgetPoolSize", s_widgets));
        }

        [Fact]
        public void TyposAreRankedByCaseThenByTheSharedBeginning()
        {
            // The singular of a plural first, whatever the casing; then by how much of the beginning they share.
            var candidates = new[] { "Get-AzDms", "Get-AzVIS", "Get-AzVM", "Get-AzVmss" };
            Assert.Equal(new[] { "Get-AzVM", "Get-AzVmss", "Get-AzVIS" }, Suggestions.Commands("Get-AzVMs", candidates));
            Assert.Equal(new[] { "Get-AzVM", "Get-AzVmss", "Get-AzVIS" }, Suggestions.Commands("Get-AzVms", candidates));
            Assert.Equal("Get-AzVM", Suggestions.Commands("get-azvms", candidates)[0]);
        }

        [Fact]
        public void AShortCandidateWordDoesNotMatchALongerWrittenOne()
        {
            Assert.False(Suggestions.WordMatch("Subscriptons", "Sub"));
            Assert.False(Suggestions.WordMatch("Asignments", "As"));
            Assert.True(Suggestions.WordMatch("Details", "Detail"));
            Assert.True(Suggestions.WordMatch("Db", "Database"));
        }

        [Fact]
        public void AtMostThreeAndAllFromTheCandidates()
        {
            foreach (string written in new[] { "Update-AzWidget", "Get-AzWidgetDb", "Get-AzWidgte", "Get-AzNothingLikeIt" })
            {
                var s = Suggestions.Commands(written, s_widgets);
                Assert.True(s.Count <= Suggestions.Max);
                Assert.All(s, x => Assert.Contains(x, s_widgets));
            }
        }

        // Invented names from AI answers, against the real metadata: the real cmdlet is suggested, whatever a data refresh
        // adds. Its rank is checked below, among the names suggested with it.
        [Theory]
        [InlineData("Update-AzVirtualNetwork", "Set-AzVirtualNetwork")]
        [InlineData("Get-AzAksCredential", "Import-AzAksCredential")]
        [InlineData("Update-AzTrafficManagerEndpoint", "Set-AzTrafficManagerEndpoint")]
        [InlineData("Get-AzSqlDb", "Get-AzSqlDatabase")]
        [InlineData("New-AzDnsResolverOutboundEndpointObject", "New-AzDnsResolverOutboundEndpoint")]
        [InlineData("Remove-AzVMApplication", "Remove-AzVmGalleryApplication")]
        [InlineData("Get-AzKeyVaultManagedHsmKey", "Get-AzKeyVaultKey")]
        [InlineData("New-AzStorageAcount", "New-AzStorageAccount")]
        [InlineData("Get-AzVMs", "Get-AzVM")]
        [InlineData("get-azvms", "Get-AzVM")]
        [InlineData("Get-AzSubscriptons", "Get-AzSubscription")]
        [InlineData("Get-AzRoleAsignments", "Get-AzRoleAssignment")]
        public void InventedNamesFindTheRealCmdlet(string written, string expected)
        {
            var e = Assert.Single(Assert.Single(TestSupport.Check(written).Results).Errors);
            Assert.Equal("CommandNotFoundException", e.Code);
            Assert.Contains(expected, e.Suggestions);

            var names = MetadataStore.Instance.AllNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.All(e.Suggestions, s => Assert.Contains(s, names));
        }

        // The same invented names, among the names the Az 17.1.0 data suggests with the real cmdlet: it comes first, given in
        // any order.
        [Theory]
        [InlineData("Update-AzVirtualNetwork", "Set-AzVirtualNetwork", "Get-AzVirtualNetwork", "Remove-AzVirtualNetwork")]
        [InlineData("Get-AzAksCredential", "Import-AzAksCredential", "Get-AzADSpCredential", "Get-AzADAppCredential")]
        [InlineData("Update-AzTrafficManagerEndpoint", "Set-AzTrafficManagerEndpoint", "Disable-AzTrafficManagerEndpoint", "Enable-AzTrafficManagerEndpoint")]
        [InlineData("Get-AzSqlDb", "Get-AzSqlDatabase", "Get-AzSqlDatabaseAudit", "Get-AzSqlDatabaseAdvisor")]
        [InlineData("New-AzDnsResolverOutboundEndpointObject", "New-AzDnsResolverOutboundEndpoint", "New-AzDnsResolver", "New-AzDnsResolverInboundEndpoint")]
        [InlineData("Remove-AzVMApplication", "Remove-AzVmGalleryApplication", "Remove-AzVmssGalleryApplication", "Remove-AzVM")]
        [InlineData("New-AzStorageAcount", "New-AzStorageAccount", "New-AzStorageAccountKey", "New-AzStorageAccountSASToken")]
        [InlineData("Get-AzVMs", "Get-AzVM", "Get-AzVmss", "Get-AzVIS")]
        [InlineData("get-azvms", "Get-AzVM", "Get-AzVmss", "Get-AzVIS")]
        public void InventedNamesRankTheRealCmdletFirst(string written, string expected, string other, string another)
        {
            Assert.Equal(expected, Suggestions.Commands(written, new[] { another, other, expected })[0]);
            Assert.Equal(expected, Suggestions.Commands(written, new[] { expected, another, other })[0]);
        }

        [Fact]
        public void OnlyTheDataNounsAreCached()
        {
            // A long-lived process checks many scripts: the nouns written in them are split each time, never kept (C3).
            const string Written = "AzZqUncachedWidgetFrobnicatorDatabase";
            var c = Assert.Single(TestSupport.Check("Get-" + Written + " -Name x").Results);
            Assert.Equal("CommandNotFoundException", Assert.Single(c.Errors).Code);
            Assert.False(Suggestions.IsCached(Written));
            Assert.True(Suggestions.IsCached("AzSqlDatabase"));
        }
    }
}
