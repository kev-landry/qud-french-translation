using System;
using System.Collections.Generic;
using System.Text;

namespace LanguagesOfQudFrench
{
    public enum FrenchGender
    {
        Masculine,
        Feminine,
    }

    /// <summary>
    /// French article, elision and contraction rules.
    ///
    /// This file has no reference to the game, so that tests/FrenchGrammar.Tests can
    /// compile and run it without a game install. Everything that depends on a word
    /// (its gender, whether it elides) comes from a <see cref="FrenchLexicon"/>; the
    /// rules here are the regular ones only.
    ///
    /// Names may carry the game's colour markup, which is skipped when looking for the
    /// first word:
    ///   {{shader|text}}   shader section, possibly nested
    ///   &amp;X, ^x            foreground and background colour codes
    ///   &amp;&amp;, ^^            literal ampersand and caret
    ///
    /// Articles are returned with their separator, as the engine does for English
    /// ("the "): "le ", "la ", "les ", and "l’" without a space. Generated text uses the
    /// typographic apostrophe; both apostrophes are recognised in input.
    /// </summary>
    public static class FrenchGrammar
    {
        public const char Apostrophe = '\u2019';

        private const string Vowels = "aàâäáãåæeéèêëiîïíìoôöóòõœuùûüú";

        private static readonly char[] MarkupCharacters = { '{', '&', '^' };

        public static bool IsApostrophe(char c)
        {
            return c == Apostrophe || c == '\'';
        }

        // ------------------------------------------------------------------
        // Visible text
        // ------------------------------------------------------------------

        /// <summary>
        /// Index of the first character at or after <paramref name="index"/> that is not
        /// colour markup, or <c>text.Length</c> when only markup remains.
        /// </summary>
        public static int SkipMarkup(string text, int index)
        {
            while (index < text.Length)
            {
                char c = text[index];
                char next = index + 1 < text.Length ? text[index + 1] : '\0';
                if (c == '{' && next == '{')
                {
                    // The shader name runs up to the pipe; the text follows it.
                    int pipe = text.IndexOf('|', index + 2);
                    if (pipe < 0) return text.Length;
                    index = pipe + 1;
                }
                else if (c == '}' && next == '}')
                {
                    index += 2;
                }
                else if ((c == '&' || c == '^') && next != '\0' && next != c)
                {
                    index += 2;
                }
                else
                {
                    return index;
                }
            }
            return index;
        }

        /// <summary>
        /// <paramref name="text"/> as displayed: colour markup removed, "&amp;&amp;" and "^^"
        /// reduced to the character they show.
        /// </summary>
        public static string Visible(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.IndexOfAny(MarkupCharacters) < 0) return text;

            StringBuilder visible = new StringBuilder(text.Length);
            int index = 0;
            while ((index = SkipMarkup(text, index)) < text.Length)
            {
                char c = text[index];
                bool escaped = (c == '&' || c == '^') && index + 1 < text.Length && text[index + 1] == c;
                visible.Append(c);
                index += escaped ? 2 : 1;
            }
            return visible.ToString();
        }

        /// <summary>
        /// The first visible word of <paramref name="text"/>: letters, digits and inner
        /// hyphens ("chauve-souris"), wherever the colour markup falls
        /// ("{{r|phalène}}-lueur"). Leading symbols and punctuation are skipped.
        /// Returns an empty string when there is no word.
        /// </summary>
        public static string FirstWord(string text)
        {
            string visible = Visible(text);
            int start = 0;
            while (start < visible.Length && !char.IsLetterOrDigit(visible[start])) start++;
            int end = start;
            while (end < visible.Length && IsWordCharacter(visible, end)) end++;
            if (start == 0 && end == visible.Length) return visible;
            return visible.Substring(start, end - start);
        }

        private static bool IsWordCharacter(string text, int index)
        {
            char c = text[index];
            if (char.IsLetterOrDigit(c)) return true;
            return c == '-'
                && index > 0 && char.IsLetter(text[index - 1])
                && index + 1 < text.Length && char.IsLetter(text[index + 1]);
        }

        // ------------------------------------------------------------------
        // Elision
        // ------------------------------------------------------------------

        /// <summary>
        /// Whether "le", "la" and "de" elide before <paramref name="text"/>: "l’automate",
        /// "d’Agolgot", but "le hibou".
        ///
        /// Regular rule: a vowel elides, and so does "h" (mute by default). "y" followed
        /// by a vowel is a semi-vowel and does not ("le yaourt"). A digit does not.
        /// Words that depart from the rule are listed in the lexicon, either way
        /// ("hache" does not elide, "yeux" does). For a hyphenated word the lexicon is
        /// asked for the whole word, then for its first part ("haut-parleur" follows
        /// "haut").
        /// </summary>
        public static bool Elides(string text, FrenchLexicon lexicon)
        {
            return WordElides(FirstWord(text), lexicon);
        }

