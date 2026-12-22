using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using XRL.World;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The parts of an object's displayed name. The game fills it (GetDisplayNameEvent):
    /// the name, what its parts and effects add to it ("wet", "[swimming]"), and the
    /// colour. <see cref="TranslatorFrench.CreateDescriptionBuilder"/> gives it to the
    /// game, which asks each language for its own.
    ///
    /// The parts are kept as the game gives them, with their English place, since the
    /// game's code reads and replaces them. Only the final text is French: word order and
    /// agreement (<see cref="FrenchNames"/>), adjectives and titles written in the code
    /// (GRAMMAR/english-name-parts.tsv) and tags (route "NameTag" of ROUTES/rules.tsv).
    /// </summary>
    public sealed class FrenchDescriptionBuilder : DescriptionBuilder
    {
        private readonly List<string> honorifics = new List<string>();

        public override void AddHonorific(string Honorific, int OrderAdjust = 0)
        {
            if (!BaseOnly) honorifics.Add(Honorific);
            base.AddHonorific(Honorific, OrderAdjust);
        }

        // The game joins titles and "with" clauses into one part: they are translated
        // before that.
        public override void AddTitle(string Title, int OrderAdjust = 0)
        {
            base.AddTitle(FrenchPart(Title), OrderAdjust);
        }

        public override void AddWithClause(string Clause, int OrderAdjust = 0)
        {
            base.AddWithClause(FrenchPart(Clause), OrderAdjust);
        }

        private static string FrenchPart(string part)
        {
            return FrenchRoutes.Active ? FrenchNames.TranslatePart(part, FrenchGrammarData.Lexicon) : part;
        }

        public override void Clear()
        {
            honorifics.Clear();
            base.Clear();
        }

        protected override string ToStringCountMany()
        {
            if (!FrenchRoutes.Active) return base.ToStringCountMany();

            List<string> keys = new List<string>(Keys);
            keys.Sort(descOrderComparison);
            List<FrenchNames.Part> parts = new List<FrenchNames.Part>(keys.Count);
            FrenchGender gender = FrenchGender.Masculine;
            bool plural = false, known = false;
            foreach (string key in keys)
            {
                int order = this[key];
                string text = key;
                if (FrenchNames.IsAdjective(order))
                {
                    text = FrenchPart(key);
                    if (!known) FrenchGrammarData.AgreementOf(Object, PrimaryBase, out gender, out plural);
                    known = true;
                }
                else if (order > ORDER_CLAUSE)
                {
                    text = FrenchRoutes.TranslateNameTag(key);
                    if (!ReferenceEquals(text, key))
                    {
                        if (!known) FrenchGrammarData.AgreementOf(Object, PrimaryBase, out gender, out plural);
                        known = true;
                        text = FrenchInflection.AgreePhrase(text, gender, plural, FrenchGrammarData.Lexicon);
                    }
                }
                if (order > 0) text = FrenchNames.ContractClause(text, FrenchGrammarData.Lexicon);
                if (text.Length > 0) parts.Add(new FrenchNames.Part(text, order, honorifics.Contains(key)));
            }
            return FrenchNames.Compose(parts, Color, gender, plural, FrenchGrammarData.Lexicon);
        }

        /// <summary>
        /// The game keeps its GetDisplayNameEvent objects, each with its builder. Those
        /// created before French became the language have the English one: replace it.
        /// </summary>
        public static void ReplaceKeptBuilders()
        {
            FieldInfo pool = AccessTools.Field(typeof(PooledEvent<GetDisplayNameEvent>), "Pool");
            List<GetDisplayNameEvent> kept = pool == null ? null : pool.GetValue(null) as List<GetDisplayNameEvent>;
            if (kept == null) return;
            foreach (GetDisplayNameEvent item in kept)
            {
                // A builder in use belongs to a name being built.
                if (item != null && !(item.DB is FrenchDescriptionBuilder) && item.DB.Count == 0) item.DB = new FrenchDescriptionBuilder();
            }
        }
    }
}
