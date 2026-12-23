using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class NumberTests
    {
        [Theory]
        [InlineData(0, "zéro")]
        [InlineData(1, "un")]
        [InlineData(16, "seize")]
        [InlineData(17, "dix-sept")]
        [InlineData(20, "vingt")]
        [InlineData(21, "vingt et un")]
        [InlineData(22, "vingt-deux")]
        [InlineData(61, "soixante et un")]
        [InlineData(70, "soixante-dix")]
        [InlineData(71, "soixante et onze")]
        [InlineData(77, "soixante-dix-sept")]
        [InlineData(80, "quatre-vingts")]
        [InlineData(81, "quatre-vingt-un")]
        [InlineData(90, "quatre-vingt-dix")]
        [InlineData(91, "quatre-vingt-onze")]
        [InlineData(99, "quatre-vingt-dix-neuf")]
        [InlineData(100, "cent")]
        [InlineData(101, "cent un")]
        [InlineData(200, "deux cents")]
        [InlineData(201, "deux cent un")]
        [InlineData(280, "deux cent quatre-vingts")]
        [InlineData(1000, "mille")]
        [InlineData(1001, "mille un")]
        [InlineData(2000, "deux mille")]
        [InlineData(80000, "quatre-vingt mille")]
        [InlineData(200000, "deux cent mille")]
        [InlineData(1000000, "un million")]
        [InlineData(2000000, "deux millions")]
        [InlineData(200000000, "deux cents millions")]
        [InlineData(1234567, "un million deux cent trente-quatre mille cinq cent soixante-sept")]
        [InlineData(1000000000, "un milliard")]
        [InlineData(-5, "moins cinq")]
        [InlineData(long.MaxValue, "neuf trillions deux cent vingt-trois billiards trois cent soixante-douze billions trente-six milliards huit cent cinquante-quatre millions sept cent soixante-quinze mille huit cent sept")]
        [InlineData(long.MinValue, "moins neuf trillions deux cent vingt-trois billiards trois cent soixante-douze billions trente-six milliards huit cent cinquante-quatre millions sept cent soixante-quinze mille huit cent huit")]
        public void Cardinal(long number, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.Cardinal(number));
        }

        [Theory]
        [InlineData(0, "aucun")]
        [InlineData(1, "un")]
        [InlineData(3, "trois")]
        public void CardinalNo(long number, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.CardinalNo(number));
        }

        [Theory]
        [InlineData(0, FrenchGender.Feminine, "zéro")]
        [InlineData(1, FrenchGender.Feminine, "une")]
        [InlineData(1, FrenchGender.Masculine, "un")]
        [InlineData(21, FrenchGender.Feminine, "vingt et une")]
        [InlineData(71, FrenchGender.Feminine, "soixante et onze")]
        [InlineData(1001, FrenchGender.Feminine, "mille une")]
        [InlineData(-1, FrenchGender.Feminine, "moins une")]
        public void Cardinal_before_a_noun(long number, FrenchGender gender, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.Cardinal(number, gender));
        }

        [Theory]
        [InlineData(0, FrenchGender.Feminine, "aucune")]
        [InlineData(0, FrenchGender.Masculine, "aucun")]
        [InlineData(1, FrenchGender.Feminine, "une")]
        public void CardinalNo_before_a_noun(long number, FrenchGender gender, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.CardinalNo(number, gender));
        }

        [Theory]
        [InlineData(0, "zéroième")]
        [InlineData(1, "premier")]
        [InlineData(2, "deuxième")]
        [InlineData(3, "troisième")]
        [InlineData(4, "quatrième")]
        [InlineData(5, "cinquième")]
        [InlineData(9, "neuvième")]
        [InlineData(10, "dixième")]
        [InlineData(11, "onzième")]
        [InlineData(21, "vingt et unième")]
        [InlineData(30, "trentième")]
        [InlineData(71, "soixante et onzième")]
        [InlineData(80, "quatre-vingtième")]
        [InlineData(81, "quatre-vingt-unième")]
        [InlineData(100, "centième")]
        [InlineData(200, "deux centième")]
        [InlineData(1000, "millième")]
        [InlineData(1000000, "millionième")]
        [InlineData(2000000, "deux millionième")]
        [InlineData(1000001, "un million unième")]
        [InlineData(-1, "moins premier")]
        [InlineData(-2, "moins deuxième")]
        [InlineData(-1000000, "moins millionième")]
        [InlineData(long.MinValue, "moins neuf trillions deux cent vingt-trois billiards trois cent soixante-douze billions trente-six milliards huit cent cinquante-quatre millions sept cent soixante-quinze mille huit cent huitième")]
        public void Ordinal(long number, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.Ordinal(number));
        }

        [Theory]
        [InlineData(1, "1er")]
        [InlineData(2, "2e")]
        [InlineData(21, "21e")]
        [InlineData(100, "100e")]
        public void OrdinalWithDigits(long number, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.OrdinalWithDigits(number));
        }

        [Theory]
        [InlineData(1, "1er")]
        [InlineData(2, "2")]
        [InlineData(19, "19")]
        [InlineData(21, "21")]
        [InlineData(30, "30")]
        public void DayOfMonth(int day, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.DayOfMonth(day));
        }

        [Theory]
        [InlineData(0, "jamais")]
        [InlineData(1, "une fois")]
        [InlineData(2, "deux fois")]
        [InlineData(11, "onze fois")]
        [InlineData(21, "vingt et une fois")]
        [InlineData(71, "soixante et onze fois")]
        [InlineData(81, "quatre-vingt-une fois")]
        [InlineData(101, "cent une fois")]
        [InlineData(1000, "mille fois")]
        [InlineData(999999, "neuf cent quatre-vingt-dix-neuf mille neuf cent quatre-vingt-dix-neuf fois")]
        [InlineData(1000000, "un million de fois")]
        [InlineData(1000001, "un million une fois")]
        [InlineData(1001000, "un million mille fois")]
        [InlineData(2000000000, "deux milliards de fois")]
        [InlineData(-2000000, "moins deux millions de fois")]
        [InlineData(-3, "moins trois fois")]
        public void Multiplicative(long number, string expected)
        {
            Assert.Equal(expected, FrenchNumbers.Multiplicative(number));
        }
    }
}