        /// <summary>
        /// Same as <see cref="Elides"/>, for a word already extracted with
        /// <see cref="FirstWord"/>.
        /// </summary>
        public static bool WordElides(string word, FrenchLexicon lexicon)
        {
            if (word.Length == 0) return false;

            if (lexicon != null)
            {
                bool listed;
                if (lexicon.TryGetElision(word, out listed)) return listed;
                int hyphen = word.IndexOf('-');
                if (hyphen > 0 && lexicon.TryGetElision(word.Substring(0, hyphen), out listed)) return listed;
            }

            char first = char.ToLowerInvariant(word[0]);
            if (first == 'h') return true;
            if (first == 'y') return word.Length == 1 || !IsVowel(word[1]);
            return IsVowel(first);
        }

        private static bool IsVowel(char c)
        {
            return Vowels.IndexOf(char.ToLowerInvariant(c)) >= 0;
        }

        // ------------------------------------------------------------------
        // Articles
        // ------------------------------------------------------------------

        /// <summary>"le ", "la ", "l’" or "les ".</summary>
        public static string DefiniteArticle(FrenchGender gender, bool plural, bool elides)
        {
            if (plural) return "les ";
            if (elides) return "l\u2019";
            return gender == FrenchGender.Feminine ? "la " : "le ";
        }

