using System.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Numbers written out in French, with the traditional spelling: hyphens below one
    /// hundred only, "et" in 21, 31 … 71 ("vingt et un", "soixante et onze").
    ///
    /// No reference to the game: compiled and run by tests/FrenchGrammar.Tests.
    ///
    /// The callers do not know the noun that the number qualifies, so the masculine
    /// forms are used ("un", "premier"), except where the noun is part of the result
    /// ("une fois").
    /// </summary>
    public static class FrenchNumbers
    {
        private static readonly string[] Units =
        {
            "zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf", "dix",
            "onze", "douze", "treize", "quatorze", "quinze", "seize", "dix-sept", "dix-huit", "dix-neuf",
        };

        private static readonly string[] Tens =
        {
            "", "", "vingt", "trente", "quarante", "cinquante", "soixante",
        };

        // Scale words above one thousand are nouns: they take a plural "s" and need
        // "un" ("un million"), unlike "mille".
        private static readonly string[] ScaleNouns = { "trillion", "billiard", "billion", "milliard", "million" };

        private static readonly ulong[] ScaleValues =
        {
            1000000000000000000UL, 1000000000000000UL, 1000000000000UL, 1000000000UL, 1000000UL,
        };

        private static readonly char[] WordSeparators = { ' ', '-' };

        /// <summary>0: "zéro", 21: "vingt et un", 80: "quatre-vingts", 1200: "mille deux cents".</summary>
        public static string Cardinal(long number)
        {
            return Cardinal(number, false);
        }

        /// <summary>Same as <see cref="Cardinal(long)"/>, but "aucun" for zero.</summary>
        public static string CardinalNo(long number)
        {
            return number == 0 ? "aucun" : Cardinal(number);
        }

        /// <summary>
        /// The cardinal before a noun of the given gender: a final "un" agrees with a
        /// feminine noun ("une portion", "vingt et une portions").
        /// </summary>
        public static string Cardinal(long number, FrenchGender gender)
        {
            return Cardinal(number, gender == FrenchGender.Feminine);
        }

        /// <summary>
        /// Same as <see cref="Cardinal(long, FrenchGender)"/>, but "aucun" or
        /// "aucune" for zero.
        /// </summary>
        public static string CardinalNo(long number, FrenchGender gender)
        {
            if (number != 0) return Cardinal(number, gender);
            return gender == FrenchGender.Feminine ? "aucune" : "aucun";
        }

        /// <summary>1: "premier", 2: "deuxième", 21: "vingt et unième", 80: "quatre-vingtième".</summary>
        public static string Ordinal(long number)
        {
            string ordinal = Ordinal(Magnitude(number));
            return number < 0 ? "moins " + ordinal : ordinal;
        }

        private static string Ordinal(ulong magnitude)
        {
            if (magnitude == 1) return "premier";

            string cardinal = Cardinal(magnitude, false);
            int lastWord = cardinal.LastIndexOfAny(WordSeparators) + 1;
            string head = cardinal.Substring(0, lastWord);
            string word = cardinal.Substring(lastWord);

            // "un million" gives "millionième".
            if (head == "un ") head = "";

            // "quatre-vingts", "deux cents", "deux millions" lose their plural mark.
            if (word != "trois" && word[word.Length - 1] == 's') word = word.Substring(0, word.Length - 1);

            if (word == "cinq") word = "cinqu";
            else if (word == "neuf") word = "neuv";
            else if (word[word.Length - 1] == 'e') word = word.Substring(0, word.Length - 1);
            return head + word + "ième";
        }

        /// <summary>1: "1er", 2: "2e", 21: "21e".</summary>
        public static string OrdinalWithDigits(long number)
        {
            return number + (number == 1 || number == -1 ? "er" : "e");
        }

        /// <summary>
        /// The day in a date: 1: "1er", 2: "2", 19: "19". Only the first day of a month
        /// takes an ordinal ("le 1er", "le 19").
        /// </summary>
        public static string DayOfMonth(int day)
        {
            return day == 1 ? OrdinalWithDigits(day) : day.ToString();
        }

        /// <summary>
        /// 0: "jamais", 1: "une fois", 3: "trois fois", 21: "vingt et une fois",
        /// 2 000 000: "deux millions de fois".
        /// </summary>
        public static string Multiplicative(long number)
        {
            if (number == 0) return "jamais";
            // "million" and the larger scales are nouns, linked with "de" when nothing
            // follows them.
            bool endsWithScaleNoun = Magnitude(number) % ScaleValues[ScaleValues.Length - 1] == 0;
            return Cardinal(number, true) + (endsWithScaleNoun ? " de fois" : " fois");
        }

        // long.MinValue has no positive counterpart.
        private static ulong Magnitude(long number)
        {
            return number < 0 ? (ulong)(-(number + 1)) + 1 : (ulong)number;
        }

        private static string Cardinal(long number, bool feminine)
        {
            string cardinal = Cardinal(Magnitude(number), feminine);
            return number < 0 ? "moins " + cardinal : cardinal;
        }

        // feminine: the final "un" agrees with a feminine noun ("vingt et une fois").
        private static string Cardinal(ulong rest, bool feminine)
        {
            if (rest == 0) return Units[0];

            StringBuilder text = new StringBuilder();

            for (int i = 0; i < ScaleValues.Length; i++)
            {
                int count = (int)(rest / ScaleValues[i]);
                rest %= ScaleValues[i];
                if (count == 0) continue;
                AppendWord(text, BelowThousand(count, true));
                AppendWord(text, count > 1 ? ScaleNouns[i] + "s" : ScaleNouns[i]);
            }

            int thousands = (int)(rest / 1000);
            int units = (int)(rest % 1000);
            if (thousands > 0)
            {
                // "mille" alone for 1000; "vingt" and "cent" stay invariable before it.
                if (thousands > 1) AppendWord(text, BelowThousand(thousands, false));
                AppendWord(text, "mille");
            }
            if (units > 0) AppendWord(text, BelowThousand(units, true));

            if (feminine && EndsWithUn(units)) text.Append('e');
            return text.ToString();
        }

        // 1, 21, 31 … 61, 81 end with the word "un"; 11, 71 and 91 end with "onze".
        private static bool EndsWithUn(int belowThousand)
        {
            int lastTwo = belowThousand % 100;
            return lastTwo % 10 == 1 && lastTwo != 11 && lastTwo != 71 && lastTwo != 91;
        }

        private static void AppendWord(StringBuilder text, string word)
        {
            if (text.Length > 0) text.Append(' ');
            text.Append(word);
        }

        // closing: no numeral follows this group, so "cent" and "vingt" take their
        // plural mark when multiplied ("deux cents", but "deux cent mille").
        private static string BelowThousand(int number, bool closing)
        {
            int hundreds = number / 100;
            int rest = number % 100;
            string text = "";
            if (hundreds > 0)
            {
                text = hundreds == 1 ? "cent" : Units[hundreds] + " cent";
                if (hundreds > 1 && rest == 0 && closing) text += "s";
            }
            if (rest == 0) return text;
            return (text.Length > 0 ? text + " " : "") + BelowHundred(rest, closing);
        }

        private static string BelowHundred(int number, bool closing)
        {
            if (number < 20) return Units[number];

            int ten = number / 10;
            int unit = number % 10;
            if (ten == 7 || ten == 9)
            {
                // 70 to 79 and 90 to 99 count on from sixty and eighty.
                string stem = ten == 7 ? "soixante" : "quatre-vingt";
                return stem + (ten == 7 && unit == 1 ? " et " : "-") + Units[10 + unit];
            }
            if (ten == 8)
            {
                if (unit == 0) return closing ? "quatre-vingts" : "quatre-vingt";
                return "quatre-vingt-" + Units[unit];
            }
            if (unit == 0) return Tens[ten];
            return Tens[ten] + (unit == 1 ? " et " : "-") + Units[unit];
        }
    }
}
