using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class ArticleTests
    {
        private const FrenchGender M = FrenchGender.Masculine;
        private const FrenchGender F = FrenchGender.Feminine;

        // What the language provider does for a name that needs the default article.
        private static string WithDefinite(string name, FrenchGender gender, bool plural)
        {
            bool elides = FrenchGrammar.Elides(name, TestData.Lexicon);
            return FrenchGrammar.DefiniteArticle(gender, plural, elides) + name;
        }

        [Theory]
        [InlineData("hache à main", F, false, "la hache à main")]
        [InlineData("automate", M, false, "l’automate")]
        [InlineData("hibou", M, false, "le hibou")]
        [InlineData("homme", M, false, "l’homme")]
        [InlineData("fouilleurs", M, true, "les fouilleurs")]
        [InlineData("fouilleur", M, false, "le fouilleur")]
        [InlineData("épée", F, false, "l’épée")]
        [InlineData("torche", F, false, "la torche")]
        [InlineData("haches", F, true, "les haches")]
        [InlineData("hindren", M, false, "le hindren")]
        [InlineData("Hindriarche", F, false, "la Hindriarche")]
        [InlineData("Yeux", M, false, "l’Yeux")]
        [InlineData("yaourt", M, false, "le yaourt")]
        [InlineData("onze", M, false, "le onze")]
        [InlineData("haut-parleur", M, false, "le haut-parleur")]
        [InlineData("œil", M, false, "l’œil")]
        [InlineData("3e œil", M, false, "le 3e œil")]
        public void Definite_article_agrees_and_elides(string name, FrenchGender gender, bool plural, string expected)
        {
            Assert.Equal(expected, WithDefinite(name, gender, plural));
        }

        [Theory]
        [InlineData("{{R|salamandre}}", F, "la {{R|salamandre}}")]
        [InlineData("{{Y|automate}} chromé", M, "l’{{Y|automate}} chromé")]
        [InlineData("{{r|h}}ache", F, "la {{r|h}}ache")]
        [InlineData("{{K|{{r|é}}pée}} rouillée", F, "l’{{K|{{r|é}}pée}} rouillée")]
        [InlineData("&Yautomate", M, "l’&Yautomate")]
        [InlineData("^k&Yhibou", M, "le ^k&Yhibou")]
        [InlineData("{{C|hibou}}", M, "le {{C|hibou}}")]
        public void Definite_article_ignores_colour_markup(string name, FrenchGender gender, string expected)
        {
            Assert.Equal(expected, WithDefinite(name, gender, false));
        }

        [Theory]
        // |le: the article of a bare noun, then the contractions of |au and |de.
        [InlineData("nord", "le nord", "au nord", "du nord")]
        [InlineData("ouest", "l’ouest", "à l’ouest", "de l’ouest")]
        [InlineData("est", "l’est", "à l’est", "de l’est")]
        [InlineData("sud-ouest", "le sud-ouest", "au sud-ouest", "du sud-ouest")]
        [InlineData("{{r|ouest}}", "l’{{r|ouest}}", "à l’{{r|ouest}}", "de l’{{r|ouest}}")]
        [InlineData("hache", "la hache", "à la hache", "de la hache")]
        [InlineData("paire", "la paire", "à la paire", "de la paire")]
        [InlineData("ami", "l’ami", "à l’ami", "de l’ami")]
        [InlineData("amie", "l’amie", "à l’amie", "de l’amie")]
        [InlineData("amis", "les amis", "aux amis", "des amis")]
        [InlineData("amies", "les amies", "aux amies", "des amies")]
        [InlineData("Mauvaises Terres", "les Mauvaises Terres", "aux Mauvaises Terres", "des Mauvaises Terres")]
        public void Le_gives_a_bare_noun_its_article(string noun, string le, string au, string de)
        {
            string phrase = FrenchGrammar.Le(noun, TestData.Lexicon);
            Assert.Equal(le, phrase);
            Assert.Equal(au, FrenchGrammar.A(phrase));
            Assert.Equal(de, FrenchGrammar.De(phrase, TestData.Lexicon));
        }

        [Fact]
        public void Le_leaves_an_empty_phrase_alone()
        {
            Assert.Equal("", FrenchGrammar.Le("", TestData.Lexicon));
        }

        [Theory]
        // |de on an object pronoun: "autour =pronouns.objective|de=".
        [InlineData("elle", "d’elle")]
        [InlineData("elles", "d’elles")]
        [InlineData("eux", "d’eux")]
        [InlineData("ellui", "d’ellui")]
        [InlineData("lui", "de lui")]
        [InlineData("vous", "de vous")]
        public void De_elides_before_a_pronoun(string pronoun, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.De(pronoun, TestData.Lexicon));
        }

        [Theory]
        // |article, alone and with the contraction of |de.
        [InlineData("fouilleur", "un fouilleur", "d’un fouilleur")]
        [InlineData("hache à main", "une hache à main", "d’une hache à main")]
        [InlineData("petite caisse", "une petite caisse", "d’une petite caisse")]
        [InlineData("{{r|hache}}", "une {{r|hache}}", "d’une {{r|hache}}")]
        // A number and a phrase that has its article do not take another one.
        [InlineData("8", "8", "de 8")]
        [InlineData("l’épée", "l’épée", "de l’épée")]
        [InlineData("une hache", "une hache", "d’une hache")]
        [InlineData("", "", "")]
        public void Un_gives_a_bare_phrase_its_article(string phrase, string un, string de)
        {
            string result = FrenchGrammar.Un(phrase, TestData.Lexicon);
            Assert.Equal(un, result);
            Assert.Equal(de, FrenchGrammar.De(result, TestData.Lexicon));
        }

        [Theory]
        [InlineData("arme", false, "cette")]
        [InlineData("arme", true, "ces")]
        [InlineData("artefact", false, "cet")]
        [InlineData("homme", false, "cet")]
        [InlineData("bouclier", false, "ce")]
        public void Demonstrative_agrees_with_its_noun(string noun, bool plural, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.Demonstrative(noun, plural, TestData.Lexicon));
        }

        [Theory]
        [InlineData(M, false, "un ")]
        [InlineData(F, false, "une ")]
        [InlineData(M, true, "des ")]
        [InlineData(F, true, "des ")]
        public void Indefinite_article(FrenchGender gender, bool plural, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.IndefiniteArticle(gender, plural));
        }

        [Theory]
        [InlineData(M, false, false, "du ")]
        [InlineData(F, false, false, "de la ")]
        [InlineData(M, false, true, "de l’")]
        [InlineData(F, false, true, "de l’")]
        [InlineData(F, true, true, "des ")]
        public void Partitive_article(FrenchGender gender, bool plural, bool elides, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.PartitiveArticle(gender, plural, elides));
        }

        [Theory]
        [InlineData("le fouilleur", "du fouilleur")]
        [InlineData("la hache", "de la hache")]
        [InlineData("l’automate", "de l’automate")]
        [InlineData("l'automate", "de l’automate")]
        [InlineData("les fouilleurs", "des fouilleurs")]
        [InlineData("Agolgot", "d’Agolgot")]
        [InlineData("Mehmet", "de Mehmet")]
        [InlineData("{{agolgot|Agolgot}}", "d’{{agolgot|Agolgot}}")]
        [InlineData("{{r|le qudzu}}", "{{r|du qudzu}}")]
        [InlineData("des fouilleurs", "de fouilleurs")]
        [InlineData("des automates", "d’automates")]
        [InlineData("des haches", "de haches")]
        [InlineData("un fouilleur", "d’un fouilleur")]
        [InlineData("hiboux", "de hiboux")]
        [InlineData("Le Gall", "de Le Gall")]
        [InlineData("lecteur de puces", "de lecteur de puces")]
        [InlineData("de schiste", "de de schiste")]
        public void De_contracts_with_the_article(string phrase, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.De(phrase, TestData.Lexicon));
        }

        // "besoin de" + "du sable" is "besoin de sable".
        [Theory]
        [InlineData("du sable", "de sable")]
        [InlineData("du acier", "d’acier")]
        [InlineData("de la viande", "de viande")]
        [InlineData("de la eau", "d’eau")]
        [InlineData("de l’armure en cuir", "d’armure en cuir")]
        [InlineData("de l'armure en cuir", "d’armure en cuir")]
        [InlineData("de l’hachette", "de hachette")]
        [InlineData("{{r|du sable}}", "{{r|de sable}}")]
        [InlineData("{{r|de la viande}}", "{{r|de viande}}")]
        [InlineData("{{r|de l’eau}}", "{{r|d’eau}}")]
        [InlineData("{{r|du}} sable", "{{r|de}} sable")]
        [InlineData("{{r|des}} automates", "{{r|d’}}automates")]
        [InlineData("{{r|de}} la {{b|viande}}", "{{r|de}} {{b|viande}}")]
        public void De_takes_the_place_of_a_partitive_article(string phrase, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.De(phrase, TestData.Lexicon));
        }

        [Theory]
        [InlineData("{{r|le}} fouilleur", "{{r|du}} fouilleur", "{{r|au}} fouilleur")]
        [InlineData("{{r|les}} {{b|fouilleurs}}", "{{r|des}} {{b|fouilleurs}}", "{{r|aux}} {{b|fouilleurs}}")]
        [InlineData("&yle &Yfouilleur", "&ydu &Yfouilleur", "&yau &Yfouilleur")]
        [InlineData("{{r|la}} hache", "de {{r|la}} hache", "à {{r|la}} hache")]
        [InlineData("{{r|l'automate}}", "de {{r|l’automate}}", "à {{r|l’automate}}")]
        public void Contractions_look_through_colour_markup(string phrase, string de, string a)
        {
            Assert.Equal(de, FrenchGrammar.De(phrase, TestData.Lexicon));
            Assert.Equal(a, FrenchGrammar.A(phrase));
        }

        [Theory]
        [InlineData("le fouilleur", "au fouilleur")]
        [InlineData("les fouilleurs", "aux fouilleurs")]
        [InlineData("la hache", "à la hache")]
        [InlineData("l’automate", "à l’automate")]
        [InlineData("l'automate", "à l’automate")]
        [InlineData("du sable", "à du sable")]
        [InlineData("Mehmet", "à Mehmet")]
        [InlineData("{{r|le qudzu}}", "{{r|au qudzu}}")]
        [InlineData("un fouilleur", "à un fouilleur")]
        [InlineData("lecteur de puces", "à lecteur de puces")]
        public void A_contracts_with_the_article(string phrase, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.A(phrase));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Empty_input_gives_empty_output(string input)
        {
            Assert.Equal("", FrenchGrammar.FirstWord(input));
            Assert.False(FrenchGrammar.Elides(input, TestData.Lexicon));
            Assert.Equal("", FrenchGrammar.De(input, TestData.Lexicon));
            Assert.Equal("", FrenchGrammar.A(input));
            Assert.Equal("", FrenchGrammar.ImposedArticle(input));
            Assert.False(FrenchGrammar.NeedsSpaceAfter(input));
            Assert.Equal(input, FrenchGrammar.Capitalize(input));
        }

        [Theory]
        [InlineData("{{R|}}")]
        [InlineData("&Y")]
        [InlineData("{{unterminated")]
        [InlineData("...")]
        public void A_name_without_any_word_takes_the_plain_article(string name)
        {
            Assert.Equal("", FrenchGrammar.FirstWord(name));
            Assert.Equal("le " + name, WithDefinite(name, M, false));
            Assert.Equal("de " + name, FrenchGrammar.De(name, TestData.Lexicon));
        }

        [Fact]
        public void Elision_follows_the_regular_rule_without_a_lexicon()
        {
            Assert.True(FrenchGrammar.Elides("automate", null));
            Assert.True(FrenchGrammar.Elides("homme", null));
            // "hache" is an exception, which only the data knows.
            Assert.True(FrenchGrammar.Elides("hache", null));
            Assert.False(FrenchGrammar.Elides("hache", TestData.Lexicon));
            Assert.False(FrenchGrammar.Elides("fouilleur", null));
        }

        [Theory]
        [InlineData("hache à main", "hache")]
        [InlineData("{{R|salamandre}}", "salamandre")]
        [InlineData("{{Y|acier}} hache à main", "acier")]
        [InlineData("poisson-lueur", "poisson-lueur")]
        [InlineData("{{r|h}}ache", "hache")]
        [InlineData("{{K|{{r|é}}pée}}", "épée")]
        [InlineData("&Yautomate &yrouillé", "automate")]
        [InlineData("l’automate", "l")]
        [InlineData("  [torche]", "torche")]
        [InlineData("&&-torche", "torche")]
        [InlineData("Agolgot,", "Agolgot")]
        [InlineData("x-", "x")]
        [InlineData("{{r|phalène}}-lueur", "phalène-lueur")]
        [InlineData("phalène-{{r|lueur}}", "phalène-lueur")]
        [InlineData("{{r|corbeau}}-{{b|lueur}} noir", "corbeau-lueur")]
        [InlineData("&Yhaut&y-&Yparleur", "haut-parleur")]
        public void First_word(string text, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.FirstWord(text));
        }

        [Theory]
        [InlineData("la", true)]
        [InlineData("la ", false)]
        [InlineData("l’", false)]
        [InlineData("l'", false)]
        [InlineData("demi-", false)]
        [InlineData("", false)]
        [InlineData("{{r|l’}}", false)]
        [InlineData("{{K|{{r|l'}}}}", false)]
        [InlineData("{{r|la}}", true)]
        [InlineData("{{r|la }}", false)]
        public void Space_after_an_article(string article, bool expected)
        {
            Assert.Equal(expected, FrenchGrammar.NeedsSpaceAfter(article));
        }

        [Theory]
        [InlineData("l’ ", "l’")]
        [InlineData("l' ", "l’")]
        [InlineData("L' ", "L’")]
        [InlineData("de l' ", "de l’")]
        [InlineData("d' ", "d’")]
        [InlineData("le ", "le ")]
        [InlineData("l’", "l’")]
        [InlineData(" ", " ")]
        [InlineData("", "")]
        // Stored by the engine with its own separator, which then adds another.
        [InlineData("the  ", "the ")]
        [InlineData("The  ", "The ")]
        [InlineData("le   ", "le ")]
        // English possessives are read by TryStripEnglishPossessive, untouched.
        [InlineData("Mehmet's ", "Mehmet's ")]
        [InlineData("les fouilleurs' ", "les fouilleurs' ")]
        [InlineData("Cal' ", "Cal' ")]
        public void An_article_read_from_the_game_data_is_tidied(string article, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.ImposedArticle(article));
        }

        [Theory]
        [InlineData("les ", "Les ")]
        [InlineData("l’", "L’")]
        [InlineData("Une ", "Une ")]
        [InlineData("écu", "Écu")]
        public void Capitalize(string value, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.Capitalize(value));
        }

        [Theory]
        [InlineData("Le babouin massif", "le babouin massif")]
        [InlineData("L’automate", "l’automate")]
        [InlineData("{{r|Une hache}}", "{{r|une hache}}")]
        [InlineData("Les fouilleurs", "les fouilleurs")]
        [InlineData("Lebah", "Lebah")]
        [InlineData("Mehmet", "Mehmet")]
        [InlineData("", "")]
        [InlineData(null, null)]
        public void A_phrase_that_opened_a_sentence_loses_the_capital_of_its_article(string phrase, string expected)
        {
            Assert.Equal(expected, FrenchGrammar.LowerArticle(phrase));
        }

        [Theory]
        [InlineData("Mehmet's", "Mehmet")]
        [InlineData("le fouilleur's", "le fouilleur")]
        [InlineData("les fouilleurs'", "les fouilleurs")]
        [InlineData("{{B|Mehmet's}}", "{{B|Mehmet}}")]
        [InlineData("{{w-W-Y sequence|Polluxus'}}", "{{w-W-Y sequence|Polluxus}}")]
        public void English_possessive_gives_back_the_possessor(string value, string expected)
        {
            string possessor;
            Assert.True(FrenchGrammar.TryStripEnglishPossessive(value, out possessor));
            Assert.Equal(expected, possessor);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("votre")]
        [InlineData("son")]
        [InlineData("l'")]
        [InlineData("l’")]
        [InlineData("'s")]
        [InlineData("s'")]
        [InlineData("your")]
        public void Other_default_articles_are_not_possessors(string value)
        {
            string possessor;
            Assert.False(FrenchGrammar.TryStripEnglishPossessive(value, out possessor));
        }
    }
}
