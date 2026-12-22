using System;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class MeaningfulWordTests
    {
        [Theory]
        [InlineData("la sieste", "sieste")]
        [InlineData("l\u2019acte de bont\u00e9", "acte|bont\u00e9")]
        [InlineData("l'acte", "acte")]
        [InlineData("les Fellahs de Joppa", "Fellahs|Joppa")]
        [InlineData("le Palais d\u2019Ur", "Palais|Ur")]
        [InlineData("ceux qui dorment sous le sel", "dorment|sel")]
        [InlineData("dos-sal\u00e9 g\u00e9ant", "dos-sal\u00e9|g\u00e9ant")]
        [InlineData("aujourd\u2019hui", "aujourd\u2019hui")]
        // French nouns that are English function words.
        [InlineData("or", "or")]
        [InlineData("l\u2019as de l\u2019an", "as|an")]
        // A numbered sultan.
        [InlineData("Oth II", "Oth")]
        // Punctuation, and the spaces that French puts before it.
        [InlineData("la sieste, la nuit", "sieste|nuit")]
        [InlineData("quoi\u202f?", "")]
        // A phrase that is still English.
        [InlineData("the nap of the sultan", "nap|sultan")]
        [InlineData("de la", "")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void Function_words_are_not_meaningful(string phrase, string expected)
        {
            Assert.Equal(expected, string.Join("|", FrenchGrammar.MeaningfulWords(phrase)));
        }

        [Fact]
        public void Every_meaningful_word_can_be_drawn_and_no_other()
        {
            Assert.Equal("acte", FrenchGrammar.MeaningfulWord("l\u2019acte de bont\u00e9", count => 0));
            Assert.Equal("bont\u00e9", FrenchGrammar.MeaningfulWord("l\u2019acte de bont\u00e9", count => count - 1));
        }

        [Fact]
        public void A_single_word_is_not_drawn()
        {
            Func<int, int> never = count => throw new InvalidOperationException("no draw expected");
            Assert.Equal("sieste", FrenchGrammar.MeaningfulWord("la sieste", never));
        }

        [Theory]
        [InlineData("de la", "de la")]
        [InlineData("II", "II")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void A_phrase_without_a_meaningful_word_is_returned_whole(string phrase, string expected)
        {
            Func<int, int> never = count => throw new InvalidOperationException("no draw expected");
            Assert.Equal(expected, FrenchGrammar.MeaningfulWord(phrase, never));
        }
    }
}
