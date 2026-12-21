using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Translates the names of body parts and equipment slots, which the game builds
    /// in English from a part type and its position: "left hand", "Upper Right Arm",
    /// "Hindfeet", "Worn on Hands", "deuxième left hand", "Left Hand (2)".
    ///
    /// The name is taken apart and rebuilt in French word order, with agreement:
    /// "main gauche", "Bras droit supérieur", "Pieds arrière", "Porté sur les mains",
    /// "deuxième main gauche", "Main gauche (2)".
    ///
    /// The words are data, read from languages/lang-fr/GRAMMAR:
    ///
    ///   body-parts.tsv            English name, French noun, "m" or "f", "s" or "p"
    ///   body-part-modifiers.tsv   English word, French word, kind
    ///
    /// The kind of a modifier is "agrees" or "invariable" for a position ("left",
    /// "hind"), and "prefix", "prefix+le" or "prefix+de" for the words that introduce
    /// a slot ("worn on"): alone, followed by the definite article, or by "de" and the
    /// definite article.
    ///
    /// A name with a word that is not listed is returned unchanged.
    ///
    /// This file has no reference to the game, so that it is tested outside it.
    /// </summary>
    public sealed class FrenchBodyParts
    {
        public const string PartsFile = "body-parts.tsv";
        public const string ModifiersFile = "body-part-modifiers.tsv";

        private enum ModifierKind { Agrees, Invariable, Prefix, PrefixLe, PrefixDe }

        private struct Part
        {
            public string French;
            public FrenchGender Gender;
            public bool Plural;
        }

        private struct Modifier
        {
            public string English;
            public string French;
            public ModifierKind Kind;

            public bool IsPrefix { get { return Kind != ModifierKind.Agrees && Kind != ModifierKind.Invariable; } }
        }

        private readonly Dictionary<string, Part> parts = new Dictionary<string, Part>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Modifier> modifiers = new Dictionary<string, Modifier>(StringComparer.OrdinalIgnoreCase);
        private readonly FrenchLexicon lexicon;

        public FrenchBodyParts(FrenchLexicon lexicon)
        {
            this.lexicon = lexicon;
        }

        public int PartCount { get { return parts.Count; } }

        /// <summary>
        /// Reads the data files from <paramref name="directory"/>. A missing file or an
        /// invalid line is reported in <paramref name="errors"/> and skipped.
        /// </summary>
        public static FrenchBodyParts Load(string directory, FrenchLexicon lexicon, ICollection<string> errors)
        {
            FrenchBodyParts bodyParts = new FrenchBodyParts(lexicon);
            FrenchLexicon.ReadFile(Path.Combine(directory, PartsFile), errors, 4, 4, bodyParts.AddPart);
            FrenchLexicon.ReadFile(Path.Combine(directory, ModifiersFile), errors, 3, 3, bodyParts.AddModifier);
            return bodyParts;
        }

        /// <summary>Adds one "English, French, gender, number" entry. Returns null, or the reason it is invalid.</summary>
        public string AddPart(string[] fields)
        {
            Part part = new Part { French = fields[1] };
            if (fields[2] == "m") part.Gender = FrenchGender.Masculine;
            else if (fields[2] == "f") part.Gender = FrenchGender.Feminine;
            else return "expected \"m\" or \"f\", found \"" + fields[2] + "\"";
            if (fields[3] == "p") part.Plural = true;
            else if (fields[3] != "s") return "expected \"s\" or \"p\", found \"" + fields[3] + "\"";
            if (parts.ContainsKey(fields[0])) return "duplicate entry \"" + fields[0] + "\"";
            parts.Add(fields[0], part);
            return null;
        }

        /// <summary>Adds one "English, French, kind" entry. Returns null, or the reason it is invalid.</summary>
        public string AddModifier(string[] fields)
        {
            Modifier modifier = new Modifier { English = fields[0], French = fields[1] };
            switch (fields[2])
            {
                case "agrees": modifier.Kind = ModifierKind.Agrees; break;
                case "invariable": modifier.Kind = ModifierKind.Invariable; break;
                case "prefix": modifier.Kind = ModifierKind.Prefix; break;
                case "prefix+le": modifier.Kind = ModifierKind.PrefixLe; break;
                case "prefix+de": modifier.Kind = ModifierKind.PrefixDe; break;
                default: return "unknown kind \"" + fields[2] + "\"";
            }
            if (modifiers.ContainsKey(fields[0])) return "duplicate entry \"" + fields[0] + "\"";
            modifiers.Add(fields[0], modifier);
            return null;
        }

        /// <summary>The French for a body part name built by the game, or the name unchanged.</summary>
        public string Translate(string name)
        {
            string french;
            TryTranslate(name, out french);
            return french;
        }

        /// <summary>
        /// Same as <see cref="Translate"/>. Returns false, and the name unchanged, when
        /// a word of the name is not listed.
        /// </summary>
        public bool TryTranslate(string name, out string french)
        {
            french = name;
            if (string.IsNullOrEmpty(name)) return false;

            // The game wraps the whole name in the colour of the part category.
            string opening = "", closing = "", text = name;
            if (text.StartsWith("{{", StringComparison.Ordinal) && text.EndsWith("}}", StringComparison.Ordinal))
            {
                int pipe = text.IndexOf('|');
                if (pipe < 0) return false;
                opening = text.Substring(0, pipe + 1);
                closing = "}}";
                text = text.Substring(pipe + 1, text.Length - pipe - 3);
            }
            if (text.Length == 0 || text.IndexOfAny(new[] { '{', '}', '&', '^' }) >= 0) return false;

            // "(2)": the position among parts of the same name.
            string position = "";
            int parenthesis = text.LastIndexOf(" (", StringComparison.Ordinal);
            if (parenthesis > 0 && text[text.Length - 1] == ')')
            {
                position = text.Substring(parenthesis);
                text = text.Substring(0, parenthesis);
            }

            string[] words = text.Split(' ');
            if (Array.IndexOf(words, "") >= 0) return false;

            // The words before the English name are an ordinal, already in French
            // ("vingt et unième").
            for (int lead = 0; lead < words.Length; lead++)
            {
                if (lead > 0 && !IsOrdinal(words[lead - 1])) continue;
                string composed = Compose(words, lead);
                if (composed == null) continue;
                if (char.IsUpper(text[0])) composed = FrenchGrammar.Capitalize(composed);
                french = opening + composed + position + closing;
                return true;
            }
            return false;
        }

        private static bool IsOrdinal(string word)
        {
            string lower = word.ToLowerInvariant();
            return lower == "premier" || lower.EndsWith("ième", StringComparison.Ordinal);
        }

        // The French for words[lead..], preceded by the ordinal words[..lead], or null
        // when a word is not listed.
        private string Compose(string[] words, int lead)
        {
            int index = lead;

            Modifier prefix = new Modifier();
            bool hasPrefix = false;
            for (int length = Math.Min(3, words.Length - index - 1); length > 0 && !hasPrefix; length--)
            {
                Modifier candidate;
                if (modifiers.TryGetValue(string.Join(" ", words, index, length), out candidate) && candidate.IsPrefix)
                {
                    prefix = candidate;
                    hasPrefix = true;
                    index += length;
                }
            }

            List<Modifier> positions = new List<Modifier>();
            Part part;
            while (true)
            {
                if (index >= words.Length) return null;
                string rest = string.Join(" ", words, index, words.Length - index);
                if (parts.TryGetValue(rest, out part)) break;

                Modifier modifier;
                if (index == words.Length - 1)
                {
                    // "Hindfoot": the game joins "fore", "hind" and "mid" to a one-word name.
                    if (!TrySplitJoined(rest, out modifier, out part)) return null;
                    positions.Add(modifier);
                    break;
                }
                if (!modifiers.TryGetValue(words[index], out modifier) || modifier.IsPrefix) return null;
                positions.Add(modifier);
                index++;
            }

            // French puts the positions after the noun, the closest to it first:
            // "upper left arm" is "bras gauche supérieur".
            StringBuilder phrase = new StringBuilder();
            if (lead > 0)
            {
                for (int i = 0; i < lead - 1; i++) phrase.Append(words[i].ToLowerInvariant()).Append(' ');
                string ordinal = words[lead - 1].ToLowerInvariant();
                if (ordinal == "premier") ordinal = FrenchInflection.AgreeWord(ordinal, part.Gender, part.Plural, lexicon);
                else if (part.Plural) ordinal += "s";
                phrase.Append(ordinal).Append(' ');
            }
            phrase.Append(part.French);
            for (int i = positions.Count - 1; i >= 0; i--)
            {
                string word = positions[i].French;
                if (positions[i].Kind == ModifierKind.Agrees) word = FrenchInflection.AgreeWord(word, part.Gender, part.Plural, lexicon);
                phrase.Append(' ').Append(word);
            }

            if (!hasPrefix) return phrase.ToString();
            if (prefix.Kind == ModifierKind.Prefix) return prefix.French + " " + phrase;

            string noun = phrase.ToString();
            string withArticle = FrenchGrammar.DefiniteArticle(part.Gender, part.Plural, FrenchGrammar.Elides(noun, lexicon)) + noun;
            if (prefix.Kind == ModifierKind.PrefixDe) withArticle = FrenchGrammar.De(withArticle, lexicon);
            return prefix.French + " " + withArticle;
        }

        private bool TrySplitJoined(string word, out Modifier modifier, out Part part)
        {
            modifier = new Modifier();
            part = new Part();
            int best = 0;
            foreach (Modifier candidate in modifiers.Values)
            {
                int length = candidate.English.Length;
                if (candidate.IsPrefix || length <= best || length >= word.Length) continue;
                if (!word.StartsWith(candidate.English, StringComparison.OrdinalIgnoreCase)) continue;
                Part joined;
                if (!parts.TryGetValue(word.Substring(length), out joined)) continue;
                modifier = candidate;
                part = joined;
                best = length;
            }
            return best > 0;
        }
    }
}