        /// <summary>
        /// The definite article before a noun that has none, with elision:
        ///   nord            -> le nord
        ///   ouest           -> l’ouest
        ///   petite caisse   -> la petite caisse
        ///   collines        -> les collines
        /// Gender and number are those the lexicon gives for the noun; a noun that is
        /// not listed is masculine singular. An empty phrase is returned unchanged.
        /// </summary>
        public static string Le(string phrase, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(phrase)) return "";
            FrenchGender gender;
            bool plural;
            GenderAndNumber(phrase, lexicon, out gender, out plural);
            return DefiniteArticle(gender, plural, Elides(phrase, lexicon)) + phrase;
        }

        /// <summary>"un ", "une " or "des ".</summary>
        public static string IndefiniteArticle(FrenchGender gender, bool plural)
        {
            if (plural) return "des ";
            return gender == FrenchGender.Feminine ? "une " : "un ";
        }

        /// <summary>
        /// The demonstrative before a noun: "ce", "cet" before a vowel or a mute h,
        /// "cette", "ces". No space follows it.
        /// </summary>
        public static string Demonstrative(FrenchGender gender, bool plural, bool elides)
        {
            if (plural) return "ces";
            if (gender == FrenchGender.Feminine) return "cette";
            return elides ? "cet" : "ce";
        }

        /// <summary>The demonstrative before <paramref name="noun"/>, whose gender the lexicon gives.</summary>
        public static string Demonstrative(string noun, bool plural, FrenchLexicon lexicon)
        {
            FrenchGender gender = FrenchGender.Masculine;
            FrenchGender listed;
            if (lexicon != null && lexicon.TryGetGender(FirstWord(noun), out listed)) gender = listed;
            return Demonstrative(gender, plural, Elides(noun, lexicon));
        }

        /// <summary>
        /// The gender of a phrase that names something: the one the lexicon gives for
        /// its noun ("petite caisse" follows "caisse"), else masculine.
        /// </summary>
        public static FrenchGender GenderOfPhrase(string phrase, FrenchLexicon lexicon)
        {
            FrenchGender gender;
            bool plural;
            GenderAndNumber(phrase, lexicon, out gender, out plural);
            return gender;
        }

        /// <summary>The gender and number that the lexicon gives for the noun of a phrase, else masculine singular.</summary>
        public static void GenderAndNumber(string phrase, FrenchLexicon lexicon, out FrenchGender gender, out bool plural)
        {
            gender = FrenchGender.Masculine;
            plural = false;
            if (lexicon != null && !string.IsNullOrEmpty(phrase)) lexicon.TryGetNoun(FrenchNames.HeadNoun(phrase, lexicon), out gender, out plural);
        }

        /// <summary>
        /// "un", "une" or "des" before a phrase that has no article:
        ///   fouilleur        -> un fouilleur
        ///   petite caisse    -> une petite caisse
        ///   collines         -> des collines
        /// A phrase that starts with a number or already has an article is returned
        /// unchanged: "8", "une hache", "l’épée".
        /// </summary>
        public static string Un(string phrase, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(phrase)) return "";
            string first = FirstWord(phrase);
            if (first.Length == 0 || char.IsDigit(first[0]) || HasArticle(phrase)) return phrase;
            FrenchGender gender;
            bool plural;
            GenderAndNumber(phrase, lexicon, out gender, out plural);
            return IndefiniteArticle(gender, plural) + phrase;
        }

        private static readonly string[] Articles = { "un", "une", "des", "du", "de", "le", "la", "les" };

        private static bool HasArticle(string phrase)
        {
            int start = SkipMarkup(phrase, 0);
            int next;
            foreach (string article in Articles)
            {
                if (StartsWithWord(phrase, start, article, out next)) return true;
            }
            return StartsWithElidedArticle(phrase, start);
        }

        /// <summary>
        /// Article of an uncountable quantity: "du sable", "de la viande", "de l’eau",
        /// and "des " in the plural.
        /// </summary>
        public static string PartitiveArticle(FrenchGender gender, bool plural, bool elides)
        {
            if (plural) return "des ";
            if (elides) return "de l\u2019";
            return gender == FrenchGender.Feminine ? "de la " : "du ";
        }

        /// <summary>
        /// Whether a space is needed between <paramref name="prefix"/> and the word that
        /// follows it. None after an elided article ("l’"), after a hyphen, or when the
        /// prefix already ends with white space or is empty. Markup that closes the
        /// prefix is looked through: "{{r|l’}}" takes no space either.
        /// </summary>
        public static bool NeedsSpaceAfter(string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return false;
            int end = prefix.Length;
            while (end >= 2 && prefix[end - 1] == '}' && prefix[end - 2] == '}') end -= 2;
            return end > 0 && NeedsSpaceAfter(prefix[end - 1]);
        }

        public static bool NeedsSpaceAfter(char last)
        {
            return last != '-' && !IsApostrophe(last) && !char.IsWhiteSpace(last);
        }

        /// <summary>
        /// Tidies an article that the engine read from the game data. The engine
        /// appends a space to it, whatever it holds:
        ///   "l' "    -> "l’"     an elided article takes no space, and the
        ///                        typographic apostrophe
        ///   "the  "  -> "the "   the engine stores some articles with their own
        ///                        separator (a region named "The Oasis")
        /// Anything else is returned unchanged, including an English possessive
        /// ("the snapjaws' ").
        /// </summary>
        public static string ImposedArticle(string article)
        {
            if (article == null) return "";
            int end = article.Length;
            while (end >= 2 && article[end - 1] == ' ' && article[end - 2] == ' ') end--;

            bool elided = end >= 3 && article[end - 1] == ' ' && IsApostrophe(article[end - 2])
                && (article[end - 3] == 'l' || article[end - 3] == 'L' || article[end - 3] == 'd' || article[end - 3] == 'D')
                && (end == 3 || article[end - 4] == ' ');
            if (elided) return article.Substring(0, end - 2) + Apostrophe;
            return end == article.Length ? article : article.Substring(0, end);
        }

        public static string Capitalize(string value)
        {
            if (string.IsNullOrEmpty(value) || !char.IsLower(value[0])) return value;
            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }

        // ------------------------------------------------------------------
        // Possessive determiners
        // ------------------------------------------------------------------

        /// <summary>
        /// The possessive determiner, which agrees with the thing possessed:
        ///   il, elle, iel   son, sa, ses      ("son épée": "sa" elides into "son")
        ///   ils, elles      leur, leurs
        ///   vous            votre, vos
        /// Returned with its separator, like the articles: "son ".
        /// </summary>
        public static string PossessiveDeterminer(FrenchPerson possessor, FrenchGender gender, bool plural, bool elides)
        {
            switch (possessor)
            {
                case FrenchPerson.SecondPlural:
                    return plural ? "vos " : "votre ";
                case FrenchPerson.ThirdPlural:
                    return plural ? "leurs " : "leur ";
                default:
                    if (plural) return "ses ";
                    return gender == FrenchGender.Feminine && !elides ? "sa " : "son ";
            }
        }

        /// <summary>
        /// The possessor that a possessive determiner stands for: "votre" and "vos"
        /// give the second person plural, "leur" and "leurs" the third person plural,
        /// "son", "sa" and "ses" the third person singular. Case and a trailing space
        /// are ignored. Returns false for any other word.
        /// </summary>
        public static bool TryGetPossessor(string determiner, out FrenchPerson possessor)
        {
            possessor = FrenchPerson.ThirdSingular;
            if (determiner == null) return false;
            switch (determiner.Trim().ToLowerInvariant())
            {
                case "son":
                case "sa":
                case "ses":
                    return true;
                case "leur":
                case "leurs":
                    possessor = FrenchPerson.ThirdPlural;
                    return true;
                case "votre":
                case "vos":
                    possessor = FrenchPerson.SecondPlural;
                    return true;
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------------
        // Contractions
        // ------------------------------------------------------------------

        /// <summary>
        /// "de" followed by a noun phrase:
        ///   le fouilleur    -> du fouilleur
        ///   les fouilleurs  -> des fouilleurs
        ///   la hache        -> de la hache
        ///   l’automate      -> de l’automate
        ///   Mehmet, Agolgot -> de Mehmet, d’Agolgot
        /// "de" takes the place of an indefinite plural or partitive article:
        ///   des fouilleurs  -> de fouilleurs
        ///   du sable        -> de sable
        ///   de la viande    -> de viande
        ///   de l’eau        -> d’eau
        /// An empty phrase is returned unchanged.
        /// </summary>
        public static string De(string phrase, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(phrase)) return "";
            int start = SkipMarkup(phrase, 0);
            int next;
            if (StartsWithWord(phrase, start, "le", out next)) return ReplaceWord(phrase, start, 2, "du");
            if (StartsWithWord(phrase, start, "les", out next)) return ReplaceWord(phrase, start, 3, "des");
            if (StartsWithWord(phrase, start, "la", out next)) return "de " + phrase;
            if (StartsWithElidedArticle(phrase, start)) return "de " + WithTypographicApostrophe(phrase, start + 1);

            // Where the noun starts once the article is taken out, and the markup found
            // inside the article, which is kept.
            int noun = -1;
            string markup = "";
            if (StartsWithWord(phrase, start, "des", out next) || StartsWithWord(phrase, start, "du", out next))
            {
                int articleEnd = start + (phrase[start + 1] == 'u' ? 2 : 3);
                markup = phrase.Substring(articleEnd, next - 1 - articleEnd);
                noun = next;
            }
            else if (StartsWithWord(phrase, start, "de", out next))
            {
                markup = phrase.Substring(start + 2, next - 3 - start);
                int afterLa;
                if (StartsWithWord(phrase, next, "la", out afterLa))
                {
                    markup += phrase.Substring(next + 2, afterLa - 3 - next);
                    noun = afterLa;
                }
                else if (StartsWithElidedArticle(phrase, next))
                {
                    noun = next + 2;
                }
            }

            if (noun < 0) return (Elides(phrase, lexicon) ? "d\u2019" : "de ") + phrase;
            string rest = phrase.Substring(noun);
            return phrase.Substring(0, start) + (Elides(rest, lexicon) ? "d\u2019" + markup : "de" + markup + " ") + rest;
        }

        /// <summary>
        /// "à" followed by a noun phrase:
        ///   le fouilleur    -> au fouilleur
        ///   les fouilleurs  -> aux fouilleurs
        ///   la hache        -> à la hache
        ///   l’automate      -> à l’automate
        ///   Mehmet          -> à Mehmet
        /// An empty phrase is returned unchanged.
        /// </summary>
        public static string A(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return "";
            int start = SkipMarkup(phrase, 0);
            int next;
            if (StartsWithWord(phrase, start, "le", out next)) return ReplaceWord(phrase, start, 2, "au");
            if (StartsWithWord(phrase, start, "les", out next)) return ReplaceWord(phrase, start, 3, "aux");
            if (StartsWithElidedArticle(phrase, start)) return "à " + WithTypographicApostrophe(phrase, start + 1);
            return "à " + phrase;
        }

        /// <summary>
        /// A noun phrase that opened a sentence, for use inside one: "Le babouin" gives
        /// "le babouin", "L’automate" gives "l’automate". A phrase that does not start with
        /// an article is a proper name and stays as it is.
        /// </summary>
        public static string LowerArticle(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            int start = SkipMarkup(phrase, 0);
            if (start >= phrase.Length || !char.IsUpper(phrase[start])) return phrase;
            string lowered = phrase.Substring(0, start) + char.ToLowerInvariant(phrase[start]) + phrase.Substring(start + 1);
            if (StartsWithElidedArticle(lowered, start)) return lowered;
            int next;
            foreach (string article in new[] { "le", "la", "les", "un", "une", "des" })
                if (StartsWithWord(lowered, start, article, out next)) return lowered;
            return phrase;
        }

        // ------------------------------------------------------------------
        // The possessive of a name
        // ------------------------------------------------------------------

        /// <summary>
        /// What English writes "the snapjaw's head": the thing possessed with its
        /// article, then "de" and the possessor.
        ///   tête, le fouilleur        -> la tête du fouilleur
        ///   esprit, Mehmet            -> l’esprit de Mehmet
        ///   blessures, les fouilleurs -> les blessures des fouilleurs
        /// Gender and number of the thing possessed are those the lexicon gives for
        /// its noun. Without a thing possessed, the possessor alone; without a
        /// possessor, the thing with its article.
        /// </summary>
        public static string Genitive(string possessed, string possessor, FrenchLexicon lexicon)
        {
            FrenchGender gender;
            bool plural;
            GenderAndNumber(possessed, lexicon, out gender, out plural);
            return Genitive(possessed, gender, plural, possessor, lexicon);
        }

        /// <summary>The same, for a thing whose gender and number are known: a body part, an object.</summary>
        public static string Genitive(string possessed, FrenchGender gender, bool plural, string possessor, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(possessed)) return possessor ?? "";
            return GenitiveOfNamed(DefiniteArticle(gender, plural, Elides(possessed, lexicon)) + possessed, possessor, lexicon);
        }

        /// <summary>The same, for a thing that already has its article: "la hache", "du fouilleur".</summary>
        public static string GenitiveOfNamed(string possessed, string possessor, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(possessed)) return possessor ?? "";
            if (string.IsNullOrEmpty(possessor)) return possessed;
            return possessed + " " + De(possessor, lexicon);
        }

        /// <summary>
        /// The thing possessed after the determiner of a possessor that has no name in
        /// the sentence, the player above all: "votre tête", "vos blessures", "son épée".
        /// </summary>
        public static string Possessed(string possessed, FrenchPerson possessor, FrenchLexicon lexicon)
        {
            FrenchGender gender;
            bool plural;
            GenderAndNumber(possessed, lexicon, out gender, out plural);
            return Possessed(possessed, gender, plural, possessor, lexicon);
        }

        /// <summary>The same, for a thing whose gender and number are known.</summary>
        public static string Possessed(string possessed, FrenchGender gender, bool plural, FrenchPerson possessor, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(possessed)) return "";
            return PossessiveDeterminer(possessor, gender, plural, Elides(possessed, lexicon)) + possessed;
        }

        /// <summary>
        /// Reads back the possessor from the English possessive the game builds with
        /// Grammar.MakePossessive: "Mehmet's" gives "Mehmet", "les fouilleurs'" gives
        /// "les fouilleurs". Closing colour markup stays in place:
        /// "{{B|Mehmet's}}" gives "{{B|Mehmet}}". Returns false for anything else.
        /// </summary>
        public static bool TryStripEnglishPossessive(string value, out string possessor)
        {
            possessor = null;
            if (string.IsNullOrEmpty(value)) return false;

            int end = value.Length;
            while (end >= 2 && value[end - 1] == '}' && value[end - 2] == '}') end -= 2;

            int nameEnd;
            if (end >= 3 && value[end - 1] == 's' && value[end - 2] == '\'') nameEnd = end - 2;
            else if (end >= 3 && value[end - 1] == '\'' && value[end - 2] == 's') nameEnd = end - 1;
            else return false;

            possessor = value.Substring(0, nameEnd) + value.Substring(end);
            return true;
        }

        /// <summary>
        /// The name inside a value that the game hands over already in the English
        /// possessive ("fouilleur's" gives "fouilleur"), or the value unchanged.
        /// </summary>
        public static string OwnerOf(string value)
        {
            string owner;
            return TryStripEnglishPossessive(value, out owner) ? owner : value;
        }

        // Whether the word stands at this position, followed by a space: next is then
        // the index after that space. Markup may sit between the word and the space
        // ("{{r|le}} fouilleur").
        //
        // Only lower-case articles are matched. A capitalised "Le" opens a proper name,
        // whose article may contract ("Le Havre") or not ("Le Gall"): telling them
        // apart needs data that does not exist yet. Templates are expected to
        // capitalise after contracting, not before.
        // ------------------------------------------------------------------
        // Lists
        // ------------------------------------------------------------------

        /// <summary>
        /// The list that English writes "the a, the b, the c": French enumerates
        /// without an article and, like the English, without a conjunction: "dents
        /// luisantes, poil rêche, yeux enfoncés". The items are separated by semicolons
        /// when one of them holds a comma.
        /// </summary>
        public static string BareList(IReadOnlyList<string> items, bool capitalize)
        {
            if (items == null || items.Count == 0) return "";
            string separator = ", ";
            foreach (string item in items)
            {
                if (item != null && item.IndexOf(',') >= 0) separator = " ; ";
            }
            string list = string.Join(separator, items);
            return capitalize ? Capitalize(list) : list;
        }

        // ------------------------------------------------------------------
        // The word that stands for a phrase
        // ------------------------------------------------------------------

        // Words that carry no meaning of their own. French first: articles, prepositions,
        // conjunctions, demonstratives and relatives, possessives, personal pronouns.
        // "or", "as", "but" and "an" are left out of the English ones: they are French nouns.
        private static readonly HashSet<string> FunctionWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "le", "la", "les", "un", "une", "des", "du", "de", "au", "aux",
            "\u00e0", "a", "en", "dans", "sur", "sous", "par", "pour", "avec", "sans", "chez", "vers", "entre",
            "contre", "depuis", "pendant", "selon", "d\u00e8s", "hors", "parmi", "pr\u00e8s", "jusque",
            "et", "ou", "mais", "ni", "car", "donc", "que", "comme", "si", "quand", "puisque", "lorsque", "ne",
            "ce", "cet", "cette", "ces", "celui", "celle", "ceux", "celles", "qui", "quoi", "dont", "o\u00f9",
            "tel", "telle", "tels", "telles", "aucun", "aucune", "nul", "nulle",
            "mon", "ma", "mes", "ton", "ta", "tes", "son", "sa", "ses", "notre", "nos", "votre", "vos", "leur", "leurs",
            "je", "tu", "il", "elle", "on", "nous", "vous", "ils", "elles", "se", "me", "te", "lui", "y",
            "the", "at", "by", "in", "of", "to", "up", "from", "with", "into", "out",
            "this", "that", "those", "these", "such", "none", "neither", "who", "whom", "whose",
            "and", "nor", "for",
        };

        // What an apostrophe ties to the next word: "l’acte", "d’Ur", "qu’elle".
        private static readonly string[] ElidedWords =
        {
            "l", "d", "j", "m", "n", "s", "t", "c", "qu", "jusqu", "lorsqu", "puisqu", "quoiqu",
        };

        private static readonly char[] WordSeparators = { ' ', '\u00a0', '\u202f' };
        private static readonly char[] WordPunctuation = { ',', ';', ':', '.', '!', '?', '\u00ab', '\u00bb', '"', '(', ')' };

        /// <summary>
        /// The words of a phrase that can stand for it in a made-up name: "la sieste"
        /// gives "sieste", "l’acte de bonté" gives "acte" and "bonté", "les Fellahs de
        /// Joppa" gives "Fellahs" and "Joppa", "Oth II" gives "Oth". Articles,
        /// prepositions and other function words are left out, an elided one is taken
        /// off its word, and a Roman numeral is not a word.
        /// </summary>
        public static List<string> MeaningfulWords(string phrase)
        {
            List<string> words = new List<string>();
            if (string.IsNullOrEmpty(phrase)) return words;
            foreach (string part in phrase.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                string word = WithoutElision(part.Trim(WordPunctuation));
                if (word.Length == 0 || FunctionWords.Contains(word) || IsRomanNumeral(word)) continue;
                words.Add(word);
            }
            return words;
        }

        /// <summary>
        /// One of the <see cref="MeaningfulWords"/> of a phrase: <paramref name="pick"/>
        /// receives their count and returns an index. A phrase that has none is
        /// returned whole: the caller is never left without a word.
        /// </summary>
        public static string MeaningfulWord(string phrase, Func<int, int> pick)
        {
            List<string> words = MeaningfulWords(phrase);
            if (words.Count == 0) return phrase ?? "";
            return words.Count == 1 ? words[0] : words[pick(words.Count)];
        }

        private static string WithoutElision(string word)
        {
            for (int i = 1; i < word.Length - 1 && i <= 7; i++)
            {
                if (!IsApostrophe(word[i]) && word[i] != '\'') continue;
                string before = word.Substring(0, i).ToLowerInvariant();
                return Array.IndexOf(ElidedWords, before) >= 0 ? word.Substring(i + 1) : word;
            }
            return word;
        }

        // The game numbers its sultans up to ten.
        private static bool IsRomanNumeral(string word)
        {
            foreach (char c in word)
            {
                if (c != 'I' && c != 'V' && c != 'X') return false;
            }
            return true;
        }

        private static bool StartsWithWord(string phrase, int start, string word, out int next)
        {
            next = -1;
            int end = start + word.Length;
            if (end >= phrase.Length || string.CompareOrdinal(phrase, start, word, 0, word.Length) != 0) return false;
            int space = SkipMarkup(phrase, end);
            if (space >= phrase.Length || phrase[space] != ' ') return false;
            next = space + 1;
            return true;
        }

        private static bool StartsWithElidedArticle(string phrase, int start)
        {
            return start >= 0 && start + 1 < phrase.Length && phrase[start] == 'l' && IsApostrophe(phrase[start + 1]);
        }

        private static string WithTypographicApostrophe(string phrase, int index)
        {
            if (phrase[index] == Apostrophe) return phrase;
            return phrase.Substring(0, index) + Apostrophe + phrase.Substring(index + 1);
        }

        // The replacement stays where the article was, inside any markup around it:
        // "{{r|le qudzu}}" becomes "{{r|du qudzu}}".
        private static string ReplaceWord(string phrase, int start, int length, string replacement)
        {
            return phrase.Substring(0, start) + replacement + phrase.Substring(start + length);
        }
    }

    /// <summary>
    /// The possessive of a name, which English writes before the thing possessed
    /// ("the snapjaw's head", "your head"). French writes the thing first when the
    /// possessor is named ("la tête du claquemâchoire") and a determiner before it
    /// when the possessor is the player ("votre tête"): no text put in the place of
    /// "the snapjaw's" fits both. The thing possessed and its possessor are therefore
    /// written by one token, in one of two ways.
    ///
    /// A thing that the translation writes is given to the possessive token:
    ///
    ///   =subject.the.name's:tête=            la tête du fouilleur, votre tête
    ///   =subject.The.name's:esprit=          L’esprit de Mehmet, Votre esprit
    ///   =subject.the.name's:blessures=       les blessures du fouilleur, vos blessures
    ///   =origin.the.name's:cendre étouffante:W=
    ///                                        la {{W|cendre étouffante}} du fouilleur
    ///
    /// The first parameter that is not one of the game's own (withTitles, long…) is
    /// the thing possessed; the lexicon gives its gender and number. The next one is
    /// its colour.
    ///
    /// A thing that another token writes takes its possessor with |of, and the
    /// possessive token of the English is left out:
    ///
    ///   =part.ordinalName|of#object=         le bras gauche du fouilleur, votre bras gauche
    ///   =weapon.the.name|of#object=          la hache du fouilleur, votre hache
    ///   =limb.ordinalName|Of#subject:withTitles=
    ///
    /// Without a thing possessed the possessive token gives the possessor alone, which
    /// |de turns into the complement of a noun written before it ("au nom
    /// =player.t's|de=", "au nom de Mehmet"). That form suits a text where the
    /// possessor is always named: a chronicle, the name of a quest. Where the
    /// sentence addresses the player it would name them ("de Mehmet" for "votre"):
    /// name the thing instead.
    ///
    /// The tokens are in PossessiveReplacers.fr.cs (GenitiveReplacers).
    /// </summary>
    public static class FrenchGenitive
    {
        // Parameters of the game's possessive tokens: none of them is a thing possessed.
        private static readonly HashSet<string> Flags = new HashSet<string>
        {
            "withTitles", "long", "single", "asPossessed", "asIfKnown", "noConfusion", "includeAdjunctNoun", "direct",
        };

        /// <summary>Whether a parameter belongs to the game's token rather than to the thing possessed.</summary>
        public static bool IsFlag(string parameter)
        {
            return Flags.Contains(parameter);
        }

        /// <summary>
        /// The name that the game gives to a severed limb, "fouilleur's {{c|left arm}}"
        /// (Body.Dismember: the possessive of the creature's bare name, then the name of the
        /// body part in its colour), in French order: "{{c|bras gauche}} de fouilleur",
        /// "{{c|tête}} d’Iseppa". The article of the limb comes later, as for any name.
        /// Null when <paramref name="name"/> is not built that way.
        /// </summary>
        public static string SeveredLimb(string name, string part, Func<string, string> translatePart, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(part)) return null;
            string closing = name.EndsWith("}}", StringComparison.Ordinal) ? "}}" : "";
            int partStart = name.Length - closing.Length - part.Length;
            if (partStart < 2 || string.CompareOrdinal(name, partStart, part, 0, part.Length) != 0) return null;

            int ownerEnd = partStart;
            string opening = "";
            if (closing.Length > 0)
            {
                ownerEnd = name.LastIndexOf("{{", partStart, StringComparison.Ordinal);
                if (ownerEnd < 0 || name[partStart - 1] != '|') return null;
                opening = name.Substring(ownerEnd, partStart - ownerEnd);
            }

            string owner;
            if (ownerEnd < 1 || name[ownerEnd - 1] != ' ') return null;
            if (!FrenchGrammar.TryStripEnglishPossessive(name.Substring(0, ownerEnd - 1), out owner) || owner.Length == 0) return null;
            string french = translatePart == null ? part : translatePart(part);
            return opening + french + closing + " " + FrenchGrammar.De(owner, lexicon);
        }

        /// <summary>
        /// A landmark after its preposition, as the game adds it to the directions toward
        /// someone (IZoneLandmark.Append: "in Argyve's workshop", "by the village mill",
        /// "in her tent"): "dans l’atelier d’Argyve", "près du moulin de village", "dans sa
        /// tente". <paramref name="owner"/> is the name of who owns the place, with its
        /// article if it has one, or null; <paramref name="own"/> says that the place belongs
        /// to the one the sentence is about, whose person is <paramref name="person"/>.
        /// A preposition that ends with "de" or "à" contracts with the article.
        /// </summary>
        public static string Landmark(string preposition, string place, FrenchGender gender, bool plural, string owner, bool own,
            FrenchPerson person, bool indefinite, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(place)) return preposition ?? "";
            string phrase;
            if (own) phrase = FrenchGrammar.Possessed(place, gender, plural, person, lexicon);
            else if (!string.IsNullOrEmpty(owner)) phrase = FrenchGrammar.Genitive(place, gender, plural, owner, lexicon);
            else if (indefinite) phrase = FrenchGrammar.IndefiniteArticle(gender, plural) + place;
            else phrase = FrenchGrammar.DefiniteArticle(gender, plural, FrenchGrammar.Elides(place, lexicon)) + place;

            string before = (preposition ?? "").Trim();
            if (before.Length == 0) return phrase;
            if (before == "de" || before.EndsWith(" de", StringComparison.Ordinal))
                return before.Substring(0, before.Length - 2) + FrenchGrammar.De(phrase, lexicon);
            if (before == "à" || before.EndsWith(" à", StringComparison.Ordinal))
                return before.Substring(0, before.Length - 1) + FrenchGrammar.A(phrase);
            return before + " " + phrase;
        }

        /// <summary>
        /// The thing possessed and its colour among the parameters of a token: the
        /// first two that are not parameters of the game. Null when there is none.
        /// </summary>
        public static void Read(IEnumerable<string> parameters, out string thing, out string colour)
        {
            thing = null;
            colour = null;
            if (parameters == null) return;
            foreach (string parameter in parameters)
            {
                if (string.IsNullOrEmpty(parameter) || IsFlag(parameter)) continue;
                if (thing == null) thing = parameter;
                else if (colour == null) colour = parameter;
            }
        }

        /// <summary>The thing in its colour: "{{W|cendre étouffante}}".</summary>
        public static string Coloured(string thing, string colour)
        {
            if (string.IsNullOrEmpty(thing) || string.IsNullOrEmpty(colour)) return thing;
            return "{{" + colour + "|" + thing + "}}";
        }

        /// <summary>
        /// The group for a possessor that the sentence names: "la tête du fouilleur".
        /// <paramref name="possessor"/> comes with its article ("le fouilleur", "Mehmet").
        /// </summary>
        public static string OfNamed(string thing, string colour, string possessor, FrenchLexicon lexicon)
        {
            FrenchGender gender;
            bool plural;
            FrenchGrammar.GenderAndNumber(thing, lexicon, out gender, out plural);
            return FrenchGrammar.Genitive(Coloured(thing, colour), gender, plural, possessor, lexicon);
        }

        /// <summary>
        /// |of for a possessor that the sentence names. The thing is what a token wrote,
        /// with its article or without: "bras gauche" and "la hache" give "le bras gauche
        /// du fouilleur" and "la hache du fouilleur"; "une dague" keeps its article.
        /// </summary>
        public static string Belonging(string thing, string possessor, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(thing)) return possessor ?? "";
            string article, rest;
            string named = FrenchTitles.TryStripArticle(thing, out article, out rest) ? thing : FrenchGrammar.Le(thing, lexicon);
            return FrenchGrammar.GenitiveOfNamed(named, possessor, lexicon);
        }

        /// <summary>
        /// |of for the player, or another possessor that has no name in the sentence:
        /// the determiner takes the place of the article. "bras gauche" and "la hache"
        /// give "votre bras gauche" and "votre hache", "les gants" gives "vos gants".
        /// </summary>
        public static string Belonging(string thing, FrenchPerson possessor, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(thing)) return "";
            string article, rest;
            if (!FrenchTitles.TryStripArticle(thing, out article, out rest)) return FrenchGrammar.Possessed(thing, possessor, lexicon);
            // The article says the number, and the gender when it is not elided.
            bool plural = article == "les" || article == "des" || article == "some";
            FrenchGender gender = article == "la" || article == "une" ? FrenchGender.Feminine
                : article == "le" || article == "un" ? FrenchGender.Masculine
                : FrenchGrammar.GenderOfPhrase(rest, lexicon);
            return FrenchGrammar.Possessed(rest, gender, plural, possessor, lexicon);
        }

        /// <summary>The group for a possessor that the sentence addresses or has just named: "votre tête".</summary>
        public static string OfPerson(string thing, string colour, FrenchPerson possessor, FrenchLexicon lexicon)
        {
            FrenchGender gender;
            bool plural;
            FrenchGrammar.GenderAndNumber(thing, lexicon, out gender, out plural);
            return FrenchGrammar.Possessed(Coloured(thing, colour), gender, plural, possessor, lexicon);
        }
    }
}
