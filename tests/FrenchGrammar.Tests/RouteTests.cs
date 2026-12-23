using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The mod's real route rules (languages/lang-fr/ROUTES), run on the cases of
    /// tests/routes.tsv.
    /// </summary>
    public class RouteTests
    {
        public sealed class Case
        {
            public int Line;
            public string Route, Text, Expected, Rule, Source;

            public override string ToString()
            {
                return "routes.tsv:" + Line + " [" + Route + "] " + Text;
            }
        }

        private static readonly List<string> LoadErrors = new List<string>();

        private static readonly FrenchRouteRules Rules =
            FrenchRouteRules.Load(Path.Combine(AppContext.BaseDirectory, "ROUTES"), TestData.Lexicon, LoadErrors);

        private static readonly List<string> CaseErrors = new List<string>();

        private static readonly List<Case> AllCases = ReadCases();

        private static List<Case> ReadCases()
        {
            List<Case> cases = new List<Case>();
            string path = Path.Combine(AppContext.BaseDirectory, "routes.tsv");
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] fields = line.Split('\t');
                if (fields.Length != 5)
                {
                    CaseErrors.Add("routes.tsv:" + (i + 1) + ": expected 5 tab-separated fields");
                    continue;
                }
                cases.Add(new Case
                {
                    Line = i + 1,
                    Route = fields[0].Trim(),
                    Text = fields[1].Trim().Replace("\\n", "\n"),
                    Expected = fields[2].Trim().Replace("\\n", "\n"),
                    Rule = fields[3].Trim(),
                    Source = fields[4].Trim(),
                });
            }
            return cases;
        }

        public static IEnumerable<object[]> Cases()
        {
            return AllCases.Select(c => new object[] { c });
        }

        [Fact]
        public void RulesAndCasesLoadWithoutError()
        {
            Assert.Empty(LoadErrors);
            Assert.Empty(CaseErrors);
            Assert.NotEmpty(AllCases);
            Assert.True(Rules.Count > 0);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void CaseGivesExpectedText(Case c)
        {
            Assert.Contains(c.Route, FrenchRouteRules.Routes);
            string result, rule;
            bool applied = Rules.TryApply(c.Route, c.Text, out result, out rule);
            Assert.Equal(c.Expected, result);
            Assert.Equal(c.Rule, applied ? rule : "-");
            if (!applied) Assert.Equal(c.Text, c.Expected);
        }

        /// <summary>A text that the rules produced is French: no rule rewrites it again.</summary>
        [Theory]
        [MemberData(nameof(Cases))]
        public void ResultIsStable(Case c)
        {
            foreach (string route in FrenchRouteRules.Routes)
                Assert.Equal(c.Expected, Rules.Apply(route, c.Expected));
        }

        [Fact]
        public void EveryRuleHasACase()
        {
            HashSet<string> covered = new HashSet<string>(AllCases.Select(c => c.Rule));
            Assert.DoesNotContain(Rules.RuleIds, id => !covered.Contains(id));
        }

        [Fact]
        public void EveryCaseNamesItsSource()
        {
            Assert.DoesNotContain(AllCases, c => !(c.Source.StartsWith("log:") || c.Source.StartsWith("screen:") || c.Source.StartsWith("code:")));
        }

        // The names that ZoneManager.SetActiveZone and SpreadPax.Check look for.
        [Theory]
        [InlineData("ville des os, les mines d’asphalte, 18 strates de profondeur", "City of Bones", "Asphalt Mines")]
        [InlineData("Grande mer, les mines d’asphalte", "Great Sea", "Asphalt Mines")]
        [InlineData("catacombes populaires, la tombe des dévoreurs", "Tomb of the Eaters")]
        [InlineData("une arche rouillée, surface", "rusted archway")]
        [InlineData("Red Rock, surface")]
        public void ZoneNamesCarryTheEnglishThatTheGameLooksFor(string zone, params string[] expected)
        {
            string result = Rules.AppendEnglish("zone-name", zone);
            Assert.StartsWith(zone, result);
            Assert.Equal(expected.OrderBy(name => name), result.Substring(zone.Length).Split('\n', StringSplitOptions.RemoveEmptyEntries).OrderBy(name => name));
        }

        [Theory]
        // A colour around the whole text is kept, as are the colours of what is kept.
        [InlineData("{{g|You die!}}", "{{g|Vous mourez !}}")]
        [InlineData("&RYou die!", "&RVous mourez !")]
        [InlineData("&RYou die!&y", "&RVous mourez !&y")]
        [InlineData("{{r|Le {{W|fouilleur}} dies!}}", "{{r|Le {{W|fouilleur}} meurt !}}")]
        [InlineData("&RLe fouilleur&y dies!", "&RLe fouilleur&y meurt !")]
        [InlineData("{{W|Le fouilleur}} dies!", "{{W|Le fouilleur}} meurt !")]
        [InlineData("Le {{W|fouilleur dies!}}", "Le {{W|fouilleur dies!}}")]
        [InlineData("Le fouilleur {{R|dies}}!", "Le fouilleur {{R|dies}}!")]
        [InlineData("Le fouilleur &Rdies!", "Le fouilleur &Rdies!")]
        // "&&" displays an ampersand: it is not a colour code.
        [InlineData("Dupont && fils dies!", "Dupont && fils meurt !")]
        public void ColoursAreKeptOrTheTextIsLeftAlone(string text, string expected)
        {
            Assert.Equal(expected, Rules.Apply("MessageLog", text));
        }

        // Only the game knows the player: a rule hands it the participle to agree.
        [Theory]
        [InlineData("You were bitten to death by un babouin.", "Vous avez été mordue à mort par un babouin.")]
        [InlineData("You were immolated.", "Vous avez été brûlée vive.")]
        [InlineData("You bled to death.", "Vous êtes morte vidée de votre sang.")]
        [InlineData("You were dissolved by une limace.", "Vous avez été dissoute par une limace.")]
        [InlineData("You were lased to death by une tourelle.", "Vous avez été tuée au laser par une tourelle.")]
        [InlineData("You were psychically extinguished by Mehmet.", "Vous avez été anéantie par voie psychique par Mehmet.")]
        [InlineData("You were cooked.", "Vous avez été cuite.")]
        public void WhatKilledThePlayerAgreesWithThem(string text, string expected)
        {
            FrenchRouteRules rules = FrenchRouteRules.Load(Path.Combine(AppContext.BaseDirectory, "ROUTES"), TestData.Lexicon, new List<string>());
            rules.AgreeWithPlayer = word => FrenchInflection.AgreePhrase(word, FrenchGender.Feminine, false, TestData.Lexicon);
            Assert.Equal(expected, rules.Apply("Journal", text));
        }

        [Theory]
        // "$" matches before a final line break, which the rule would drop.
        [InlineData("You die!\n")]
        [InlineData("You die!\n\n")]
        public void TextThatTheRuleDoesNotCoverIsLeftAlone(string text)
        {
            Assert.Equal(text, Rules.Apply("MessageLog", text));
        }

        [Theory]
        // A colour code colours all that follows: captures that change order would change colour.
        [InlineData("^(?<a>.+) XX (?<b>.+)$", "{b} YY {a}", "&Rone&y XX &Gtwo&y", "&Rone&y XX &Gtwo&y")]
        [InlineData("^(?<a>.+) XX (?<b>.+)$", "{b} YY {a}", "one XX {{G|two}}", "{{G|two}} YY one")]
        // A group repeated by a quantifier only keeps its last capture.
        [InlineData("^((?<a>.)+) XX$", "{a} YY", "abc XX", "abc XX")]
        public void RuleThatWouldLoseSomethingDoesNotApply(string pattern, string replacement, string text, string expected)
        {
            FrenchRouteRules rules = new FrenchRouteRules(TestData.Lexicon);
            Assert.Null(rules.AddRule(new[] { "probe", "MessageLog", pattern, replacement }));
            Assert.Equal(expected, rules.Apply("MessageLog", text));
        }

        // The game writes the possessor first, "Your" or a French name with the English
        // mark; one piece writes the thing possessed and its possessor in French order.
        private const string Glow = "^(?<who>Your|.+?'s?) glow dims\\.$";
        private const string Drain = "^You resist (?<who>your|the|.+?'s?|\\S+) life drain!$";
        private const string Wounds = "^One of (?<who>your|.+?'s?) wounds stops bleeding because of (?<by>your|.+?'s?) attack\\.$";
        private const string Spikes = "^Spikes grow out of (?<who>your|the|son|.+?'s?) (?<part>.+)!$";
        private const string Mount = "^(?<what>\\w+) of (?<who>your|.+?'s?) mount!$";

        [Theory]
        [InlineData(Glow, "{who's:lueur} faiblit.", "Your glow dims.", "Votre lueur faiblit.")]
        [InlineData(Glow, "{who's:lueur} faiblit.", "Le fouilleur's glow dims.", "La lueur du fouilleur faiblit.")]
        [InlineData(Glow, "{who's:lueur} faiblit.", "Mehmet's glow dims.", "La lueur de Mehmet faiblit.")]
        [InlineData(Glow, "{who's:lueur} faiblit.", "Les fouilleurs' glow dims.", "La lueur des fouilleurs faiblit.")]
        [InlineData(Glow, "{who's:lueur} faiblit.", "L’automate's glow dims.", "La lueur de l’automate faiblit.")]
        [InlineData(Glow, "{who's:esprit} faiblit.", "Iseppa's glow dims.", "L’esprit d’Iseppa faiblit.")]
        // The colour of the name is kept, wherever the game closed it.
        [InlineData(Glow, "{who's:lueur} faiblit.", "{{B|Mehmet's}} glow dims.", "La lueur de {{B|Mehmet}} faiblit.")]
        [InlineData(Glow, "{who's:lueur} faiblit.", "{{B|Mehmet}}'s glow dims.", "La lueur de {{B|Mehmet}} faiblit.")]
        [InlineData(Glow, "{who's:lueur} faiblit.", "{{r|Le fouilleur's glow dims.}}", "{{r|La lueur du fouilleur faiblit.}}")]
        // A coloured "Your" would lose its colour: the text is left alone.
        [InlineData(Glow, "{who's:lueur} faiblit.", "{{G|Your}} glow dims.", "{{G|Your}} glow dims.")]
        // A capital only where a sentence starts.
        [InlineData(Glow, "Enfin. {who's:lueur} faiblit.", "Your glow dims.", "Enfin. Votre lueur faiblit.")]
        [InlineData(Glow, "Enfin, {who's:lueur} faiblit.", "Le fouilleur's glow dims.", "Enfin, la lueur du fouilleur faiblit.")]
        // After "de" and "à", contracted with the article of the thing.
        [InlineData(Drain, "Vous résistez {who's:drain de vie:a} !", "You resist le fouilleur's life drain!", "Vous résistez au drain de vie du fouilleur !")]
        [InlineData(Drain, "Vous résistez {who's:drain de vie:a} !", "You resist your life drain!", "Vous résistez à votre drain de vie !")]
        [InlineData(Wounds, "L’une {who's:blessures:de} se referme grâce {by's:attaque:a}.", "One of your wounds stops bleeding because of le fouilleur's attack.", "L’une de vos blessures se referme grâce à l’attaque du fouilleur.")]
        [InlineData(Wounds, "L’une {who's:blessures:de} se referme grâce {by's:attaque:a}.", "One of les fouilleurs' wounds stops bleeding because of your attack.", "L’une des blessures des fouilleurs se referme grâce à votre attaque.")]
        // The determiner of a pronoun set, which the game writes for a creature already
        // named, agrees with the thing; "the" means that nobody owns it.
        [InlineData(Drain, "Vous résistez {who's:drain de vie:a} !", "You resist son life drain!", "Vous résistez à son drain de vie !")]
        [InlineData(Drain, "Vous résistez {who's:attaque:a} !", "You resist son life drain!", "Vous résistez à son attaque !")]
        [InlineData(Drain, "Vous résistez {who's:blessures:a} !", "You resist leur life drain!", "Vous résistez à leurs blessures !")]
        [InlineData(Drain, "Vous résistez {who's:lueur:a} !", "You resist son life drain!", "Vous résistez à sa lueur !")]
        [InlineData(Drain, "Vous résistez {who's:drain de vie:a} !", "You resist the life drain!", "Vous résistez au drain de vie !")]
        [InlineData(Drain, "à cause {who's:attaque:de}", "You resist the life drain!", "à cause de l’attaque")]
        [InlineData(Spikes, "Des pointes sortent {part:of:who:de} !", "Spikes grow out of the bras gauche!", "Des pointes sortent du bras gauche !")]
        [InlineData(Spikes, "Des pointes sortent {part:of:who:de} !", "Spikes grow out of son bras gauche!", "Des pointes sortent de son bras gauche !")]
        // A thing that another group captured: a body part, the name of an object.
        [InlineData(Spikes, "Des pointes sortent {part:of:who:de} !", "Spikes grow out of your bras gauche!", "Des pointes sortent de votre bras gauche !")]
        [InlineData(Spikes, "Des pointes sortent {part:of:who:de} !", "Spikes grow out of le fouilleur's bras gauche!", "Des pointes sortent du bras gauche du fouilleur !")]
        [InlineData(Spikes, "Des pointes sortent {part:of:who:de} !", "Spikes grow out of le fouilleur's {{c|tête}}!", "Des pointes sortent de la {{c|tête}} du fouilleur !")]
        [InlineData(Spikes, "{part:of:who} !", "Spikes grow out of Mehmet's mains!", "Les mains de Mehmet !")]
        public void PossessorAndThingPossessedAreWrittenInFrenchOrder(string pattern, string replacement, string text, string expected)
        {
            FrenchRouteRules rules = new FrenchRouteRules(TestData.Lexicon);
            Assert.Null(rules.AddRule(new[] { "probe", "MessageLog", pattern, replacement }));
            Assert.Equal(expected, rules.Apply("MessageLog", text));
        }

        [Theory]
        [InlineData("le bras gauche", "{limb:le}")]
        [InlineData("au bras gauche", "{limb:le:a}")]
        [InlineData("du bras gauche", "{limb:le:de}")]
        public void ACapturedNounTakesItsDefiniteArticle(string expected, string piece)
        {
            FrenchRouteRules rules = new FrenchRouteRules(TestData.Lexicon);
            Assert.Null(rules.AddRule(new[] { "probe", "Journal", "^on \\S+ (?<limb>.+)$", piece }));
            Assert.Equal(expected, rules.Apply("Journal", "on votre bras gauche"));
        }

        [Fact]
        public void ALiteralThatEndsWithASpaceKeepsIt()
        {
            // "…the favorite dish of " + villageName: the code glues a name to the literal.
            FrenchRouteRules rules = new FrenchRouteRules(TestData.Lexicon);
            Assert.Null(rules.AddRule(new[] { "probe", "Journal", "^the favorite dish of(?<gap> )?$", "le plat que préfère{?{gap}}" }));
            Assert.Equal("le plat que préfère ", rules.Apply("Journal", "the favorite dish of "));
            Assert.Equal("le plat que préfère", rules.Apply("Journal", "the favorite dish of"));
        }

        [Fact]
        public void ThingPossessedCanBeTranslatedByAMap()
        {
            FrenchRouteRules rules = new FrenchRouteRules(TestData.Lexicon);
            Assert.Null(rules.AddMapEntry(new[] { "machine", "Flywheel", "volant" }));
            Assert.Null(rules.AddRule(new[] { "probe", "MessageLog", Mount, "{what:machine:of:who} !" }));
            Assert.Equal("Le volant du fouilleur !", rules.Apply("MessageLog", "Flywheel of le fouilleur's mount!"));
            Assert.Equal("Votre volant !", rules.Apply("MessageLog", "Flywheel of your mount!"));
            Assert.Equal("Gear of your mount!", rules.Apply("MessageLog", "Gear of your mount!"));
        }

        [Fact]
        public void LongTextsAreLeftAlone()
        {
            string text = new string('x', FrenchRouteRules.MaxTextLength) + " dies!";
            Assert.Equal(text, Rules.Apply("MessageLog", text));
        }

        [Theory]
        [InlineData("id\tMessageLog\tYou die!\tVous mourez !", "anchored")]
        [InlineData("id\tUIText\t^You die!$\tVous mourez !", "unknown route")]
        [InlineData("id\tMessageLog\t^(?<who>.+) dies!$\tmeurt !", "drops")]
        [InlineData("id\tMessageLog\t^You die!$\t{who} meurt !", "does not capture")]
        [InlineData("id\tMessageLog\t^(?<who>.+) dies!$\t{who:nom} meurt !", "unknown map")]
        [InlineData("id\tMessageLog\t^(?<who>.+) dies!$\t{who meurt !", "unclosed")]
        [InlineData("id\tMessageLog\t^(?<who>.+ dies!$\t{who} meurt !", "invalid pattern")]
        [InlineData("id\tMessageLog\t^(?<who>.+?'s) glow dims$\t{who's:zorglub} faiblit", "no gender")]
        [InlineData("id\tMessageLog\t^(?<who>.+?'s) glow dims$\t{who's} faiblit", "invalid token")]
        [InlineData("id\tMessageLog\t^(?<who>.+?'s) (?<part>.+) dims$\t{part:of} faiblit", "invalid token")]
        [InlineData("id\tMessageLog\t^(?<who>.+?'s) (?<part>.+) dims$\t{part:of:whom} faiblit", "does not capture")]
        [InlineData("id\tMessageLog\t^(?<who>.+?'s) (?<part>.+) dims$\t{part:of:who:le} faiblit", "invalid token")]
        public void InvalidRuleIsRefused(string line, string reason)
        {
            FrenchRouteRules rules = new FrenchRouteRules(TestData.Lexicon);
            string problem = rules.AddRule(line.Split('\t'));
            Assert.NotNull(problem);
            Assert.Contains(reason, problem);
            Assert.Equal(0, rules.Count);
        }

        [Theory]
        [InlineData("glass chérubin babouin", "chérubin babouin de verre")]
        [InlineData("mechanical glass chérubin babouin mécanique", "chérubin babouin mécanique de verre")]
        [InlineData("mechanical chérubin ours", "chérubin ours mécanique")]
        [InlineData("star chérubin chauve-souris", "chérubin chauve-souris stellaire")]
        [InlineData("chérubin tortue", "chérubin tortue")]
        [InlineData("", "")]
        public void Name_of_a_cherub(string name, string expected)
        {
            Assert.Equal(expected, FrenchCherubs.Name(name, word => Rules.TranslateWord("cherub-caste", word)));
        }

        // The two texts of CherubimSpawner, as the game writes them.
        private const string Cherub = "Gallium veins press against the underside of =pronouns.possessive= crystalline *skin* and gleam warmly. =pronouns.Possessive= body is perfect, and the whole of it is wet with amniotic slick; could =pronouns.subjective= have just now peeled =pronouns.reflexive= off an oil canvas? =verb:Were:afterpronoun= =pronouns.subjective= cast into the material realm by a dreaming, dripping brain? Whatever the embryo, =pronouns.subjective= =verb:are:afterpronoun= now the archetypal *creatureType*; it's all there in impeccable simulacrum: *features*. Perfection is realized.";
        private const string MechanicalCherub = "Dials tick and vacuum tubes mantle under synthetic *skin* and inside plastic joints. *features* are wrought from a vast and furcate machinery into the ideal form of the *creatureType*. By the artistry of =pronouns.possessive= construction, =pronouns.subjective= closely =verb:resemble:afterpronoun= =pronouns.possessive= referent, but an exposed cog here and an exhaust valve there betray the truth of =pronouns.possessive= nature. =pronouns.Possessive= movements are short and mimetic; =pronouns.subjective= =verb:inhabit:afterpronoun= the valley between the mountains of life and imagination.";

        [Theory]
        [InlineData(Cherub, "fourrure", "chérubin babouin", "vastes épaules,visage doux,yeux songeurs", " =pronouns.possessive:f= fourrure de cristal ", "l’archétype du babouin ;", " : vastes épaules, visage doux et yeux songeurs. ")]
        [InlineData(Cherub, "écailles", "chérubin tortue", "iridescence", " =pronouns.possessive:pl= écailles de cristal ", "l’archétype de la tortue ;", " : iridescence. ")]
        [InlineData(MechanicalCherub, "châssis", "chérubin ours mécanique", "éclat de chrome, diodes clignotantes", " =pronouns.possessive:m= châssis de synthèse ", "la forme idéale de l’ours.", ". Éclat de chrome et diodes clignotantes : ")]
        public void Description_of_a_cherub(string english, string skin, string name, string features, string skinText, string kindText, string featureText)
        {
            string template = Rules.TranslateWord("cherub-text", english);
            Assert.NotEqual(english, template);
            string text = FrenchCherubs.Describe(template, skin, FrenchCherubs.Kind(name), features, TestData.Lexicon);
            Assert.Contains(skinText, text);
            Assert.Contains(kindText, text);
            Assert.Contains(featureText, text);
            Assert.DoesNotContain("*", text);
        }

        [Fact]
        public void A_popup_of_several_lines_is_rewritten_line_by_line()
        {
            string text = "Vous volez à une vitesse de 3.\n\n{{C|* This mutation's base rank is 3.}}\n{{G|+ This mutation's rank is increased by 2 due to your high Ego.}}\n\n"
                + "It will cost {{C|1}} mutation point to increase Ailes's rank by 1.\nDo you wish to increase this mutation's rank?";
            string result, rule;
            Assert.True(Rules.TryApply("Popup", text, out result, out rule));
            Assert.Equal("Vous volez à une vitesse de 3.\n\n{{C|* Le rang de base de cette mutation est 3.}}\n{{G|+ Le rang de cette mutation augmente de 2 grâce à votre Ego élevé.}}\n\n"
                + "Faire monter Ailes d’un rang coûtera {{C|1}} point de mutation.\nVoulez-vous augmenter le rang de cette mutation ?", result);
            Assert.Equal("mutation-base-rank+mutation-rank-high+mutation-cost+mutation-increase-ask", rule);

            // A route that is not read by line, and a text of which no line is known, stay as they are.
            Assert.False(Rules.TryApply("MessageLog", text, out result, out rule));
            Assert.False(Rules.TryApply("Popup", "Première ligne.\nSeconde ligne.", out result, out rule));
        }
    }
}
