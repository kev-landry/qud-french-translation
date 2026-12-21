using System;
using System.Collections.Generic;
using System.IO;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Word-level grammar data, read from the tab-separated files of
    /// languages/lang-fr/GRAMMAR:
    ///
    ///   genders.tsv   noun, then "m" or "f"
    ///   elision.tsv   word, then "yes" or "no"
    ///
    /// Lines starting with "#" and blank lines are ignored. Lookups ignore case.
    ///
    /// Like FrenchGrammar, this file has no reference to the game and is compiled by
    /// the out-of-game tests, which also load the real data files.
    /// </summary>
    public sealed class FrenchLexicon
    {
        public const string GendersFile = "genders.tsv";
        public const string ElisionFile = "elision.tsv";

        private readonly Dictionary<string, FrenchGender> genders =
            new Dictionary<string, FrenchGender>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, bool> elisions =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        public int GenderCount { get { return genders.Count; } }

        public int ElisionCount { get { return elisions.Count; } }

        /// <summary>Gender of a noun, when it is listed.</summary>
        public bool TryGetGender(string noun, out FrenchGender gender)
        {
            return genders.TryGetValue(noun, out gender);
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
        /// Reads both data files from <paramref name="directory"/>. A missing file or
        /// an invalid line is reported in <paramref name="errors"/> and skipped, so
        /// that one bad line never disables the rest of the data.
        /// </summary>
        public static FrenchLexicon Load(string directory, ICollection<string> errors)
        {
            FrenchLexicon lexicon = new FrenchLexicon();
            lexicon.ReadFile(Path.Combine(directory, GendersFile), errors, lexicon.AddGender);
            lexicon.ReadFile(Path.Combine(directory, ElisionFile), errors, lexicon.AddElision);
            return lexicon;
        }

        /// <summary>Adds one "noun, gender" entry. Returns null, or the reason it is invalid.</summary>
        public string AddGender(string noun, string value)
        {
            FrenchGender gender;
            if (value == "m") gender = FrenchGender.Masculine;
            else if (value == "f") gender = FrenchGender.Feminine;
            else return "expected \"m\" or \"f\", found \"" + value + "\"";
            if (genders.ContainsKey(noun)) return "duplicate entry \"" + noun + "\"";
            genders.Add(noun, gender);
            return null;
        }

        /// <summary>Adds one "word, elision" entry. Returns null, or the reason it is invalid.</summary>
        public string AddElision(string word, string value)
        {
            bool elides;
            if (value == "yes") elides = true;
            else if (value == "no") elides = false;
            else return "expected \"yes\" or \"no\", found \"" + value + "\"";
            if (elisions.ContainsKey(word)) return "duplicate entry \"" + word + "\"";
            elisions.Add(word, elides);
            return null;
        }

        private void ReadFile(string path, ICollection<string> errors, Func<string, string, string> add)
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
                string problem = fields.Length == 2
                    ? add(fields[0].Trim(), fields[1].Trim())
                    : "expected two tab-separated fields";
                if (problem != null) errors.Add(path + ":" + (i + 1) + ": " + problem);
            }
        }
    }
}
