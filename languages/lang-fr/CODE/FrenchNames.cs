using System;
using System.Collections.Generic;
using System.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Word order and agreement of a displayed name built from several parts.
    ///
    /// The game keeps the parts of a name with a number that gives their English place:
    /// marks and adjectives, then the name itself, then epithets, titles, clauses and
    /// tags ("wet" "glowfish" "[swimming]"). French puts most adjectives after the name
    /// and makes them agree:
    ///
    ///   mouillé + poisson-lueur              poisson-lueur mouillé
    ///   taché de vase + serpe en acier       serpe en acier tachée de vase
    ///   petit + rocher                       petit rocher
    ///   ensanglanté + fouilleur, le balafré  fouilleur ensanglanté, le balafré
    ///   l’Ancien + Irudad                    Irudad l’Ancien
    ///
    /// Only the order and the endings change: no part is lost. This file has no reference
    /// to the game, so that the out-of-game tests can compile it.
    /// </summary>
    public static class FrenchNames
    {
        // Places of the English order (constants of XRL.World.DescriptionBuilder): marks
        // around -800, adjectives around -500, the name around 10, epithets 70, titles
        // 540, clauses 600, tags 1100.
        private const int FirstAdjective = -700;
        private const int LastAdjective = -100;
        private const int FirstEpithet = 70;
        private const int FirstTitle = 300;
        private const int LastColoured = 600;

        /// <summary>One part of a name, with its English place.</summary>
        public struct Part
        {
            public readonly string Text;
            public readonly int Order;
            /// <summary>A form of address ("Gardien"): it stays before the name.</summary>
            public readonly bool Honorific;

            public Part(string text, int order, bool honorific = false)
            {
                Text = text;
                Order = order;
                Honorific = honorific;
            }
        }

        /// <summary>Whether a part of this place is an adjective.</summary>
        public static bool IsAdjective(int order)
        {
            return order >= FirstAdjective && order <= LastAdjective;
        }

        /// <summary>
        /// The name made of <paramref name="parts"/>, given in their English order.
        /// <paramref name="colour"/>, if any, covers the name up to its clauses and tags,
        /// as in the game.
        /// </summary>
        public static string Compose(IList<Part> parts, string colour, FrenchGender gender, bool plural, FrenchLexicon lexicon)
        {
            List<string> before = new List<string>();
            List<string> after = new List<string>();
            List<string> appositions = new List<string>();
            List<Part> others = new List<Part>();
            string beforeNoun = null;
            int beforeNounIndex = -1;
            foreach (Part part in parts)
            {
                if (!IsAdjective(part.Order))
                {
                    if (part.Order < FirstAdjective) before.Add(part.Text);
                    else others.Add(part);
                    continue;
                }
                string visible = FrenchGrammar.Visible(part.Text);
                if (StartsWithArticle(visible)) appositions.Add(part.Text);
                else if (part.Honorific || IntroducesName(visible)) before.Add(part.Text);
                else if (lexicon.IsBeforeNoun(FrenchGrammar.FirstWord(visible)))
                {
                    // The one nearest to the noun may change before a vowel ("vieil automate").
                    beforeNoun = visible;
                    beforeNounIndex = before.Count;
                    before.Add(FrenchInflection.AgreePhrase(part.Text, gender, plural, lexicon));
                }
                // The English adjective nearest to the noun comes last, the French one first.
                else after.Insert(0, FrenchInflection.AgreePhrase(part.Text, gender, plural, lexicon));
            }

            string form;
            if (beforeNoun != null && beforeNounIndex == before.Count - 1 && others.Count > 0
                && gender == FrenchGender.Masculine && !plural
                && lexicon.TryGetFormBeforeVowel(beforeNoun, out form) && FrenchGrammar.Elides(others[0].Text, lexicon))
                before[beforeNounIndex] = before[beforeNounIndex].Replace(beforeNoun, form);

            StringBuilder name = new StringBuilder();
            bool coloured = !string.IsNullOrEmpty(colour);
            if (coloured) name.Append("{{").Append(colour).Append('|');
            bool first = true;
            foreach (string text in before) Append(name, text, ref first);

            bool described = false, apposed = false;
            for (int i = 0; i <= others.Count; i++)
            {
                bool end = i == others.Count;
                int order = end ? int.MaxValue : others[i].Order;
                string text = end ? null : others[i].Text;
                if (!apposed && order >= FirstEpithet)
                {
                    foreach (string apposition in appositions) Append(name, apposition, ref first);
                    apposed = true;
                }
                if (!described && (order >= FirstTitle || order >= FirstEpithet && text[0] == ','))
                {
                    foreach (string adjective in after) Append(name, adjective, ref first);
                    described = true;
                }
                if (coloured && order > LastColoured)
                {
                    name.Append("}}");
                    coloured = false;
                }
                if (!end) Append(name, text, ref first);
            }
            return name.ToString();
        }

        private static void Append(StringBuilder name, string text, ref bool first)
        {
            if (!first && NeedsSpaceBefore(text)) name.Append(' ');
            name.Append(text);
            first = false;
        }

        /// <summary>
        /// Whether a space separates <paramref name="part"/> from the part before it. The
        /// game writes none before a colon; French does.
        /// </summary>
        public static bool NeedsSpaceBefore(string part)
        {
            return part.Length == 0 || part[0] != ',' && part[0] != '-';
        }

        // "[Implant] -", "Excalibur,": the text introduces the name.
        private static bool IntroducesName(string visible)
        {
            return visible.EndsWith("-", StringComparison.Ordinal) || visible.EndsWith(",", StringComparison.Ordinal)
                || visible.EndsWith(":", StringComparison.Ordinal);
        }

        private static bool StartsWithArticle(string visible)
        {
            return visible.StartsWith("le ", StringComparison.OrdinalIgnoreCase) || visible.StartsWith("la ", StringComparison.OrdinalIgnoreCase)
                || visible.StartsWith("les ", StringComparison.OrdinalIgnoreCase)
                || visible.Length > 2 && (visible[0] == 'l' || visible[0] == 'L') && FrenchGrammar.IsApostrophe(visible[1]);
        }

        /// <summary>
        /// The name of a mixed liquid: "salé" + "eau" gives "eau salée", "sanglant" +
        /// "saumâtre" + "eau" gives "eau saumâtre sanglante".
        /// </summary>
        public static string LiquidName(IList<string> adjectives, string noun, FrenchLexicon lexicon)
        {
            if (adjectives.Count == 0) return noun;
            FrenchGender gender;
            bool plural;
            FrenchGrammar.GenderAndNumber(noun, lexicon, out gender, out plural);
            List<Part> parts = new List<Part>();
            foreach (string adjective in adjectives) parts.Add(new Part(adjective, LastAdjective));
            parts.Add(new Part(noun, 0));
            return Compose(parts, null, gender, plural, lexicon);
        }

        /// <summary>
        /// A clause that starts with "de", a word of its own in the data of the object:
        /// "de eau salée" gives "d’eau salée", "de le vin" gives "du vin".
        /// </summary>
        public static string ContractClause(string clause, FrenchLexicon lexicon)
        {
            return clause.StartsWith("de ", StringComparison.Ordinal) && clause.Length > 3
                ? FrenchGrammar.De(clause.Substring(3), lexicon) : clause;
        }

        /// <summary>
        /// The word of <paramref name="name"/> that gives its gender: the first one that
        /// is not an adjective placed before the noun ("petite caisse" gives "caisse").
        /// </summary>
        public static string HeadNoun(string name, FrenchLexicon lexicon)
        {
            string word = FrenchGrammar.FirstWord(name);
            if (!lexicon.IsFormBeforeNoun(word)) return word;

            string rest = FrenchGrammar.Visible(name);
            string noun = word;
            while (lexicon.IsFormBeforeNoun(noun))
            {
                rest = rest.Substring(rest.IndexOf(noun, StringComparison.Ordinal) + noun.Length);
                noun = FrenchGrammar.FirstWord(rest);
                if (noun.Length == 0 || FrenchInflection.EndsAgreement(noun)) return word;
            }
            // "faux" is also a noun ("faux courbe").
            FrenchGender gender;
            return !lexicon.TryGetGender(noun, out gender) && lexicon.TryGetGender(word, out gender) ? word : noun;
        }

        /// <summary>
        /// A French name that the game's code wrote after an English adjective
        /// ("animated porte", "mechanical babouin"): the adjective, from
        /// GRAMMAR/english-name-parts.tsv, goes after the name and agrees with it:
        /// "porte animée", "babouin mécanique". Any other name is returned unchanged.
        /// </summary>
        public static string WithEnglishPrefix(string name, string english, FrenchLexicon lexicon)
        {
            string french;
            if (string.IsNullOrEmpty(name) || name.Length <= english.Length + 1 || name[english.Length] != ' '
                || !name.StartsWith(english, StringComparison.OrdinalIgnoreCase)
                || !lexicon.TryGetEnglishNamePart(english, out french)) return name;
            return FrenchTitles.Describe(name.Substring(english.Length + 1), french, lexicon);
        }

        /// <summary>
        /// French of an adjective or title that the game writes in English, from
        /// GRAMMAR/english-name-parts.tsv, with the colours it had; any other text
        /// unchanged. "the" after the name of an intelligent item ("Excalibur the" +
        /// "long sword") becomes a comma.
        /// </summary>
        public static string TranslatePart(string part, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(part)) return part;
            if (part.EndsWith(" the", StringComparison.Ordinal)) return part.Substring(0, part.Length - 4) + ",";
            string visible = FrenchGrammar.Visible(part);
            string french;
            if (!lexicon.TryGetEnglishNamePart(visible, out french)) return part;
            // Colours inside the English word ("mi{{R|c}}roserrated") have no place in the
            // French one: the entry gives its own.
            return part.IndexOf(visible, StringComparison.Ordinal) >= 0 ? part.Replace(visible, french) : french;
        }
    }

    /// <summary>
    /// Name and description of a cherub, which CherubimSpawner assembles in the code: it
    /// writes English adjectives before the name ("mechanical glass chérubin babouin
    /// mécanique") and takes the first word of the name for the creature that the cherub
    /// is the archetype of ("chérubin").
    ///
    /// The tables name a cherub « chérubin » and its creature: « chérubin babouin »,
    /// « chérubin babouin mécanique ». The English texts and their French are in the
    /// cherub-… maps of ROUTES/maps.tsv.
    /// </summary>
    public static class FrenchCherubs
    {
        private const string EnglishMechanical = "mechanical";
        private const string Mechanical = " mécanique";

        /// <summary>
        /// The name with its English adjectives in French, after the noun:
        /// "mechanical glass chérubin babouin mécanique" gives « chérubin babouin
        /// mécanique de verre ». <paramref name="caste"/> gives the French of an
        /// adjective, or the same word when it is not one.
        /// </summary>
        public static string Name(string name, Func<string, string> caste)
        {
            if (string.IsNullOrEmpty(name)) return name;
            string castes = "";
            bool mechanical = false;
            int space;
            while ((space = name.IndexOf(' ')) > 0)
            {
                string word = name.Substring(0, space);
                if (word == EnglishMechanical) mechanical = true;
                else
                {
                    string french = caste(word);
                    if (french == word) break;
                    castes += " " + french;
                }
                name = name.Substring(space + 1);
            }
            if (mechanical && !name.EndsWith(Mechanical, StringComparison.Ordinal)) name += Mechanical;
            return name + castes;
        }

        /// <summary>The creature of a cherub: « babouin » for « chérubin babouin mécanique ».</summary>
        public static string Kind(string name)
        {
            int space = name.IndexOf(' ');
            string kind = space < 0 ? name : name.Substring(space + 1);
            return kind.EndsWith(Mechanical, StringComparison.Ordinal) ? kind.Substring(0, kind.Length - Mechanical.Length) : kind;
        }

        /// <summary>
        /// The French description from its template:
        ///   *skin*          the skin with its possessive (« =pronouns.possessive:f= peau »);
        ///   *creatureType*  the creature after "de" (« du babouin », « de l’ours »);
        ///   *features*      the features as a list (« vastes épaules, visage doux et yeux
        ///                   songeurs »), with a capital at the start of a sentence.
        /// The features come from the table, separated by commas and without an article.
        /// </summary>
        public static string Describe(string template, string skin, string kind, string features, FrenchLexicon lexicon)
        {
            FrenchGender gender;
            bool plural;
            FrenchGrammar.GenderAndNumber(skin, lexicon, out gender, out plural);
            string form = plural ? "pl" : gender == FrenchGender.Feminine ? "f" : "m";
            string list = List(features);
            string text = template
                .Replace("*skin*", "=pronouns.possessive:" + form + "= " + skin)
                .Replace("*creatureType*", FrenchGrammar.De(FrenchGrammar.Le(kind, lexicon), lexicon));
            int start = text.IndexOf("*features*", StringComparison.Ordinal);
            if (start < 0 || list.Length == 0) return text;
            if (start >= 2 && text.Substring(start - 2, 2) == ". ") list = char.ToUpperInvariant(list[0]) + list.Substring(1);
            return text.Replace("*features*", list);
        }

        private static string List(string features)
        {
            List<string> items = new List<string>();
            foreach (string feature in (features ?? "").Split(','))
            {
                if (feature.Trim().Length > 0) items.Add(feature.Trim());
            }
            if (items.Count < 2) return string.Concat(items);
            string last = items[items.Count - 1];
            items.RemoveAt(items.Count - 1);
            return string.Join(", ", items) + " et " + last;
        }
    }

    /// <summary>
    /// The description of a golem. The game fills it by searching its text for a few
    /// fixed words (GolemQuestSelection.ProcessDescription), and writes "a" or "an" before
    /// the creature and the object that it draws at random.
    ///
    /// No reference to the game: compiled by the out-of-game tests.
    /// </summary>
    public static class FrenchGolems
    {
        /// <summary>
        /// Writes a drawn name where the text asks for it: "=hamsa=" becomes the name,
        /// "=hamsa.an=" the name with its French article ("une dague", "des gants"), or
        /// the name alone when it is a proper one.
        /// </summary>
        public static string Fill(string text, string token, string name, bool proper, FrenchLexicon lexicon)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(name)) return text;
            return text
                .Replace("=" + token + ".an=", proper ? name : FrenchGrammar.Un(name, lexicon))
                .Replace("=" + token + "=", name);
        }
    }
}
