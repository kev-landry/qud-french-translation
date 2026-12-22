using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class InflectionTests
    {
        [Theory]
        // Regular.
        [InlineData("hache", "haches")]
        [InlineData("gant", "gants")]
        [InlineData("fouilleur", "fouilleurs")]
        [InlineData("dague", "dagues")]
        [InlineData("détail", "détails")]
        [InlineData("trou", "trous")]
        // Unchanged in -s, -x, -z.
        [InlineData("corps", "corps")]
        [InlineData("prix", "prix")]
        [InlineData("gaz", "gaz")]
        [InlineData("souris", "souris")]
        // -al, -au, -eau, -eu, -œu.
        [InlineData("cristal", "cristaux")]
        [InlineData("métal", "métaux")]
        [InlineData("tuyau", "tuyaux")]
        [InlineData("couteau", "couteaux")]
        [InlineData("feu", "feux")]
        [InlineData("vœu", "vœux")]
        // Listed exceptions.
        [InlineData("chacal", "chacals")]
        [InlineData("festival", "festivals")]
        [InlineData("vitrail", "vitraux")]
        [InlineData("corail", "coraux")]
        [InlineData("bijou", "bijoux")]
        [InlineData("hibou", "hiboux")]
        [InlineData("pneu", "pneus")]
        [InlineData("œil", "yeux")]
        [InlineData("ciel", "cieux")]
        // Compounds.
        [InlineData("poisson-lueur", "poissons-lueurs")]
        [InlineData("phalène-lueur", "phalènes-lueurs")]
        [InlineData("chauve-souris", "chauves-souris")]
        [InlineData("lance-flammes", "lance-flammes")]
        [InlineData("crache-graines", "crache-graines")]
        [InlineData("porte-clé", "porte-clés")]
        [InlineData("demi-heure", "demi-heures")]
        [InlineData("haut-parleur", "haut-parleurs")]
        [InlineData("arc-en-ciel", "arcs-en-ciel")]
        [InlineData("sous-marin", "sous-marins")]
        [InlineData("contre-attaque", "contre-attaques")]
        [InlineData("sous-routine", "sous-routines")]
        [InlineData("nano-tissu", "nano-tissus")]
        [InlineData("co-pilote", "co-pilotes")]
        [InlineData("barbe-de-bile", "barbes-de-bile")]
        [InlineData("chasse-neige", "chasse-neiges")]
        [InlineData("ouvre-boîte", "ouvre-boîtes")]
        [InlineData("nouveau-né", "nouveau-nés")]
        [InlineData("timbre-poste", "timbres-poste")]
        // Case.
        [InlineData("Cristal", "Cristaux")]
        [InlineData("Œil", "Yeux")]
        [InlineData("CRISTAL", "CRISTAUX")]
        public void Plural_of_a_word(string singular, string plural)
        {
            Assert.Equal(plural, FrenchInflection.PluralOfWord(singular, TestData.Lexicon));
        }

        [Theory]
        [InlineData("hache à main", "haches à main")]
        [InlineData("hache à main en {{Y|acier}}", "haches à main en {{Y|acier}}")]
        [InlineData("gant en cuir", "gants en cuir")]
        [InlineData("cristal hexagonal massif", "cristaux hexagonaux massifs")]
        [InlineData("corps de singe albino", "corps de singe albino")]
        [InlineData("cadavre de babouin de quartz", "cadavres de babouin de quartz")]
        [InlineData("cadavre d’{{Y|ours}}", "cadavres d’{{Y|ours}}")]
        [InlineData("rivière Opal", "rivières Opal")]
        [InlineData("tuyau hydraulique en verre", "tuyaux hydrauliques en verre")]
        [InlineData("morceau d’acier", "morceaux d’acier")]
        [InlineData("{{R|salamandre}}", "{{R|salamandres}}")]
        [InlineData("{{c|cellule}} solaire", "{{c|cellules}} solaires")]
        [InlineData("{{r|phalène}}-lueur", "{{r|phalènes}}-lueurs")]
        [InlineData("{{K|griffe}} {{Y|tachetée}}", "{{K|griffes}} {{Y|tachetées}}")]
        [InlineData("poignard x3", "poignards x3")]
        [InlineData("robe ardoise", "robes ardoise")]
        [InlineData("robe terre d’ombre", "robes terre d’ombre")]
        [InlineData("petite robe {{o|orange}}", "petites robes {{o|orange}}")]
        [InlineData("ardoise", "ardoises")]
        [InlineData("grande ardoise", "grandes ardoises")]
        [InlineData("orange amère", "oranges amères")]
        [InlineData("", "")]
        public void Plural_of_a_noun_phrase(string singular, string plural)
        {
            Assert.Equal(plural, FrenchInflection.PluralOfPhrase(singular, TestData.Lexicon));
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, false)]
        [InlineData(-1, false)]
        [InlineData(2, true)]
        [InlineData(-2, true)]
        [InlineData(100, true)]
        public void Zero_and_one_are_singular(long count, bool plural)
        {
            Assert.Equal(plural, FrenchInflection.IsPluralCount(count));
        }

        // masculine singular, feminine singular, masculine plural, feminine plural
        [Theory]
        [InlineData("étourdi", "étourdie", "étourdis", "étourdies")]
        [InlineData("rouge", "rouge", "rouges", "rouges")]
        [InlineData("brûlé", "brûlée", "brûlés", "brûlées")]
        [InlineData("heureux", "heureuse", "heureux", "heureuses")]
        [InlineData("vif", "vive", "vifs", "vives")]
        [InlineData("cruel", "cruelle", "cruels", "cruelles")]
        [InlineData("ancien", "ancienne", "anciens", "anciennes")]
        [InlineData("muet", "muette", "muets", "muettes")]
        [InlineData("complet", "complète", "complets", "complètes")]
        [InlineData("fier", "fière", "fiers", "fières")]
        [InlineData("brutal", "brutale", "brutaux", "brutales")]
        [InlineData("final", "finale", "finals", "finales")]
        [InlineData("blanc", "blanche", "blancs", "blanches")]
        [InlineData("dissous", "dissoute", "dissous", "dissoutes")]
        [InlineData("destructeur", "destructrice", "destructeurs", "destructrices")]
        [InlineData("assis", "assise", "assis", "assises")]
        [InlineData("gros", "grosse", "gros", "grosses")]
        [InlineData("épais", "épaisse", "épais", "épaisses")]
        [InlineData("seul", "seule", "seuls", "seules")]
        [InlineData("nul", "nulle", "nuls", "nulles")]
        [InlineData("flatteur", "flatteuse", "flatteurs", "flatteuses")]
        [InlineData("créateur", "créatrice", "créateurs", "créatrices")]
        [InlineData("protecteur", "protectrice", "protecteurs", "protectrices")]
        [InlineData("beau", "belle", "beaux", "belles")]
        [InlineData("jumeau", "jumelle", "jumeaux", "jumelles")]
        [InlineData("aigu", "aiguë", "aigus", "aiguës")]
        [InlineData("bref", "brève", "brefs", "brèves")]
        [InlineData("sot", "sotte", "sots", "sottes")]
        [InlineData("paysan", "paysanne", "paysans", "paysannes")]
        [InlineData("marron", "marron", "marron", "marron")]
        [InlineData("ardoise", "ardoise", "ardoise", "ardoise")]
        public void Agreement_of_an_adjective(string m, string f, string mp, string fp)
        {
            Assert.Equal(m, FrenchInflection.AgreeWord(m, FrenchGender.Masculine, false, TestData.Lexicon));
            Assert.Equal(f, FrenchInflection.AgreeWord(m, FrenchGender.Feminine, false, TestData.Lexicon));
            Assert.Equal(mp, FrenchInflection.AgreeWord(m, FrenchGender.Masculine, true, TestData.Lexicon));
            Assert.Equal(fp, FrenchInflection.AgreeWord(m, FrenchGender.Feminine, true, TestData.Lexicon));
        }

        [Theory]
        [InlineData("couvert de sang", "couverte de sang")]
        [InlineData("{{r|étourdi}}", "{{r|étourdie}}")]
        [InlineData("pris au piège", "prise au piège")]
        public void Agreement_of_a_participle_phrase(string masculine, string feminine)
        {
            Assert.Equal(feminine, FrenchInflection.AgreePhrase(masculine, FrenchGender.Feminine, false, TestData.Lexicon));
        }

        // possessor, gender, plural, elides, expected
        [Theory]
        [InlineData(FrenchPerson.ThirdSingular, FrenchGender.Masculine, false, false, "son ")]
        [InlineData(FrenchPerson.ThirdSingular, FrenchGender.Feminine, false, false, "sa ")]
        [InlineData(FrenchPerson.ThirdSingular, FrenchGender.Feminine, false, true, "son ")]
        [InlineData(FrenchPerson.ThirdSingular, FrenchGender.Feminine, true, false, "ses ")]
        [InlineData(FrenchPerson.ThirdPlural, FrenchGender.Feminine, false, false, "leur ")]
        [InlineData(FrenchPerson.ThirdPlural, FrenchGender.Masculine, true, false, "leurs ")]
        [InlineData(FrenchPerson.SecondPlural, FrenchGender.Feminine, false, true, "votre ")]
        [InlineData(FrenchPerson.SecondPlural, FrenchGender.Masculine, true, false, "vos ")]
        public void Possessive_determiner(FrenchPerson possessor, FrenchGender gender, bool plural, bool elides, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.PossessiveDeterminer(possessor, gender, plural, elides));
        }

        [Theory]
        [InlineData("votre", true, FrenchPerson.SecondPlural)]
        [InlineData("Vos ", true, FrenchPerson.SecondPlural)]
        [InlineData("sa", true, FrenchPerson.ThirdSingular)]
        [InlineData("leur", true, FrenchPerson.ThirdPlural)]
        [InlineData("the", false, FrenchPerson.ThirdSingular)]
        [InlineData("xyr", false, FrenchPerson.ThirdSingular)]
        [InlineData(null, false, FrenchPerson.ThirdSingular)]
        public void Possessor_of_a_determiner(string determiner, bool found, FrenchPerson expected)
        {
            FrenchPerson possessor;
            Assert.Equal(found, FrenchGrammar.TryGetPossessor(determiner, out possessor));
            Assert.Equal(expected, possessor);
        }
    }
}
