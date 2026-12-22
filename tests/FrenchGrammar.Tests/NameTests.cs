using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>Order and agreement of the parts of a displayed name (FrenchNames).</summary>
    public class NameTests
    {
        // Places of the parts in the game: XRL.World.DescriptionBuilder.
        private const int Mark = -800, Adjective = -500, Honorific = -440, Base = 10, Epithet = 70, Title = 540, Clause = 600, Tag = 1100;

        private static FrenchNames.Part Part(string text, int order, bool honorific = false)
        {
            return new FrenchNames.Part(text, order, honorific);
        }

        private static string Compose(FrenchGender gender, bool plural, params FrenchNames.Part[] parts)
        {
            return FrenchNames.Compose(parts, null, gender, plural, TestData.Lexicon);
        }

        [Fact]
        public void AdjectiveFollowsTheNounAndAgrees()
        {
            // Seen in game on 2026-12-22: "mouillé poisson-lueur [swimming]", "taché de vase serpe à vigne en acier".
            Assert.Equal("poisson-lueur {{B|mouillé}} {{y|[{{B|à la nage}}]}}", Compose(FrenchGender.Masculine, false,
                Part("{{B|mouillé}}", Adjective - 25), Part("poisson-lueur", Base), Part("{{y|[{{B|à la nage}}]}}", Tag)));
            Assert.Equal("serpe à vigne en {{Y|acier}} tachée de {{g|vase}}", Compose(FrenchGender.Feminine, false,
                Part("taché de {{g|vase}}", Adjective - 20), Part("serpe à vigne en {{Y|acier}}", Base)));
            Assert.Equal("amibe géante {{r|ensanglantée}}", Compose(FrenchGender.Feminine, false,
                Part("{{r|ensanglanté}}", Adjective), Part("amibe géante", Base)));
            Assert.Equal("fouilleurs gelés", Compose(FrenchGender.Masculine, true,
                Part("gelé", Adjective), Part("fouilleurs", Base)));
        }

        [Fact]
        public void EnglishAdjectiveNearestToTheNounComesFirst()
        {
            Assert.Equal("dague en fer gravée aiguisée tachée de sang", Compose(FrenchGender.Feminine, false,
                Part("taché de sang", Adjective - 25), Part("aiguisé", Adjective - 20), Part("gravé", Adjective), Part("dague en fer", Base)));
        }

        [Fact]
        public void ShortAdjectivesStayBeforeTheNoun()
        {
            Assert.Equal("petite roche moussue", Compose(FrenchGender.Feminine, false,
                Part("petit", Adjective - 20), Part("moussu", Adjective), Part("roche", Base)));
            Assert.Equal("vieil automate", Compose(FrenchGender.Masculine, false, Part("vieux", Adjective), Part("automate", Base)));
            Assert.Equal("vieux hibou", Compose(FrenchGender.Masculine, false, Part("vieux", Adjective), Part("hibou", Base)));
            Assert.Equal("vieille épée", Compose(FrenchGender.Feminine, false, Part("vieux", Adjective), Part("épée", Base)));
        }

        [Fact]
        public void HonorificsFrameTheName()
        {
            Assert.Equal("Irudad l’Ancien", Compose(FrenchGender.Masculine, false,
                Part("l’Ancien", Honorific, true), Part("Irudad", Base)));
            Assert.Equal("Gardien Yrame ensanglanté", Compose(FrenchGender.Masculine, false,
                Part("ensanglanté", Adjective - 25), Part("Gardien", Honorific, true), Part("Yrame", Base)));
        }

        [Fact]
        public void EpithetsTitlesAndClausesStayLast()
        {
            Assert.Equal("fouilleur ensanglanté, le balafré", Compose(FrenchGender.Masculine, false,
                Part("ensanglanté", Adjective), Part("fouilleur", Base), Part(", le balafré", Epithet)));
            Assert.Equal("Resheph le Pénitent ensanglanté, dernier sultan", Compose(FrenchGender.Masculine, false,
                Part("ensanglanté", Adjective), Part("Resheph", Base), Part("le Pénitent", Epithet), Part(", dernier sultan", Title)));
            Assert.Equal("outre scellée de 32 drams d’eau [vide]", Compose(FrenchGender.Feminine, false,
                Part("scellé", Adjective), Part("outre", Base), Part("de 32 drams d’eau", Clause), Part("[vide]", Tag)));
        }

        [Theory]
        [InlineData("{{B|eau}}", "{{B|eau}}")]
        [InlineData("{{B|eau}}", "{{B|eau}} {{Y|salée}}", "{{Y|salé}}")]
        [InlineData("{{B|eau}}", "{{B|eau}} {{w|saumâtre}} {{r|sanglante}}", "{{r|sanglant}}", "{{w|saumâtre}}")]
        [InlineData("{{m|vin}}", "{{m|vin}} {{Y|dilué}}", "{{Y|dilué}}")]
        [InlineData("{{Y|sel}}", "{{Y|sel}} {{C|lumineux}}", "{{C|lumineux}}")]
        [InlineData("{{slimy|vase}}", "{{slimy|vase}} {{C|lumineuse}}", "{{C|lumineux}}")]
        [InlineData("{{g|algues}}", "{{g|algues}} {{Y|salées}}", "{{Y|salé}}")]
        [InlineData("{{brainbrine|saumure cérébrale}}", "{{brainbrine|saumure cérébrale}} {{W|sucrée}}", "{{W|sucré}}")]
        public void AdjectivesOfALiquidFollowIt(string noun, string expected, params string[] adjectives)
        {
            Assert.Equal(expected, FrenchNames.LiquidName(adjectives, noun, TestData.Lexicon));
        }

        [Theory]
        [InlineData("de {{B|eau douce}}", "d’{{B|eau douce}}")]
        [InlineData("de {{m|vin}}", "de {{m|vin}}")]
        [InlineData("de 32 drams d’eau", "de 32 drams d’eau")]
        [InlineData("[vide]", "[vide]")]
        [InlineData("dent", "dent")]
        public void AClauseIsContracted(string clause, string expected)
        {
            Assert.Equal(expected, FrenchNames.ContractClause(clause, TestData.Lexicon));
        }

        [Fact]
        public void TextThatIntroducesTheNameStaysFirst()
        {
            Assert.Equal("[{{W|Implant}}] - optique nocturne rouillée", Compose(FrenchGender.Feminine, false,
                Part("rouillé", Adjective), Part("[{{W|Implant}}] -", Adjective + 40), Part("optique nocturne", Base)));
            string sword = FrenchNames.TranslatePart("{{R|Ezmahil}} the", TestData.Lexicon);
            Assert.Equal("{{R|Ezmahil}}, épée longue aiguisée", Compose(FrenchGender.Feminine, false,
                Part(sword, Adjective - 60), Part("aiguisé", Adjective - 20), Part("épée longue", Base)));
            Assert.Equal("! dague rouillée", Compose(FrenchGender.Feminine, false,
                Part("!", Mark), Part("rouillé", Adjective), Part("dague", Base)));
        }

        [Fact]
        public void ColourCoversTheNameButNotItsTags()
        {
            FrenchNames.Part[] parts = { Part("ensanglanté", Adjective), Part("hache", Base), Part("[vide]", Tag) };
            Assert.Equal("{{r|hache ensanglantée}} [vide]", FrenchNames.Compose(parts, "r", FrenchGender.Feminine, false, TestData.Lexicon));
            FrenchNames.Part[] untagged = { Part("ensanglanté", Adjective), Part("hache", Base) };
            Assert.Equal("{{r|hache ensanglantée}}", FrenchNames.Compose(untagged, "r", FrenchGender.Feminine, false, TestData.Lexicon));
        }

        [Theory]
        [InlineData("petite caisse", "caisse")]
        [InlineData("{{K|vieille}} épée longue", "épée")]
        [InlineData("hache à main", "hache")]
        [InlineData("faux en acier", "faux")]
        [InlineData("grand", "grand")]
        [InlineData("", "")]
        public void HeadNounSkipsTheAdjectivesBeforeIt(string name, string noun)
        {
            Assert.Equal(noun, FrenchNames.HeadNoun(name, TestData.Lexicon));
        }

        [Theory]
        [InlineData("mighty", "surpuissant")]
        [InlineData("{{c|smart}}", "{{c|intelligent}}")]
        [InlineData("{{Y|lege{{W|n}}dary}}", "{{Y|lége{{W|n}}daire}}")]
        [InlineData("{{r|ensanglanté}}", "{{r|ensanglanté}}")]
        public void PartsWrittenInTheCodeAreTranslated(string english, string french)
        {
            Assert.Equal(french, FrenchNames.TranslatePart(english, TestData.Lexicon));
        }

        [Theory]
        [InlineData("[{{B|assis sur}} {{B|une chaise}}]", "[{{B|assise sur}} {{B|une chaise}}]")]
        [InlineData("[{{r|fêlé}}]", "[{{r|fêlée}}]")]
        [InlineData("{{y|[{{B|à la nage}}]}}", "{{y|[{{B|à la nage}}]}}")]
        [InlineData("{{y|({{W|faible}})}}", "{{y|({{W|faible}})}}")]
        public void TagsAgree(string tag, string feminine)
        {
            Assert.Equal(feminine, FrenchInflection.AgreePhrase(tag, FrenchGender.Feminine, false, TestData.Lexicon));
        }

        [Theory]
        [InlineData("animated porte", "animated", "porte anim\u00e9e")]
        [InlineData("Animated Porte", "animated", "Porte anim\u00e9e")]
        [InlineData("animated automate", "animated", "automate anim\u00e9")]
        [InlineData("mechanical babouin", "mechanical", "babouin m\u00e9canique")]
        [InlineData("mechanical hache \u00e0 main", "mechanical", "hache \u00e0 main m\u00e9canique")]
        // Not the prefix, or nothing after it.
        [InlineData("animatedporte", "animated", "animatedporte")]
        [InlineData("animated", "animated", "animated")]
        [InlineData("porte", "animated", "porte")]
        [InlineData("", "animated", "")]
        public void An_English_adjective_before_a_French_name_goes_after_it(string name, string english, string expected)
        {
            Assert.Equal(expected, FrenchNames.WithEnglishPrefix(name, english, TestData.Lexicon));
        }

        [Theory]
        [InlineData("=hamsa.an=", "dague", false, "une dague")]
        [InlineData("=hamsa.an=", "automate", false, "un automate")]
        [InlineData("=hamsa.an=", "gants", false, "des gants")]
        [InlineData("=hamsa.an=", "{{w|dague en bronze}}", false, "une {{w|dague en bronze}}")]
        [InlineData("=hamsa.an=", "Stopsvaalinn", true, "Stopsvaalinn")]
        [InlineData("=hamsa=, =hamsa.an=.", "dague", false, "dague, une dague.")]
        [InlineData("=atzmus.creature.an=", "dague", false, "=atzmus.creature.an=")]
        [InlineData("=hamsa.an=", "", false, "=hamsa.an=")]
        public void A_golem_names_what_was_drawn_with_its_French_article(string text, string name, bool proper, string expected)
        {
            Assert.Equal(expected, FrenchGolems.Fill(text, "hamsa", name, proper, TestData.Lexicon));
        }

        [Theory]
        [InlineData("dents luisantes|poil r\u00eache|yeux enfonc\u00e9s", false, "dents luisantes, poil r\u00eache, yeux enfonc\u00e9s")]
        [InlineData("dents luisantes|poil r\u00eache", true, "Dents luisantes, poil r\u00eache")]
        [InlineData("yeux, sans \u00e2ge|port fier", false, "yeux, sans \u00e2ge ; port fier")]
        [InlineData("port fier", false, "port fier")]
        public void The_list_of_features_has_no_article(string items, bool capitalize, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.BareList(items.Split('|'), capitalize));
            Assert.Equal("", FrenchGrammar.BareList(new string[0], capitalize));
        }
    }
}
