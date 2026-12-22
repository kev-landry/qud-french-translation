using System.Collections.Generic;
using XRL.Language;
using XRL.World;
using XRL.World.Text;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The verb tokens in French. Each method takes the place of the game's token
    /// with the same key and argument types (GameObjectReplacers,
    /// GenderedNounReplacers): the game matches an override on both.
    ///
    /// The verb parameter is a French verb phrase in the infinitive, which the token
    /// conjugates for its subject (see FrenchVerbs and docs/french-tokens.md):
    ///
    ///   =subject.Does:vous manquer=     Le fouilleur vous manque / Vous vous manquez
    ///   =subject.verb:se glisser=       se glisse / vous glissez / se glissent
    ///   =subject.it.does:ne pas pouvoir= il ne peut pas
    ///
    /// An English verb, which the game passes from its code and older translations
    /// still contain, is translated through GRAMMAR/english-verbs.tsv. The player is
    /// "vous"; a plural object takes the third person plural.
    ///
    /// The past tense keys ("did", "didly") are the same tokens in the game and stay
    /// so here: French tables write the past tense in full.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class VerbReplacers
    {
        private const string DefaultVerb = "faire";

        // ------------------------------------------------------------------
        // The verb alone
        // ------------------------------------------------------------------

        /// <summary>=object.verb:glisser=: the verb conjugated for the object.</summary>
        [VariableReplacer(Override = true, Default = DefaultVerb)]
        [VariableParametrizedExample("glisser", "glisse", new object[] { "Iseppa" })]
        [VariableParametrizedExample("se glisser:afterpronoun", "se glisse", new object[] { "Iseppa" })]
        [VariableParametrizedExample("miss", "manque", new object[] { "Iseppa" })]
        [VariableParametrizedExample("se décomposer", "se décomposent", new object[] { "FossilizedRemains" })]
        public static string Verb(VariableContext Context, GameObject Object)
        {
            string verb = Context.Parameters.Count >= 1 ? Context.Parameters[0] : Context.Default;
            return FrenchGrammarData.Conjugate(verb, FrenchGrammarData.PersonOf(Object));
        }

        /// <summary>=object.verb#verb=: the verb passed as an argument.</summary>
        [VariableReplacer(Override = true, Default = DefaultVerb)]
        [VariableExample("arrive", new object[] { "Neek", "arriver" })]
        public static string Verb(VariableContext Context, GameObject Object, string Verb)
        {
            return FrenchGrammarData.Conjugate(Verb, FrenchGrammarData.PersonOf(Object));
        }

        /// <summary>=object.verb#noun=: the name of a gendered noun used as the verb.</summary>
        [VariableReplacer(Override = true, Default = DefaultVerb)]
        public static string Verb(VariableContext Context, GameObject Object, GenderedNoun Verb)
        {
            return FrenchGrammarData.Conjugate(Verb.Name, FrenchGrammarData.PersonOf(Object));
        }

        /// <summary>=noun.verb:glisser= for a noun given with its pronoun set.</summary>
        [VariableReplacer(Override = true, Default = DefaultVerb)]
        [VariableParametrizedExample("siffler", "siffle", new object[] { "sleepy bear:female" })]
        [VariableParametrizedExample("se décomposer", "se décomposent", new object[] { "remains:plural" })]
        public static string Verb(VariableContext Context, GenderedNoun Object)
        {
            string verb = Context.Parameters.Count >= 1 ? Context.Parameters[0] : Context.Default;
            return FrenchGrammarData.Conjugate(verb, FrenchGrammarData.PersonOf(Object.Pronouns));
        }

        /// <summary>
        /// =list.verb:glisser=: the verb for a list of objects: as for the object when
        /// there is one, else in the third person plural.
        /// </summary>
        [VariableReplacer(Override = true, Default = DefaultVerb)]
        [VariableParametrizedExample("étudier", "étudient", new object[] { "Iseppa;;Barathrum" })]
        [VariableParametrizedExample("étudier", "étudie", new object[] { "Iseppa" })]
        public static string Verb(VariableContext Context, IReadOnlyList<GameObject> Objects)
        {
            if (Objects.Count == 1) return Verb(Context, Objects[0]);
            string verb = Context.Parameters.Count >= 1 ? Context.Parameters[0] : Context.Default;
            return FrenchGrammarData.Conjugate(verb, FrenchPerson.ThirdPlural);
        }

        /// <summary>=verb:glisser=: the verb for the first argument of the text.</summary>
        [VariableReplacer(Override = true)]
        public static string Verb(VariableContext Context)
        {
            var arguments = Context.Invocation.Arguments;
            if (arguments != null && arguments.Count > 0)
            {
                GameObject gameObject = arguments[0] as GameObject;
                if (gameObject != null) return Verb(Context, gameObject);
                if (arguments[0] is GenderedNoun) return Verb(Context, (GenderedNoun)arguments[0]);
            }
            return Verb(Context, new GenderedNoun("rien"));
        }

        /// <summary>
        /// =object.ternaryVerb#test:gagner:perdre=: the first verb when the argument is
        /// true, the second otherwise.
        /// </summary>
        [VariableReplacer(Override = true, Default = DefaultVerb)]
        [VariableParametrizedExample("gagner:perdre", "gagne", new object[] { "Neek", true })]
        [VariableParametrizedExample("gagner:perdre:afterpronoun", "perd", new object[] { "Neek", false })]
        public static string TernaryVerb(VariableContext Context, GameObject Object, bool Value)
        {
            string verb = Context.GetParameter(Value ? 0 : 1);
            if (string.IsNullOrEmpty(verb) || verb == "afterpronoun") verb = Context.Default;
            return FrenchGrammarData.Conjugate(verb, FrenchGrammarData.PersonOf(Object));
        }

        // ------------------------------------------------------------------
        // Subject and verb
        // ------------------------------------------------------------------

        /// <summary>
        /// =object.Does:verbe=: the object's name with its article, then the verb:
        /// "Le fouilleur glisse", "Vous glissez". Accepts the game's parameters: an
        /// adverb ("adverb:déjà"), single, long, withTitles, includeAdjunctNoun,
        /// asIfKnown, notAsPossessed, withIndefiniteArticle.
        /// </summary>
        [VariableReplacer(new string[] { "does", "did" }, Override = true, Default = DefaultVerb, Capitalization = true)]
        [VariableParametrizedExample("siffler", "Iseppa siffle", new object[] { "Iseppa" })]
        [VariableParametrizedExample("siffler", "vous sifflez:Vous sifflez", new object[] { "Player" })]
        [VariableParametrizedExample("vous manquer", "Iseppa vous manque", new object[] { "Iseppa" })]
        [VariableParametrizedExample("avoir:adverb:déjà", "Neek a déjà", new object[] { "Neek" })]
        [VariableParametrizedExample("have:adverb:already", "Neek a déjà", new object[] { "Neek" })]
        [VariableParametrizedExample("se décomposer", "les restes fossiles se décomposent:Les restes fossiles se décomposent", new object[] { "FossilizedRemains" })]
        public static string Does(VariableContext Context, GameObject Object)
        {
            string verb = Context.Parameters.Count >= 1 ? Context.Parameters[0] : Context.Default;
            string adverb = null;
            for (int i = 1; i < Context.Parameters.Count; i++)
            {
                if (Context.Parameters[i] != "adverb") continue;
                if (i + 1 < Context.Parameters.Count) adverb = Context.Parameters[i + 1];
                else MetricsManager.LogWarning("GameObject.does replacer: parameter \"adverb\" is missing a following adverb string parameter");
                break;
            }
            return SubjectAndVerb(Context, Object, verb, adverb, Context.HasParameter("withIndefiniteArticle"));
        }

        /// <summary>=object.Does#verb=: the verb passed as an argument.</summary>
        [VariableReplacer(new string[] { "does", "did" }, Override = true, Capitalization = true)]
        [VariableExample("Iseppa siffle", new object[] { "Iseppa", "siffler" })]
        public static string Does(VariableContext Context, GameObject Object, string Verb)
        {
            return SubjectAndVerb(Context, Object, Verb, null, false);
        }

        /// <summary>=noun.Does:verbe= for a noun given with its pronoun set.</summary>
        [VariableReplacer(new string[] { "does", "did" }, Override = true, Default = DefaultVerb, Capitalization = true)]
        [VariableParametrizedExample("siffler", "l’ourse endormie siffle:L’ourse endormie siffle", new object[] { "ourse endormie:female" })]
        [VariableParametrizedExample("se décomposer", "les restes se décomposent:Les restes se décomposent", new object[] { "restes:plural" })]
        public static string Does(VariableContext Context, GenderedNoun Object)
        {
            string verb = Context.Parameters.Count >= 1 ? Context.Parameters[0] : Context.Default;
            string name = NounWithArticle(Object);
            if (Context.Capitalize) name = FrenchGrammar.Capitalize(name);
            return name + " " + FrenchGrammarData.Conjugate(verb, FrenchGrammarData.PersonOf(Object.Pronouns));
        }

        /// <summary>
        /// =object.Doesly:adverbe:verbe=: same as =object.Does:verbe:adverb:adverbe=.
        /// The adverb comes after the verb: "Le fouilleur clique simplement".
        /// </summary>
        [VariableReplacer(new string[] { "doesly", "didly" }, Override = true, Default = DefaultVerb, Capitalization = true)]
        [VariableParametrizedExample("simplement:cliquer", "Neek clique simplement", new object[] { "Neek" })]
        [VariableParametrizedExample("merely:click", "Neek clique simplement", new object[] { "Neek" })]
        public static string DoesAdverbially(VariableContext Context, GameObject Object)
        {
            if (Context.Parameters.Count >= 1)
            {
                string adverb = Context.TakeParameter(0);
                Context.Parameters.Add("adverb");
                Context.Parameters.Add(adverb);
            }
            else
            {
                MetricsManager.LogError("GameObject.doesly replacer: missing required first parameter; use replacer GameObject.does if you don't require an adverb");
            }
            return Does(Context, Object);
        }

        /// <summary>
        /// =object.Doesly.if:adverbe:verbe#test=: with the adverb when the argument is
        /// true, without it otherwise.
        /// </summary>
        [VariableReplacer(new string[] { "doesly.if", "didly.if" }, Override = true, Default = DefaultVerb, Capitalization = true)]
        [VariableParametrizedExample("accidentellement:tirer", "Iseppa tire accidentellement", new object[] { "Iseppa", true })]
        [VariableParametrizedExample("accidentellement:tirer", "Iseppa tire", new object[] { "Iseppa", false })]
        public static string DoesAdverbiallyIf(VariableContext Context, GameObject Object, bool Test)
        {
            if (Test) return DoesAdverbially(Context, Object);
            Context.TakeParameter(0);
            return Does(Context, Object);
        }

        /// <summary>
        /// =object.it.does:verbe=: the subject pronoun and the verb: "il glisse",
        /// "vous glissez", "elles glissent". With "avoidPronoun:il", the name replaces
        /// the pronoun when the pronoun would be "il".
        /// </summary>
        [VariableReplacer(new string[] { "it.does" }, Override = true, Default = DefaultVerb, Capitalization = true)]
        [VariableParametrizedExample("se prélasser", "il se prélasse:Il se prélasse", new object[] { "Euclid" })]
        [VariableParametrizedExample("bask", "il se prélasse:Il se prélasse", new object[] { "Euclid" })]
        [VariableParametrizedExample("frémir", "ils frémissent:Ils frémissent", new object[] { "FossilizedRemains" })]
        public static void ItDoes(VariableContext Context, GameObject Object)
        {
            string verb = Context.Parameters.Count >= 1 ? Context.Parameters[0] : Context.Default;
            string pronoun = SubjectPronoun(Object);
            bool avoid = false;
            for (int i = 1; i < Context.Parameters.Count; i++)
            {
                if (Context.Parameters[i] == "avoidPronoun")
                {
                    avoid = avoid || (i + 1 < Context.Parameters.Count && Context.Parameters[i + 1] == pronoun);
                    i++;
                }
                else
                {
                    MetricsManager.LogWarning("Unused parameter \"" + Context.Parameters[i] + "\" to GameObject.it.does replacer");
                }
            }

            string subject = avoid
                ? Object.GetDisplayName(WithDefiniteArticle: true, Short: true, WithoutTitles: true, Capitalize: Context.Capitalize)
                : pronoun;
            if (!avoid && Context.Capitalize) subject = FrenchGrammar.Capitalize(subject);
            Context.Value.Append(subject).Append(' ').Append(FrenchGrammarData.Conjugate(verb, FrenchGrammarData.PersonOf(Object)));
        }

        // ------------------------------------------------------------------
        // être and avoir
        // ------------------------------------------------------------------

        /// <summary>=object.is=: "est", "sont" or "êtes".</summary>
        [VariableReplacer(new string[] { "is" }, Override = true, Default = "est")]
        [VariableExample("est", new object[] { "Iseppa" })]
        [VariableExample("sont", new object[] { "FossilizedRemains" })]
        public static string Is(VariableContext Context, GameObject Object)
        {
            return FrenchGrammarData.Conjugate("être", FrenchGrammarData.PersonOf(Object));
        }

        /// <summary>=noun.is= for a noun given with its pronoun set.</summary>
        [VariableReplacer(new string[] { "is" }, Override = true, Default = "est")]
        [VariableExample("est", new object[] { "ourse:female" })]
        [VariableExample("sont", new object[] { "restes:plural" })]
        public static string Is(VariableContext Context, GenderedNoun Noun)
        {
            return FrenchGrammarData.Conjugate("être", FrenchGrammarData.PersonOf(Noun.Pronouns));
        }

        /// <summary>=object.itis=: "il est", "elle est", "ils sont", "vous êtes".</summary>
        [VariableReplacer(new string[] { "it.is", "itis", "it's", "they're" }, Override = true, Capitalization = true)]
        [VariableExample("il est:Il est", new object[] { "Barathrum" })]
        [VariableExample("elle est:Elle est", new object[] { "Iseppa" })]
        [VariableExample("ils sont:Ils sont", new object[] { "FossilizedRemains" })]
        public static string Itis(VariableContext Context, GameObject Object)
        {
            return PronounAndVerb(Context, SubjectPronoun(Object), "être", FrenchGrammarData.PersonOf(Object));
        }

        /// <summary>=noun.itis= for a noun given with its pronoun set.</summary>
        [VariableReplacer(new string[] { "itis" }, Override = true, Default = "il est", Capitalization = true)]
        [VariableExample("elle est:Elle est", new object[] { "ourse:female" })]
        public static string Itis(VariableContext Context, GenderedNoun Noun)
        {
            return PronounAndVerb(Context, Noun.Pronouns.Subjective, "être", FrenchGrammarData.PersonOf(Noun.Pronouns));
        }

        /// <summary>=object.ithas=: "il a", "elle a", "ils ont", "vous avez".</summary>
        [VariableReplacer(new string[] { "it.has", "ithas", "they've" }, Override = true, Capitalization = true)]
        [VariableExample("il a:Il a", new object[] { "Barathrum" })]
        [VariableExample("ils ont:Ils ont", new object[] { "FossilizedRemains" })]
        public static string Ithas(VariableContext Context, GameObject Object)
        {
            return PronounAndVerb(Context, SubjectPronoun(Object), "avoir", FrenchGrammarData.PersonOf(Object));
        }

        // ------------------------------------------------------------------
        // Agreement
        // ------------------------------------------------------------------

        /// <summary>
        /// =object.agree:étourdi=: an adjective or participle, written in the
        /// masculine singular, agreed with the object: "étourdie" for a feminine
        /// noun, "étourdis" for a plural object. Words after a preposition do not
        /// change: =object.agree:couvert de sang=.
        /// </summary>
        [VariableReplacer(new string[] { "agree" }, Capitalization = true)]
        [VariableParametrizedExample("étourdi", "étourdi:Étourdi", new object[] { "Barathrum" })]
        [VariableParametrizedExample("étourdi", "étourdie:Étourdie", new object[] { "Iseppa" })]
        [VariableParametrizedExample("couvert de sang", "couverts de sang:Couverts de sang", new object[] { "FossilizedRemains" })]
        public static string Agree(VariableContext Context, GameObject Object)
        {
            string word = Context.GetParameter(0, "");
            bool plural = !(Object.IsPlayer() && Grammar.AllowSecondPerson) && Object.GetPlurality();
            string agreed = FrenchInflection.AgreePhrase(word, FrenchGrammarData.GenderForAgreement(Object), plural, FrenchGrammarData.Lexicon);
            return Context.Capitalize ? FrenchGrammar.Capitalize(agreed) : agreed;
        }

        /// <summary>=noun.agree:étourdi= for a noun given with its pronoun set.</summary>
        [VariableReplacer(new string[] { "agree" }, Capitalization = true)]
        [VariableParametrizedExample("étourdi", "étourdie:Étourdie", new object[] { "ourse:female" })]
        public static string Agree(VariableContext Context, GenderedNoun Noun)
        {
            string word = Context.GetParameter(0, "");
            string agreed = FrenchInflection.AgreePhrase(word, FrenchGrammarData.GenderOfPronouns(Noun.Pronouns),
                Noun.Pronouns != null && Noun.Pronouns.Plural, FrenchGrammarData.Lexicon);
            return Context.Capitalize ? FrenchGrammar.Capitalize(agreed) : agreed;
        }

        // ------------------------------------------------------------------

        // The name as GameObject.does builds it, then the verb. A name that contains a
        // comma (a title in apposition) is closed by one: "Eschelstadt II, grand
        // prêtre de l’Échasse, prêche".
        private static string SubjectAndVerb(VariableContext Context, GameObject Object, string verb, string adverb, bool indefinite)
        {
            bool adjunct;
            string name = Object.GetDisplayName(
                out adjunct,
                AsIfKnown: Context.HasParameter("asIfKnown"),
                Single: Context.HasParameter("single"),
                WithoutTitles: !Context.HasParameter("withTitles"),
                Short: !Context.HasParameter("long"),
                WithIndefiniteArticle: indefinite,
                WithDefiniteArticle: !indefinite,
                Capitalize: Context.Capitalize,
                SecondPerson: true,
                IncludeAdjunctNoun: Context.HasParameter("includeAdjunctNoun") ? true : (bool?)null,
                AsPossessed: !Context.HasParameter("notAsPossessed"));

            // With an adjunct noun ("une paire de gants"), that singular noun is the subject.
            FrenchPerson person = adjunct ? FrenchPerson.ThirdSingular : FrenchGrammarData.PersonOf(Object, Context.HasParameter("asIfKnown"));
            string conjugated = FrenchGrammarData.Conjugate(verb, person, adverb);
            bool apposition = name.IndexOf(',') >= 0 && !name.EndsWith(",");
            return name + (apposition ? ", " : " ") + conjugated;
        }

        // "vous" for the player (the game gives it the "player" pronoun set), else
        // the pronoun of the object's gender or pronoun set.
        private static string SubjectPronoun(GameObject Object)
        {
            return Object.GetPronounProvider().Subjective;
        }

        private static string PronounAndVerb(VariableContext Context, string pronoun, string verb, FrenchPerson person)
        {
            string text = pronoun + " " + FrenchGrammarData.Conjugate(verb, person);
            return Context.Capitalize ? FrenchGrammar.Capitalize(text) : text;
        }

        // "le", "la", "l’" or "les" and the noun; a proper noun stands alone.
        private static string NounWithArticle(GenderedNoun Noun)
        {
            if (Noun.Proper) return Noun.Name;
            bool plural = Noun.Pronouns != null && Noun.Pronouns.Plural;
            string first = FrenchGrammar.FirstWord(Noun.Name);
            FrenchGender gender;
            if (!FrenchGrammarData.Lexicon.TryGetGender(first, out gender))
                gender = FrenchGrammarData.GenderOfPronouns(Noun.Pronouns);
            string article = FrenchGrammar.DefiniteArticle(gender, plural, FrenchGrammar.WordElides(first, FrenchGrammarData.Lexicon));
            return article + Noun.Name;
        }

        /// <summary>
        /// =verb.pastTense=, =verb.pastParticiple=: the past participle of a French verb
        /// phrase that is itself a value ("prier devant", QuestVerb). The sentence gives
        /// the auxiliary: "Vous avez =verb.pastTense= l’autel".
        /// </summary>
        [VariableReplacer(new string[] { "pastTense", "pastParticiple" }, Override = true)]
        public static string PastParticiple(VariableContext Context, string Root)
        {
            return FrenchVerbs.PastParticiple(Root);
        }
    }
}
