using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The possessive of a name: "the snapjaw's head" is "la tête du claquemâchoire",
    /// "your head" is "votre tête".
    /// </summary>
    public class GenitiveTests
    {
        private static readonly FrenchBodyParts BodyParts = FrenchBodyParts.Load(TestData.Directory, TestData.Lexicon, TestData.Errors);

        [Theory]
        [InlineData("fouilleur's", "de fouilleur")]
        [InlineData("fouilleurs'", "de fouilleurs")]
        [InlineData("ours'", "d’ours")]
        [InlineData("{{B|Iseppa's}}", "d’{{B|Iseppa}}")]
        [InlineData("le fouilleur", "du fouilleur")]
        public void De_reads_back_a_possessive_that_the_game_wrote(string value, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.De(FrenchGrammar.OwnerOf(value), TestData.Lexicon));
        }

        [Theory]
        [InlineData("dans", "atelier", false, "Argyve", false, false, "dans l’atelier d’Argyve")]
        [InlineData("dans", "atelier", false, null, true, false, "dans son atelier")]
        [InlineData("dans", "tente", true, null, true, false, "dans sa tente")]
        [InlineData("dans", "cabane", true, "le fermier", false, false, "dans la cabane du fermier")]
        [InlineData("près de", "moulin de village", false, null, false, false, "près du moulin de village")]
        [InlineData("près de", "plaque de vigne d’eau", true, null, false, false, "près de la plaque de vigne d’eau")]
        [InlineData("près de", "atelier", false, "Argyve", false, false, "près de l’atelier d’Argyve")]
        [InlineData("près de", "tente", true, null, true, false, "près de sa tente")]
        [InlineData("près de", "sanctuaire à Resheph", false, null, false, true, "près d’un sanctuaire à Resheph")]
        [InlineData("face à", "moulin de village", false, null, false, false, "face au moulin de village")]
        [InlineData("", "tente", true, null, false, true, "une tente")]
        [InlineData("dans", "", false, null, false, false, "dans")]
        public void A_landmark_follows_its_preposition(string preposition, string place, bool feminine, string owner, bool own, bool indefinite, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.Landmark(preposition, place, feminine ? FrenchGender.Feminine : FrenchGender.Masculine, false,
                owner, own, FrenchPerson.ThirdSingular, indefinite, TestData.Lexicon));
        }

        [Theory]
        [InlineData("fouilleur's {{c|left arm}}", "left arm", "{{c|bras gauche}} de fouilleur")]
        [InlineData("Iseppa's {{c|head}}", "head", "{{c|tête}} d’Iseppa")]
        [InlineData("ours' tail", "tail", "queue d’ours")]
        [InlineData("fouilleur légendaire's {{c|left arm}}", "left arm", "{{c|bras gauche}} de fouilleur légendaire")]
        [InlineData("homme-chèvre's {{W|right hand}}", "right hand", "{{W|main droite}} d’homme-chèvre")]
        public void A_severed_limb_is_named_before_its_owner(string name, string part, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.SeveredLimb(name, part, BodyParts.Translate, TestData.Lexicon));
        }

        [Theory]
        [InlineData("membre tranché", "left arm")]
        [InlineData("fouilleur {{c|left arm}}", "left arm")]
        [InlineData("{{c|left arm}}", "left arm")]
        [InlineData("fouilleur's {{c|left arm}}", "")]
        [InlineData("", "left arm")]
        public void A_name_built_otherwise_is_left_alone(string name, string part)
        {
            Assert.Null(FrenchGenitive.SeveredLimb(name, part, BodyParts.Translate, TestData.Lexicon));
        }

        [Theory]
        [InlineData("tête", "le fouilleur", "la tête du fouilleur")]
        [InlineData("tête", "la hache", "la tête de la hache")]
        [InlineData("tête", "l’automate", "la tête de l’automate")]
        [InlineData("tête", "les fouilleurs", "la tête des fouilleurs")]
        [InlineData("tête", "Mehmet", "la tête de Mehmet")]
        [InlineData("tête", "Iseppa", "la tête d’Iseppa")]
        [InlineData("tête", "un fouilleur", "la tête d’un fouilleur")]
        [InlineData("esprit", "le fouilleur", "l’esprit du fouilleur")]
        [InlineData("blessures", "le fouilleur", "les blessures du fouilleur")]
        [InlineData("défense mentale", "le fouilleur", "la défense mentale du fouilleur")]
        [InlineData("coup de bouclier", "Mehmet", "le coup de bouclier de Mehmet")]
        [InlineData("bouton d’activation", "la hache", "le bouton d’activation de la hache")]
        [InlineData("hache", "le fouilleur", "la hache du fouilleur")]
        [InlineData("mot inconnu", "le fouilleur", "le mot inconnu du fouilleur")]
        [InlineData("", "le fouilleur", "le fouilleur")]
        [InlineData("tête", "", "la tête")]
        public void A_named_possessor_follows_the_thing(string thing, string possessor, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.Genitive(thing, possessor, TestData.Lexicon));
        }

        [Theory]
        [InlineData("tête", FrenchPerson.SecondPlural, "votre tête")]
        [InlineData("esprit", FrenchPerson.SecondPlural, "votre esprit")]
        [InlineData("blessures", FrenchPerson.SecondPlural, "vos blessures")]
        [InlineData("tête", FrenchPerson.ThirdSingular, "sa tête")]
        [InlineData("épée", FrenchPerson.ThirdSingular, "son épée")]
        [InlineData("blessures", FrenchPerson.ThirdPlural, "leurs blessures")]
        [InlineData("", FrenchPerson.SecondPlural, "")]
        public void A_possessor_without_a_name_gives_a_determiner(string thing, FrenchPerson possessor, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.Possessed(thing, possessor, TestData.Lexicon));
        }

        [Theory]
        [InlineData("cendre étouffante", "W", "le fouilleur", "la {{W|cendre étouffante}} du fouilleur")]
        [InlineData("esprit", "rules", "Mehmet", "l’{{rules|esprit}} de Mehmet")]
        [InlineData("poison", null, "les fouilleurs", "le poison des fouilleurs")]
        public void The_thing_keeps_its_colour(string thing, string colour, string possessor, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.OfNamed(thing, colour, possessor, TestData.Lexicon));
        }

        [Theory]
        [InlineData("cendre étouffante", "W", "votre {{W|cendre étouffante}}")]
        [InlineData("écorce", "g", "votre {{g|écorce}}")]
        [InlineData("blessures", null, "vos blessures")]
        public void The_player_keeps_the_colour_too(string thing, string colour, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.OfPerson(thing, colour, FrenchPerson.SecondPlural, TestData.Lexicon));
        }

        [Theory]
        [InlineData(new string[0], null, null)]
        [InlineData(new[] { "withTitles" }, null, null)]
        [InlineData(new[] { "tête" }, "tête", null)]
        [InlineData(new[] { "withTitles", "défense mentale" }, "défense mentale", null)]
        [InlineData(new[] { "cendre étouffante", "W" }, "cendre étouffante", "W")]
        [InlineData(new[] { "long", "single", "cendre étouffante", "asIfKnown", "W" }, "cendre étouffante", "W")]
        public void The_thing_and_its_colour_are_the_parameters_the_game_does_not_know(string[] parameters, string thing, string colour)
        {
            string readThing, readColour;
            FrenchGenitive.Read(parameters, out readThing, out readColour);
            Assert.Equal(thing, readThing);
            Assert.Equal(colour, readColour);
        }

        [Theory]
        [InlineData("la hache", "le fouilleur", "la hache du fouilleur")]
        [InlineData("l’épée", "Mehmet", "l’épée de Mehmet")]
        [InlineData("les gants", "les fouilleurs", "les gants des fouilleurs")]
        public void A_thing_that_has_its_article_keeps_it(string thing, string possessor, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.GenitiveOfNamed(thing, possessor, TestData.Lexicon));
        }

        // |of#possessor: the thing is what another token wrote, with its article or without.
        [Theory]
        [InlineData("bras gauche", "le fouilleur", "le bras gauche du fouilleur")]
        [InlineData("mains", "Iseppa", "les mains d’Iseppa")]
        [InlineData("tête", "les fouilleurs", "la tête des fouilleurs")]
        [InlineData("la hache à main", "le fouilleur", "la hache à main du fouilleur")]
        [InlineData("l’épée", "Mehmet", "l’épée de Mehmet")]
        [InlineData("les gants", "l’automate", "les gants de l’automate")]
        [InlineData("{{c|hache}} à main", "le fouilleur", "la {{c|hache}} à main du fouilleur")]
        [InlineData("{{W|épée}}", "Mehmet", "l’{{W|épée}} de Mehmet")]
        [InlineData("une dague", "le fouilleur", "une dague du fouilleur")]
        [InlineData("", "le fouilleur", "le fouilleur")]
        public void A_thing_written_by_a_token_takes_its_named_possessor(string thing, string possessor, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.Belonging(thing, possessor, TestData.Lexicon));
        }

        [Theory]
        [InlineData("bras gauche", "votre bras gauche")]
        [InlineData("mains", "vos mains")]
        [InlineData("tête", "votre tête")]
        [InlineData("la hache à main", "votre hache à main")]
        [InlineData("l’épée", "votre épée")]
        [InlineData("l’automate", "votre automate")]
        [InlineData("les gants", "vos gants")]
        [InlineData("{{c|hache}} à main", "votre {{c|hache}} à main")]
        [InlineData("{{W|gants}}", "vos {{W|gants}}")]
        [InlineData("une dague", "votre dague")]
        [InlineData("des gants", "vos gants")]
        [InlineData("", "")]
        public void A_thing_written_by_a_token_takes_the_determiner_of_the_player(string thing, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.Belonging(thing, FrenchPerson.SecondPlural, TestData.Lexicon));
        }

        [Theory]
        [InlineData("l’épée", FrenchPerson.ThirdSingular, "son épée")]
        [InlineData("la hache à main", FrenchPerson.ThirdSingular, "sa hache à main")]
        [InlineData("les gants", FrenchPerson.ThirdPlural, "leurs gants")]
        public void The_determiner_follows_the_article_that_the_token_wrote(string thing, FrenchPerson possessor, string expected)
        {
            Assert.Equal(expected, FrenchGenitive.Belonging(thing, possessor, TestData.Lexicon));
        }

        // |de after the group: "à cause =origin.the.name's:poison:g|de=".
        [Theory]
        [InlineData("le {{g|poison}} du fouilleur", "du {{g|poison}} du fouilleur")]
        [InlineData("votre {{g|poison}}", "de votre {{g|poison}}")]
        [InlineData("les blessures de Mehmet", "des blessures de Mehmet")]
        [InlineData("l’esprit d’Iseppa", "de l’esprit d’Iseppa")]
        [InlineData("{{W|le fouilleur}}", "{{W|du fouilleur}}")]
        public void The_group_takes_de_like_any_noun(string group, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.De(group, TestData.Lexicon));
        }
    }
}
