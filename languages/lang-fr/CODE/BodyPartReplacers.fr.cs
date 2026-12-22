using XRL;
using XRL.Language;
using XRL.World;
using XRL.World.Anatomy;
using XRL.World.Parts.Skill;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The names that tokens read from the game's English data rather than from a table:
    /// body parts (=part.name=, =part.a.name=, =limb.type.name=) and skills
    /// (=skill.name=).
    ///
    /// Body parts are translated by GRAMMAR/body-parts.tsv, as on the equipment screen.
    /// The positioned names (=part.ordinalName=, =part.cardinal=) need nothing here:
    /// the game's methods that build them are patched (RoutePatches).
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class BodyPartReplacers
    {
        private static string French(string name)
        {
            return FrenchRoutes.TranslateBodyPart(name);
        }

        private static void Append(VariableContext Context, string name)
        {
            // The game lowers the first letter when the token has none in capital.
            Context.Value.Append(French(name));
            if (Context.Capitalize) Context.Value.InitUpper();
            else Context.Value.InitLower();
        }

        // ------------------------------------------------------------------
        // Names
        // ------------------------------------------------------------------

        [VariableReplacer(new string[] { "name" }, Override = true, Capitalization = true)]
        public static void PartName(VariableContext Context, BodyPart Part)
        {
            Append(Context, Part.Name);
        }

        [VariableReplacer(new string[] { "name" }, Override = true, Capitalization = true)]
        public static void PartTypeName(VariableContext Context, BodyPartType PartType)
        {
            Append(Context, PartType.Name);
        }

        /// <summary>=type.type=: the type of a slot, "Main" or "main".</summary>
        [VariableReplacer(new string[] { "type" }, Override = true, Capitalization = true)]
        public static void PartType(VariableContext Context, BodyPartType Type)
        {
            Append(Context, Type.Type);
        }

        [VariableReplacer(new string[] { "type.name" }, Override = true, Capitalization = true)]
        public static void TypeName(VariableContext Context, BodyPart Part)
        {
            Append(Context, Part.TypeModel().Name);
        }

        [VariableReplacer(new string[] { "variant.type.name" }, Override = true, Capitalization = true)]
        public static void VariantTypeName(VariableContext Context, BodyPart Part)
        {
            Append(Context, Part.VariantTypeModel().Name);
        }

        /// <summary>=value|bodypart=: a body part that the game gives as a word ("Hands").</summary>
        [VariablePostProcessor(new string[] { "bodypart" })]
        public static void BodyPartWord(VariableContext Context)
        {
            if (Context.Value.Length > 0) Context.Value.Rebase(French(Context.Value.ToString()));
        }

        /// <summary>=part.a.name=: "un bras", "des mains".</summary>
        [VariableReplacer(new string[] { "a.name" }, Override = true, Capitalization = true)]
        public static string WithIndefiniteArticle(VariableContext Context, BodyPart Part)
        {
            string name = French(Part.Name).ToLowerInvariant();
            string text = FrenchGrammar.IndefiniteArticle(GenderOf(Part), Part.Plural) + name;
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        /// <summary>=part.pluralize=: the name in the plural.</summary>
        [VariableReplacer(new string[] { "pluralize", "plural" }, Override = true, Capitalization = true)]
        public static string Plural(VariableContext Context, BodyPart Part)
        {
            string text = French(Part.Name);
            if (!Part.Plural) text = FrenchInflection.PluralOfPhrase(text, FrenchGrammarData.Lexicon);
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        /// <summary>
        /// =part.countable.name#n=: the name as it follows a number: "bras gauches",
        /// "ensembles de mains" for a part that is already plural.
        /// </summary>
        [VariableReplacer(new string[] { "countable.name" }, Override = true)]
        public static string CountableName(VariableContext Context, BodyPart Part, int Number = 1)
        {
            bool plural = Context.HasParameter("plural") || FrenchInflection.IsPluralCount(Number);
            string name = French(Part.Name);
            if (Part.Plural) return (plural ? "ensembles " : "ensemble ") + FrenchGrammar.De(name, FrenchGrammarData.Lexicon);
            return plural ? FrenchInflection.PluralOfPhrase(name, FrenchGrammarData.Lexicon) : name;
        }

        // ------------------------------------------------------------------
        // Agreement
        // ------------------------------------------------------------------

        internal static FrenchGender GenderOf(BodyPart part)
        {
            return FrenchGrammar.GenderOfPhrase(French(part.Name), FrenchGrammarData.Lexicon);
        }

        /// <summary>=limb.agree:tranché=: "tranché", "tranchée", "tranchés" for a part of the body.</summary>
        [VariableReplacer(new string[] { "agree" }, Capitalization = true)]
        public static string Agree(VariableContext Context, BodyPart Part)
        {
            string agreed = FrenchInflection.AgreePhrase(Context.GetParameter(0, ""), GenderOf(Part), Part.Plural, FrenchGrammarData.Lexicon);
            return Context.Capitalize ? FrenchGrammar.Capitalize(agreed) : agreed;
        }

        /// <summary>=part.is=: "est" or "sont". The game's tables use this token but the game has none for a body part.</summary>
        [VariableReplacer(new string[] { "is" })]
        public static string Is(VariableContext Context, BodyPart Part)
        {
            return FrenchGrammarData.Conjugate("être", Part.Plural ? FrenchPerson.ThirdPlural : FrenchPerson.ThirdSingular);
        }

        /// <summary>
        /// =subject.its#part= =part.ordinalName=: the possessive that agrees with a body
        /// part: "sa main gauche", "son oreille", "ses pieds", "votre bras".
        /// </summary>
        [VariableReplacer(new string[] { "possessive", "their", "its", "possessiveAdjective" }, Capitalization = true)]
        public static string Possessive(VariableContext Context, GameObject Object, BodyPart Part)
        {
            string text = FrenchGrammar.PossessiveDeterminer(FrenchGrammarData.PersonOf(Object), GenderOf(Part), Part.Plural,
                FrenchGrammar.Elides(French(Part.Name), FrenchGrammarData.Lexicon)).TrimEnd();
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        // ------------------------------------------------------------------
        // Skills
        // ------------------------------------------------------------------

        /// <summary>
        /// =skill.name= for a skill or power that an effect teaches. The game gives the
        /// English key of its data; the skill screen, the name of the table.
        /// </summary>
        [VariableReplacer(new string[] { "name" }, Override = true)]
        public static string SkillName(VariableContext Context, BaseSkill Skill)
        {
            IBaseSkillEntry entry = Skill.Entry;
            return entry == null ? Skill.DisplayName : entry.GetDisplayName();
        }
    }
}
