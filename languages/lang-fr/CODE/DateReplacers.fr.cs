using XRL.Language;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The day of a date. The game writes an ordinal ("the 19th of Shwut Ux") and asks a
    /// language whose dates do not use ordinals to replace this one token
    /// (CalendarReplacers.DisplayDate): =day=, =time.day= and Calendar.GetDay() all read it.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class DateReplacers
    {
        /// <summary>
        /// =daynumber.displayDate=: "19", "1er" for the first, and the French name of the
        /// Ides for the fifteenth (Strings.fr.xml, "Calendar Day 15").
        /// </summary>
        [VariableReplacer(Override = true)]
        [VariableExample("1er", new object[] { 1 })]
        [VariableExample("2", new object[] { 2 })]
        [VariableExample("jour des Ides", new object[] { 15 })]
        [VariableExample("21", new object[] { 21 })]
        public static void DisplayDate(VariableContext Context, int DayNumber)
        {
            Context.Value.Append(DayNumber == 15 ? Strings._S("Calendar Day 15", "Ides") : FrenchNumbers.DayOfMonth(DayNumber));
        }
    }
}
