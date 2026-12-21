using XRL.World;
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
}
