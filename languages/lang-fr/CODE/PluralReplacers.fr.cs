using System.Collections.Generic;
using XRL.Language;
using XRL.World;
using XRL.World.Anatomy;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The plural tokens in French. Each method takes the place of the game's token
    /// with the same key and argument types (GameObjectReplacers, PostProcessors,
    /// NumberReplacers, ListReplacers, BodyPartReplacers).
    ///
    /// Two differences with English:
    ///   - French plural rules apply to the head noun and its adjectives, up to the
    ///     first preposition: "hache à main" gives "haches à main" (FrenchInflection,
    ///     GRAMMAR/plurals.tsv);
    ///   - 0 and 1 take the singular: "0 point", "1 point", "2 points".
    ///
    /// The post-processors have their own method names: a replacer without keys
    /// takes its key from its method name ("pluralize").
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class PluralReplacers
    {
        private static string Plural(string phrase)
        {
            return FrenchInflection.PluralOfPhrase(phrase, FrenchGrammarData.Lexicon);
        }

        private static bool IsPlural(long number)
        {
            return FrenchInflection.IsPluralCount(number);
        }

        // ------------------------------------------------------------------
        // Post-processors: =value|pluralize=
        // ------------------------------------------------------------------

        /// <summary>=word|pluralize=: the plural of the value.</summary>
        [VariablePostProcessor(new string[] { "pluralize", "plural" }, Override = true)]
        [VariablePostProcessorExample("hache à main", "haches à main", new object[] { })]
        [VariablePostProcessorExample("cristal", "cristaux", new object[] { })]
        [VariablePostProcessorExample("œil", "yeux", new object[] { })]
        public static void PluralizeValue(VariableContext Context)
        {
            Context.Value.Rebase(Plural(Context.Value.ToString()));
        }

        /// <summary>=word|pluralize#number=: the plural when the number is 2 or more.</summary>
        [VariablePostProcessor(new string[] { "pluralize", "plural" }, Override = true)]
        [VariablePostProcessorExample("tour", "tours", new object[] { 10 })]
        [VariablePostProcessorExample("tour", "tour", new object[] { 1 })]
        [VariablePostProcessorExample("tour", "tour", new object[] { 0 })]
        public static void PluralizeValue(VariableContext Context, int Number)
        {
            if (IsPlural(Number)) PluralizeValue(Context);
        }

        /// <summary>=word|pluralize#object=: the plural when the object is plural.</summary>
        [VariablePostProcessor(new string[] { "pluralize", "plural" }, Override = true)]
        public static void PluralizeValue(VariableContext Context, GameObject Object)
        {
            if (Object.GetPlurality(Context.HasParameter("asIfKnown"))) PluralizeValue(Context);
        }

        // ------------------------------------------------------------------
        // Numbers: =number.pluralize:point=, =number.things:point=
        // ------------------------------------------------------------------

        /// <summary>
        /// =number.pluralize:point= gives "point" or "points";
        /// =number.pluralize:œil:yeux= gives the second word in the plural.
        /// </summary>
        [VariableReplacer(Override = true)]
        [VariableParametrizedExample("point", "points", new object[] { 2 })]
        [VariableParametrizedExample("point", "point", new object[] { 1 })]
        [VariableParametrizedExample("point", "point", new object[] { 0 })]
        [VariableParametrizedExample("cristal", "cristaux", new object[] { 3 })]
        [VariableParametrizedExample("tour:tours", "tour", new object[] { 1 })]
        public static string Pluralize(VariableContext Context, int Number)
        {
            return NumberAndWord(Context, Number);
        }

        [VariableReplacer(Override = true)]
        [VariableParametrizedExample("point", "points", new object[] { 2L })]
        [VariableParametrizedExample("point", "point", new object[] { 0L })]
        public static string Pluralize(VariableContext Context, long Number)
        {
            return NumberAndWord(Context, Number);
        }

        private static string NumberAndWord(VariableContext Context, long Number)
        {
            string singular = Context.GetParameter(0, "");
            if (!IsPlural(Number)) return singular;
            return Context.Parameters.Count <= 1 ? Plural(singular) : Context.Parameters[1];
        }

        /// <summary>
        /// =number.isplural:pluriel:singulier=: the first parameter when the number is
        /// 2 or more, else the second.
        /// </summary>
        [VariableReplacer(new string[] { "isplural", "isPlural", "ifplural", "ifPlural" }, Override = true)]
        [VariableParametrizedExample("sont:est", "est", new object[] { 0 })]
        [VariableParametrizedExample("sont:est", "sont", new object[] { 23 })]
        public static string TernaryPlural(VariableContext Context, int Number)
        {
            if (Context.Parameters.Count == 0) return "";
            if (IsPlural(Number)) return Context.Parameters[0];
            return Context.Parameters.Count > 1 ? Context.Parameters[1] : "";
        }

        /// <summary>=number.things:tour= gives "1 tour", "0 tour", "3 tours".</summary>
        [VariableReplacer(Override = true, Default = "chose")]
        [VariableParametrizedExample("", "1 chose", new object[] { 1 })]
        [VariableParametrizedExample("", "3 choses", new object[] { 3 })]
        [VariableParametrizedExample("tour", "0 tour", new object[] { 0 })]
        [VariableParametrizedExample("œil:yeux", "2 yeux", new object[] { 2 })]
        public static void Things(VariableContext Context, int Number)
        {
            string singular = Context.GetParameter(0, Context.Default);
            if (string.IsNullOrEmpty(singular)) singular = Context.Default;
            string word = IsPlural(Number) ? Context.GetParameter(1, Plural(singular)) : singular;
            Context.Value.Append(Number).Compound(word, " ");
        }

        /// <summary>=number.things#singulier#pluriel=: the words passed as arguments.</summary>
        [VariableReplacer(Override = true)]
        [VariableExample("10 lignes", new object[] { 10, "ligne" })]
        [VariableExample("0 ligne", new object[] { 0, "ligne" })]
        public static void Things(VariableContext Context, int Number, string Singular, string Plural = null)
        {
            Context.Value.Append(Number).Compound(IsPlural(Number) ? (Plural ?? PluralReplacers.Plural(Singular)) : Singular, " ");
        }

        [VariableReplacer(Override = true)]
        [VariableExample("10 lignes", new object[] { 10L, "ligne" })]
        public static void Things(VariableContext Context, long Number, string Singular, string Plural = null)
        {
            Context.Value.Append(Number).Compound(IsPlural(Number) ? (Plural ?? PluralReplacers.Plural(Singular)) : Singular, " ");
        }

        /// <summary>
        /// =number.cardinal.things:portion= gives "zéro portion", "une portion",
        /// "vingt et une portions": the number agrees with the noun's gender
        /// (GRAMMAR/genders.tsv).
        /// </summary>
        [VariableReplacer(new string[] { "cardinal.things" }, Override = true, Capitalization = true)]
        [VariableParametrizedExample("portion", "zéro portion:Zéro portion", new object[] { 0 })]
        [VariableParametrizedExample("portion", "une portion:Une portion", new object[] { 1 })]
        [VariableParametrizedExample("portion", "deux portions:Deux portions", new object[] { 2 })]
        [VariableParametrizedExample("tour restant:tours restants", "deux tours restants:Deux tours restants", new object[] { 2 })]
        public static void CardinalThings(VariableContext Context, int Number)
        {
            CountedWords(Context, Number, false, Context.GetParameter(0, ""), Context.GetParameter(1));
        }

        [VariableReplacer(new string[] { "cardinal.things" }, Override = true, Capitalization = true)]
        public static void CardinalThings(VariableContext Context, long Number)
        {
            CountedWords(Context, Number, false, Context.GetParameter(0, ""), Context.GetParameter(1));
        }

        [VariableReplacer(new string[] { "cardinal.things" }, Override = true, Capitalization = true)]
        [VariableExample("deux portions:Deux portions", new object[] { 2, "portion" })]
        [VariableExample("vingt et une portions:Vingt et une portions", new object[] { 21, "portion" })]
        public static void CardinalThings(VariableContext Context, int Number, string Singular, string Plural = null)
        {
            CountedWords(Context, Number, false, Singular, Plural);
        }

        [VariableReplacer(new string[] { "cardinal.things" }, Override = true, Capitalization = true)]
        public static void CardinalThings(VariableContext Context, long Number, string Singular, string Plural = null)
        {
            CountedWords(Context, Number, false, Singular, Plural);
        }

        /// <summary>=number.cardinal.no.things:portion= gives "aucune portion", "deux portions".</summary>
        [VariableReplacer(new string[] { "cardinal.no.things" }, Override = true, Capitalization = true)]
        [VariableParametrizedExample("portion", "aucune portion:Aucune portion", new object[] { 0 })]
        [VariableParametrizedExample("portion", "deux portions:Deux portions", new object[] { 2 })]
        public static void CardinalNoThings(VariableContext Context, int Number)
        {
            CountedWords(Context, Number, true, Context.GetParameter(0, ""), Context.GetParameter(1));
        }

        [VariableReplacer(new string[] { "cardinal.no.things" }, Override = true, Capitalization = true)]
        public static void CardinalNoThings(VariableContext Context, long Number)
        {
            CountedWords(Context, Number, true, Context.GetParameter(0, ""), Context.GetParameter(1));
        }

        [VariableReplacer(new string[] { "cardinal.no.things" }, Override = true, Capitalization = true)]
        public static void CardinalNoThings(VariableContext Context, int Number, string Singular, string Plural = null)
        {
            CountedWords(Context, Number, true, Singular, Plural);
        }

        [VariableReplacer(new string[] { "cardinal.no.things" }, Override = true, Capitalization = true)]
        public static void CardinalNoThings(VariableContext Context, long Number, string Singular, string Plural = null)
        {
            CountedWords(Context, Number, true, Singular, Plural);
        }

        // The number in words agrees with the noun: "une portion", "aucune portion".
        private static void CountedWords(VariableContext Context, long Number, bool noForZero, string singular, string plural)
        {
            FrenchGender gender;
            string noun = FrenchGrammar.FirstWord(singular ?? "");
            if (noun.Length == 0 || !FrenchGrammarData.Lexicon.TryGetGender(noun, out gender)) gender = FrenchGender.Masculine;
            Context.Value.Append(noForZero ? FrenchNumbers.CardinalNo(Number, gender) : FrenchNumbers.Cardinal(Number, gender));
            Context.Value.Compound(IsPlural(Number) ? (plural ?? Plural(singular)) : singular);
            if (Context.Capitalize) Context.Value.InitUpper();
        }

        // ------------------------------------------------------------------
        // Objects: =object.pluralize=, =object.pluralize:mot=
        // ------------------------------------------------------------------

        /// <summary>
        /// =object.pluralize=: the object's name without article, in the plural.
        /// Accepts withTitles, asIfKnown and direct, like =object.shortsingle=.
        /// </summary>
        [VariableReplacer(new string[] { "pluralize", "plural" }, Override = true, Capitalization = true)]
        [VariableExample("restes fossiles:Restes fossiles", new object[] { "FossilizedRemains" })]
        public static string ForcePlural(VariableContext Context, GameObject Object)
        {
            bool asIfKnown = Context.HasParameter("asIfKnown") || Context.HasParameter("direct");
            string name = GameObjectReplacers.ShortSingle(Context, Object);
            return Object.GetPlurality(asIfKnown) ? name : Plural(name);
        }

        /// <summary>=object.pluralize.word:mot=: the word, in the plural when the object is plural.</summary>
        [VariableReplacer(new string[] { "pluralize.word" }, Override = true)]
        [VariableParametrizedExample("compagnon", "compagnon", new object[] { "Neek" })]
        [VariableParametrizedExample("compagnon", "compagnons", new object[] { "FossilizedRemains" })]
        public static void PluralizeWord(VariableContext Context, GameObject Object)
        {
            string word = Context.GetParameter(0);
            Context.Value.Append(Object.IsPlural ? Plural(word) : word);
            if (Context.Capitalize) Context.Value.InitUpper();
        }

        /// <summary>=object.pluralize#mot=: the word, in the plural when the object is plural.</summary>
        [VariableReplacer(new string[] { "pluralize", "plural", "pluralize.word" }, Override = true, Capitalization = true)]
        [VariableExample("os:Os", new object[] { "FossilizedRemains", "os" })]
        [VariableExample("fromage:Fromage", new object[] { "Neek", "fromage" })]
        public static void ForcePlural(VariableContext Context, GameObject Object, string What)
        {
            Context.Value.Append(Object.IsPlural ? Plural(What) : What);
            if (Context.Capitalize) Context.Value.InitUpper();
        }

        /// <summary>
        /// =word.pluralize= for a text argument: its plural, as in "Arms On Equip
        /// Description With Hands" (=hand.pluralize=). Replaces the game's
        /// StringReplacers.Pluralize, whose key comes from its method name.
        /// </summary>
        [VariableReplacer(Override = true)]
        [VariableExample("pinces", new object[] { "pince" })]
        [VariableExample("haches à main", new object[] { "hache à main" })]
        public static string Pluralize(VariableContext Context, string Root)
        {
            return Plural(Root ?? "");
        }

        /// <summary>=word.pluralize#n=: the plural of the text when n is 2 or more.</summary>
        [VariableReplacer(Override = true)]
        [VariableExample("pince", new object[] { "pince", 1 })]
        [VariableExample("pince", new object[] { "pince", 0 })]
        [VariableExample("pinces", new object[] { "pince", 2 })]
        public static string Pluralize(VariableContext Context, string Root, int N)
        {
            return IsPlural(N) ? Plural(Root ?? "") : Root;
        }

        /// <summary>=part.pluralize=: the body part's name in the plural.</summary>
        [VariableReplacer(new string[] { "pluralize", "plural" }, Override = true, Capitalization = true)]
        public static string ForcePlural(VariableContext Context, BodyPart Part)
        {
            string text = Part.Plural ? Part.Name : Plural(Part.Name);
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        /// <summary>
        /// =list.pluralize:chose= for a list of values: by the number of values, as
        /// =number.pluralize=.
        /// </summary>
        [VariableReplacer(Override = true)]
        [VariableParametrizedExample("chose", "choses", new object[] { "1;;2" })]
        [VariableParametrizedExample("chose", "chose", new object[] { "1" })]
        public static string Pluralize(VariableContext Context, IReadOnlyList<object> List)
        {
            return NumberAndWord(Context, List.Count);
        }

        /// <summary>
        /// =list.pluralize:était:étaient=: the first word for one singular object, the
        /// second (or the plural of the first) otherwise.
        /// </summary>
        [VariableReplacer(Override = true)]
        public static string Pluralize(VariableContext Context, IReadOnlyList<GameObject> List)
        {
            if (List.Count == 1 && !List[0].IsPlural) return Context.Parameters[0];
            if (Context.Parameters.Count <= 1) return Plural(Context.Parameters[0]);
            return Context.Parameters[1];
        }
    }
}
