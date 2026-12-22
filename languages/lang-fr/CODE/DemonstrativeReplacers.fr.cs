using XRL.World;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// "This" and "that" in French: =object.this=, =object.that=, =object.this.them=.
    ///
    /// The English word stands alone or before a noun, whatever the noun. In French the
    /// word before a noun agrees with it, and the noun is not the name of the object
    /// ("cette arme" for a dagger). The token takes that noun as its parameter:
    ///
    ///   =object.this:artefact= artefact          cet artefact
    ///   =subject.this:category= =subject.descriptiveCategory:matchPlurality=
    ///                                            cette arme, ces objets
    ///   =pronouns.this:personTerm= =pronouns.personTerm=
    ///                                            cet homme, cette femme
    ///   =object.this=                            cet objet, ces objets
    ///
    /// Without a parameter, it is a whole phrase. The number is the object's, as in the
    /// game. French uses the same word for "this" and "that".
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class DemonstrativeReplacers
    {
        private const string DefaultNoun = "objet";

        // Parameters of the game's own tokens, which are not a noun.
        private static bool IsFlag(string parameter)
        {
            return parameter == "asIfKnown" || parameter == "pluralStack" || parameter == "includeAdjunctNoun" || parameter == "single";
        }

        [VariableReplacer(new string[] { "this", "indicativeProximal", "that", "indicativeDistal" }, Override = true, Capitalization = true)]
        [VariableExample("cet objet:Cet objet", new object[] { "Chem Cell" })]
        [VariableExample("ces objets:Ces objets", new object[] { "FossilizedRemains" })]
        [VariableParametrizedExample("arme", "cette:Cette", new object[] { "Chem Cell" })]
        [VariableParametrizedExample("arme", "ces:Ces", new object[] { "FossilizedRemains" })]
        [VariableParametrizedExample("artefact", "cet:Cet", new object[] { "Chem Cell" })]
        [VariableParametrizedExample("personTerm", "cette:Cette", new object[] { "Iseppa" })]
        public static string Demonstrative(VariableContext Context, GameObject Object)
        {
            string noun = null;
            foreach (string parameter in Context.Parameters)
            {
                if (noun == null && !IsFlag(parameter)) noun = parameter;
            }
            bool alone = string.IsNullOrEmpty(noun);
            if (alone) noun = DefaultNoun;
            else if (noun == "category") noun = Object.GetDescriptiveCategory();
            else if (noun == "personTerm") noun = Object.GetPronounProvider(AllowSecondPerson: false).PersonTerm;

            bool plural = Object.GetPlurality(Context.HasParameter("asIfKnown")) && !Context.HasParameter("includeAdjunctNoun")
                || Object.Count > 1 && Context.HasParameter("pluralStack");
            string text = FrenchGrammar.Demonstrative(noun, plural, FrenchGrammarData.Lexicon);
            if (alone) text += " " + (plural ? FrenchInflection.PluralOfPhrase(noun, FrenchGrammarData.Lexicon) : noun);
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        /// <summary>
        /// A thing is "cet objet", a person keeps the pronoun. The game uses it before
        /// =object.nounIfBareIndicative:device=, which is empty for a person: then the
        /// token takes the same noun, "=object.this.them:appareil= =object.nounIfBareIndicative:appareil=".
        /// </summary>
        [VariableReplacer(new string[] { "this.they", "indicativeProximalSubjective", "that.they", "indicativeDistalSubjective" }, Override = true, Capitalization = true)]
        [VariableExample("elle:Elle", new object[] { "Iseppa" })]
        [VariableExample("cet objet:Cet objet", new object[] { "Chem Cell" })]
        public static string DemonstrativeSubjective(VariableContext Context, GameObject Object)
        {
            IPronounProvider pronouns = Object.GetPronounProvider(Context.HasParameter("asIfKnown"));
            if (pronouns.UseBareIndicative) return Demonstrative(Context, Object);
            return Context.Capitalize ? pronouns.CapitalizedSubjective : pronouns.Subjective;
        }

        [VariableReplacer(new string[] { "this.them", "indicativeProximalObjective", "that.them", "indicativeDistalObjective" }, Override = true, Capitalization = true)]
        [VariableExample("cet objet:Cet objet", new object[] { "Chem Cell" })]
        [VariableParametrizedExample("appareil", "cet:Cet", new object[] { "Chem Cell" })]
        public static string DemonstrativeObjective(VariableContext Context, GameObject Object)
        {
            IPronounProvider pronouns = Object.GetPronounProvider(Context.HasParameter("asIfKnown"));
            if (pronouns.UseBareIndicative) return Demonstrative(Context, Object);
            return Context.Capitalize ? pronouns.CapitalizedObjective : pronouns.Objective;
        }

        /// <summary>
        /// "One of those", "pair of those": "un objet de ce genre", "une paire de ce
        /// genre", with its article. The game writes it in code, for an artifact whose
        /// kind the player begins to recognise.
        /// </summary>
        [VariableReplacer(new string[] { "one.of.those" }, Override = true, Capitalization = true)]
        [VariableExample("un objet de ce genre:Un objet de ce genre", new object[] { "Turbow" })]
        [VariableExample("une paire de ce genre:Une paire de ce genre", new object[] { "Leather Gloves" })]
        public static string OneOfThose(VariableContext Context, GameObject Object)
        {
            string noun;
            bool post;
            Object.GetAdjunctNoun(out noun, out post, AsIfKnown: true);
            if (string.IsNullOrEmpty(noun) || post) noun = Object.IsPlural ? "ensemble" : DefaultNoun;
            FrenchGender gender;
            if (!FrenchGrammarData.Lexicon.TryGetGender(FrenchGrammar.FirstWord(noun), out gender)) gender = FrenchGender.Masculine;
            string text = FrenchGrammar.IndefiniteArticle(gender, false) + noun + " de ce genre";
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }
    }
}
