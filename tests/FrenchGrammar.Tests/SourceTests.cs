using System.Collections.Generic;
using System.IO;
using System.Xml;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>
    /// The English of a French text read on screen (FrenchSources.cs): how an English
    /// table and its French table are paired, and how a text of the screen is found.
    /// </summary>
    public class SourceTests
    {
        private const string Mark = "\u25B6";

        private static XmlElement Xml(string text)
        {
            XmlDocument document = new XmlDocument();
            document.LoadXml(text);
            return document.DocumentElement;
        }

        private static FrenchSourceIndex Index(string english, string french, string table = "Table")
        {
            FrenchSourceIndex index = new FrenchSourceIndex();
            index.AddTables(table, english == null ? null : Xml(english), Xml(french));
            return index;
        }

        private static readonly string EnglishObjects = @"<objects>
  <object Name='Torch' Load='Merge'>
    <part Name='Render' DisplayName='" + Mark + @"torch' />
    <part Name='Description' Short='" + Mark + @"A length of brinestalk is wrapped in oil-sodden cloth.' />
    <tag Name='SimpleConversation' Value='" + Mark + "Live and drink.~" + Mark + @"Peace, friend.' />
  </object>
  <object Name='Bed' Load='Merge'>
    <part Name='Render' DisplayName='" + Mark + @"bed' />
  </object>
</objects>";

        private const string FrenchObjects = @"<objects>
  <object Name='Bed' Load='Merge'>
    <part Name='Render' DisplayName='lit' />
    <xtagGrammar gender='m' />
  </object>
  <object Name='Torch' Load='Merge'>
    <part Name='Description' Short='Un tronçon de tige de saumure, enveloppé d’un linge gorgé d’huile.' />
    <part Name='Render' DisplayName='{{w|torche}}' />
    <tag Name='SimpleConversation' Value='Que l’eau vous garde.~Paix, l’ami.' />
  </object>
</objects>";

        [Theory]
        [InlineData("{{W|Force}} : {{C|15}}", "Force : 15")]
        [InlineData("{{r|{{W|deux}} niveaux}}", "deux niveaux")]
        [InlineData("&yVous &Wgagnez", "Vous gagnez")]
        [InlineData("R&&D et 2 ^^ 3", "R&D et 2 ^ 3")]
        [InlineData("<color=#009403FF>Keypad 7</color>", "Keypad 7")]
        [InlineData("l’ami\u00A0:\u202Foui\n  non", "l'ami : oui non")]
        [InlineData("a < b et b > c", "a < b et b > c")]
        public void Plain_is_the_text_as_the_player_reads_it(string text, string expected)
        {
            Assert.Equal(expected, FrenchSourceIndex.Plain(text));
        }

        [Fact]
        public void Elements_are_paired_by_what_the_English_does_not_mark_whatever_their_order()
        {
            FrenchSourceIndex index = Index(EnglishObjects, FrenchObjects, "Items");

            FrenchSourceMatch name = Assert.Single(index.Find("torche"));
            Assert.Equal("torch", name.English);
            Assert.Equal("Items", name.Table);
            Assert.Equal(FrenchSourceIndex.Whole, name.How);
            Assert.Equal("bed", Assert.Single(index.Find("lit")).English);
            Assert.Equal("A length of brinestalk is wrapped in oil-sodden cloth.",
                Assert.Single(index.Find("Un tronçon de tige de saumure, enveloppé d’un linge gorgé d’huile.")).English);
        }

        [Fact]
        public void Each_text_of_a_list_between_tildes_has_its_English()
        {
            FrenchSourceIndex index = Index(EnglishObjects, FrenchObjects);
            Assert.Equal("Peace, friend.", Assert.Single(index.Find("Paix, l’ami.")).English);
            Assert.Equal("Live and drink.", Assert.Single(index.Find("Que l’eau vous garde.")).English);
        }

        [Fact]
        public void The_text_of_an_element_and_the_text_after_a_child_are_paired()
        {
            FrenchSourceIndex index = Index(
                "<mutations><mutation Name='Wings'><description>" + Mark + "You fly. <stat Name='Level'/> per level, at most.</description></mutation></mutations>",
                "<mutations><mutation Name='Wings'><description>Vous volez. <stat Name='Level'/> par niveau, au plus.</description></mutation></mutations>");
            Assert.Equal("You fly.", Assert.Single(index.Find("Vous volez.")).English);
            Assert.Equal("per level, at most.", Assert.Single(index.Find("par niveau, au plus.")).English);
        }

        [Fact]
        public void A_string_of_the_mod_alone_has_its_identifier_for_English()
        {
            FrenchSourceIndex index = Index(null,
                "<strings><string Context='QudFR' ID='No text on screen.'>Aucun texte à l’écran.</string>"
                + "<string Context='QudFR' ID='Saved:' Value='Noté :' /></strings>");
            Assert.Equal("No text on screen.", Assert.Single(index.Find("Aucun texte à l'écran.")).English);
            Assert.Equal("Saved:", Assert.Single(index.Find("Noté :")).English);
        }

        [Fact]
        public void A_text_still_in_English_is_only_found_whole_and_an_unmarked_attribute_never()
        {
            FrenchSourceIndex index = Index(
                "<objects><object Name='Qud' Tile='qud.png'><part Name='Render' DisplayName='" + Mark + "the salt marshes of Qud' /></object></objects>",
                "<objects><object Name='Qud' Tile='qud.png'><part Name='Render' DisplayName='the salt marshes of Qud' /></object></objects>");
            Assert.Equal(0, index.Count);
            Assert.Equal("the salt marshes of Qud", Assert.Single(index.Find("The salt marshes of Qud")).English);
            Assert.Empty(index.Find("You enter the salt marshes of Qud."));
            Assert.Empty(index.Find("qud.png"));
        }

        [Fact]
        public void A_text_is_found_whatever_its_case_and_its_markup()
        {
            FrenchSourceIndex index = new FrenchSourceIndex();
            index.Add("Strings", "Compétences", "Skills");
            index.Add("Strings", "{{W|Points d’attribut}}", "Attribute Points");
            Assert.Equal("Skills", Assert.Single(index.Find("COMPÉTENCES")).English);
            Assert.Equal("Attribute Points", Assert.Single(index.Find("Points d'attribut")).English);
        }

        [Fact]
        public void A_table_text_inside_a_longer_text_is_found_longest_first()
        {
            FrenchSourceIndex index = new FrenchSourceIndex();
            index.Add("Creatures", "Une masse de poils emmêlés qui gronde.", "A snarling mess of matted hair.");
            index.Add("Strings", "Poids : 12 livres, selon toute apparence.", "Weight: 12 lbs., by all appearances.");
            index.Add("Strings", "poils", "hair");

            List<FrenchSourceMatch> found = index.Find("Une masse de poils emmêlés qui gronde.\n\nPoids : 12 livres, selon toute apparence.");
            Assert.Equal(2, found.Count);
            Assert.Equal(FrenchSourceIndex.Contained, found[0].How);
            Assert.Equal("Weight: 12 lbs., by all appearances.", found[0].English);
            Assert.Equal("A snarling mess of matted hair.", found[1].English);
        }

        [Fact]
        public void A_text_with_tokens_is_found_by_the_sentence_it_produces()
        {
            FrenchSourceIndex index = new FrenchSourceIndex();
            index.Add("Strings", "Vous rechargez =object.the.name= : =ammo.a.or.stack.name=.", "You reload =object.the.name= with =ammo.a.or.stack.name=.");
            index.Add("Strings", "Vous rechargez =object.the.name=.", "You reload =object.the.name=.");
            index.Add("Strings", "=subject.T= =verb:être= ici.", "=subject.T= =verb:are= here.");
            index.Add("Items", "revolver en chrome nickelé", "nickel-plated chrome revolver");
            index.Add("Items", "balle de plomb de gros calibre", "large lead slug");

            // The sentence comes before the names it holds, and the fullest template first.
            List<FrenchSourceMatch> found = index.Find(":: Vous rechargez votre revolver en chrome nickelé : balle de plomb de gros calibre X6.", 5);
            Assert.Equal(FrenchSourceIndex.Template, found[0].How);
            Assert.Equal("You reload =object.the.name= with =ammo.a.or.stack.name=.", found[0].English);
            Assert.Equal(FrenchSourceIndex.Contained, found[1].How);
            Assert.Equal("large lead slug", found[1].English);
            Assert.Equal("nickel-plated chrome revolver", found[2].English);
            Assert.Equal(3, found.Count);
            // A template with too little text of its own would match anything.
            Assert.Empty(index.Find("Le fouilleur est ici."));
        }

        [Fact]
        public void The_labels_of_an_assembled_line_are_found_one_by_one()
        {
            FrenchSourceIndex index = new FrenchSourceIndex();
            index.Add("Strings", "Niveau", "Level");
            index.Add("Strings", "PV", "HP");
            index.Add("Strings", "Poids", "Weight");

            List<FrenchSourceMatch> found = index.Find("Niveau : 4 » PV : 26/28 » XP : 1280/1975 » Poids : 423#", 5);
            Assert.Equal(new[] { "Level", "HP", "Weight" }, found.ConvertAll(match => match.English).ToArray());
            Assert.All(found, match => Assert.Equal(FrenchSourceIndex.Label, match.How));
            Assert.Equal("HP", Assert.Single(index.Find("PV : 28 / 28")).English);
        }

        [Fact]
        public void A_text_that_no_table_holds_has_no_source()
        {
            FrenchSourceIndex index = new FrenchSourceIndex();
            index.Add("Strings", "Compétences", "Skills");
            Assert.Empty(index.Find("Siscka"));
            Assert.Empty(index.Find("42"));
            Assert.Empty(index.Find(""));
            Assert.Empty(index.Find(null));
        }

        /// <summary>
        /// The real tables, when the English export is in the cache of the tools
        /// (tools/dev.sh export): the pairing must not lose the bulk of them.
        /// </summary>
        [Fact]
        public void The_real_tables_are_paired()
        {
            string tables = TestData.TablesDirectory;
            string repository = Path.GetFullPath(Path.Combine(tables, "..", ".."));
            string revision = File.ReadAllText(Path.Combine(repository, "tools", "export-revision")).Trim();
            string export = Path.Combine(repository, ".translation-cache", revision, "ExampleLanguage");
            if (!Directory.Exists(export)) return;

            FrenchSourceIndex index = new FrenchSourceIndex();
            foreach (string file in Directory.GetFiles(tables, "*.fr.xml"))
            {
                string name = Path.GetFileName(file);
                string table = name.Substring(0, name.Length - ".fr.xml".Length);
                string english = Path.Combine(export, table + ".example.xml");
                XmlDocument frenchDocument = new XmlDocument(), englishDocument = null;
                frenchDocument.Load(file);
                if (File.Exists(english))
                {
                    englishDocument = new XmlDocument();
                    englishDocument.Load(english);
                }
                index.AddTables(table, englishDocument == null ? null : englishDocument.DocumentElement, frenchDocument.DocumentElement);
            }

            Assert.True(index.Count > 15000, "only " + index.Count + " pairs of French and English");
            FrenchSourceMatch torch = Assert.Single(index.Find("torche"), match => match.Table == "Items");
            Assert.Equal("torch", torch.English);
            List<FrenchSourceMatch> message = index.Find(":: Vous passez devant un portail en tige de saumure et une flaque de sel dilué.");
            Assert.NotEmpty(message);
            Assert.Equal("You pass by =passed.andList=.", message[0].English);
        }
    }
}
