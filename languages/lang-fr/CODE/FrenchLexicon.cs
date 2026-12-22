using System;
using System.Collections.Generic;
using System.IO;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Word-level grammar data, read from the tab-separated files of
    /// languages/lang-fr/GRAMMAR:
    ///
    ///   genders.tsv          noun, then "m" or "f"
    ///   elision.tsv          word, then "yes" or "no"
    ///   plurals.tsv          singular, then plural
    ///   adjectives.tsv       masculine, then feminine, or "invariable"
    ///   verbs.tsv            infinitive, then the present tense for "il", "ils" and
    ///                        "vous", optionally followed by "exact"
    ///   english-verbs.tsv    English verb, then French verb phrase
    ///   english-adverbs.tsv  English adverb, then French adverb
    ///
    /// Lines starting with "#" and blank lines are ignored. Lookups ignore case.
    /// The other data files of the mod are read with the same <see cref="ReadFile"/>.
    ///
    /// Like FrenchGrammar, this file has no reference to the game and is compiled by
    /// the out-of-game tests, which also load the real data files.
    /// </summary>
    public sealed class FrenchLexicon
    {
        public const string GendersFile = "genders.tsv";
        public const string ElisionFile = "elision.tsv";
        public const string PluralsFile = "plurals.tsv";
        public const string AdjectivesFile = "adjectives.tsv";
        /// <summary>Second column of adjectives.tsv for an adjective that never changes.</summary>
        public const string InvariableMark = "invariable";
        public const string BeforeNounFile = "adjectives-before-noun.tsv";
        public const string EnglishNamePartsFile = "english-name-parts.tsv";
        public const string VerbsFile = "verbs.tsv";
        public const string EnglishVerbsFile = "english-verbs.tsv";
        public const string EnglishAdverbsFile = "english-adverbs.tsv";

        /// <summary>Every data file, in the order they are read.</summary>
        public static readonly string[] Files =
        {
            GendersFile, ElisionFile, PluralsFile, AdjectivesFile, BeforeNounFile, EnglishNamePartsFile,
            VerbsFile, EnglishVerbsFile, EnglishAdverbsFile, FrenchBodyParts.PartsFile,
        };

        /// <summary>The present tense of an irregular verb, or of a verb ending.</summary>
        public sealed class VerbEntry
        {
            public readonly string Infinitive;

            /// <summary>Forms for "il", "ils" and "vous", in <see cref="FrenchPerson"/> order.</summary>
            public readonly string[] Forms;

            /// <summary>
            /// Whether the entry applies to this infinitive only. Otherwise it also
            /// applies to the verbs that end with it: "venir" gives "devenir".
            /// </summary>
            public readonly bool Exact;

            public VerbEntry(string infinitive, string[] forms, bool exact)
            {
                Infinitive = infinitive;
                Forms = forms;
                Exact = exact;
            }
        }

        private readonly Dictionary<string, FrenchGender> genders =
            new Dictionary<string, FrenchGender>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, bool> elisions =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> plurals =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> feminines =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Adjective placed before its noun, and its form before a vowel or null.
        private readonly Dictionary<string, string> beforeNoun =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<string> beforeNounForms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> invariableAdjectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> englishNameParts =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, VerbEntry> verbs =
            new Dictionary<string, VerbEntry>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> englishVerbs =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> englishAdverbs =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public int GenderCount { get { return genders.Count; } }

        public int ElisionCount { get { return elisions.Count; } }

        public int PluralCount { get { return plurals.Count; } }

        public int AdjectiveCount { get { return feminines.Count; } }

        public int BeforeNounCount { get { return beforeNoun.Count; } }

        public int EnglishNamePartCount { get { return englishNameParts.Count; } }

        public int VerbCount { get { return verbs.Count; } }

        public int EnglishVerbCount { get { return englishVerbs.Count; } }

        public int EnglishAdverbCount { get { return englishAdverbs.Count; } }

        /// <summary>Gender of a noun, singular or plural, when it is listed.</summary>
        public bool TryGetGender(string noun, out FrenchGender gender)
        {
            bool plural;
            return TryGetNoun(noun, out gender, out plural);
        }

        /// <summary>
        /// Gender and number of a noun as a text writes it: "collines" is the plural of
        /// "colline". A listed word is singular, or invariable ("bras").
        /// </summary>
        public bool TryGetNoun(string word, out FrenchGender gender, out bool plural)
        {
            plural = false;
            if (genders.TryGetValue(word, out gender)) return true;
            if (word.Length < 3 || word[word.Length - 1] != 's' && word[word.Length - 1] != 'x') return false;
            plural = genders.TryGetValue(word.Substring(0, word.Length - 1), out gender)
                || word.EndsWith("aux", StringComparison.Ordinal) && genders.TryGetValue(word.Substring(0, word.Length - 3) + "al", out gender);
            return plural;
        }

        /// <summary>
        /// Whether a word elides, when it is listed as departing from the regular rule
        /// (see <see cref="FrenchGrammar.Elides"/>).
        /// </summary>
        public bool TryGetElision(string word, out bool elides)
        {
            return elisions.TryGetValue(word, out elides);
        }

        /// <summary>
        /// Plural of a word that departs from the regular rules
        /// (see <see cref="FrenchInflection.PluralOfWord"/>). An entry that ends with a
        /// hyphen is the invariable first part of compound words ("lance-").
        /// </summary>
        public bool TryGetPlural(string singular, out string plural)
        {
            return plurals.TryGetValue(singular, out plural);
        }

        /// <summary>Feminine of an adjective or participle that departs from the regular rules.</summary>
        public bool TryGetFeminine(string masculine, out string feminine)
        {
            return feminines.TryGetValue(masculine, out feminine);
        }

        /// <summary>
        /// Whether an adjective never changes, in gender or in number: a noun used as a
        /// colour ("des robes ardoise"). adjectives.tsv, "invariable" in the second column.
        /// </summary>
        public bool IsInvariableAdjective(string word)
        {
            return invariableAdjectives.Contains(word);
        }

        /// <summary>French of an adjective or title that the game writes in English in a name.</summary>
        public bool TryGetEnglishNamePart(string english, out string french)
        {
            return englishNameParts.TryGetValue(english, out french);
        }

        /// <summary>Whether an adjective, in the masculine singular, comes before its noun ("petit").</summary>
        public bool IsBeforeNoun(string masculine)
        {
            return beforeNoun.ContainsKey(masculine);
        }

        /// <summary>Same as <see cref="IsBeforeNoun"/> for any form of the adjective ("petites").</summary>
        public bool IsFormBeforeNoun(string word)
        {
            return beforeNounForms.Contains(word);
        }

        /// <summary>The masculine singular before a vowel, when it differs: "vieux" gives "vieil".</summary>
        public bool TryGetFormBeforeVowel(string masculine, out string form)
        {
            return beforeNoun.TryGetValue(masculine, out form) && form != null;
        }

        /// <summary>The entry listed for this exact infinitive or ending.</summary>
        public bool TryGetVerb(string infinitive, out VerbEntry entry)
        {
            return verbs.TryGetValue(infinitive, out entry);
        }

        /// <summary>The French verb phrase for an English verb ("miss" gives "manquer").</summary>
        public bool TryGetEnglishVerb(string english, out string french)
        {
            return englishVerbs.TryGetValue(english, out french);
        }

        /// <summary>The French adverb for an English one ("already" gives "déjà").</summary>
        public bool TryGetEnglishAdverb(string english, out string french)
        {
            return englishAdverbs.TryGetValue(english, out french);
        }

        /// <summary>
        /// Reads all data files from <paramref name="directory"/>. A missing file or
        /// an invalid line is reported in <paramref name="errors"/> and skipped, so
        /// that one bad line never disables the rest of the data.
        /// </summary>
        public static FrenchLexicon Load(string directory, ICollection<string> errors)
        {
            FrenchLexicon lexicon = new FrenchLexicon();
            ReadFile(Path.Combine(directory, GendersFile), errors, 2, 2, lexicon.AddGender);
            ReadFile(Path.Combine(directory, ElisionFile), errors, 2, 2, lexicon.AddElision);
            ReadFile(Path.Combine(directory, PluralsFile), errors, 2, 2, lexicon.AddPlural);
            ReadFile(Path.Combine(directory, AdjectivesFile), errors, 2, 2, lexicon.AddFeminine);
            ReadFile(Path.Combine(directory, BeforeNounFile), errors, 1, 2, lexicon.AddBeforeNoun);
            ReadFile(Path.Combine(directory, EnglishNamePartsFile), errors, 2, 2, lexicon.AddEnglishNamePart);
            ReadFile(Path.Combine(directory, VerbsFile), errors, 4, 5, lexicon.AddVerb);
            ReadFile(Path.Combine(directory, EnglishVerbsFile), errors, 2, 2, lexicon.AddEnglishVerb);
            ReadFile(Path.Combine(directory, EnglishAdverbsFile), errors, 2, 2, lexicon.AddEnglishAdverb);
            // Last: finds the noun of "petite fissure" with the adjectives read above.
            ReadFile(Path.Combine(directory, FrenchBodyParts.PartsFile), errors, 4, 4, lexicon.AddBodyPartGender);
            return lexicon;
        }

        /// <summary>Adds one "noun, gender" entry. Returns null, or the reason it is invalid.</summary>
        public string AddGender(string noun, string gender)
        {
            return AddGender(new[] { noun, gender });
        }

        /// <summary>Adds one "word, elision" entry. Returns null, or the reason it is invalid.</summary>
        public string AddElision(string word, string elision)
        {
            return AddElision(new[] { word, elision });
        }

        private string AddGender(string[] fields)
        {
            FrenchGender gender;
            if (fields[1] == "m") gender = FrenchGender.Masculine;
            else if (fields[1] == "f") gender = FrenchGender.Feminine;
            else return "expected \"m\" or \"f\", found \"" + fields[1] + "\"";
            return Add(genders, fields[0], gender);
        }

        // body-parts.tsv gives the gender of its nouns: they need no line in genders.tsv.
        // FrenchBodyParts reports the invalid lines of that file.
        private string AddBodyPartGender(string[] fields)
        {
            string noun = FrenchNames.HeadNoun(fields[1], this);
            if (fields[3] == "p" && (noun.EndsWith("s", StringComparison.Ordinal) || noun.EndsWith("x", StringComparison.Ordinal)))
                noun = noun.Substring(0, noun.Length - 1);
            FrenchGender known;
            if ((fields[2] == "m" || fields[2] == "f") && !TryGetGender(noun, out known)) AddGender(noun, fields[2]);
            return null;
        }

        private string AddElision(string[] fields)
        {
            bool elides;
            if (fields[1] == "yes") elides = true;
            else if (fields[1] == "no") elides = false;
            else return "expected \"yes\" or \"no\", found \"" + fields[1] + "\"";
            return Add(elisions, fields[0], elides);
        }

        /// <summary>Adds one "singular, plural" entry. Returns null, or the reason it is invalid.</summary>
        public string AddPlural(string[] fields)
        {
            if (fields[0].EndsWith("-", StringComparison.Ordinal) != fields[1].EndsWith("-", StringComparison.Ordinal))
                return "a compound prefix ends with \"-\" in both columns";
            return Add(plurals, fields[0], fields[1]);
        }

        /// <summary>
        /// Adds one "masculine, feminine" entry, or one "word, invariable" entry.
        /// Returns null, or the reason it is invalid.
        /// </summary>
        public string AddFeminine(string[] fields)
        {
            if (fields[1] == InvariableMark)
            {
                return invariableAdjectives.Add(fields[0]) ? null : "\"" + fields[0] + "\" is listed twice";
            }
            return Add(feminines, fields[0], fields[1]);
        }

        /// <summary>
        /// Adds one "adjective [, form before a vowel]" entry: an adjective placed before
        /// its noun. Its feminine and plural must be known by then. Returns null, or the
        /// reason it is invalid.
        /// </summary>
        public string AddBeforeNoun(string[] fields)
        {
            string problem = Add(beforeNoun, fields[0], fields.Length > 1 ? fields[1] : null);
            if (problem != null) return problem;
            if (fields.Length > 1) beforeNounForms.Add(fields[1]);
            foreach (FrenchGender gender in new[] { FrenchGender.Masculine, FrenchGender.Feminine })
            {
                beforeNounForms.Add(FrenchInflection.AgreeWord(fields[0], gender, false, this));
                beforeNounForms.Add(FrenchInflection.AgreeWord(fields[0], gender, true, this));
            }
            return null;
        }

        /// <summary>Adds one "English part of a name, French" entry. Returns null, or the reason it is invalid.</summary>
        public string AddEnglishNamePart(string[] fields)
        {
            return Add(englishNameParts, fields[0], fields[1]);
        }

        /// <summary>
        /// Adds one "infinitive, il, ils, vous [, exact]" entry. Returns null, or the
        /// reason it is invalid.
        /// </summary>
        public string AddVerb(string[] fields)
        {
            bool exact = false;
            if (fields.Length == 5)
            {
                if (fields[4] != "exact") return "expected \"exact\" or nothing in the fifth column, found \"" + fields[4] + "\"";
                exact = true;
            }
            string[] forms = { fields[1], fields[2], fields[3] };
            return Add(verbs, fields[0], new VerbEntry(fields[0], forms, exact));
        }

        /// <summary>Adds one "English verb, French verb phrase" entry. Returns null, or the reason it is invalid.</summary>
        public string AddEnglishVerb(string[] fields)
        {
            return Add(englishVerbs, fields[0], fields[1]);
        }

        /// <summary>Adds one "English adverb, French adverb" entry. Returns null, or the reason it is invalid.</summary>
        public string AddEnglishAdverb(string[] fields)
        {
            return Add(englishAdverbs, fields[0], fields[1]);
        }

        private static string Add<T>(Dictionary<string, T> map, string key, T value)
        {
            if (map.ContainsKey(key)) return "duplicate entry \"" + key + "\"";
            map.Add(key, value);
            return null;
        }

        /// <summary>
        /// Reads a data file: UTF-8, one entry per line, fields separated by a
        /// tabulation, "#" starts a comment line. <paramref name="add"/> receives the
        /// trimmed fields of a line and returns null, or the reason the line is invalid.
        /// </summary>
        public static void ReadFile(string path, ICollection<string> errors, int minFields, int maxFields, Func<string[], string> add)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path);
            }
            catch (IOException error)
            {
                errors.Add(path + ": " + error.Message);
                return;
            }
            catch (UnauthorizedAccessException error)
            {
                // Not an IOException: a file that may not be read, or a folder in its place.
                errors.Add(path + ": " + error.Message);
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] fields = line.Split('\t');
                for (int f = 0; f < fields.Length; f++) fields[f] = fields[f].Trim();
                string problem;
                if (fields.Length < minFields || fields.Length > maxFields)
                    problem = minFields == maxFields
                        ? "expected " + minFields + " tab-separated fields"
                        : "expected " + minFields + " to " + maxFields + " tab-separated fields";
                else if (Array.IndexOf(fields, "") >= 0)
                    problem = "empty field";
                else
                    problem = add(fields);
                if (problem != null) errors.Add(path + ":" + (i + 1) + ": " + problem);
            }
        }
    }
}
