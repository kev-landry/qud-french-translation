using XRL;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Text tokens that only exist, or behave differently, when French is the active
    /// language. The game registers this class for Lang="fr" only.
    ///
    /// Articles and names are not redefined here: the native tokens (=object.the.name=,
    /// =object.t=, =object.a.name=, …) call the French language provider and keep all
    /// their parameters (withTitles, long, single, asIfKnown, …).
    ///
    /// The examples are run in game by the "testlangreplacers" wish.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class VariableReplacers
    {
        /// <summary>
        /// Puts "de" before the noun phrase produced by a token, with the contraction:
        /// =object.the.name|de= gives "du fouilleur", "de la hache", "de l’automate",
        /// "des fouilleurs", "d’Agolgot". It takes the place of a partitive article:
        /// "du sable" gives "de sable".
        /// Apply it to a token that produces the whole phrase, not to a bare article
        /// (=object.the=), and capitalise afterwards if needed (|de|capitalize).
        /// A value that the game wrote in the English possessive before handing it over
        /// (=creaturePossessive=, "fouilleur's") gives the name back: "de fouilleur".
        /// </summary>
        [VariablePostProcessor(new string[] { "de" })]
        [VariablePostProcessorExample("le fouilleur", "du fouilleur", new object[] { })]
        [VariablePostProcessorExample("les fouilleurs", "des fouilleurs", new object[] { })]
        [VariablePostProcessorExample("la hache à main", "de la hache à main", new object[] { })]
        [VariablePostProcessorExample("l\u2019automate", "de l\u2019automate", new object[] { })]
        [VariablePostProcessorExample("le hibou", "du hibou", new object[] { })]
        [VariablePostProcessorExample("{{r|le qudzu}}", "{{r|du qudzu}}", new object[] { })]
        [VariablePostProcessorExample("Mehmet", "de Mehmet", new object[] { })]
        [VariablePostProcessorExample("{{agolgot|Agolgot}}", "d\u2019{{agolgot|Agolgot}}", new object[] { })]
        [VariablePostProcessorExample("des fouilleurs", "de fouilleurs", new object[] { })]
        [VariablePostProcessorExample("du sable", "de sable", new object[] { })]
        [VariablePostProcessorExample("de l\u2019armure en cuir", "d\u2019armure en cuir", new object[] { })]
        [VariablePostProcessorExample("fouilleur's", "de fouilleur", new object[] { })]
        public static void De(VariableContext Context)
        {
            if (Context.Value.Length == 0) return;
            Context.Value.Rebase(FrenchGrammar.De(FrenchGrammar.OwnerOf(Context.Value.ToString()), FrenchGrammarData.Lexicon));
        }

        /// <summary>
        /// Puts "à" before the noun phrase produced by a token, with the contraction:
        /// =object.the.name|au= gives "au fouilleur", "à la hache", "à l’automate",
        /// "aux fouilleurs", "à Mehmet". Same usage notes as |de.
        /// </summary>
        [VariablePostProcessor(new string[] { "au" })]
        [VariablePostProcessorExample("le fouilleur", "au fouilleur", new object[] { })]
        [VariablePostProcessorExample("les fouilleurs", "aux fouilleurs", new object[] { })]
        [VariablePostProcessorExample("la hache à main", "à la hache à main", new object[] { })]
        [VariablePostProcessorExample("l\u2019automate", "à l\u2019automate", new object[] { })]
        [VariablePostProcessorExample("Mehmet", "à Mehmet", new object[] { })]
        public static void Au(VariableContext Context)
        {
            if (Context.Value.Length == 0) return;
            Context.Value.Rebase(FrenchGrammar.A(FrenchGrammar.OwnerOf(Context.Value.ToString())));
        }

        /// <summary>
        /// Puts the definite article before a singular noun that a token produces
        /// without one: =dir.direction.expanded|le= gives "le nord", "l’ouest". The
        /// gender is read from GRAMMAR/genders.tsv (masculine when the noun is not
        /// listed). Follow it with |de or |au for the contraction:
        /// =dir.direction.expanded|le|au= gives "au nord", "à l’ouest".
        /// Do not apply it to the name of a game object: =object.the.name= already
        /// has its article, with the gender of the object.
        /// </summary>
        [VariablePostProcessor(new string[] { "le" })]
        [VariablePostProcessorExample("nord", "le nord", new object[] { })]
        [VariablePostProcessorExample("ouest", "l\u2019ouest", new object[] { })]
        [VariablePostProcessorExample("sud-est", "le sud-est", new object[] { })]
        [VariablePostProcessorExample("{{r|est}}", "l\u2019{{r|est}}", new object[] { })]
        public static void Le(VariableContext Context)
        {
            if (Context.Value.Length == 0) return;
            Context.Value.Rebase(FrenchGrammar.Le(Context.Value.ToString(), FrenchGrammarData.Lexicon));
        }

        /// <summary>
        /// =EskhindRoadDirection=: the game keeps the direction of the hollow tree of Bey Lah
        /// by its English name ("north"), and shows it as it is.
        /// </summary>
        [VariableReplacer(new string[] { "EskhindRoadDirection" }, Override = true)]
        public static string EskhindRoadDirection(VariableContext Context)
        {
            string direction = The.Game == null ? null : The.Game.GetStringGameState("EskhindRoadDirection");
            return FrenchRoutes.TranslateWord("road-direction", direction ?? "");
        }

        /// <summary>
        /// =effect.being.effected=: what the second head of a two-headed creature shakes off.
        /// The game writes "being " before the name of the effect ("shake off being
        /// confused"), "the effect" or "a mental state" when the effect has none. In French
        /// the name follows « l’effet », whatever its form: « chasser l’effet confus ».
        /// </summary>
        [VariableReplacer(new string[] { "being.effected" }, Override = true)]
        public static void BeingEffected(VariableContext Context, XRL.World.Effect fx, bool Definite = true)
        {
            string state = fx == null ? null : fx.GetStateDescription();
            if (string.IsNullOrEmpty(state)) Context.Value.Append(Definite ? "l\u2019effet" : "un état mental");
            else Context.Value.Append("l\u2019effet ").Append(state);
        }

        /// <summary>
        /// Replaces the native |spaceAfter, which the game uses to join an article and a
        /// name ("=article|spaceAfter==name="): no space after an apostrophe, so that an
        /// elided article gives "l’automate". Otherwise identical: no space after a
        /// hyphen, after white space or after an empty value.
        /// </summary>
        [VariablePostProcessor(new string[] { "spaceAfter" }, Override = true)]
        [VariablePostProcessorExample("la", "la ", new object[] { })]
        [VariablePostProcessorExample("la ", "la ", new object[] { })]
        [VariablePostProcessorExample("l\u2019", "l\u2019", new object[] { })]
        [VariablePostProcessorExample("l'", "l'", new object[] { })]
        [VariablePostProcessorExample("{{r|l\u2019}}", "{{r|l\u2019}}", new object[] { })]
        [VariablePostProcessorExample("demi-", "demi-", new object[] { })]
        [VariablePostProcessorExample("", "", new object[] { })]
        public static void SpaceAfter(VariableContext Context)
        {
            // Markup that closes the value is looked through.
            int end = Context.Value.Length;
            while (end >= 2 && Context.Value[end - 1] == '}' && Context.Value[end - 2] == '}') end -= 2;
            if (end != 0 && FrenchGrammar.NeedsSpaceAfter(Context.Value[end - 1]))
                Context.Value.Append(' ');
        }
    }
}
