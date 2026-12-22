using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The possessive of a name: "the snapjaw's head" is "la tête du claquemâchoire",
    /// "your head" is "votre tête".
    /// </summary>
    public class GenitiveTests
    {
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
