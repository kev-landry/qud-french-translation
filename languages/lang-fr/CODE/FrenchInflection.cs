using System;
using System.Collections.Generic;
using System.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Plural of nouns and noun phrases, and agreement of adjectives and participles.
    ///
    /// A noun phrase is a name as the tables write it (docs/object-names.md): the head
    /// noun first, then its adjectives, then complements introduced by a preposition.
    /// Only the head noun and the adjectives before the first preposition change:
    ///
    ///   hache à main en {{Y|acier}}   haches à main en {{Y|acier}}
    ///   cristal hexagonal            cristaux hexagonaux
    ///   corps de singe albino        corps de singe albino
    ///   poisson-lueur                poissons-lueurs
    ///
    /// Colour markup is kept around the words it covers. Words that depart from the
    /// regular rules are listed in the lexicon (GRAMMAR/plurals.tsv,
    /// GRAMMAR/adjectives.tsv). This file has no reference to the game, so that the
    /// out-of-game tests can compile it.
    /// </summary>
    public static class FrenchInflection
    {
        // Words that end the part of a noun phrase that agrees.
        private static readonly HashSet<string> Prepositions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "à", "au", "aux", "de", "du", "des", "en", "pour", "avec", "sans", "sur", "sous", "dans",
            "par", "contre", "entre", "vers", "chez", "et", "ou", "qui", "que", "comme", "d", "l",
        };

        /// <summary>Whether <paramref name="word"/> ends the part of a noun phrase that agrees.</summary>
        public static bool EndsAgreement(string word)
        {
            return Prepositions.Contains(word);
        }

        // ------------------------------------------------------------------
        // Number
        // ------------------------------------------------------------------

        /// <summary>
        /// Whether a count takes the plural. In French 0 and 1 are singular: "0 point",
        /// "1 point", "2 points".
        /// </summary>
        public static bool IsPluralCount(long count)
        {
            return count >= 2 || count <= -2;
        }

        /// <summary>
        /// Plural of a single word:
        ///   the lexicon entry if any ("œil" gives "yeux", "bal" gives "bals");
        ///   unchanged when it ends in -s, -x or -z ("corps", "prix");
        ///   -al gives -aux ("cristal"), -au, -eau, -eu and -œu take -x ("tuyau",
        ///   "couteau", "feu", "vœu");
        ///   otherwise -s.
        /// A hyphenated word is put in the plural part by part, up to a preposition
        /// ("arcs-en-ciel"); a first part listed with a hyphen in the lexicon does not
        /// change ("lance-flammes", "demi-heures"), nor does a first part that is a
        /// preposition ("sous-marins", "contre-attaques").
        /// </summary>
        public static string PluralOfWord(string word, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(word)) return word;

            string listed;
            if (lexicon != null && lexicon.TryGetPlural(word, out listed)) return SameCase(word, listed);

            int hyphen = word.IndexOf('-');
            if (hyphen > 0 && hyphen < word.Length - 1)
            {
                string[] parts = word.Split('-');
                for (int i = 0; i < parts.Length; i++)
                {
                    bool last = i == parts.Length - 1;
                    if (Prepositions.Contains(parts[i]))
                    {
                        if (i > 0) break;
                        if (!last) continue;
                    }
                    if (!last && lexicon != null && lexicon.TryGetPlural(parts[i] + "-", out listed)) continue;
                    parts[i] = PluralOfWord(parts[i], lexicon);
                }
                return string.Join("-", parts);
            }

            string lower = word.ToLowerInvariant();
            if (lower.EndsWith("s", StringComparison.Ordinal) || lower.EndsWith("x", StringComparison.Ordinal)
                || lower.EndsWith("z", StringComparison.Ordinal))
                return word;
            if (lower.EndsWith("al", StringComparison.Ordinal)) return word.Substring(0, word.Length - 2) + Suffix(word, "aux");
            if (lower.EndsWith("au", StringComparison.Ordinal) || lower.EndsWith("eu", StringComparison.Ordinal)
                || lower.EndsWith("œu", StringComparison.Ordinal))
                return word + Suffix(word, "x");
            return word + Suffix(word, "s");
        }

        /// <summary>
        /// Plural of a noun phrase: see the class summary. <paramref name="lexicon"/>
        /// gives the words that depart from the rules.
        /// </summary>
        public static string PluralOfPhrase(string phrase, FrenchLexicon lexicon)
        {
            return RewriteHead(phrase, (words, index) => IsColourAfterNoun(words, index, lexicon) ? words[index] : PluralOfWord(words[index], lexicon));
        }

        // "robes ardoise": a noun used as a colour does not change after the noun it
        // colours. It is the noun itself after adjectives only: "grandes ardoises".
        private static bool IsColourAfterNoun(IReadOnlyList<string> words, int index, FrenchLexicon lexicon)
        {
            if (lexicon == null || !lexicon.IsInvariableAdjective(words[index])) return false;
            for (int i = 0; i < index; i++)
            {
                if (!lexicon.IsFormBeforeNoun(words[i])) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Agreement
        // ------------------------------------------------------------------

        /// <summary>
        /// Feminine of an adjective or participle:
        ///   the lexicon entry if any ("blanc" gives "blanche");
        ///   unchanged when it ends in a silent -e ("rouge");
        ///   -é → -ée, -eux → -euse, -ateur → -atrice, -cteur → -ctrice,
        ///   -eur → -euse, -eau → -elle, -if → -ive, -f → -ve, -el → -elle,
        ///   -eil → -eille, -en → -enne, -on → -onne, -et → -ette, -er → -ère,
        ///   -gu → -guë, -x → -se;
        ///   otherwise -e ("étourdi" gives "étourdie").
        /// </summary>
        public static string FeminineOfWord(string word, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(word)) return word;
            string listed;
            if (lexicon != null && lexicon.TryGetFeminine(word, out listed)) return SameCase(word, listed);

            string lower = word.ToLowerInvariant();
            if (lower.EndsWith("e", StringComparison.Ordinal)) return word;
            if (lower.EndsWith("é", StringComparison.Ordinal)) return word + Suffix(word, "e");

            string[,] endings =
            {
                { "eux", "euse" }, { "ateur", "atrice" }, { "cteur", "ctrice" }, { "eur", "euse" },
                { "eau", "elle" }, { "if", "ive" }, { "f", "ve" },
                { "el", "elle" }, { "eil", "eille" }, { "en", "enne" }, { "on", "onne" },
                { "et", "ette" }, { "er", "ère" }, { "gu", "guë" }, { "x", "se" },
            };
            for (int i = 0; i < endings.GetLength(0); i++)
            {
                string ending = endings[i, 0];
                if (lower.EndsWith(ending, StringComparison.Ordinal))
                    return word.Substring(0, word.Length - ending.Length) + Suffix(word, endings[i, 1]);
            }
            return word + Suffix(word, "e");
        }

        /// <summary>
        /// An adjective or participle agreed in gender and number:
        /// "étourdi" gives "étourdie", "étourdis", "étourdies"; "brutal" gives "brutaux".
        /// A noun used as a colour never changes: "ardoise", "orange".
        /// </summary>
        public static string AgreeWord(string word, FrenchGender gender, bool plural, FrenchLexicon lexicon)
        {
            if (lexicon != null && lexicon.IsInvariableAdjective(word)) return word;
            if (gender == FrenchGender.Feminine)
            {
                string feminine = FeminineOfWord(word, lexicon);
                return plural ? PluralOfWord(feminine, lexicon) : feminine;
            }
            return plural ? PluralOfWord(word, lexicon) : word;
        }

        /// <summary>
        /// An adjective or participle phrase agreed in gender and number, up to the
        /// first preposition: "couvert de sang" gives "couverte de sang".
        /// </summary>
        public static string AgreePhrase(string phrase, FrenchGender gender, bool plural, FrenchLexicon lexicon)
        {
            return RewriteHead(phrase, word => AgreeWord(word, gender, plural, lexicon));
        }

        // ------------------------------------------------------------------
        // Words in marked-up text
        // ------------------------------------------------------------------

        private struct Word
        {
            public int Start;   // in the visible text
            public int Length;
        }

        // Applies change to each word of the phrase up to the first preposition, a
        // digit, a punctuation mark or a capitalised word after the first one (a
        // proper name: "rivières Opal").
        private static string RewriteHead(string phrase, Func<string, string> change)
        {
            return RewriteHead(phrase, (words, index) => change(words[index]));
        }

        // The same, for a change that depends on the other words of the head.
        private static string RewriteHead(string phrase, Func<IReadOnlyList<string>, int, string> change)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;

            List<int> positions;
            string visible = VisibleWithPositions(phrase, out positions);

            List<Word> head = new List<Word>();
            int index = 0;
            while (index < visible.Length)
            {
                char c = visible[index];
                if (c == ' ')
                {
                    index++;
                    continue;
                }
                if (c == '[' && head.Count == 0)
                {
                    // "[enluminé]", "[assis sur une chaise]"
                    index++;
                    continue;
                }
                if (!char.IsLetter(c)) break;

                int end = index;
                while (end < visible.Length && IsWordCharacter(visible, end)) end++;
                string word = visible.Substring(index, end - index);
                bool elided = end < visible.Length && FrenchGrammar.IsApostrophe(visible[end]);
                if (elided || Prepositions.Contains(word)) break;
                if (head.Count > 0 && char.IsUpper(word[0])) break;
                if (end < visible.Length && visible[end] != ' ' && !char.IsLetter(visible[end]))
                {
                    // A word glued to punctuation ("arc," "x3") still agrees, and ends the phrase.
                    head.Add(new Word { Start = index, Length = end - index });
                    break;
                }
                head.Add(new Word { Start = index, Length = end - index });
                index = end;
            }

            string[] words = new string[head.Count];
            for (int i = 0; i < head.Count; i++) words[i] = visible.Substring(head[i].Start, head[i].Length);

            StringBuilder result = new StringBuilder(phrase);
            for (int i = head.Count - 1; i >= 0; i--)
            {
                Word w = head[i];
                string word = words[i];
                string changed = change(words, i);
                if (changed == word) continue;

                // The parts of a compound word are replaced one by one, so that markup
                // around one part stays there: "{{r|phalènes}}-lueurs".
                string[] parts = word.Split('-');
                string[] changedParts = changed.Split('-');
                if (parts.Length != changedParts.Length)
                {
                    parts = new[] { word };
                    changedParts = new[] { changed };
                }
                int start = w.Start + word.Length;
                for (int part = parts.Length - 1; part >= 0; part--)
                {
                    start -= parts[part].Length;
                    Replace(result, positions, start, parts[part], changedParts[part]);
                    start--;
                }
            }
            return result.ToString();
        }

        // Replaces a word that starts at visible index start by its changed form. Only
        // the ending that differs is rewritten, so that markup inside the word stays.
        private static void Replace(StringBuilder text, List<int> positions, int start, string word, string changed)
        {
            if (word == changed || word.Length == 0) return;
            int common = 0;
            while (common < word.Length && common < changed.Length && word[common] == changed[common]) common++;

            int end = positions[start + word.Length - 1] + 1;
            int from = common < word.Length ? positions[start + common] : end;
            // Markup inside the changed ending would be lost: rewrite the whole word,
            // or leave it when markup is inside it too.
            if (end - from != word.Length - common)
            {
                from = positions[start];
                common = 0;
                if (end - from != word.Length) return;
            }
            text.Remove(from, end - from);
            text.Insert(from, changed.Substring(common));
        }

        private static bool IsWordCharacter(string text, int index)
        {
            char c = text[index];
            if (char.IsLetter(c)) return true;
            return c == '-' && index > 0 && char.IsLetter(text[index - 1])
                && index + 1 < text.Length && char.IsLetter(text[index + 1]);
        }

        // The text as displayed, and for each of its characters the index of that
        // character in the marked-up text.
        private static string VisibleWithPositions(string text, out List<int> positions)
        {
            positions = new List<int>(text.Length);
            StringBuilder visible = new StringBuilder(text.Length);
            int index = 0;
            while ((index = FrenchGrammar.SkipMarkup(text, index)) < text.Length)
            {
                char c = text[index];
                bool escaped = (c == '&' || c == '^') && index + 1 < text.Length && text[index + 1] == c;
                visible.Append(c);
                positions.Add(index);
                index += escaped ? 2 : 1;
            }
            return visible.ToString();
        }

        // A whole word in the case of the word it replaces: "Œil" gives "Yeux".
        private static string SameCase(string original, string replacement)
        {
            if (IsAllCaps(original)) return replacement.ToUpperInvariant();
            if (char.IsUpper(original[0])) return FrenchGrammar.Capitalize(replacement);
            return replacement;
        }

        // An ending in the case of the word it is added to: "CRISTAUX", "Cristaux".
        private static string Suffix(string word, string ending)
        {
            return IsAllCaps(word) ? ending.ToUpperInvariant() : ending;
        }

        private static bool IsAllCaps(string word)
        {
            return word.Length > 1 && word == word.ToUpperInvariant() && word != word.ToLowerInvariant();
        }
    }
}
