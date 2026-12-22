using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>The names of Factions.fr.xml and ChiliadFactions.fr.xml, with the article that a sentence gives them.</summary>
    public class FactionTests
    {
        private static IEnumerable<XElement> Factions()
        {
            return new[] { "Factions.fr.xml", "ChiliadFactions.fr.xml" }
                .SelectMany(file => XDocument.Load(Path.Combine(TestData.TablesDirectory, file)).Root.Elements("faction"))
                .Where(faction => faction.Attribute("DisplayName") != null);
        }

        // As FactionReplacers.FormattedName builds it. The game's own Plural is true by default.
        private static string Formatted(XElement faction)
        {
            string name = (string)faction.Attribute("DisplayName");
            if ((string)faction.Attribute("FormatWithArticle") != "true") return name;
            return FrenchGrammar.DefiniteArticle(FrenchGrammar.GenderOfPhrase(name, TestData.Lexicon),
                (string)faction.Attribute("Plural") != "false", FrenchGrammar.Elides(name, TestData.Lexicon)) + name;
        }

        [Fact]
        public void A_name_has_no_article_of_its_own()
        {
            string article, rest;
            Assert.DoesNotContain(Factions().Select(faction => (string)faction.Attribute("DisplayName")),
                name => FrenchTitles.TryStripArticle(name, out article, out rest));
        }

        [Fact]
        public void Only_a_proper_name_goes_without_an_article()
        {
            Assert.Equal(new[] { "Chavvah" }, Factions().Where(faction => (string)faction.Attribute("FormatWithArticle") != "true")
                .Select(faction => (string)faction.Attribute("Name")));
        }

        [Theory]
        [InlineData("Antelopes", "les antilopes")]
        [InlineData("Joppa", "les villageois de Joppa")]
        [InlineData("Naphtaali", "la tribu des Naphtaali")]
        [InlineData("Issachari", "la tribu des Issachari")]
        [InlineData("Consortium", "le Consortium de Phyta")]
        [InlineData("Wardens", "la Communion des gardiens")]
        [InlineData("Merchants", "la Guilde des marchands")]
        [InlineData("Resheph", "le Culte de l\u2019Agneau enroul\u00e9")]
        [InlineData("Daughters", "les Filles de l\u2019Exil")]
        [InlineData("Quetzal Council", "le Conseil de Quetzal")]
        [InlineData("Chavvah", "Chavvah, l\u2019Arbre de la Vie")]
        public void A_sentence_adds_the_article(string id, string expected)
        {
            Assert.Equal(expected, Formatted(Factions().Single(faction => (string)faction.Attribute("Name") == id)));
        }

        [Theory]
        // The cult that gives its name to a village (HistoricEvent ImportedFoodOrDrink generateFactionName).
        [InlineData("Culte du Sel", "le ")]
        [InlineData("Ordre du Sel", "l\u2019")]
        [InlineData("\u00c9glise du Sel", "l\u2019")]
        [InlineData("Soci\u00e9t\u00e9 du Sel", "la ")]
        public void A_village_cult_takes_a_singular_article(string name, string article)
        {
            Assert.Equal(article, FrenchGrammar.DefiniteArticle(FrenchGrammar.GenderOfPhrase(name, TestData.Lexicon), false,
                FrenchGrammar.Elides(name, TestData.Lexicon)));
        }
    }
}
