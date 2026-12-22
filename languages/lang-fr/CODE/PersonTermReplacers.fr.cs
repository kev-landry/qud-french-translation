using XRL.World;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The words that name or address a person according to their pronouns:
    /// =player.formalAddressTerm= gives "ami", "amie" or "amis" (Genders.fr.xml,
    /// PronounSets.fr.xml).
    ///
    /// The game reads them from the pronoun set in use. For the player that is the
    /// "you" set, whose words are the same for everyone: "friend" needs no gender in
    /// English. In French it does, so these tokens read the player's own pronouns.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class PersonTermReplacers
    {
        private static IPronounProvider PronounsOf(GameObject person)
        {
            return person.GetPronounProvider(AllowSecondPerson: false);
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        [VariableExample("femme:Femme", new object[] { "Iseppa" })]
        [VariableExample("homme:Homme", new object[] { "Barathrum" })]
        [VariableExample("gens:Gens", new object[] { "FossilizedRemains" })]
        public static string PersonTerm(VariableContext Context, GameObject Object)
        {
            if (Object == null) return null;
            IPronounProvider pronouns = PronounsOf(Object);
            return Context.Capitalize ? pronouns.CapitalizedPersonTerm : pronouns.PersonTerm;
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        [VariableExample("fille:Fille", new object[] { "Iseppa" })]
        [VariableExample("garçon:Garçon", new object[] { "Barathrum" })]
        [VariableExample("enfants:Enfants", new object[] { "FossilizedRemains" })]
        public static string ImmaturePersonTerm(VariableContext Context, GameObject Object)
        {
            if (Object == null) return null;
            IPronounProvider pronouns = PronounsOf(Object);
            return Context.Capitalize ? pronouns.CapitalizedImmaturePersonTerm : pronouns.ImmaturePersonTerm;
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        [VariableExample("amie:Amie", new object[] { "Iseppa" })]
        [VariableExample("ami:Ami", new object[] { "Barathrum" })]
        [VariableExample("amis:Amis", new object[] { "FossilizedRemains" })]
        public static string FormalAddressTerm(VariableContext Context, GameObject Object)
        {
            if (Object == null) return null;
            IPronounProvider pronouns = PronounsOf(Object);
            return Context.Capitalize ? pronouns.CapitalizedFormalAddressTerm : pronouns.FormalAddressTerm;
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        [VariableExample("fille:Fille", new object[] { "Iseppa" })]
        [VariableExample("fils:Fils", new object[] { "Barathrum" })]
        [VariableExample("enfants:Enfants", new object[] { "FossilizedRemains" })]
        public static string OffspringTerm(VariableContext Context, GameObject Object)
        {
            if (Object == null) return null;
            IPronounProvider pronouns = PronounsOf(Object);
            return Context.Capitalize ? pronouns.CapitalizedOffspringTerm : pronouns.OffspringTerm;
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        [VariableExample("sœur:Sœur", new object[] { "Iseppa" })]
        [VariableExample("frère:Frère", new object[] { "Barathrum" })]
        public static string SiblingTerm(VariableContext Context, GameObject Object)
        {
            if (Object == null) return null;
            IPronounProvider pronouns = PronounsOf(Object);
            return Context.Capitalize ? pronouns.CapitalizedSiblingTerm : pronouns.SiblingTerm;
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        [VariableExample("mère:Mère", new object[] { "Iseppa" })]
        [VariableExample("père:Père", new object[] { "Barathrum" })]
        public static string ParentTerm(VariableContext Context, GameObject Object)
        {
            if (Object == null) return null;
            IPronounProvider pronouns = PronounsOf(Object);
            return Context.Capitalize ? pronouns.CapitalizedParentTerm : pronouns.ParentTerm;
        }

        // The species of a creature is an English word that the game also compares ("human",
        // "dromad"): only what is displayed is translated (map "species" of ROUTES/maps.tsv).
        private static string FrenchSpecies(VariableContext context, GameObject creature, string species)
        {
            string french = FrenchRoutes.TranslateWord("species", species ?? "creature");
            // Said of a person, "humain" agrees with them; the other species are nouns.
            if (species == "human")
                french = FrenchInflection.AgreeWord(french, FrenchGrammarData.GenderOfPronouns(PronounsOf(creature)), false, FrenchGrammarData.Lexicon);
            return context.Capitalize ? FrenchGrammar.Capitalize(french) : french;
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        public static string Species(VariableContext Context, GameObject Object)
        {
            return Object == null ? null : FrenchSpecies(Context, Object, Object.GetSpecies());
        }

        [VariableReplacer(Override = true, Capitalization = true)]
        public static string ApparentSpecies(VariableContext Context, GameObject Object)
        {
            return Object == null ? null : FrenchSpecies(Context, Object, Object.GetApparentSpecies());
        }
    }
}
