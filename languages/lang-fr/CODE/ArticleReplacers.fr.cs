using XRL.World;
using XRL.World.Text;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// "A" and "an" in French, where the game adds the article to a word rather than to
    /// an object: =value|article=, =number.a.or.cardinal.things:mur=, =noun.a.name=; and
    /// the names of objects that are counted, =number.a.or.cardinal.names#object=.
    ///
    /// The gender comes from GRAMMAR/genders.tsv, the plural from FrenchInflection. In
    /// front of a number the article disappears: =n.a.number=% gives "8%".
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class ArticleReplacers
    {
        private static FrenchLexicon Lexicon
        {
            get { return FrenchGrammarData.Lexicon; }
        }

        private static string Capital(VariableContext Context, string text)
        {
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        /// <summary>
        /// =value|article=: "un" or "une" before a word or a group of words. Follow it
        /// with |de or |au: =value|article|de= gives "d’un fouilleur".
        /// </summary>
        [VariablePostProcessor(new string[] { "article" }, Override = true, Capitalization = true)]
        [VariablePostProcessorExample("fouilleur", "un fouilleur:Un fouilleur", new object[] { })]
        [VariablePostProcessorExample("hache à main", "une hache à main:Une hache à main", new object[] { })]
        [VariablePostProcessorExample("petite caisse", "une petite caisse:Une petite caisse", new object[] { })]
        [VariablePostProcessorExample("8", "8:8", new object[] { })]
        public static void Article(VariableContext Context)
        {
            if (Context.Value.Length == 0) return;
            Context.Value.Rebase(Capital(Context, FrenchGrammar.Un(Context.Value.ToString(), Lexicon)));
        }

        /// <summary>=number.a.number=: the number alone.</summary>
        [VariableReplacer(new string[] { "a.number" }, Override = true, Capitalization = true)]
        [VariableExample("8:8", new object[] { 8 })]
        public static void Number(VariableContext Context, int Number)
        {
            Context.Value.Append(Number);
        }

        // ------------------------------------------------------------------
        // Counted words
        // ------------------------------------------------------------------

        /// <summary>
        /// =number.a.or.cardinal.things:mur= gives "un mur", "trois murs". Takes the
        /// word and its irregular plural as parameters or as arguments.
        /// </summary>
        [VariableReplacer(new string[] { "a.or.cardinal.things" }, Override = true, Capitalization = true)]
        [VariableExample("zéro portion:Zéro portion", new object[] { 0, "portion" })]
        [VariableExample("une portion:Une portion", new object[] { 1, "portion" })]
        [VariableParametrizedExample("mur:murs", "deux murs:Deux murs", new object[] { 2 })]
        public static void CardinalThings(VariableContext Context, int Number, string Singular = null, string Plural = null)
        {
            string singular = Context.GetParameter(0, Singular ?? "");
            string plural = Context.GetParameter(1, Plural);
            FrenchGender gender = FrenchGrammar.GenderOfPhrase(singular, Lexicon);
            Context.Value.Append(Capital(Context, FrenchNumbers.Cardinal(Number, gender) + " " + Counted(Number, singular, plural)));
        }

        /// <summary>=number.a.or.x.things:pomme= gives "une pomme", "36 pommes".</summary>
        [VariableReplacer(new string[] { "a.or.x.things" }, Override = true, Capitalization = true)]
        [VariableParametrizedExample("carotte", "une carotte:Une carotte", new object[] { 1 })]
        [VariableParametrizedExample("carotte", "36 carottes:36 carottes", new object[] { 36 })]
        public static void NumberOfThings(VariableContext Context, int Number)
        {
            string singular = Context.GetParameter(0, "");
            string text = Number == 1 ? FrenchGrammar.Un(singular, Lexicon) : Number + " " + Counted(Number, singular, Context.GetParameter(1));
            Context.Value.Append(Capital(Context, text));
        }

        private static string Counted(int number, string singular, string plural)
        {
            if (!FrenchInflection.IsPluralCount(number)) return singular;
            return string.IsNullOrEmpty(plural) ? FrenchInflection.PluralOfPhrase(singular, Lexicon) : plural;
        }

        // ------------------------------------------------------------------
        // Counted objects
        // ------------------------------------------------------------------

        /// <summary>=object.pluralName=: the name of one object, in the plural, whatever its number.</summary>
        [VariableReplacer(new string[] { "pluralName" }, Override = true)]
        public static string PluralName(VariableContext Context, GameObject Object)
        {
            FrenchGender gender;
            return NameToCount(Context, Object, true, !Context.HasParameter("useUnknown"), out gender);
        }

        /// <summary>=number.cardinal.names#object= gives "une hache à main", "deux haches à main".</summary>
        [VariableReplacer(new string[] { "cardinal.names" }, Override = true, Capitalization = true)]
        public static void CardinalNames(VariableContext Context, int Number, GameObject Object)
        {
            FrenchGender gender;
            string name = NameToCount(Context, Object, FrenchInflection.IsPluralCount(Number), Context.HasParameter("asIfKnown"), out gender);
            Context.Value.Append(Capital(Context, FrenchNumbers.Cardinal(Number, gender) + " " + name));
        }

        /// <summary>
        /// =number.a.or.cardinal.names#object= gives "aucune hache à main", "une hache à
        /// main", "deux haches à main"; a proper name or a quantity keeps the article of
        /// =object.a.name=.
        /// </summary>
        [VariableReplacer(new string[] { "a.or.cardinal.names" }, Override = true, Capitalization = true)]
        public static void IndefiniteOrCardinalNames(VariableContext Context, int Number, GameObject Object)
        {
            IndefiniteOrCounted(Context, Number, Object, true);
        }

        /// <summary>=number.a.or.x.things#object= gives "une hache à main", "36 haches à main".</summary>
        [VariableReplacer(new string[] { "a.or.x.things" }, Override = true, Capitalization = true)]
        public static void NumberOfNames(VariableContext Context, int Number, GameObject Object)
        {
            IndefiniteOrCounted(Context, Number, Object, false);
        }

        private static void IndefiniteOrCounted(VariableContext Context, int number, GameObject target, bool inWords)
        {
            bool asIfKnown = Context.HasParameter("asIfKnown");
            string text;
            if (number == 1)
            {
                text = target.GetDisplayName(AsIfKnown: asIfKnown, Single: true, WithoutTitles: !Context.HasParameter("withTitles"),
                    Short: true, WithIndefiniteArticle: true);
            }
            else
            {
                FrenchGender gender;
                string name = NameToCount(Context, target, FrenchInflection.IsPluralCount(number), asIfKnown, out gender);
                text = (inWords ? FrenchNumbers.CardinalNo(number, gender) : number.ToString()) + " " + name;
            }
            Context.Value.Append(Capital(Context, text));
        }

        /// <summary>
        /// =object.countable.name#n=: the name of the object as it follows a number
        /// ("hache à main", "paires de gants"). Accepts plural, stripped, asIfKnown and
        /// onlyDirect, like the game's token.
        /// </summary>
        [VariableReplacer(new string[] { "countable.name" }, Override = true, Default = "chose")]
        public static string CountableName(VariableContext Context, GameObject Object, int Number = 1)
        {
            bool onlyDirect = Context.HasParameter("onlyDirect");
            bool stripped = Context.HasParameter("stripped");
            bool asIfKnown = onlyDirect || Context.HasParameter("asIfKnown");
            bool plural = Context.HasParameter("plural") || FrenchInflection.IsPluralCount(Number);
            string noun;
            bool post;
            Object.GetAdjunctNoun(out noun, out post, asIfKnown);
            if (string.IsNullOrEmpty(noun) && Object.GetPlurality(asIfKnown)) noun = GameObject.DefaultAdjunctNoun;

            string name = onlyDirect
                ? stripped ? Object.DisplayNameOnlyDirectAndStripped : Object.DisplayNameOnlyDirect
                : Object.GetDisplayName(AsIfKnown: asIfKnown, Single: true, NoConfusion: true, Stripped: stripped,
                    WithoutTitles: true, Short: true, IncludeAdjunctNoun: false, IncludeImplantPrefix: false);
            if (string.IsNullOrEmpty(noun)) return plural ? FrenchInflection.PluralOfPhrase(name, Lexicon) : name;
            if (plural) noun = FrenchInflection.PluralOfPhrase(noun, Lexicon);
            return post ? name + " " + noun : noun + " " + FrenchGrammar.De(name, Lexicon);
        }

        // The name of one object without article, with the noun that counts it ("paire de
        // gants"), as GameObjectReplacers.PluralName builds it.
        private static string NameToCount(VariableContext Context, GameObject target, bool plural, bool asIfKnown, out FrenchGender gender)
        {
            bool adjunct;
            string name = target.GetDisplayName(
                out adjunct,
                AsIfKnown: asIfKnown,
                Single: true,
                NoConfusion: true,
                WithoutTitles: !Context.HasParameter("withTitles"),
                Short: true,
                BaseOnly: true,
                IncludeAdjunctNoun: true);
            bool ignored;
            if (adjunct) gender = FrenchGrammar.GenderOfPhrase(name, Lexicon);
            else FrenchGrammarData.AgreementOf(target, name, out gender, out ignored);
            return plural ? FrenchInflection.PluralOfPhrase(name, Lexicon) : name;
        }

        // ------------------------------------------------------------------
        // Nouns given with their pronoun set
        // ------------------------------------------------------------------

        private static FrenchGender GenderOf(GenderedNoun noun)
        {
            FrenchGender gender;
            if (Lexicon.TryGetGender(FrenchNames.HeadNoun(noun.Name, Lexicon), out gender)) return gender;
            return FrenchGrammarData.GenderOfPronouns(noun.Pronouns);
        }

        /// <summary>
        /// =noun.a.name= gives "un ours", "une ourse", "des cornes"; a proper noun stands
        /// alone. English has two tokens, because "a" has no plural.
        /// </summary>
        [VariableReplacer(new string[] { "an", "a.name", "a.name.or.plural" }, Override = true, Default = "une chose", Capitalization = true)]
        [VariableExample("une ourse:Une ourse", new object[] { "ourse:female" })]
        [VariableExample("des cornes:Des cornes", new object[] { "cornes:plural" })]
        public static string WithIndefiniteArticle(VariableContext Context, GenderedNoun Noun)
        {
            if (Noun.Proper) return Noun.Name;
            bool plural = Noun.Pronouns != null && Noun.Pronouns.Plural;
            return Capital(Context, FrenchGrammar.IndefiniteArticle(GenderOf(Noun), plural) + Noun.Name);
        }

        /// <summary>=noun.t= gives "l’ours", "les cornes".</summary>
        [VariableReplacer(new string[] { "t" }, Override = true, Default = "la chose", Capitalization = true)]
        [VariableExample("l\u2019ourse:L\u2019ourse", new object[] { "ourse:female" })]
        public static string WithDefiniteArticle(VariableContext Context, GenderedNoun Noun)
        {
            if (Noun.Proper) return Noun.Name;
            bool plural = Noun.Pronouns != null && Noun.Pronouns.Plural;
            return Capital(Context, FrenchGrammar.DefiniteArticle(GenderOf(Noun), plural, FrenchGrammar.Elides(Noun.Name, Lexicon)) + Noun.Name);
        }

        /// <summary>=noun.a= gives the article alone, with its space.</summary>
        [VariableReplacer(new string[] { "a" }, Override = true, Default = "un ", Capitalization = true)]
        [VariableExample("une :Une ", new object[] { "ourse:female" })]
        public static string IndefiniteArticle(VariableContext Context, GenderedNoun Noun)
        {
            if (Noun.Proper) return "";
            return Capital(Context, FrenchGrammar.IndefiniteArticle(GenderOf(Noun), Noun.Pronouns != null && Noun.Pronouns.Plural));
        }
    }
}
