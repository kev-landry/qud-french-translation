using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using XRL;
using XRL.Language;
using XRL.World;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// French language provider. The game selects it when French is the active
    /// language (LanguageLoader.LoadLanguages) and calls it both from text tokens
    /// (=object.the.name=) and from sentences assembled in the game's own code
    /// (GameObject.t(), GameObject.Does()).
    ///
    /// It overrides what TranslatorBase writes in English: articles, the possessed
    /// form of a name, list punctuation, numbers and the culture used for dates. The
    /// French rules themselves are in FrenchGrammar and FrenchNumbers; this class
    /// only connects them to game objects.
    /// </summary>
    [LanguageProvider("fr")]
    public class TranslatorFrench : TranslatorBase
    {
        // What TranslatorBase returns when the data imposes no article.
        private const string EnglishDefinite = "the ";
        private const string EnglishDefiniteCapital = "The ";
        private const string EnglishIndefinite = "a ";
        private const string EnglishIndefiniteCapital = "A ";
        private const string EnglishIndefiniteVowel = "an ";
        private const string EnglishIndefiniteVowelCapital = "An ";
        private const string EnglishPartitive = "some ";
        private const string EnglishPartitiveCapital = "Some ";

        /// <summary>
        /// A display name being built that may be possessed: tells
        /// <see cref="DefiniteArticle"/> which object is concerned, and brings back the
        /// possessor it took out of the article position.
        /// </summary>
        private sealed class PossessedName
        {
            public readonly GameObject Object;
            public string Possessor;

            public PossessedName(GameObject target)
            {
                Object = target;
            }
        }

        // Display names are built on the game thread and on the UI thread, and one
        // name can be built while another is in progress.
        [ThreadStatic]
        private static PossessedName pending;

        private enum ArticleKind
        {
            Definite,
            Indefinite,
            Partitive,
            Demonstrative,
        }

        private static readonly CultureInfo French = FindFrenchCulture();

        public TranslatorFrench()
        {
            try
            {
                FrenchDescriptionBuilder.ReplaceKeptBuilders();
            }
            catch (Exception error)
            {
                // Names made with the builders kept by the game stay in English order.
                UnityEngine.Debug.LogWarning(FrenchGrammarData.LogPrefix + "Name builders not replaced: " + error);
            }
        }

        /// <summary>Used by the game to format dates and to compare and sort text.</summary>
        public override CultureInfo GetCultureInfo()
        {
            return French;
        }

        private static CultureInfo FindFrenchCulture()
        {
            try
            {
                return CultureInfo.GetCultureInfo("fr-FR");
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }

        // ------------------------------------------------------------------
        // Articles
        // ------------------------------------------------------------------

        /// <summary>
        /// TranslatorBase decides whether an article applies at all: none for a proper
        /// name, the one imposed by the object's data (DefiniteArticle property or
        /// tag, xtagGrammar dArticle) or by the caller (a possessive determiner). Only
        /// its English default is replaced by the French article.
        ///
        /// An unidentified artifact is named after a stand-in object ("artefact
        /// étrange"): TranslatorBase calls this method again with that object, whose
        /// grammar then applies.
        ///
        /// Where TranslatorBase would put an English possessive ("Mehmet's"), the
        /// object takes its own article and the possessor is handed back to
        /// <see cref="GameObjectDisplayName"/>, which writes it after the name.
        ///
        /// Where it would put the possessive determiner of a pronoun set ("son",
        /// "votre"), the determiner is made to agree with the object possessed: "sa
        /// dague", "son épée", "ses gants", "vos gants".
        /// </summary>
        public override string DefiniteArticle(DefiniteArticleParams Params)
        {
            string article = base.DefiniteArticle(Params);

            FrenchPerson owner;
            if (Params.UseAsDefault != null && FrenchGrammar.TryGetPossessor(Params.UseAsDefault, out owner)
                && article == (Params.Capital ? Params.UseAsDefault.InitUpper() : Params.UseAsDefault) + " ")
            {
                // =subject.Its.item#item= passes the capitalised determiner of the pronoun set.
                bool capital = Params.Capital || char.IsUpper(Params.UseAsDefault[0]);
                return PossessiveDeterminer(owner, Params.Object, Params.Word, Params.AsIfKnown, Params.UsingAdjunctNoun, capital);
            }

            // =container.the.name:withIndicativeProximal= passes the game's "this" or "these".
            if (Params.UseAsDefault != null && IsEnglishDemonstrative(Params.UseAsDefault)
                && string.Equals(article, Params.UseAsDefault + " ", StringComparison.OrdinalIgnoreCase))
                return FrenchArticle(ArticleKind.Demonstrative, Params.Object, Params.Word, Params.AsIfKnown, Params.UsingAdjunctNoun, char.IsUpper(article[0]));

            PossessedName request = pending;
            string possessor;
            if (request != null && Params.UseAsDefault != null && ReferenceEquals(request.Object, Params.Object)
                && FrenchGrammar.TryStripEnglishPossessive(Params.UseAsDefault, out possessor)
                && article == (Params.Capital ? Params.UseAsDefault.InitUpper() : Params.UseAsDefault) + " ")
            {
                request.Possessor = possessor;
                Params.UseAsDefault = null;
                article = base.DefiniteArticle(Params);
            }

            article = FrenchGrammar.ImposedArticle(article);
            if (article == EnglishDefinite || article == EnglishDefiniteCapital)
                return FrenchArticle(ArticleKind.Definite, Params.Object, Params.Word, Params.AsIfKnown, Params.UsingAdjunctNoun, Params.Capital);
            return article;
        }

        private static bool IsEnglishDemonstrative(string word)
        {
            return string.Equals(word, "this", StringComparison.OrdinalIgnoreCase) || string.Equals(word, "these", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Same division of work as <see cref="DefiniteArticle"/>. TranslatorBase
        /// answers "some" for plural objects and for mass nouns (xtagGrammar
        /// massNoun), which become "des" and the partitive article.
        /// </summary>
        public override string IndefiniteArticle(IndefiniteArticleParams Params)
        {
            string article = FrenchGrammar.ImposedArticle(base.IndefiniteArticle(Params));
            ArticleKind kind;
            switch (article)
            {
                case EnglishIndefinite:
                case EnglishIndefiniteCapital:
                case EnglishIndefiniteVowel:
                case EnglishIndefiniteVowelCapital:
                    kind = ArticleKind.Indefinite;
                    break;
                case EnglishPartitive:
                case EnglishPartitiveCapital:
                    kind = ArticleKind.Partitive;
                    break;
                // The base game gives "the" as indefinite article to unique things.
                case EnglishDefinite:
                case EnglishDefiniteCapital:
                    kind = ArticleKind.Definite;
                    break;
                default:
                    return article;
            }
            return FrenchArticle(kind, Params.Object, Params.Word, Params.AsIfKnown, Params.UsingAdjunctNoun, Params.Capital);
        }

        // ------------------------------------------------------------------
        // Names of places and of generated things
        // ------------------------------------------------------------------

        /// <summary>The article of a zone before its name: see <see cref="FrenchTitles.ArticleBefore"/>.</summary>
        public override void AddArticle(AddArticleParams Params)
        {
            Params.SB.Insert(0, FrenchTitles.ArticleBefore(Params.Article.ToString(), Params.SB.ToString(), FrenchGrammarData.Lexicon));
        }

        /// <summary>
        /// Splits a name that starts with its article: zones, regions, relics and
        /// heirlooms, whose French comes from the tables ("la Tombe des sultans").
        /// </summary>
        public override void ExtractArticle(ref string Name, out string Article)
        {
            string rest;
            if (FrenchTitles.TryStripArticle(Name, out Article, out rest)) Name = rest;
        }

        /// <summary>A region revealed on the world map takes the article of its French name.</summary>
        public override void ExtractAndSetDefiniteArticle(GameObject Object, string Name)
        {
            string article, rest;
            FrenchTitles.TryStripArticle(Name, out article, out rest);
            base.ExtractAndSetDefiniteArticle(Object, rest);
            Object.SetStringProperty("IndefiniteArticle", article);
            Object.SetStringProperty("DefiniteArticle", article);
            Object.SetStringProperty("OverrideIArticle", article);
        }

        /// <summary>The adjective of a biome follows the name of the zone and agrees with it.</summary>
        public override void MutateZoneName(MutateZoneNameParams Params)
        {
            if (Params.Adjective.IsNullOrEmpty() || Params.Buffer.Length == 0 || Params.Buffer.Equals(ZoneNameSurface))
                base.MutateZoneName(Params);
            else
                Params.Buffer.Rebase(FrenchTitles.Describe(Params.Buffer.ToString(), Params.Adjective, FrenchGrammarData.Lexicon));
        }

        private static string FrenchArticle(ArticleKind kind, GameObject target, string name, bool asIfKnown, bool usingAdjunctNoun, bool capital)
        {
            // With an adjunct noun ("une paire de gants"), the article belongs to that
            // noun, which is singular and comes first in the name.
            bool plural = !usingAdjunctNoun && target.GetPlurality(asIfKnown);

            string article;
            if (plural)
            {
                article = kind == ArticleKind.Definite ? "les " : kind == ArticleKind.Demonstrative ? "ces " : "des ";
            }
            else
            {
                FrenchGender gender;
                bool elides;
                // "un" and "une" do not elide: with a declared gender the name is not needed.
                NounOf(target, name, asIfKnown, usingAdjunctNoun, kind != ArticleKind.Indefinite, out gender, out elides);
                if (kind == ArticleKind.Definite) article = FrenchGrammar.DefiniteArticle(gender, false, elides);
                else if (kind == ArticleKind.Indefinite) article = FrenchGrammar.IndefiniteArticle(gender, false);
                else if (kind == ArticleKind.Demonstrative) article = FrenchGrammar.Demonstrative(gender, false, elides) + " ";
                else article = FrenchGrammar.PartitiveArticle(gender, false, elides);
            }
            return capital ? FrenchGrammar.Capitalize(article) : article;
        }

        private static string PossessiveDeterminer(FrenchPerson owner, GameObject target, string name, bool asIfKnown, bool usingAdjunctNoun, bool capital)
        {
            bool plural = !usingAdjunctNoun && target.GetPlurality(asIfKnown);
            FrenchGender gender = FrenchGender.Masculine;
            bool elides = false;
            // Only "sa" depends on the noun: "sa dague", "son épée".
            if (!plural && owner == FrenchPerson.ThirdSingular)
                NounOf(target, name, asIfKnown, usingAdjunctNoun, true, out gender, out elides);
            string determiner = FrenchGrammar.PossessiveDeterminer(owner, gender, plural, elides);
            return capital ? FrenchGrammar.Capitalize(determiner) : determiner;
        }

        // Gender of the noun that names target, and whether that noun elides the
        // article before it. The name is built only when needed.
        private static void NounOf(GameObject target, string name, bool asIfKnown, bool usingAdjunctNoun, bool needElision, out FrenchGender gender, out bool elides)
        {
            bool declared = FrenchGrammarData.TryGetDeclaredGender(target, usingAdjunctNoun, out gender);
            elides = false;
            if (declared && !needElision) return;

            // Callers that only want the article (=object.the=) do not pass the name.
            if (name == null)
                name = target.GetDisplayName(AsIfKnown: asIfKnown, Short: true);

            // The article elides before the first word, but agrees with the noun: "la petite caisse".
            if (!declared) gender = FrenchGrammarData.GenderOfNoun(target, FrenchNames.HeadNoun(name, FrenchGrammarData.Lexicon), name, usingAdjunctNoun);
            if (needElision) elides = FrenchGrammar.Elides(name, FrenchGrammarData.Lexicon);
        }

        // ------------------------------------------------------------------
        // Display name
        // ------------------------------------------------------------------

        /// <summary>The builder that puts the parts of a name in French order.</summary>
        public override DescriptionBuilder CreateDescriptionBuilder(int Cutoff = int.MaxValue, bool BaseOnly = false)
        {
            // As in TranslatorBase, the cutoff is set by the caller afterwards.
            return new FrenchDescriptionBuilder { BaseOnly = BaseOnly };
        }

        /// <summary>
        /// Builds the possessed form the French way: "la dague de Mehmet", "la hache du
        /// fouilleur". TranslatorBase puts the possessor where the article goes
        /// ("Mehmet's" + name), which has no French equivalent.
        ///
        /// The game asks for a possessed form in two ways:
        ///   - AsPossessed (GameObject.t(), GameObject.Does()): the possessor is the
        ///     explicit one, else the creature holding the object;
        ///   - a default article built with Grammar.MakePossessive, the English
        ///     "'s" form of the possessor's name (=possessor.the.name's.item#item=,
        ///     =possessor.poss#item=).
        /// Both reach <see cref="DefiniteArticle"/> as its default article, and only
        /// when TranslatorBase has decided that the possessor applies: not for a
        /// proper name, an imposed article, or a hidden object asked without
        /// AsPossessed. The name itself is built by TranslatorBase with the request
        /// unchanged, so that its rules (adjunct noun, hidden objects) apply in its
        /// own order.
        ///
        /// Possessive determiners ("votre", "son") are taken by TranslatorBase from the
        /// pronoun sets, and made to agree by <see cref="DefiniteArticle"/>.
        /// </summary>
        public override string GameObjectDisplayName(GameObject GO, out bool AdjunctNounActive, GameObjectDisplayNameParams Params)
        {
            // No other request can put a possessor in place of the article.
            if (!Params.AsPossessed && Params.DefaultDefiniteArticle == null)
                return base.GameObjectDisplayName(GO, out AdjunctNounActive, Params);

            PossessedName outer = pending;
            PossessedName request = new PossessedName(GO);
            pending = request;
            string name;
            try
            {
                name = base.GameObjectDisplayName(GO, out AdjunctNounActive, Params);
            }
            finally
            {
                pending = outer;
            }

            if (request.Possessor == null) return name;
            // At the start of a sentence the game capitalises the possessor, which comes
            // first in English ("The baboon's rock hits you!").
            string possessor = Params.Capitalize ? FrenchGrammar.LowerArticle(request.Possessor) : request.Possessor;
            return name + " " + FrenchGrammar.De(possessor, FrenchGrammarData.Lexicon);
        }

        // ------------------------------------------------------------------
        // Lists
        // ------------------------------------------------------------------

        // The words and separators come from the string tables ("MakeAndList …",
        // "MakeOrList …"). French puts no comma before "et" and "ou".

        public override string MakeAndList(IReadOnlyList<string> List, MakeAndListParams Params = default(MakeAndListParams))
        {
            Params.SerialComma = false;
            return base.MakeAndList(List, Params);
        }

        public override string MakeOrList(IReadOnlyList<string> List, MakeOrListParams Params = default(MakeOrListParams))
        {
            Params.SerialComma = false;
            return base.MakeOrList(List, Params);
        }

        // ------------------------------------------------------------------
        // Numbers
        // ------------------------------------------------------------------

        public override string Cardinal(long num)
        {
            return FrenchNumbers.Cardinal(num);
        }

        public override string CardinalNo(long num)
        {
            return FrenchNumbers.CardinalNo(num);
        }

        public override string Ordinal(long num)
        {
            return FrenchNumbers.Ordinal(num);
        }

        public override string OrdinalWithDigits(long num)
        {
            return FrenchNumbers.OrdinalWithDigits(num);
        }

        public override string Multiplicative(long num)
        {
            return FrenchNumbers.Multiplicative(num);
        }
    }

    /// <summary>
    /// Grammar data of the running game: the lexicon read from the mod folder, the
    /// gender and grammatical person of game objects, and the conjugation of the verbs
    /// that tokens pass.
    ///
    /// The gender of an object comes from, in this order:
    ///   1. its blueprint: &lt;xtagGrammar gender="m|f"/&gt; in the object tables, inherited
    ///      by child blueprints like any other blueprint data;
    ///   2. the lexicon entry of the first word of its displayed name;
    ///   3. masculine. This case is written once per blueprint and noun to
    ///      Player.log, so that missing data can be listed (tools/dev.sh
    ///      gender-misses).
    ///
    /// A verb that cannot be conjugated is written once to Player.log too
    /// (tools/dev.sh verb-misses).
    /// </summary>
    [HasModSensitiveStaticCache]
    public static class FrenchGrammarData
    {
        public const string LogPrefix = "[QudFR] ";
        public const string FallbackLogPrefix = LogPrefix + "Gender fallback: ";
        public const string VerbFallbackLogPrefix = LogPrefix + "Verb fallback: ";

        private static readonly object Sync = new object();
        private static readonly HashSet<string> ReportedFallbacks = new HashSet<string>();
        private static readonly HashSet<string> ReportedVerbs = new HashSet<string>();
        private static volatile FrenchLexicon lexicon;

        /// <summary>The lexicon, read from disk on first use.</summary>
        public static FrenchLexicon Lexicon
        {
            get
            {
                FrenchLexicon current = lexicon;
                if (current != null) return current;
                lock (Sync)
                {
                    if (lexicon == null) lexicon = LoadLexicon();
                    return lexicon;
                }
            }
        }

        /// <summary>
        /// Runs when the game (re)builds its mod-dependent caches: the data is read
        /// again on next use, and fallbacks are reported afresh.
        /// </summary>
        [ModSensitiveCacheInit]
        public static void Reset()
        {
            lock (Sync)
            {
                lexicon = null;
                ReportedFallbacks.Clear();
                ReportedVerbs.Clear();
            }
        }

        /// <summary>
        /// The gender declared by the blueprint of <paramref name="subject"/>, if any.
        /// An adjunct noun ("paire", "costume") has its own gender, unrelated to the
        /// object's: nothing is declared for it.
        /// </summary>
        public static bool TryGetDeclaredGender(GameObject subject, bool usingAdjunctNoun, out FrenchGender gender)
        {
            gender = FrenchGender.Masculine;
            if (usingAdjunctNoun) return false;
            string declared = subject.GetxTag("Grammar", "gender");
            if (declared == "f") gender = FrenchGender.Feminine;
            else if (declared != "m") return false;
            return true;
        }

        /// <summary>
        /// Gender of the noun <paramref name="firstWord"/>, first word of the displayed
        /// <paramref name="name"/> of <paramref name="subject"/>, when the blueprint
        /// declares none: the lexicon entry, else masculine.
        /// </summary>
        public static FrenchGender GenderOfNoun(GameObject subject, string firstWord, string name, bool usingAdjunctNoun)
        {
            FrenchGender gender;
            if (firstWord.Length > 0 && Lexicon.TryGetGender(firstWord, out gender)) return gender;

            ReportFallback(usingAdjunctNoun ? null : subject.Blueprint, firstWord, name);
            return FrenchGender.Masculine;
        }

        /// <summary>
        /// The person a verb agrees with when <paramref name="subject"/> is its
        /// subject: the player is "vous", a plural object "ils", anything else "il".
        /// The pseudo-plural of English ("they" for one person) does not exist in
        /// French and is ignored.
        /// </summary>
        public static FrenchPerson PersonOf(GameObject subject, bool asIfKnown = false)
        {
            if (subject == null) return FrenchPerson.ThirdSingular;
            if (subject.IsPlayer() && Grammar.AllowSecondPerson) return FrenchPerson.SecondPlural;
            return subject.GetPlurality(asIfKnown) ? FrenchPerson.ThirdPlural : FrenchPerson.ThirdSingular;
        }

        /// <summary>The person of a noun given with its pronoun set.</summary>
        public static FrenchPerson PersonOf(IPronounProvider pronouns)
        {
            return pronouns != null && pronouns.Plural ? FrenchPerson.ThirdPlural : FrenchPerson.ThirdSingular;
        }

        /// <summary>
        /// Gender that an adjective or participle takes when it describes
        /// <paramref name="subject"/>:
        ///   - the player, and a proper name without a declared gender: the pronoun
        ///     ("elle" gives the feminine);
        ///   - anything else: the gender of the noun that names it ("la créature",
        ///     "le fouilleur"), as for its article.
        /// </summary>
        public static FrenchGender GenderForAgreement(GameObject subject)
        {
            if (subject == null) return FrenchGender.Masculine;
            FrenchGender gender;
            bool player = subject.IsPlayer() && Grammar.AllowSecondPerson;
            if (!player && TryGetDeclaredGender(subject, false, out gender)) return gender;
            // The player's own pronouns, not the "vous" of the second person.
            if (player || subject.HasProperName) return GenderOfPronouns(subject.GetPronounProvider(AllowSecondPerson: false));

            string name = subject.GetDisplayName(Short: true);
            return GenderOfNoun(subject, FrenchNames.HeadNoun(name, Lexicon), name, false);
        }

        /// <summary>
        /// Gender and number of the adjectives added to <paramref name="name"/>, the
        /// name of <paramref name="subject"/> without them. Same rules as
        /// <see cref="GenderForAgreement"/>, which cannot be used while the displayed
        /// name is being built. An object not understood shows another name ("artefact
        /// étrange"): the gender its blueprint declares is not the one of that name.
        /// </summary>
        public static void AgreementOf(GameObject subject, string name, out FrenchGender gender, out bool plural)
        {
            gender = FrenchGender.Masculine;
            plural = subject != null && subject.GetPlurality();
            bool declared = subject != null && TryGetDeclaredGender(subject, false, out gender);
            if (subject != null && subject.HasProperName)
            {
                if (!declared) gender = GenderOfPronouns(subject.GetPronounProvider(AllowSecondPerson: false));
                return;
            }
            if (declared && subject.Understood()) return;

            FrenchGender listed;
            string noun = FrenchNames.HeadNoun(name ?? "", Lexicon);
            if (noun.Length > 0 && Lexicon.TryGetGender(noun, out listed)) gender = listed;
        }

        /// <summary>Feminine when the subject pronoun of the set is "elle" or "elles".</summary>
        public static FrenchGender GenderOfPronouns(IPronounProvider pronouns)
        {
            string subjective = pronouns == null ? null : pronouns.Subjective;
            return subjective != null && subjective.StartsWith("elle", StringComparison.OrdinalIgnoreCase)
                ? FrenchGender.Feminine
                : FrenchGender.Masculine;
        }

        /// <summary>
        /// Present tense of the verb phrase a token passes, for
        /// <paramref name="person"/>. The phrase is French ("se glisser", "ne pas
        /// pouvoir"), or an English verb that GRAMMAR/english-verbs.tsv translates; an
        /// English adverb is translated by GRAMMAR/english-adverbs.tsv.
        ///
        /// A verb that cannot be conjugated is reported once to Player.log. The text
        /// stays readable: an English verb takes its English form ("he shloops"), a
        /// French phrase is left in the infinitive.
        /// </summary>
        public static string Conjugate(string verb, FrenchPerson person, string adverb = null)
        {
            if (string.IsNullOrEmpty(verb)) return verb;
            FrenchLexicon data = Lexicon;

            string phrase = verb.Trim();
            string translated;
            if (data.TryGetEnglishVerb(phrase, out translated)) phrase = translated;
            string frenchAdverb = adverb;
            if (!string.IsNullOrEmpty(adverb) && data.TryGetEnglishAdverb(adverb.Trim(), out translated)) frenchAdverb = translated;

            string result;
            if (FrenchVerbs.TryConjugatePhrase(phrase, person, frenchAdverb, data, out result)) return result;

            ReportVerbFallback(verb);
            if (!LooksEnglish(phrase)) return result;
            string english = person == FrenchPerson.ThirdSingular ? Grammar.ThirdPerson(phrase) : phrase;
            return string.IsNullOrEmpty(adverb) ? english : adverb + " " + english;
        }

        // One word of plain letters: French infinitives end in -er, -ir, -re or
        // -oir, or carry an accent, a space or an apostrophe.
        private static bool LooksEnglish(string phrase)
        {
            foreach (char c in phrase)
            {
                if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z') && c != '\'') return false;
            }
            string lower = phrase.ToLowerInvariant();
            return !(lower.EndsWith("er", StringComparison.Ordinal) || lower.EndsWith("ir", StringComparison.Ordinal)
                || lower.EndsWith("re", StringComparison.Ordinal));
        }

        private static void ReportVerbFallback(string verb)
        {
            lock (Sync)
            {
                if (!ReportedVerbs.Add(verb)) return;
            }
            UnityEngine.Debug.Log(VerbFallbackLogPrefix + "verb=\"" + verb + "\"");
        }

        private static void ReportFallback(string blueprint, string noun, string name)
        {
            // One line per blueprint and noun. An adjunct noun, or an object without a
            // blueprint, is reported with an empty blueprint.
            string key = (blueprint ?? "") + "\n" + noun;
            lock (Sync)
            {
                if (!ReportedFallbacks.Add(key)) return;
            }
            UnityEngine.Debug.Log(FallbackLogPrefix + "blueprint=\"" + (blueprint ?? "") + "\" noun=\"" + noun + "\" name=\"" + name + "\"");
        }

        private static FrenchLexicon LoadLexicon()
        {
            string directory = FindDataDirectory("GRAMMAR");
            if (directory == null)
            {
                UnityEngine.Debug.LogWarning(LogPrefix + "Grammar data not found: every noun without a declared gender is treated as masculine.");
                return new FrenchLexicon();
            }

            List<string> errors = new List<string>();
            FrenchLexicon loaded = FrenchLexicon.Load(directory, errors);
            foreach (string error in errors)
                UnityEngine.Debug.LogWarning(LogPrefix + "Grammar data: " + error);
            UnityEngine.Debug.Log(LogPrefix + "Grammar data loaded: " + loaded.GenderCount + " genders, " + loaded.ElisionCount + " elision entries, "
                + loaded.PluralCount + " plurals, " + loaded.AdjectiveCount + " feminines, "
                + loaded.BeforeNounCount + " adjectives before the noun, " + loaded.EnglishNamePartCount + " English name parts, " + loaded.VerbCount + " verbs, "
                + loaded.EnglishVerbCount + " English verbs, " + loaded.EnglishAdverbCount + " English adverbs, " + errors.Count + " error(s).");
            return loaded;
        }

        /// <summary>
        /// A data folder of languages/lang-fr ("GRAMMAR", "ROUTES"): in the mod that
        /// owns this code, else in any loaded mod that ships the folder. Null when
        /// there is none.
        /// </summary>
        public static string FindDataDirectory(string folder)
        {
            ModInfo owner = ModManager.GetMod(typeof(FrenchGrammarData).Assembly);
            if (owner != null) return DataDirectoryOf(owner, folder);
            foreach (ModInfo mod in ModManager.Mods)
            {
                string directory = DataDirectoryOf(mod, folder);
                if (Directory.Exists(directory)) return directory;
            }
            return null;
        }

        private static string DataDirectoryOf(ModInfo mod, string folder)
        {
            return Path.Combine(mod.Path, "languages", "lang-fr", folder);
        }
    }
}
