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

using Microsoft.Azure.Commands.Batch.Test.Track2;
using Microsoft.WindowsAzure.Commands.ScenarioTest;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using Xunit;
using Xunit.Sdk;

namespace Microsoft.Azure.Commands.Batch.Test
{
    public class FakeBatchServiceTests
    {
        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("0.25", "0.2500000000000001", false)]
        [InlineData("1e-30", "2e-30", false)]
        [InlineData("0.25", "0.25000000000000000000000000000001", false)]
        [InlineData("0.25", "0.250", true)]
        [InlineData("0.25", "2.5E-1", true)]
        [InlineData("1", "1.0", false)]
        public void AssertJsonComparesNumbersExactly(string expected, string sent, bool same)
        {
            // Fractional numbers used to be compared as doubles, approximately: the first three passed.
            RecordedRequest request = Request("/pools?api-version=2024-07-01.20.0", "{\"value\":" + sent + "}");

            Action check = () => FakeBatchService.AssertJson("{ 'value': " + expected + " }", FakeBatchService.Body(request));

            if (same)
            {
                check();
            }
            else
            {
                Assert.Contains("JSON differs at $.value: expected " + expected + ", sent " + sent, Assert.ThrowsAny<XunitException>(check).Message);
            }
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void JsonWritesEachFractionAsGiven()
        {
            // Canned fractions used to be written from the doubles they were read into, so 0.25 reached the SDK.
            Assert.Equal("{\"value\":0.25000000000000000000000000000001,\"values\":[2e-30,1]}",
                FakeBatchService.Json("{ 'value': 0.25000000000000000000000000000001, 'values': [ 2e-30, 1 ] }"));
            Assert.Equal("0.25000000000000000000000000000001", FakeBatchService.Json("0.25000000000000000000000000000001"));
        }

        [Fact]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        public void AFractionJsonDoesntAllowIsFixedInCannedJsonAndRejectedInExpectedJson()
        {
            // Json.NET also reads .5, which isn't JSON. A canned response is written from its value, so the SDK gets 0.5.
            Assert.Equal("{\"value\":0.5,\"values\":[0.5]}", FakeBatchService.Json("{ 'value': .5, 'values': [ .5 ] }"));
            Assert.Equal("0.5", FakeBatchService.Json(".5"));

            // In expected JSON it's a mistake in the test. Compared as its double, .25000000000000000000000000000001
            // passed for 0.25.
            Assert.Contains("'.5'", Assert.Throws<ArgumentException>(() => FakeBatchService.AssertJson("{ 'value': .5 }", Sent("{\"value\":0.5}"))).Message);
            Assert.Contains("'.5'", Assert.Throws<ArgumentException>(() => FakeBatchService.AssertJson(".5", Sent("0.5"))).Message);
            Assert.Contains("'.25000000000000000000000000000001'", Assert.Throws<ArgumentException>(
                () => FakeBatchService.AssertJson("{ 'value': .25000000000000000000000000000001 }", Sent("{\"value\":0.25}"))).Message);
        }

        [Theory]
        [Trait(Category.AcceptanceType, Category.CheckIn)]
        [InlineData("path=a%252Fb", "path", "a%2Fb", true)]
        [InlineData("path=a%2Fb", "path", "a%2Fb", false)]
        [InlineData("path=a%2Fb", "path", "a/b", true)]
        [InlineData("%24filter=id%20eq%20%27a%26b%27", "$filter", "id eq 'a&b'", true)]
        public void AssertSentTakesTheQueryAsItIsMeant(string sentQuery, string name, string value, bool same)
        {
            // The expected query used to be decoded too, so a literal "%2F" passed for "/", and a value couldn't hold "&".
            RecordedRequest request = Request("/pools?api-version=2024-07-01.20.0&" + sentQuery, null);

            Action check = () => FakeBatchService.AssertSent(request, "GET", "/pools", query: new Dictionary<string, string> { { name, value } });

            if (same)
            {
                check();
            }
            else
            {
                Assert.ThrowsAny<XunitException>(check);
            }
        }

        private static RecordedRequest Request(string pathAndQuery, string body)
        {
            return new RecordedRequest
            {
                Method = body == null ? "GET" : "POST",
                Uri = new Uri(FakeBatchService.AccountUrl + pathAndQuery),
                Body = body,
            };
        }

        private static JToken Sent(string body)
        {
            return FakeBatchService.Body(Request("/pools?api-version=2024-07-01.20.0", body));
        }
    }
}
