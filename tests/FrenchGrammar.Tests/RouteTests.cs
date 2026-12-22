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
    }
}
