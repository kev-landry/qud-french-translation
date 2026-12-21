using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The verb tokens of the translation tables, as the game will conjugate them
    /// (FrenchGrammarData.Conjugate): every verb parameter, French or English, must be
    /// a phrase that conjugates. A failure names the file and the parameter: add the
    /// verb to GRAMMAR/verbs.tsv or GRAMMAR/english-verbs.tsv, or fix the table.
    /// </summary>
    public class TableTokenTests
    {
        // Same keys and parameter positions as tools/convert_verbs.py.
        private static readonly Regex VerbToken = new Regex(
            @"=(?:[A-Za-z0-9_]+\.)*(?<key>[Vv]erb|ternaryVerb|[Dd]oes|[Dd]id|[Dd]oesly|[Dd]idly|[Dd]oesly\.if|[Dd]idly\.if|[Ii]t\.does)(?<rest>(?:[:#][^=:#|\n]*)*)(?:\|[^=\n]*)?=");

        private static readonly HashSet<string> Flags = new HashSet<string>
        {
            "afterpronoun", "adverb", "avoidPronoun", "withTitles", "long", "single", "asIfKnown",
            "notAsPossessed", "includeAdjunctNoun", "withIndefiniteArticle",
        };

        [Fact]
        public void Every_verb_parameter_of_the_tables_conjugates()
        {
            List<string> failures = new List<string>();
            int count = 0;
            foreach (string path in Directory.GetFiles(TestData.TablesDirectory, "*.fr.xml"))
            {
                string text = WebUtility.HtmlDecode(File.ReadAllText(path));
                foreach (Match token in VerbToken.Matches(text))
                {
                    foreach (string verb in VerbParameters(token))
                    {
                        count++;
                        string phrase = verb;
                        string french;
                        if (TestData.Lexicon.TryGetEnglishVerb(verb, out french)) phrase = french;
                        string result;
                        if (!FrenchVerbs.TryConjugatePhrase(phrase, FrenchPerson.ThirdSingular, null, TestData.Lexicon, out result))
                            failures.Add(Path.GetFileName(path) + ": " + token.Value);
                    }
                }
            }
            Assert.True(count > 1000, "only " + count + " verb parameters found");
            Assert.Empty(failures);
        }

        private static IEnumerable<string> VerbParameters(Match token)
        {
            string key = token.Groups["key"].Value.ToLowerInvariant();
            List<string> parameters = new List<string>();
            foreach (Match segment in Regex.Matches(token.Groups["rest"].Value, "[:#][^:#]*"))
            {
                if (segment.Value[0] == ':') parameters.Add(segment.Value.Substring(1));
            }

            int[] positions = key == "ternaryverb" ? new[] { 0, 1 }
                : key.StartsWith("doesly") || key.StartsWith("didly") ? new[] { 1 }
                : new[] { 0 };
            foreach (int position in positions)
            {
                if (position < parameters.Count && parameters[position].Length > 0 && !Flags.Contains(parameters[position]))
                    yield return parameters[position];
            }
        }
    }
}
