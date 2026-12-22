using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The tokens of the translation tables that depend on the grammar data: the verbs
    /// and the possessives of a name.
    ///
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

        // ------------------------------------------------------------------
        // The possessive of a name
        // ------------------------------------------------------------------

        // =object.the.name's:tête=, =player.t's|de=: CODE/PossessiveReplacers.fr.cs (GenitiveReplacers).
        private static readonly Regex GenitiveToken = new Regex(
            @"=(?:[A-Za-z0-9_$@\[\]]+\.)*(?:[Nn]ame's|[Tt]'s|[Bb]asename's|[Rr]efname's|[Aa]n's)(?<rest>(?:[:#][^=:#|\n]*)*)(?<post>(?:\|[^=|\n]*)*)=");

        // The English source of a string is its ID: the tokens of the translation only are read.
        private static readonly Regex Identifier = new Regex("\\bID=\"[^\"]*\"");

        private static IEnumerable<KeyValuePair<string, Match>> GenitiveTokens()
        {
            foreach (string path in Directory.GetFiles(TestData.TablesDirectory, "*.fr.xml"))
            {
                string text = WebUtility.HtmlDecode(Identifier.Replace(File.ReadAllText(path), ""));
                foreach (Match token in GenitiveToken.Matches(text))
                    yield return new KeyValuePair<string, Match>(Path.GetFileName(path), token);
            }
        }

        private static void ReadGenitive(Match token, out string thing, out bool argument)
        {
            List<string> parameters = new List<string>();
            argument = false;
            foreach (Match segment in Regex.Matches(token.Groups["rest"].Value, "[:#][^:#]*"))
            {
                if (segment.Value[0] == ':') parameters.Add(segment.Value.Substring(1));
                else argument = true;
            }
            string colour;
            FrenchGenitive.Read(parameters, out thing, out colour);
            // With an argument, the parameter is the colour of the thing.
            if (argument) thing = null;
        }

        /// <summary>
        /// "Le fouilleur's tête" is not French. A possessive takes the thing possessed
        /// (=subject.The.name's:tête=, =object.the.name's#part=), or follows it with
        /// |de in a text that always names the possessor (au nom =player.t's|de=).
        /// </summary>
        [Fact]
        public void Every_possessive_of_a_name_has_the_thing_possessed()
        {
            List<string> failures = new List<string>();
            int count = 0;
            foreach (KeyValuePair<string, Match> found in GenitiveTokens())
            {
                count++;
                string thing;
                bool argument;
                ReadGenitive(found.Value, out thing, out argument);
                bool complement = Regex.IsMatch(found.Value.Groups["post"].Value, @"\|de(\||$)");
                if (thing == null && !argument && !complement) failures.Add(found.Key + ": " + found.Value.Value);
            }
            Assert.True(count > 50, "only " + count + " possessives found");
            Assert.Empty(failures);
        }

        /// <summary>
        /// The article and the determiner of the thing possessed follow its gender and
        /// number, which the lexicon gives. A failure names the token: add the noun to
        /// GRAMMAR/genders.tsv.
        /// </summary>
        [Fact]
        public void Every_thing_possessed_has_its_gender_in_the_lexicon()
        {
            List<string> failures = new List<string>();
            foreach (KeyValuePair<string, Match> found in GenitiveTokens())
            {
                string thing;
                bool argument;
                ReadGenitive(found.Value, out thing, out argument);
                if (thing == null) continue;
                FrenchGender gender;
                bool plural;
                if (!TestData.Lexicon.TryGetNoun(FrenchNames.HeadNoun(thing, TestData.Lexicon), out gender, out plural))
                    failures.Add(found.Key + ": " + found.Value.Value);
            }
            Assert.Empty(failures);
        }
    }
}
