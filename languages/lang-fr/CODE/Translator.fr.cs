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
        }

        private static readonly CultureInfo French = FindFrenchCulture();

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
        /// </summary>
        public override string DefiniteArticle(DefiniteArticleParams Params)
        {
            string article = base.DefiniteArticle(Params);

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

        // ZoneManager joins the explicit article and zone name without |spaceAfter.
        public override void AddArticle(AddArticleParams Params)
        {
            ReadOnlySpan<char> article = Params.Article.TrimEnd();
            if (article.Length > 0 && FrenchGrammar.IsApostrophe(article[article.Length - 1]))
            {
                Params.SB.Insert(0, FrenchGrammar.Apostrophe);
                Params.SB.Insert(0, article.Slice(0, article.Length - 1));
                return;
            }
            base.AddArticle(Params);
        }

        private static string FrenchArticle(ArticleKind kind, GameObject target, string name, bool asIfKnown, bool usingAdjunctNoun, bool capital)
        {
            // With an adjunct noun ("une paire de gants"), the article belongs to that
            // noun, which is singular and comes first in the name.
            bool plural = !usingAdjunctNoun && target.GetPlurality(asIfKnown);

            string article;
            if (plural)
            {
                article = kind == ArticleKind.Definite ? "les " : "des ";
            }
            else
            {
                FrenchGender gender;
                bool declared = FrenchGrammarData.TryGetDeclaredGender(target, usingAdjunctNoun, out gender);
                // "un" and "une" do not elide: with a declared gender the name is not needed.
                bool elides = false;
                if (!declared || kind != ArticleKind.Indefinite)
                {
                    // Callers that only want the article (=object.the=) do not pass the name.
                    if (name == null)
                        name = target.GetDisplayName(AsIfKnown: asIfKnown, Short: true);

                    string firstWord = FrenchGrammar.FirstWord(name);
                    if (!declared) gender = FrenchGrammarData.GenderOfNoun(target, firstWord, name, usingAdjunctNoun);
                    if (kind != ArticleKind.Indefinite) elides = FrenchGrammar.WordElides(firstWord, FrenchGrammarData.Lexicon);
                }
                if (kind == ArticleKind.Definite) article = FrenchGrammar.DefiniteArticle(gender, false, elides);
                else if (kind == ArticleKind.Indefinite) article = FrenchGrammar.IndefiniteArticle(gender, false);
                else article = FrenchGrammar.PartitiveArticle(gender, false, elides);
            }
            return capital ? FrenchGrammar.Capitalize(article) : article;
        }

        // ------------------------------------------------------------------
        // Display name
        // ------------------------------------------------------------------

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
        /// Possessive determiners ("votre", "son") are left to TranslatorBase, which
        /// takes them from the pronoun sets.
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
            return name + " " + FrenchGrammar.De(request.Possessor, FrenchGrammarData.Lexicon);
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
    /// Grammar data of the running game: the lexicon read from the mod folder, and the
    /// gender of game objects.
    ///
    /// The gender of an object comes from, in this order:
    ///   1. its blueprint: &lt;xtagGrammar gender="m|f"/&gt; in the object tables, inherited
    ///      by child blueprints like any other blueprint data;
    ///   2. the lexicon entry of the first word of its displayed name;
    ///   3. masculine. This case is written once per blueprint and noun to
    ///      Player.log, so that missing data can be listed (tools/dev.sh
    ///      gender-misses).
    /// </summary>
    [HasModSensitiveStaticCache]
    public static class FrenchGrammarData
    {
        public const string LogPrefix = "[QudFR] ";
        public const string FallbackLogPrefix = LogPrefix + "Gender fallback: ";

        private static readonly object Sync = new object();
        private static readonly HashSet<string> ReportedFallbacks = new HashSet<string>();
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
            string directory = FindDataDirectory();
            if (directory == null)
            {
                UnityEngine.Debug.LogWarning(LogPrefix + "Grammar data not found: every noun without a declared gender is treated as masculine.");
                return new FrenchLexicon();
            }

            List<string> errors = new List<string>();
            FrenchLexicon loaded = FrenchLexicon.Load(directory, errors);
            foreach (string error in errors)
                UnityEngine.Debug.LogWarning(LogPrefix + "Grammar data: " + error);
            UnityEngine.Debug.Log(LogPrefix + "Grammar data loaded: " + loaded.GenderCount + " genders, " + loaded.ElisionCount + " elision entries, " + errors.Count + " error(s).");
            return loaded;
        }

        // The GRAMMAR folder of this mod: the mod that owns this code, else any loaded
        // mod that ships the folder.
        private static string FindDataDirectory()
        {
            ModInfo owner = ModManager.GetMod(typeof(FrenchGrammarData).Assembly);
            if (owner != null) return DataDirectoryOf(owner);
            foreach (ModInfo mod in ModManager.Mods)
            {
                string directory = DataDirectoryOf(mod);
                if (Directory.Exists(directory)) return directory;
            }
            return null;
        }

        private static string DataDirectoryOf(ModInfo mod)
        {
            return Path.Combine(mod.Path, "languages", "lang-fr", "GRAMMAR");
        }
    }
}
