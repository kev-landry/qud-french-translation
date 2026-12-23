using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The token examples of the contributor guide (tests/token-examples.tsv), and the
    /// post-processor examples written next to the tokens in the mod's code, computed
    /// with the mod's grammar code and data.
    ///
    /// The game is not running here, and the token code of the mod (CODE/*Replacers.fr.cs,
    /// CODE/Translator.fr.cs) needs the game: it is not compiled in this project.
    /// <see cref="Render"/> stands for it. It calls the same grammar functions as the
    /// token named in each case, for the forms listed here only, and refuses any other
    /// form rather than guess what the game would do. The tokens themselves run in
    /// game: wishes "frgrammar" and "testlangreplacers".
    /// </summary>
    public class TokenExampleTests
    {
        private sealed class Thing
        {
            public string Name;
            public FrenchGender Gender;
            public bool Plural;
            public bool Proper;
            public bool Player;
            public string Pronoun;

            public FrenchPerson Person
            {
                get { return Player ? FrenchPerson.SecondPlural : Plural ? FrenchPerson.ThirdPlural : FrenchPerson.ThirdSingular; }
            }
        }

        private static readonly Dictionary<string, Thing> Things = new Dictionary<string, Thing>
        {
            { "fouilleur", new Thing { Name = "fouilleur", Gender = FrenchGender.Masculine, Pronoun = "il" } },
            { "hache", new Thing { Name = "hache à main", Gender = FrenchGender.Feminine, Pronoun = "elle" } },
            { "automate", new Thing { Name = "automate", Gender = FrenchGender.Masculine, Pronoun = "il" } },
            { "fouilleurs", new Thing { Name = "fouilleurs", Gender = FrenchGender.Masculine, Plural = true, Pronoun = "ils" } },
            { "Mehmet", new Thing { Name = "Mehmet", Gender = FrenchGender.Masculine, Proper = true, Pronoun = "il" } },
            { "Iseppa", new Thing { Name = "Iseppa", Gender = FrenchGender.Feminine, Proper = true, Pronoun = "elle" } },
            { "joueur", new Thing { Name = "vous", Gender = FrenchGender.Masculine, Proper = true, Player = true, Pronoun = "vous" } },
            { "dague", new Thing { Name = "dague", Gender = FrenchGender.Feminine } },
            { "épée", new Thing { Name = "épée", Gender = FrenchGender.Feminine } },
            { "gants", new Thing { Name = "gants", Gender = FrenchGender.Masculine, Plural = true } },
        };

        // The keys that the mod or the game declares with "Capitalization = true".
        private static readonly HashSet<string> Capitalized = new HashSet<string>
        {
            "the.name", "t", "a.name", "does", "doesly", "it.does", "itis", "ithas", "agree", "cardinal.things", "its", "its.item",
            "this", "the.name's", "t's", "name's",
        };

        // The possessive of a name: CODE/PossessiveReplacers.fr.cs (GenitiveReplacers). It
        // takes the thing possessed as a parameter, then its colour; without a thing it
        // gives the possessor alone.
        private static readonly HashSet<string> Genitives = new HashSet<string> { "the.name's", "t's", "name's" };

        // The number of parameters of each form that Render knows.
        private static readonly Dictionary<string, int> ParameterCounts = new Dictionary<string, int>
        {
            { "name", 0 }, { "the.name", 0 }, { "t", 0 }, { "a.name", 0 }, { "an", 0 },
            { "verb", 1 }, { "does", 1 }, { "doesly", 2 }, { "it.does", 1 }, { "is", 0 }, { "itis", 0 }, { "ithas", 0 },
            { "agree", 1 }, { "its", 1 }, { "its.item", 0 }, { "this", 1 },
            { "pluralize", 1 }, { "things", 1 }, { "cardinal.things", 1 }, { "isplural", 2 }, { "ifplural", 2 },
        };

        private static string RepositoryFile(params string[] parts)
        {
            return Path.Combine(new[] { Path.GetDirectoryName(Path.GetDirectoryName(TestData.TablesDirectory)) }.Concat(parts).ToArray());
        }

        public static IEnumerable<object[]> Examples()
        {
            int number = 0;
            foreach (string line in File.ReadAllLines(RepositoryFile("tests", "token-examples.tsv")))
            {
                number++;
                if (line.Length == 0 || line[0] == '#') continue;
                string[] fields = line.Split('\t');
                if (fields.Length != 5) throw new InvalidDataException("token-examples.tsv, line " + number + ": expected 5 fields");
                yield return new object[] { fields[1], fields[2], fields[3], fields[4] };
            }
        }

        [Theory]
        [MemberData(nameof(Examples))]
        public void Guide_example(string token, string subject, string argument, string expected)
        {
            Assert.Equal(expected, Render(token, subject, argument));
        }

        [Theory]
        [InlineData("=subject.Is=", "fouilleur", "")]
        [InlineData("=subject.Verb:frapper=", "fouilleur", "")]
        [InlineData("=n.Things:tour=", "", "2")]
        [InlineData("=n.cardinal.things:tour:tourz=", "", "2")]
        [InlineData("=subject.Does:glisser:withIndefiniteArticle=", "fouilleur", "")]
        [InlineData("=subject.Does#verb=", "fouilleur", "")]
        [InlineData("=subject.its=", "fouilleur", "")]
        [InlineData("=subject.unknown=", "fouilleur", "")]
        public void A_form_that_is_not_modelled_is_refused(string token, string subject, string argument)
        {
            Assert.Throws<NotSupportedException>(() => Render(token, subject, argument));
        }

        [Fact]
        public void Every_example_names_a_need()
        {
            foreach (string line in File.ReadAllLines(RepositoryFile("tests", "token-examples.tsv")))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                Assert.False(string.IsNullOrWhiteSpace(line.Split('\t')[0]), line);
            }
        }

        /// <summary>The text a token gives for a subject of the examples.</summary>
        private static string Render(string token, string subject, string argument)
        {
            Assert.True(token.Length > 2 && token[0] == '=' && token[token.Length - 1] == '=', "not a token: " + token);
            string[] pipeline = token.Substring(1, token.Length - 2).Split('|');
            string[] head = pipeline[0].Split('#')[0].Split(':');
            string[] parameters = head.Skip(1).ToArray();
            // "subject.Does" is the key "does" of the object "subject", capitalised.
            string key = head[0].Substring(head[0].IndexOf('.') + 1);
            if (head[0].IndexOf('.') < 0) key = "";
            bool capitalize = key.Length > 0 && char.IsUpper(key[0]);
            key = key.ToLowerInvariant();
            // A subject in quotes is the text that the token gives, whatever the token:
            // only its post-processors are computed.
            bool literal = subject.Length >= 2 && subject[0] == '"';
            if (!literal)
            {
                // Only the tokens declared with "Capitalization = true" take a capital.
                if (capitalize && !Capitalized.Contains(key)) throw new NotSupportedException("no capital form: " + token);
                bool genitive = Genitives.Contains(key);
                if (pipeline[0].Contains('#') && key != "its.item") throw new NotSupportedException("argument not modelled: " + token);
                int expected = 0;
                if (!genitive && !ParameterCounts.TryGetValue(key, out expected)) throw new NotSupportedException("token key " + key);
                bool adverb = key == "does" && parameters.Length == 3 && parameters[1] == "adverb";
                bool irregular = (key == "pluralize" || key == "things") && parameters.Length == 2;
                if (genitive ? parameters.Length > 3 : parameters.Length != expected && !adverb && !irregular)
                    throw new NotSupportedException("parameters not modelled: " + token);
            }

            string value;
            if (literal)
            {
                value = subject.Substring(1, subject.Length - 2);
            }
            else if (subject.Length == 0)
            {
                value = Counted(key, parameters, long.Parse(argument, CultureInfo.InvariantCulture));
            }
            else
            {
                value = Described(key, parameters, Things[subject], argument.Length == 0 ? null : Things[argument]);
            }
            if (capitalize) value = FrenchGrammar.Capitalize(value);

            foreach (string processor in pipeline.Skip(1))
            {
                switch (processor)
                {
                    // CODE/VariableReplacers.fr.cs
                    case "de": value = FrenchGrammar.De(FrenchGrammar.OwnerOf(value), TestData.Lexicon); break;
                    case "au": value = FrenchGrammar.A(FrenchGrammar.OwnerOf(value)); break;
                    case "le": value = FrenchGrammar.Le(value, TestData.Lexicon); break;
                    // CODE/ArticleReplacers.fr.cs
                    case "article": value = FrenchGrammar.Un(value, TestData.Lexicon); break;
                    // CODE/PluralReplacers.fr.cs
                    case "pluralize": value = FrenchInflection.PluralOfPhrase(value, TestData.Lexicon); break;
                    case "capitalize": value = FrenchGrammar.Capitalize(value); break;
                    // The possessor is the argument of the example.
                    case "of#possessor": value = Belonging(value, Things[argument]); break;
                    case "Of#possessor": value = FrenchGrammar.Capitalize(Belonging(value, Things[argument])); break;
                    default: throw new NotSupportedException("post-processor |" + processor);
                }
            }
            return value;
        }

        // Tokens of a number: CODE/PluralReplacers.fr.cs.
        private static string Counted(string key, string[] parameters, long count)
        {
            bool plural = FrenchInflection.IsPluralCount(count);
            string singular = parameters.Length > 0 ? parameters[0] : "";
            string word = !plural ? singular : parameters.Length > 1 ? parameters[1] : FrenchInflection.PluralOfPhrase(singular, TestData.Lexicon);
            switch (key)
            {
                case "pluralize": return word;
                case "things": return count.ToString(CultureInfo.InvariantCulture) + " " + word;
                case "cardinal.things":
                    FrenchGender gender;
                    if (!TestData.Lexicon.TryGetGender(FrenchGrammar.FirstWord(singular), out gender)) gender = FrenchGender.Masculine;
                    return FrenchNumbers.Cardinal(count, gender) + " " + word;
                case "isplural":
                case "ifplural":
                    return plural ? parameters[0] : parameters[1];
                default: throw new NotSupportedException("number token " + key);
            }
        }

        // Tokens of an object or a creature.
        private static string Described(string key, string[] parameters, Thing thing, Thing item)
        {
            switch (key)
            {
                // Names and articles: CODE/Translator.fr.cs gives the article of the
                // game's own tokens with these functions.
                case "name": return thing.Name;
                case "the.name":
                case "t":
                    return Named(thing, true);
                case "a.name":
                case "an":
                    return Named(thing, false);
                // The game's own token (2.0.212.33, GameObjectReplacers.cs:2282): the first
                // text for a plural object, the second otherwise.
                case "ifplural": return thing.Plural ? parameters[0] : parameters[1];

                // CODE/VerbReplacers.fr.cs
                case "verb": return Conjugate(parameters[0], thing.Person, null);
                case "does":
                    string adverb = parameters.Length >= 3 && parameters[1] == "adverb" ? parameters[2] : null;
                    return Named(thing, true) + " " + Conjugate(parameters[0], thing.Person, adverb);
                case "doesly": return Named(thing, true) + " " + Conjugate(parameters[1], thing.Person, parameters[0]);
                case "it.does": return thing.Pronoun + " " + Conjugate(parameters[0], thing.Person, null);
                case "is": return Conjugate("être", thing.Person, null);
                case "itis": return thing.Pronoun + " " + Conjugate("être", thing.Person, null);
                case "ithas": return thing.Pronoun + " " + Conjugate("avoir", thing.Person, null);
                case "agree": return FrenchInflection.AgreePhrase(parameters[0], thing.Gender, thing.Plural, TestData.Lexicon);

                // CODE/PossessiveReplacers.fr.cs, and CODE/Translator.fr.cs for the
                // possessive that agrees with a named object.
                case "its":
                case "their":
                case "possessive":
                    return FrenchGrammar.PossessiveDeterminer(thing.Person,
                        parameters[0] == "f" ? FrenchGender.Feminine : FrenchGender.Masculine, parameters[0] == "pl", false).TrimEnd();
                case "its.item":
                    Assert.NotNull(item);
                    return FrenchGrammar.PossessiveDeterminer(thing.Person, item.Gender, item.Plural,
                        FrenchGrammar.Elides(item.Name, TestData.Lexicon)) + item.Name;
                // CODE/DemonstrativeReplacers.fr.cs
                case "this": return FrenchGrammar.Demonstrative(parameters[0], thing.Plural, TestData.Lexicon);
                // CODE/PossessiveReplacers.fr.cs (GenitiveReplacers)
                case "the.name's":
                case "t's":
                case "name's":
                    return Possessive(parameters, thing);
                default: throw new NotSupportedException("token key " + key);
            }
        }

        private static string Possessive(string[] parameters, Thing possessor)
        {
            string noun, colour;
            FrenchGenitive.Read(parameters, out noun, out colour);
            if (noun == null) return possessor.Player ? "votre" : Named(possessor, true);
            return possessor.Player
                ? FrenchGenitive.OfPerson(noun, colour, possessor.Person, TestData.Lexicon)
                : FrenchGenitive.OfNamed(noun, colour, Named(possessor, true), TestData.Lexicon);
        }

        // |of#possessor: CODE/PossessiveReplacers.fr.cs (GenitiveReplacers.Of).
        private static string Belonging(string thing, Thing possessor)
        {
            return possessor.Player
                ? FrenchGenitive.Belonging(thing, possessor.Person, TestData.Lexicon)
                : FrenchGenitive.Belonging(thing, Named(possessor, true), TestData.Lexicon);
        }

        private static string Named(Thing thing, bool definite)
        {
            if (thing.Proper) return thing.Name;
            string article = definite
                ? FrenchGrammar.DefiniteArticle(thing.Gender, thing.Plural, FrenchGrammar.Elides(thing.Name, TestData.Lexicon))
                : FrenchGrammar.IndefiniteArticle(thing.Gender, thing.Plural);
            return article + thing.Name;
        }

        private static string Conjugate(string phrase, FrenchPerson person, string adverb)
        {
            string result;
            Assert.True(FrenchVerbs.TryConjugatePhrase(phrase, person, adverb, TestData.Lexicon, out result), "cannot conjugate: " + phrase);
            return result;
        }

        // ------------------------------------------------------------------
        // Examples written in the mod's code
        // ------------------------------------------------------------------

        private static readonly Regex PostProcessor = new Regex(
            @"\[VariablePostProcessor\(new string\[\] \{ ""(?<key>\w+)""[^\]]*\]\s*(?<examples>(?:\[VariablePostProcessorExample\([^\n]*\)\]\s*)+)");

        private static readonly Regex Example = new Regex(
            @"VariablePostProcessorExample\(""(?<input>(?:[^""\\]|\\.)*)"", ""(?<output>(?:[^""\\]|\\.)*)"", new object\[\] \{ \}\)");

        /// <summary>
        /// The [VariablePostProcessorExample] lines of |de, |au, |le, |article and |pluralize, which
        /// the game runs with the "testlangreplacers" wish, also hold outside the game.
        /// </summary>
        [Fact]
        public void Post_processor_examples_of_the_code_hold()
        {
            int count = 0;
            foreach (string file in new[] { "VariableReplacers.fr.cs", "PluralReplacers.fr.cs", "ArticleReplacers.fr.cs" })
            {
                string source = File.ReadAllText(Path.Combine(TestData.TablesDirectory, "CODE", file));
                foreach (Match processor in PostProcessor.Matches(source))
                {
                    string key = processor.Groups["key"].Value;
                    foreach (Match example in Example.Matches(processor.Groups["examples"].Value))
                    {
                        string input = Regex.Unescape(example.Groups["input"].Value);
                        string output = Regex.Unescape(example.Groups["output"].Value);
                        string value;
                        switch (key)
                        {
                            case "de": value = FrenchGrammar.De(FrenchGrammar.OwnerOf(input), TestData.Lexicon); break;
                            case "au": value = FrenchGrammar.A(FrenchGrammar.OwnerOf(input)); break;
                            case "le": value = FrenchGrammar.Le(input, TestData.Lexicon); break;
                            // This one has two outputs, without and with a capital.
                            case "article":
                                value = FrenchGrammar.Un(input, TestData.Lexicon);
                                value += ":" + FrenchGrammar.Capitalize(value);
                                break;
                            case "pluralize": value = FrenchInflection.PluralOfPhrase(input, TestData.Lexicon); break;
                            case "spaceAfter": value = input + (FrenchGrammar.NeedsSpaceAfter(input) ? " " : ""); break;
                            default: continue;
                        }
                        Assert.Equal(output, value);
                        count++;
                    }
                }
            }
            Assert.True(count >= 25, "only " + count + " post-processor examples found in the code");
        }
    }
}
