using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class TitleTests
    {
        [Theory]
        [InlineData("les puits de rouille", "Les Puits de rouille", "les Puits de rouille")]
        [InlineData("l\u2019escalier de la Lune", "L\u2019Escalier de la Lune", "l\u2019Escalier de la Lune")]
        [InlineData("palais de Mehmet", "Palais de Mehmet", "Palais de Mehmet")]
        // The adjective before the noun and the noun.
        [InlineData("la grande saline du nord", "La Grande Saline du nord", "la Grande Saline du nord")]
        [InlineData("points de vie", "Points de vie", "Points de vie")]
        [InlineData("{{r|les}} {{g|puits}}", "{{r|Les}} {{g|Puits}}", "{{r|les}} {{g|Puits}}")]
        [InlineData("\u00e9cole", "\u00c9cole", "\u00c9cole")]
        [InlineData("la", "La", "La")]
        [InlineData("", "", "")]
        // Written by the game's code around a French name.
        [InlineData("the puits", "The Puits", "the Puits")]
        public void A_title_capitalises_its_first_noun(string phrase, string title, string withArticle)
        {
            Assert.Equal(title, FrenchTitles.TitleCase(phrase, TestData.Lexicon));
            Assert.Equal(withArticle, FrenchTitles.TitleCaseWithArticle(phrase, TestData.Lexicon));
        }

        [Theory]
        [InlineData("Les Puits de rouille", "les Puits de rouille")]
        [InlineData("L\u2019Hydropon", "l\u2019Hydropon")]
        [InlineData("Joppa", "Joppa")]
        [InlineData("Lesage", "Lesage")]
        [InlineData("", "")]
        public void Only_an_article_loses_its_capital(string phrase, string expected)
        {
            Assert.Equal(expected, FrenchTitles.LowerArticle(phrase));
        }

        [Theory]
        [InlineData("la Tombe des sultans", "la", "Tombe des sultans")]
        [InlineData("L'Hydropon", "l\u2019", "Hydropon")]
        [InlineData("{{r|des ruines}}", "des", "{{r|ruines}}")]
        [InlineData("the outskirts", "the", "outskirts")]
        [InlineData("Lacville", "", "Lacville")]
        [InlineData("les", "", "les")]
        [InlineData(null, "", null)]
        public void A_name_gives_its_article(string name, string article, string rest)
        {
            string foundArticle, foundRest;
            Assert.Equal(article != "", FrenchTitles.TryStripArticle(name, out foundArticle, out foundRest));
            Assert.Equal(article, foundArticle);
            Assert.Equal(rest, foundRest);
        }

        [Theory]
        // The defaults follow the name.
        [InlineData("le", "jungle", "la ")]
        [InlineData("le", "collines", "les ")]
        [InlineData("the", "orbite haute", "l\u2019")]
        [InlineData("un", "ruines", "des ")]
        [InlineData("some", "ruines", "des ")]
        [InlineData("a", "jungle", "une ")]
        [InlineData("The", "jungle", "La ")]
        [InlineData("le", "Rustwell", "le ")]
        [InlineData("le", "bras", "le ")]
        // The article of the place is kept.
        [InlineData("la", "Rustwell", "la ")]
        [InlineData("l' ", "Hydropon", "l\u2019")]
        [InlineData("", "Joppa", "")]
        [InlineData(null, "Joppa", "")]
        public void A_place_has_the_article_of_its_name(string article, string name, string expected)
        {
            Assert.Equal(expected, FrenchTitles.ArticleBefore(article, name, TestData.Lexicon));
        }

        [Theory]
        [InlineData("jungle", "visqueux", "jungle visqueuse")]
        [InlineData("champs de fleurs", "enduit de vase", "champs de fleurs enduits de vase")]
        [InlineData("les collines", "goudronneux", "les collines goudronneuses")]
        [InlineData("Rustwell", "goudronneux", "Rustwell goudronneux")]
        [InlineData("jungle", "", "jungle")]
        public void The_adjective_of_a_biome_agrees_with_the_place(string name, string adjective, string expected)
        {
            Assert.Equal(expected, FrenchTitles.Describe(name, adjective, TestData.Lexicon));
        }

        [Theory]
        [InlineData("collines", "les collines", "des collines")]
        [InlineData("petite caisse", "la petite caisse", "une petite caisse")]
        public void Articles_follow_the_number_of_the_noun(string noun, string definite, string indefinite)
        {
            Assert.Equal(definite, FrenchGrammar.Le(noun, TestData.Lexicon));
            Assert.Equal(indefinite, FrenchGrammar.Un(noun, TestData.Lexicon));
        }
    }
}
