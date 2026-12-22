using System;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Titles and names of places: French capitals, the article that such a name starts
    /// with, and the adjective that a biome adds to it.
    ///
    /// French capitalises the first noun of a title and what precedes it, not every
    /// word: "Les Puits de rouille", "la Grande Saline". Capitals that the name already
    /// has are kept ("le Palais de Mehmet"). Colour markup is looked through.
    ///
    /// No reference to the game: compiled by the out-of-game tests.
    /// </summary>
    public static class FrenchTitles
    {
        // The English ones are still written by the game's code ("the " + name).
        private static readonly string[] Articles = { "le", "la", "les", "un", "une", "des", "the", "a", "an", "some" };

        /// <summary>
        /// Where the article of a phrase starts and ends (after the apostrophe of "l’")
        /// and where the noun starts. False when the phrase has no article.
        /// </summary>
        private static bool FindArticle(string phrase, out int start, out int end, out int noun)
        {
            start = end = noun = 0;
            if (string.IsNullOrEmpty(phrase)) return false;
            start = FrenchGrammar.SkipMarkup(phrase, 0);
            end = start;
            while (end < phrase.Length && char.IsLetter(phrase[end])) end++;
            string word = phrase.Substring(start, end - start).ToLowerInvariant();
            if (word == "l" && end < phrase.Length && FrenchGrammar.IsApostrophe(phrase[end]))
            {
                end++;
                noun = FrenchGrammar.SkipMarkup(phrase, end);
                return noun < phrase.Length;
            }
            if (Array.IndexOf(Articles, word) < 0) return false;
            int space = FrenchGrammar.SkipMarkup(phrase, end);
            if (space >= phrase.Length || phrase[space] != ' ') return false;
            noun = FrenchGrammar.SkipMarkup(phrase, space + 1);
            return noun < phrase.Length;
        }

        /// <summary>
        /// Takes the article off a name: "Les ruines" gives "les" and "ruines",
        /// "l’Hydropon" gives "l’" and "Hydropon". False, and the name unchanged, when it
        /// has none.
        /// </summary>
        public static bool TryStripArticle(string name, out string article, out string rest)
        {
            int start, end, noun;
            article = "";
            rest = name;
            if (!FindArticle(name, out start, out end, out noun)) return false;
            article = name.Substring(start, end - start).ToLowerInvariant();
            if (FrenchGrammar.IsApostrophe(article[article.Length - 1])) article = "l" + FrenchGrammar.Apostrophe;
            // Markup between the article and the noun is kept, the space is not.
            string between = name.Substring(end, noun - end);
            int space = between.IndexOf(' ');
            if (space >= 0) between = between.Remove(space, 1);
            rest = name.Substring(0, start) + between + name.Substring(noun);
            return true;
        }

        /// <summary>"les puits de rouille" gives "Les Puits de rouille".</summary>
        public static string TitleCase(string phrase, FrenchLexicon lexicon)
        {
            return TitleCase(phrase, lexicon, true);
        }

        /// <summary>The same with the article in lower case: "les Puits de rouille".</summary>
        public static string TitleCaseWithArticle(string phrase, FrenchLexicon lexicon)
        {
            return TitleCase(phrase, lexicon, false);
        }

        /// <summary>"Les Puits de rouille" gives "les Puits de rouille"; "Joppa" is unchanged.</summary>
        public static string LowerArticle(string phrase)
        {
            int start, end, noun;
            if (!FindArticle(phrase, out start, out end, out noun)) return phrase;
            return phrase.Substring(0, start) + char.ToLowerInvariant(phrase[start]) + phrase.Substring(start + 1);
        }

        private static string TitleCase(string phrase, FrenchLexicon lexicon, bool capitalArticle)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            char[] title = phrase.ToCharArray();
            int start, end, position;
            if (FindArticle(phrase, out start, out end, out position))
                title[start] = capitalArticle ? char.ToUpperInvariant(title[start]) : char.ToLowerInvariant(title[start]);
            else position = 0;

            while (true)
            {
                position = FrenchGrammar.SkipMarkup(phrase, position);
                while (position < phrase.Length && !char.IsLetterOrDigit(phrase[position]))
                    position = FrenchGrammar.SkipMarkup(phrase, position + 1);
                if (position >= phrase.Length) break;
                title[position] = char.ToUpperInvariant(title[position]);
                int wordEnd = position;
                while (wordEnd < phrase.Length && (char.IsLetterOrDigit(phrase[wordEnd]) || phrase[wordEnd] == '-')) wordEnd++;
                // "grande saline": the adjective before the noun and the noun.
                if (lexicon == null || !lexicon.IsFormBeforeNoun(phrase.Substring(position, wordEnd - position).ToLowerInvariant())) break;
                position = wordEnd;
            }
            return new string(title);
        }

        /// <summary>
        /// The article to write before a name of place, with its space if it takes one.
        /// The game has two default articles for every zone ("le" and "un" in the tables,
        /// "the", "a" and "some" in its code): they follow the gender and number of the
        /// name. Any other article is the one of this place and is kept.
        /// </summary>
        public static string ArticleBefore(string article, string name, FrenchLexicon lexicon)
        {
            article = (article ?? "").Trim();
            if (article.Length == 0) return "";
            if (FrenchGrammar.IsApostrophe(article[article.Length - 1]))
                return article.Substring(0, article.Length - 1) + FrenchGrammar.Apostrophe;

            string lower = article.ToLowerInvariant();
            bool definite = lower == "the" || lower == "le";
            bool indefinite = lower == "a" || lower == "an" || lower == "un";
            bool partitive = lower == "some";
            if (!definite && !indefinite && !partitive) return article + " ";

            FrenchGender gender;
            bool plural;
            if (!lexicon.TryGetNoun(FrenchNames.HeadNoun(name, lexicon), out gender, out plural))
            {
                gender = FrenchGender.Masculine;
                plural = partitive;
            }
            string french = definite ? FrenchGrammar.DefiniteArticle(gender, plural, FrenchGrammar.Elides(name, lexicon))
                : partitive ? FrenchGrammar.PartitiveArticle(gender, plural, FrenchGrammar.Elides(name, lexicon))
                : FrenchGrammar.IndefiniteArticle(gender, plural);
            return char.IsUpper(article[0]) ? FrenchGrammar.Capitalize(french) : french;
        }

        /// <summary>
        /// The name of a place with the adjective of a biome: "jungle" and "visqueux"
        /// give "jungle visqueuse", "champs de fleurs" and "enduit de vase" give "champs
        /// de fleurs enduits de vase".
        /// </summary>
        public static string Describe(string name, string adjective, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(adjective)) return name;
            string article, noun;
            TryStripArticle(name, out article, out noun);
            FrenchGender gender;
            bool plural;
            lexicon.TryGetNoun(FrenchNames.HeadNoun(noun, lexicon), out gender, out plural);
            return name + " " + FrenchInflection.AgreePhrase(adjective, gender, plural || article == "les" || article == "des", lexicon);
        }
    }
}
