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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Microsoft.Azure.PowerShell.Tools.Validator.Analysis
{
    /// <summary>Up to three suggestions, from metadata only.</summary>
    internal static class Suggestions
    {
        public const int Max = 3;

        private static readonly Regex s_wordBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", RegexOptions.CultureInvariant);
        private static readonly ConcurrentDictionary<string, string[]> s_words = new ConcurrentDictionary<string, string[]>(StringComparer.Ordinal);

        /// <summary>Verbs written in place of an Az verb: the likely intended verbs, most likely first.</summary>
        private static readonly Dictionary<string, string[]> s_verbs = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Update"] = new[] { "Set" },
            ["Set"] = new[] { "Update" },
            ["Modify"] = new[] { "Set", "Update" },
            ["Change"] = new[] { "Set", "Update" },
            ["Edit"] = new[] { "Set", "Update" },
            ["Configure"] = new[] { "Set", "Update" },
            ["Create"] = new[] { "New", "Add" },
            ["Make"] = new[] { "New", "Add" },
            ["Add"] = new[] { "New" },
            ["New"] = new[] { "Add" },
            ["Attach"] = new[] { "Add" },
            ["Delete"] = new[] { "Remove" },
            ["Destroy"] = new[] { "Remove" },
            ["Erase"] = new[] { "Remove" },
            ["Drop"] = new[] { "Remove" },
            ["Detach"] = new[] { "Remove" },
            ["List"] = new[] { "Get" },
            ["Show"] = new[] { "Get" },
            ["Fetch"] = new[] { "Get" },
            ["Retrieve"] = new[] { "Get" },
            ["Read"] = new[] { "Get" },
            ["Describe"] = new[] { "Get" },
            ["Query"] = new[] { "Get", "Search" },
            ["Find"] = new[] { "Get", "Search" },
            ["Run"] = new[] { "Invoke", "Start" },
            ["Execute"] = new[] { "Invoke", "Start" },
            ["Call"] = new[] { "Invoke" },
            ["Launch"] = new[] { "Start" },
            ["Begin"] = new[] { "Start" },
            ["Kill"] = new[] { "Stop" },
            ["Halt"] = new[] { "Stop" },
            ["Terminate"] = new[] { "Stop" },
            ["End"] = new[] { "Stop" },
            ["Shutdown"] = new[] { "Stop" },
            ["Reboot"] = new[] { "Restart" },
            ["Login"] = new[] { "Connect" },
            ["Logon"] = new[] { "Connect" },
            ["Logout"] = new[] { "Disconnect" },
            ["Logoff"] = new[] { "Disconnect" },
            ["Check"] = new[] { "Test" },
            ["Validate"] = new[] { "Test" },
            ["Verify"] = new[] { "Test" },
            ["Upload"] = new[] { "Set" },
            ["Download"] = new[] { "Get" },
        };

        /// <summary>
        /// Command names, in this order: a typo (one edit away, an adjacent swap counting as one); the same noun with
        /// another verb, likely verbs first (Update-AzVirtualNetwork: Set-AzVirtualNetwork); the same verb with a shorter
        /// or longer noun (Get-AzSqlDb: Get-AzSqlDatabase); the nearest names by edit distance, same verb first; other
        /// verbs with a shorter or longer noun. Ties are broken by name.
        /// </summary>
        public static IReadOnlyList<string> Commands(string name, IEnumerable<string> candidates)
        {
            var names = candidates.Where(c => !string.Equals(c, name, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            string verb = Verb(name), noun = Noun(name);
            bool SameVerb(string c) => string.Equals(Verb(c), verb, StringComparison.OrdinalIgnoreCase);
            bool SameNoun(string c) => noun.Length > 0 && string.Equals(Noun(c), noun, StringComparison.OrdinalIgnoreCase);
            int FullDistance(string c) => Distance(name, c, name.Length + c.Length);

            var result = new List<string>(Max);
            void Take(IEnumerable<string> ordered)
            {
                foreach (string c in ordered)
                {
                    if (result.Count == Max)
                    {
                        return;
                    }

                    if (!result.Contains(c, StringComparer.OrdinalIgnoreCase))
                    {
                        result.Add(c);
                    }
                }
            }

            // Another verb for the same noun is left to the verb ranking below, even when it's one letter away (Set, Get).
            // Among typos: the singular of a plural first (Get-AzVMs, Get-AzVms: Get-AzVM), then the longest shared
            // beginning, then the fewest edits with case counted.
            Take(names.Where(c => !SameNoun(c) && OneEdit(name, c))
                .OrderBy(c => IsSingularOf(c, name) ? 0 : 1)
                .ThenByDescending(c => CommonPrefix(name, c))
                .ThenBy(c => CaseSensitiveDistance(name, c))
                .ThenBy(c => c, StringComparer.Ordinal));
            Take(names.Where(SameNoun).OrderBy(c => VerbRank(verb, Verb(c))).ThenBy(c => c, StringComparer.Ordinal));
            if (result.Count == Max)
            {
                return result;
            }

            var writtenWords = Split(noun);
            var related = names
                .Select(c => (Name: c, Extra: Related(writtenWords, Noun(c))))
                .Where(x => x.Extra >= 0)
                .OrderBy(x => x.Extra)
                .ThenBy(x => FullDistance(x.Name))
                .ThenBy(x => x.Name, StringComparer.Ordinal)
                .Select(x => x.Name)
                .ToList();
            Take(related.Where(SameVerb));

            int bound = Bound(name);
            Take(names
                .Select(c => (Name: c, Distance: Distance(name, c, bound)))
                .Where(x => x.Distance <= bound)
                .OrderBy(x => SameVerb(x.Name) ? 0 : 1)
                .ThenBy(x => x.Distance)
                .ThenBy(x => x.Name, StringComparer.Ordinal)
                .Select(x => x.Name));
            Take(related);
            return result;
        }

        /// <summary>Nearest parameters, matching names and aliases, returned as canonical names with '-'.</summary>
        public static IReadOnlyList<string> Parameters(string written, IEnumerable<(string Parameter, string Name)> candidates)
        {
            int bound = Bound(written);
            return candidates
                .Select(c => (c.Parameter, Distance: Distance(written, c.Name, bound)))
                .Where(x => x.Distance <= bound)
                .GroupBy(x => x.Parameter, StringComparer.OrdinalIgnoreCase)
                .Select(g => (Parameter: g.Key, Distance: g.Min(x => x.Distance)))
                .OrderBy(x => x.Distance)
                .ThenBy(x => x.Parameter, StringComparer.Ordinal)
                .Select(x => "-" + x.Parameter)
                .Take(Max)
                .ToList();
        }

        private static int Bound(string s) => Math.Max(2, s.Length / 3);

        private static bool IsSingularOf(string candidate, string written) =>
            written.Length == candidate.Length + 1
            && (written[written.Length - 1] == 's' || written[written.Length - 1] == 'S')
            && string.Compare(written, 0, candidate, 0, candidate.Length, StringComparison.OrdinalIgnoreCase) == 0;

        private static int CommonPrefix(string a, string b)
        {
            int n = 0;
            while (n < a.Length && n < b.Length && char.ToLowerInvariant(a[n]) == char.ToLowerInvariant(b[n]))
            {
                n++;
            }

            return n;
        }

        private static int CaseSensitiveDistance(string a, string b)
        {
            var previous = new int[b.Length + 1];
            var current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++)
            {
                previous[j] = j;
            }

            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    current[j] = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                }

                (previous, current) = (current, previous);
            }

            return previous[b.Length];
        }

        private static string Verb(string name)
        {
            int dash = name.IndexOf('-');
            return dash > 0 ? name.Substring(0, dash) : string.Empty;
        }

        private static string Noun(string name) => name.Substring(name.IndexOf('-') + 1);

        private static string[] Split(string noun) => s_wordBoundary.Split(noun).Where(w => w.Length > 0).ToArray();

        /// <summary>A candidate noun's words, cached. Candidates come from the data, so the cache is bounded by it; a noun
        /// written in a script is split each time and never cached, so a long-lived process doesn't keep script text.</summary>
        private static string[] CandidateWords(string noun) => s_words.GetOrAdd(noun, Split);

        /// <summary>Test hook: whether a noun's words are cached.</summary>
        internal static bool IsCached(string noun) => s_words.ContainsKey(noun);

        /// <summary>The written verb's likely intended verbs first, then the others by distance.</summary>
        private static int VerbRank(string written, string candidate)
        {
            if (s_verbs.TryGetValue(written, out var likely))
            {
                int i = Array.FindIndex(likely, v => v.Equals(candidate, StringComparison.OrdinalIgnoreCase));
                if (i >= 0)
                {
                    return i;
                }
            }

            return 100 + Distance(written, candidate, written.Length + candidate.Length);
        }

        /// <summary>
        /// How many words one noun has beyond the other, when every word of the shorter matches a word of the longer in
        /// order (AzSqlDb and AzSqlDatabase: 0; AzKeyVaultManagedHsmKey and AzKeyVaultKey: 2); -1 when they're unrelated
        /// or either has fewer than two words.
        /// </summary>
        internal static int Related(string written, string candidate) => Related(Split(written), candidate);

        private static int Related(string[] a, string candidate)
        {
            var b = CandidateWords(candidate);
            if (Math.Min(a.Length, b.Length) < 2)
            {
                return -1;
            }

            return a.Length <= b.Length ? Embed(a, b, shorterIsWritten: true) : Embed(b, a, shorterIsWritten: false);
        }

        private static int Embed(string[] shorter, string[] longer, bool shorterIsWritten)
        {
            int j = 0;
            foreach (string w in shorter)
            {
                while (j < longer.Length && !(shorterIsWritten ? WordMatch(w, longer[j]) : WordMatch(longer[j], w)))
                {
                    j++;
                }

                if (j == longer.Length)
                {
                    return -1;
                }

                j++;
            }

            return longer.Length - shorter.Length;
        }

        /// <summary>
        /// A written word matches a candidate's word when they're equal, when one is a prefix of the other, or when the
        /// written word abbreviates the other: its letters in order, starting with the same letter (Db, Database). A
        /// written prefix needs two letters; a candidate's word that is a prefix of the written one needs four letters
        /// and half the written word (Detail for Details, not Sub for Subscriptons). A candidate's word never counts as
        /// an abbreviation of the written one.
        /// </summary>
        internal static bool WordMatch(string written, string candidate)
        {
            if (string.Equals(written, candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            bool writtenShorter = written.Length < candidate.Length;
            string s = writtenShorter ? written : candidate;
            string l = writtenShorter ? candidate : written;
            bool longEnough = writtenShorter ? s.Length >= 2 : s.Length >= 4 && s.Length * 2 >= l.Length;
            if (longEnough && l.StartsWith(s, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!writtenShorter || s.Length < 2 || char.ToLowerInvariant(s[0]) != char.ToLowerInvariant(l[0]))
            {
                return false;
            }

            int i = 0;
            foreach (char c in l)
            {
                if (i < s.Length && char.ToLowerInvariant(s[i]) == char.ToLowerInvariant(c))
                {
                    i++;
                }
            }

            return i == s.Length;
        }

        /// <summary>True when one case-insensitive substitution, insertion, deletion or adjacent swap turns a into b.</summary>
        internal static bool OneEdit(string a, string b)
        {
            static bool Same(char x, char y) => char.ToLowerInvariant(x) == char.ToLowerInvariant(y);
            static bool Rest(string x, int i, string y, int j)
            {
                if (x.Length - i != y.Length - j)
                {
                    return false;
                }

                for (; i < x.Length; i++, j++)
                {
                    if (!Same(x[i], y[j]))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (a.Length == b.Length)
            {
                int i = 0;
                while (i < a.Length && Same(a[i], b[i]))
                {
                    i++;
                }

                return i < a.Length && (Rest(a, i + 1, b, i + 1)
                    || (i + 1 < a.Length && Same(a[i], b[i + 1]) && Same(a[i + 1], b[i]) && Rest(a, i + 2, b, i + 2)));
            }

            if (Math.Abs(a.Length - b.Length) != 1)
            {
                return false;
            }

            string s = a.Length < b.Length ? a : b;
            string l = a.Length < b.Length ? b : a;
            int k = 0;
            while (k < s.Length && Same(s[k], l[k]))
            {
                k++;
            }

            return Rest(s, k, l, k + 1);
        }

        /// <summary>Case-insensitive Levenshtein distance; anything above <paramref name="bound"/> is reported as bound + 1.</summary>
        internal static int Distance(string a, string b, int bound)
        {
            if (Math.Abs(a.Length - b.Length) > bound)
            {
                return bound + 1;
            }

            var previous = new int[b.Length + 1];
            var current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++)
            {
                previous[j] = j;
            }

            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                int rowMin = current[0];
                char ca = char.ToLowerInvariant(a[i - 1]);
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = ca == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                    current[j] = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                    rowMin = Math.Min(rowMin, current[j]);
                }

                if (rowMin > bound)
                {
                    return bound + 1;
                }

                (previous, current) = (current, previous);
            }

            return Math.Min(previous[b.Length], bound + 1);
        }
    }
}
