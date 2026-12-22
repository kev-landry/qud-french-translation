using XRL.Language;
using XRL.World;
using XRL.World.Anatomy;
using XRL.World.Text;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The bare possessive determiner in French: =subject.its=, =subject.their=,
    /// =pronouns.possessive=.
    ///
    /// A French possessive agrees with the thing possessed, which a bare token does
    /// not know. Its parameter gives that thing's form:
    ///
    ///   =subject.its:m= épée → son épée      (also before a feminine word with a vowel)
    ///   =subject.its:f= dague → sa dague
    ///   =subject.its:pl= gants → ses gants
    ///
    /// The possessor gives the person: "son/sa/ses", "leur/leurs", "votre/vos". With
    /// no parameter, the token gives the word of the possessor's pronoun set, as the
    /// game does: "son", "sa" for a female possessor, "leur", "votre", which agrees
    /// with the possessor rather than the thing possessed. When the object is named
    /// in the token, prefer =subject.its.item#item=, which agrees by itself.
    ///
    /// A pronoun set whose possessive is not a French determiner (a neopronoun such
    /// as "xyr") keeps its own word.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class PossessiveReplacers
    {
        [VariableReplacer(new string[] { "possessive", "their", "its", "possessiveAdjective" }, Override = true, Capitalization = true)]
        [VariableExample("votre:Votre", new object[] { "Player" })]
        [VariableExample("sa:Sa", new object[] { "Iseppa" })]
        [VariableParametrizedExample("m", "son:Son", new object[] { "Iseppa" })]
        [VariableParametrizedExample("f", "sa:Sa", new object[] { "Barathrum" })]
        [VariableParametrizedExample("pl", "ses:Ses", new object[] { "Iseppa" })]
        [VariableParametrizedExample("pl", "vos:Vos", new object[] { "Player" })]
        [VariableParametrizedExample("f", "leur:Leur", new object[] { "FossilizedRemains" })]
        public static string Possessive(VariableContext Context, GameObject Object)
        {
            return Determiner(Context, Object.GetPronounProvider(), FrenchGrammarData.PersonOf(Object));
        }

        [VariableReplacer(new string[] { "possessive", "their", "its", "possessiveAdjective" }, Override = true, Capitalization = true)]
        [VariableParametrizedExample("f", "sa:Sa", new object[] { "ours:male" })]
        [VariableParametrizedExample("pl", "leurs:Leurs", new object[] { "restes:plural" })]
        public static string Possessive(VariableContext Context, GenderedNoun Noun)
        {
            return Determiner(Context, Noun.Pronouns, FrenchGrammarData.PersonOf(Noun.Pronouns));
        }

        private static string Determiner(VariableContext Context, IPronounProvider pronouns, FrenchPerson person)
        {
            string own = pronouns.PossessiveAdjective;
            FrenchPerson ignored;
            string determiner;
            string form = Context.GetParameter(0);
            if (string.IsNullOrEmpty(form) || !FrenchGrammar.TryGetPossessor(own, out ignored))
            {
                determiner = own;
            }
            else
            {
                bool plural = form == "pl";
                FrenchGender gender = form == "f" ? FrenchGender.Feminine : FrenchGender.Masculine;
                determiner = FrenchGrammar.PossessiveDeterminer(person, gender, plural, false).TrimEnd();
            }
            return Context.Capitalize ? FrenchGrammar.Capitalize(determiner) : determiner;
        }
    }

    /// <summary>
    /// The possessive of a name in French: =object.the.name's=, =object.t's=,
    /// =object.name's=, =object.basename's=, =noun.a.name's=, the |of post-processor
    /// and the |'s post-processor. FrenchGenitive explains the forms; this class
    /// connects them to the objects of the game.
    ///
    ///   =subject.The.name's:tête= explose !   La tête du fouilleur explose ! / Votre tête explose !
    ///   sur =part.ordinalName|of#object=      sur le bras gauche du fouilleur / sur votre bras gauche
    ///   au nom =player.t's|de=                au nom de Mehmet (a text in the third person)
    ///
    /// Each token keeps the parameters and the name of the game's token that it
    /// replaces (withTitles, long, single, asIfKnown…): only "'s" goes.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class GenitiveReplacers
    {
        // The name that each of the game's tokens gives to the possessor.
        private enum Possessor
        {
            Definite,
            Short,
            Plain,
            Base,
            ShortSingle,
            Titled,
        }

        private static FrenchLexicon Lexicon
        {
            get { return FrenchGrammarData.Lexicon; }
        }

        // The player, where the sentence says "vous".
        private static bool IsAddressed(GameObject Object)
        {
            return Object != null && Object.IsPlayer() && Grammar.AllowSecondPerson;
        }

        // The same names as the game's tokens, with the article that French needs
        // before a common noun, and without a capital: the possessor never opens the group.
        private static string NameOf(VariableContext Context, GameObject Object, Possessor kind)
        {
            bool withoutTitles = !Context.HasParameter("withTitles");
            switch (kind)
            {
                case Possessor.Short:
                    return Object.GetDisplayName(Single: true, Stripped: true, WithoutTitles: withoutTitles, Short: true, WithDefiniteArticle: true);
                case Possessor.Base:
                    return Object.GetDisplayName(AsIfKnown: Context.HasParameter("asIfKnown"), NoConfusion: true, NoColor: true, BaseOnly: true, WithDefiniteArticle: true);
                case Possessor.Titled:
                    // =subject.poss#thing= always names the possessor with its titles.
                    return Object.GetDisplayName(Short: true, WithDefiniteArticle: true);
                case Possessor.ShortSingle:
                    // The game's token has no article: an article token comes before it.
                    return Object.GetDisplayName(Single: true, WithoutTitles: withoutTitles, Short: true);
                case Possessor.Plain:
                    return Object.GetDisplayName(AsIfKnown: Context.HasParameter("asIfKnown"), Single: Context.HasParameter("single"),
                        NoConfusion: Context.HasParameter("noConfusion"), WithoutTitles: withoutTitles, Short: !Context.HasParameter("long"),
                        WithDefiniteArticle: true, IncludeAdjunctNoun: Context.HasParameter("includeAdjunctNoun") ? new bool?(true) : null,
                        IncludeImplantPrefix: false);
                default:
                    return Object.GetDisplayName(AsIfKnown: Context.HasParameter("asIfKnown"), Single: Context.HasParameter("single"),
                        NoConfusion: Context.HasParameter("noConfusion"), WithoutTitles: withoutTitles, Short: !Context.HasParameter("long"),
                        WithDefiniteArticle: true, AsPossessed: Context.HasParameter("asPossessed"));
            }
        }

        private static string Capital(VariableContext Context, string text)
        {
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        /// <summary>The group for a possessor that is an object of the game.</summary>
        private static string Write(VariableContext Context, GameObject Object, Possessor kind)
        {
            string thing, colour;
            FrenchGenitive.Read(Context.Parameters, out thing, out colour);
            // The possessor alone, by its name even for the player: what |de needs after a noun.
            if (thing == null) return Capital(Context, NameOf(Context, Object, kind));
            return Capital(Context, IsAddressed(Object)
                ? FrenchGenitive.OfPerson(thing, colour, FrenchGrammarData.PersonOf(Object), Lexicon)
                : FrenchGenitive.OfNamed(thing, colour, NameOf(Context, Object, kind), Lexicon));
        }

        /// <summary>The group for a possessor given by its name: a noun with its pronouns, a blueprint.</summary>
        private static string Write(VariableContext Context, string possessor)
        {
            string thing, colour;
            FrenchGenitive.Read(Context.Parameters, out thing, out colour);
            return Capital(Context, thing == null ? possessor : FrenchGenitive.OfNamed(thing, colour, possessor, Lexicon));
        }

        // The noun with the article that the token asks for, never capitalised here.
        private static string NameOf(VariableContext Context, GenderedNoun Noun, bool indefinite)
        {
            bool capitalize = Context.Capitalize;
            Context.Capitalize = false;
            try
            {
                return indefinite ? ArticleReplacers.WithIndefiniteArticle(Context, Noun) : ArticleReplacers.WithDefiniteArticle(Context, Noun);
            }
            finally
            {
                Context.Capitalize = capitalize;
            }
        }

        // ------------------------------------------------------------------
        // Objects of the game
        // ------------------------------------------------------------------

        [VariableReplacer(new string[] { "the.name's" }, Override = true, Default = "la chose", Capitalization = true)]
        [VariableParametrizedExample("tête", "votre tête:Votre tête", new object[] { "Player" })]
        [VariableParametrizedExample("tête", "la tête de Barathrum:La tête de Barathrum", new object[] { "Barathrum" })]
        [VariableParametrizedExample("esprit", "l\u2019esprit de Barathrum:L\u2019esprit de Barathrum", new object[] { "Barathrum" })]
        [VariableParametrizedExample("blessures", "vos blessures:Vos blessures", new object[] { "Player" })]
        [VariableExample("Barathrum:Barathrum", new object[] { "Barathrum" })]
        public static string TheNames(VariableContext Context, GameObject Object)
        {
            return Write(Context, Object, Possessor.Definite);
        }

        [VariableReplacer(new string[] { "t's" }, Override = true, Default = "la chose", Capitalization = true)]
        [VariableParametrizedExample("honneur", "l\u2019honneur de Barathrum:L\u2019honneur de Barathrum", new object[] { "Barathrum" })]
        public static string ShortNames(VariableContext Context, GameObject Object)
        {
            return Write(Context, Object, Possessor.Short);
        }

        [VariableReplacer(new string[] { "name's" }, Override = true, Default = "la chose", Capitalization = true)]
        [VariableParametrizedExample("maladie", "la maladie de Barathrum:La maladie de Barathrum", new object[] { "Barathrum" })]
        public static string Names(VariableContext Context, GameObject Object)
        {
            return Write(Context, Object, Possessor.Plain);
        }

        [VariableReplacer(new string[] { "basename's" }, Override = true, Capitalization = true)]
        [VariableExample("Barathrum:Barathrum", new object[] { "Barathrum" })]
        public static string BaseNames(VariableContext Context, GameObject Object)
        {
            return Write(Context, Object, Possessor.Base);
        }

        [VariableReplacer(new string[] { "shortsingle's" }, Override = true, Default = "chose", Capitalization = true)]
        public static string ShortSingleNames(VariableContext Context, GameObject Object)
        {
            return Write(Context, Object, Possessor.ShortSingle);
        }

        // ------------------------------------------------------------------
        // The game's own tokens for a possessor and its thing
        // ------------------------------------------------------------------

        // =subject.poss#object= and =subject.the.name's.item#object=, where the thing is
        // an object of the game, need nothing here: the game asks the object for its
        // name with the possessor as its article, and the language provider writes
        // that name in French order (Translator.fr.cs).

        private static string Belonging(VariableContext Context, GameObject Object, Possessor kind, string thing)
        {
            if (string.IsNullOrEmpty(thing)) return "";
            return Capital(Context, IsAddressed(Object)
                ? FrenchGenitive.Belonging(thing, FrenchGrammarData.PersonOf(Object), Lexicon)
                : FrenchGenitive.Belonging(thing, NameOf(Context, Object, kind), Lexicon));
        }

        /// <summary>=subject.poss#word=: "le venin du fouilleur", "votre venin".</summary>
        [VariableReplacer(new string[] { "possessive", "poss" }, Override = true, Capitalization = true)]
        public static string PossessedWord(VariableContext Context, GameObject Possessor, string Item)
        {
            return Belonging(Context, Possessor, GenitiveReplacers.Possessor.Titled, Item);
        }

        /// <summary>=subject.the.name's.item#word=: the same, with the titles when the token asks for them.</summary>
        [VariableReplacer(new string[] { "the.name's.item", "possessive.item" }, Override = true, Capitalization = true)]
        public static string DefinitePossessedWord(VariableContext Context, GameObject Possessor, string Item)
        {
            return Belonging(Context, Possessor, GenitiveReplacers.Possessor.Definite, Item);
        }

        /// <summary>=subject.poss#part=: "le bras gauche du fouilleur", "vos mains".</summary>
        [VariableReplacer(new string[] { "possessive", "poss" }, Override = true, Capitalization = true)]
        public static string PossessedPart(VariableContext Context, GameObject Possessor, BodyPart Item)
        {
            string thing = Item.GetOrdinalName();
            if (string.IsNullOrEmpty(thing)) return "";
            FrenchGender gender = BodyPartReplacers.GenderOf(Item);
            return Capital(Context, IsAddressed(Possessor)
                ? FrenchGrammar.Possessed(thing, gender, Item.Plural, FrenchGrammarData.PersonOf(Possessor), Lexicon)
                : FrenchGrammar.Genitive(thing, gender, Item.Plural, NameOf(Context, Possessor, GenitiveReplacers.Possessor.Titled), Lexicon));
        }

        /// <summary>=subject.poss#blueprint=: the thing is the name of a kind of object.</summary>
        [VariableReplacer(new string[] { "possessive", "poss" }, Override = true, Capitalization = true)]
        public static string PossessedKind(VariableContext Context, GameObject Possessor, GameObjectBlueprint Item)
        {
            return Belonging(Context, Possessor, GenitiveReplacers.Possessor.Titled, Item.CachedDisplayNameStripped);
        }

        // ------------------------------------------------------------------
        // Nouns given with their pronoun set, and blueprints
        // ------------------------------------------------------------------

        [VariableReplacer(new string[] { "t's", "name's", "refname's" }, Override = true, Capitalization = true)]
        [VariableParametrizedExample("tête", "la tête de l\u2019ourse:La tête de l\u2019ourse", new object[] { "ourse:female" })]
        public static string NounNames(VariableContext Context, GenderedNoun Noun)
        {
            return Write(Context, NameOf(Context, Noun, false));
        }

        [VariableReplacer(new string[] { "an's", "a.name's" }, Override = true, Capitalization = true)]
        [VariableParametrizedExample("tête", "la tête d\u2019une ourse:La tête d\u2019une ourse", new object[] { "ourse:female" })]
        public static string IndefiniteNounNames(VariableContext Context, GenderedNoun Noun)
        {
            return Write(Context, NameOf(Context, Noun, true));
        }

        [VariableReplacer(new string[] { "name's" }, Override = true, Capitalization = true)]
        public static string BlueprintNames(VariableContext Context, GameObjectBlueprint Blueprint)
        {
            return Write(Context, FrenchGrammar.Le(Blueprint.DisplayName(), Lexicon));
        }

        // ------------------------------------------------------------------
        // The post-processors
        // ------------------------------------------------------------------

        /// <summary>
        /// =part.ordinalName|of#object=: the thing that the token wrote, with its
        /// possessor: "le bras gauche du fouilleur", "votre bras gauche". The possessor
        /// is an argument, as for the game's =text|when#condition=, and may take
        /// withTitles and the other parameters of =object.the.name's=. |Of capitalises
        /// the group.
        /// </summary>
        [VariablePostProcessor(new string[] { "of" }, Capitalization = true)]
        [VariablePostProcessorExample("bras gauche", "le bras gauche de Barathrum:Le bras gauche de Barathrum", new object[] { "Barathrum" })]
        [VariablePostProcessorExample("la hache", "votre hache:Votre hache", new object[] { "Player" })]
        [VariablePostProcessorExample("mains", "vos mains:Vos mains", new object[] { "Player" })]
        public static void Of(VariableContext Context, GameObject Possessor)
        {
            if (Context.Value.Length == 0 || Possessor == null) return;
            string thing = Context.Value.ToString();
            Context.Value.Rebase(Capital(Context, IsAddressed(Possessor)
                ? FrenchGenitive.Belonging(thing, FrenchGrammarData.PersonOf(Possessor), Lexicon)
                : FrenchGenitive.Belonging(thing, NameOf(Context, Possessor, GenitiveReplacers.Possessor.Definite), Lexicon)));
        }

        /// <summary>The same for a possessor that the game gives as a noun with its pronouns.</summary>
        [VariablePostProcessor(new string[] { "of" }, Capitalization = true)]
        public static void Of(VariableContext Context, GenderedNoun Possessor)
        {
            if (Context.Value.Length == 0) return;
            Context.Value.Rebase(Capital(Context, FrenchGenitive.Belonging(Context.Value.ToString(), NameOf(Context, Possessor, false), Lexicon)));
        }

        /// <summary>The same for a possessor that the game gives as a name: "le char de Resheph".</summary>
        [VariablePostProcessor(new string[] { "of" }, Capitalization = true)]
        public static void Of(VariableContext Context, string Possessor)
        {
            if (Context.Value.Length == 0 || string.IsNullOrEmpty(Possessor)) return;
            Context.Value.Rebase(Capital(Context, FrenchGenitive.Belonging(Context.Value.ToString(), Possessor, Lexicon)));
        }

        /// <summary>
        /// =name|'s=: nothing to add in French, where the possessor follows the thing
        /// possessed. Write the thing first and follow the token with |de:
        /// "le char =spice.entity:name|'s|de=" gives "le char de Resheph".
        /// </summary>
        [VariablePostProcessor(new string[] { "possessive", "makePossessive", "'s" }, Override = true)]
        [VariablePostProcessorExample("Resheph", "Resheph", new object[] { })]
        public static void Possessive(VariableContext Context)
        {
        }
    }
}
