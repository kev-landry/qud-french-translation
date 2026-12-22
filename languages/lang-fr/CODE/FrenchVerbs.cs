using System;
using System.Collections.Generic;
using System.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The grammatical person a verb agrees with. The player is addressed as "vous".
    /// </summary>
    public enum FrenchPerson
    {
        /// <summary>il, elle, iel, le fouilleur</summary>
        ThirdSingular = 0,

        /// <summary>ils, elles, les fouilleurs</summary>
        ThirdPlural = 1,

        /// <summary>vous: the player</summary>
        SecondPlural = 2,
    }

    /// <summary>
    /// Present tense of French verbs and verb phrases.
    ///
    /// A verb phrase is what a translator writes in a verb token
    /// (=subject.Does:se glisser=): an infinitive, which is the only word conjugated,
    /// possibly preceded by a negation ("ne pas", "ne plus", "ne jamais"…) and by
    /// object or reflexive pronouns, and followed by complements:
    ///
    ///   glisser               il glisse, ils glissent, vous glissez
    ///   se glisser            il se glisse, vous vous glissez
    ///   s’écrouler            il s’écroule, vous vous écroulez
    ///   vous manquer          il vous manque
    ///   ne pas pouvoir        il ne peut pas
    ///   ne pas s’en aller     il ne s’en va pas
    ///   faire semblant        il fait semblant
    ///
    /// The regular conjugations are computed here; irregular verbs come from the
    /// lexicon (GRAMMAR/verbs.tsv). This file has no reference to the game, so that
    /// the out-of-game tests can compile it.
    /// </summary>
    public static class FrenchVerbs
    {
        // Pronouns that come before the verb, in any order the translator writes them.
        private static readonly HashSet<string> Clitics = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "se", "me", "te", "nous", "vous", "le", "la", "les", "lui", "leur", "y", "en",
        };

        // Second word of a negation: "ne pas", "ne plus"…
        private static readonly HashSet<string> Negations = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "pas", "plus", "jamais", "rien", "guère", "point", "personne",
        };

        // Clitics that elide before a vowel: "s’écroule", "l’attaque", "n’a".
        private static readonly HashSet<string> Elidable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ne", "se", "me", "te", "le", "la",
        };

        private const string FrenchVowels = "aàâäeéèêëiîïoôöuùûüyœæ";

        // Past participles that the ending of the infinitive does not give. An entry
        // applies to every verb that ends with it: "prendre" gives "surpris".
        private static readonly string[,] Participles =
        {
            { "asseoir", "assis" }, { "avoir", "eu" }, { "boire", "bu" }, { "conclure", "conclu" }, { "courir", "couru" },
            { "crire", "crit" }, { "croire", "cru" }, { "devoir", "dû" }, { "dire", "dit" }, { "être", "été" },
            { "faire", "fait" }, { "frir", "fert" }, { "indre", "int" }, { "lire", "lu" }, { "mettre", "mis" },
            { "mourir", "mort" }, { "naître", "né" }, { "naitre", "né" }, { "connaître", "connu" }, { "pouvoir", "pu" },
            { "prendre", "pris" }, { "cevoir", "çu" }, { "rire", "ri" }, { "savoir", "su" }, { "soudre", "solu" },
            { "suivre", "suivi" }, { "uire", "uit" }, { "venir", "venu" }, { "tenir", "tenu" }, { "vêtir", "vêtu" },
            { "vivre", "vécu" }, { "voir", "vu" }, { "vouloir", "voulu" }, { "vrir", "vert" },
        };

        // ------------------------------------------------------------------
        // One verb
        // ------------------------------------------------------------------

        /// <summary>
        /// Present tense of <paramref name="infinitive"/> for <paramref name="person"/>.
        /// Returns false when the verb is neither listed in the lexicon nor regular:
        /// <paramref name="form"/> is then the infinitive itself.
        ///
        /// In this order:
        ///   1. the lexicon entry for the infinitive ("être", "aller");
        ///   2. the longest lexicon entry the infinitive ends with, unless that entry
        ///      is marked exact: "devenir" follows "venir", "inscrire" follows
        ///      "crire";
        ///   3. the regular rules: verbs in -er, verbs in -ir like "finir", verbs in
        ///      -dre like "attendre".
        /// </summary>
        public static bool TryConjugate(string infinitive, FrenchPerson person, FrenchLexicon lexicon, out string form)
        {
            form = infinitive;
            if (string.IsNullOrEmpty(infinitive)) return false;
            string verb = infinitive.ToLowerInvariant();

            FrenchLexicon.VerbEntry entry;
            if (lexicon != null)
            {
                if (lexicon.TryGetVerb(verb, out entry))
                {
                    form = entry.Forms[(int)person];
                    return true;
                }
                for (int start = 1; start <= verb.Length - 3; start++)
                {
                    if (lexicon.TryGetVerb(verb.Substring(start), out entry) && !entry.Exact)
                    {
                        form = verb.Substring(0, start) + entry.Forms[(int)person];
                        return true;
                    }
                }
            }

            string regular = Regular(verb, person);
            if (regular == null) return false;
            form = regular;
            return true;
        }

        /// <summary>
        /// Whether <paramref name="infinitive"/> can be conjugated: see
        /// <see cref="TryConjugate"/>.
        /// </summary>
        public static bool IsKnown(string infinitive, FrenchLexicon lexicon)
        {
            string form;
            return TryConjugate(infinitive, FrenchPerson.ThirdSingular, lexicon, out form);
        }

        private static string Regular(string verb, FrenchPerson person)
        {
            if (verb.Length > 2 && verb.EndsWith("er", StringComparison.Ordinal))
                return FirstGroup(verb.Substring(0, verb.Length - 2), person);
            if (verb.Length > 2 && verb.EndsWith("ir", StringComparison.Ordinal))
            {
                string stem = verb.Substring(0, verb.Length - 2);
                switch (person)
                {
                    case FrenchPerson.ThirdSingular: return stem + "it";
                    case FrenchPerson.ThirdPlural: return stem + "issent";
                    default: return stem + "issez";
                }
            }
            if (verb.Length > 3 && verb.EndsWith("dre", StringComparison.Ordinal))
            {
                string stem = verb.Substring(0, verb.Length - 2);
                switch (person)
                {
                    case FrenchPerson.ThirdSingular: return stem;
                    case FrenchPerson.ThirdPlural: return stem + "ent";
                    default: return stem + "ez";
                }
            }
            return null;
        }

        // Verbs in -er, from the stem ("lev" for "lever"):
        //   - a plain or acute e before a last consonant sound takes a grave accent
        //     before a silent ending: "il lève", "il préfère", "il piège", "il aère";
        //     "appeler" and "jeter", which double their consonant, are in the lexicon;
        //   - -oyer and -uyer change y into i before a silent ending: "il nettoie";
        //     -ayer does too, one of its two accepted spellings: "il paie".
        private static string FirstGroup(string stem, FrenchPerson person)
        {
            if (person == FrenchPerson.SecondPlural) return stem + "ez";
            string ending = person == FrenchPerson.ThirdSingular ? "e" : "ent";

            if (stem.Length >= 2 && stem[stem.Length - 1] == 'y' && "aou".IndexOf(stem[stem.Length - 2]) >= 0)
                return stem.Substring(0, stem.Length - 1) + "i" + ending;

            int vowel = LastVowel(stem);
            if (vowel >= 0 && (stem[vowel] == 'e' || stem[vowel] == 'é')
                && IsSingleConsonantSound(stem.Substring(vowel + 1)))
                return stem.Substring(0, vowel) + "è" + stem.Substring(vowel + 1) + ending;

            return stem + ending;
        }

        // Index of the last vowel letter of the stem. The "u" of "gu" and "qu" is part
        // of the consonant: "lègue".
        private static int LastVowel(string stem)
        {
            for (int i = stem.Length - 1; i >= 0; i--)
            {
                if (!IsVowel(stem[i])) continue;
                if (stem[i] == 'u' && i > 0 && (stem[i - 1] == 'g' || stem[i - 1] == 'q')) continue;
                return i;
            }
            return -1;
        }

        // One consonant ("lev"), a digraph ("séch", "lég-u"), or a consonant followed
        // by r or l ("sevr", "régl"). Not a double consonant ("jett") nor two separate
        // ones ("entr", "ferm").
        private static bool IsSingleConsonantSound(string tail)
        {
            if (tail.Length == 0 || tail.Length > 3) return false;
            string first;
            if (tail.StartsWith("ch", StringComparison.Ordinal) || tail.StartsWith("gn", StringComparison.Ordinal)
                || tail.StartsWith("gu", StringComparison.Ordinal) || tail.StartsWith("qu", StringComparison.Ordinal))
                first = tail.Substring(0, 2);
            else if (!IsVowel(tail[0]))
                first = tail.Substring(0, 1);
            else
                return false;

            string rest = tail.Substring(first.Length);
            if (rest.Length == 0) return true;
            return rest.Length == 1 && (rest[0] == 'r' || rest[0] == 'l') && first != "r" && first != "l";
        }

        private static bool IsVowel(char c)
        {
            return FrenchVowels.IndexOf(char.ToLowerInvariant(c)) >= 0;
        }

        // ------------------------------------------------------------------
        // Verb phrase
        // ------------------------------------------------------------------

        /// <summary>
        /// Conjugates a verb phrase (see the class summary). <paramref name="adverb"/>,
        /// if any, goes after the verb and its negation: "il ne frappe plus jamais",
        /// "vous avez déjà". Returns false when the verb itself is unknown: the phrase
        /// is then returned with its infinitive.
        ///
        /// The negation may have two words ("ne plus jamais frapper" gives "ne frappe
        /// plus jamais"), or be written around the infinitive ("n’avoir rien" gives
        /// "n’a rien"). A capital on the first word stays on the first word.
        /// </summary>
        public static bool TryConjugatePhrase(string phrase, FrenchPerson person, string adverb, FrenchLexicon lexicon, out string result)
        {
            List<string> words = SplitPhrase(phrase);
            bool capital = words.Count > 0 && words[0].Length > 0 && char.IsUpper(words[0][0]);
            if (capital) words[0] = words[0].ToLowerInvariant();

            string negation = null;
            bool negated = false;
            if (words.Count >= 2 && Same(words[0], "ne"))
            {
                negated = true;
                int count = 1;
                while (count < words.Count - 1 && Negations.Contains(words[count])) count++;
                if (count > 1) negation = string.Join(" ", words.GetRange(1, count - 1));
                words.RemoveRange(0, count);
            }

            int verb = 0;
            while (verb < words.Count - 1 && Clitics.Contains(words[verb])) verb++;

            List<string> before = new List<string>();
            if (negated) before.Add("ne");
            for (int i = 0; i < verb; i++)
            {
                string clitic = words[i];
                // The reflexive pronoun follows the subject: "vous vous glissez".
                if (Same(clitic, "se") && person == FrenchPerson.SecondPlural) clitic = "vous";
                before.Add(clitic);
            }

            string infinitive = verb < words.Count ? words[verb] : "";
            string form = infinitive;
            bool known = verb < words.Count && TryConjugate(infinitive, person, lexicon, out form);

            StringBuilder text = new StringBuilder();
            for (int i = 0; i < before.Count; i++)
            {
                string word = before[i];
                bool beforeVerb = i + 1 == before.Count;
                string next = beforeVerb ? form : before[i + 1];
                // The elision of a verb with an aspirated h is listed by its infinitive
                // ("se hâter" gives "se hâte"); its forms keep the initial h.
                if (beforeVerb && next.Length > 0 && char.ToLowerInvariant(next[0]) == 'h') next = infinitive;
                if (Elidable.Contains(word) && FrenchGrammar.WordElides(FrenchGrammar.FirstWord(next), lexicon))
                {
                    text.Append(word, 0, word.Length - 1).Append(FrenchGrammar.Apostrophe);
                }
                else
                {
                    text.Append(word).Append(' ');
                }
            }
            text.Append(form);
            if (negation != null) text.Append(' ').Append(negation);
            if (!string.IsNullOrEmpty(adverb)) text.Append(' ').Append(adverb);
            for (int i = verb + 1; i < words.Count; i++) text.Append(' ').Append(words[i]);

            result = capital ? FrenchGrammar.Capitalize(text.ToString()) : text.ToString();
            return known;
        }

        // Words of a phrase; an elided pronoun is split from the word it is attached
        // to: "s’écrouler" gives "se", "écrouler".
        private static List<string> SplitPhrase(string phrase)
        {
            List<string> words = new List<string>();
            if (string.IsNullOrEmpty(phrase)) return words;
            foreach (string part in phrase.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string word = part;
                while (word.Length > 2 && FrenchGrammar.IsApostrophe(word[1]))
                {
                    string elided = word.Substring(0, 1).ToLowerInvariant();
                    string full = elided == "n" ? "ne" : elided == "s" ? "se" : elided == "m" ? "me"
                        : elided == "t" ? "te" : elided == "l" ? "le" : null;
                    if (full == null) break;
                    words.Add(full);
                    word = word.Substring(2);
                }
                words.Add(word);
            }
            return words;
        }

        private static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------
        // Past participle
        // ------------------------------------------------------------------

        /// <summary>
        /// The verb phrase with its infinitive as a past participle: "prier devant"
        /// gives "prié devant", "ouvrir" gives "ouvert", "prendre place sur" gives "pris
        /// place sur". The auxiliary is left to the sentence.
        /// </summary>
        public static string PastParticiple(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            int end = phrase.IndexOf(' ');
            if (end < 0) end = phrase.Length;
            return ParticipleOfVerb(phrase.Substring(0, end)) + phrase.Substring(end);
        }

        private static string ParticipleOfVerb(string infinitive)
        {
            int best = -1;
            for (int i = 0; i < Participles.GetLength(0); i++)
            {
                if (infinitive.EndsWith(Participles[i, 0], StringComparison.OrdinalIgnoreCase)
                    && (best < 0 || Participles[i, 0].Length > Participles[best, 0].Length)) best = i;
            }
            if (best >= 0) return infinitive.Substring(0, infinitive.Length - Participles[best, 0].Length) + Participles[best, 1];
            if (infinitive.EndsWith("er", StringComparison.OrdinalIgnoreCase)) return infinitive.Substring(0, infinitive.Length - 2) + "é";
            if (infinitive.EndsWith("ir", StringComparison.OrdinalIgnoreCase)) return infinitive.Substring(0, infinitive.Length - 1);
            if (infinitive.EndsWith("re", StringComparison.OrdinalIgnoreCase)) return infinitive.Substring(0, infinitive.Length - 2) + "u";
            return infinitive;
        }
    }
}
