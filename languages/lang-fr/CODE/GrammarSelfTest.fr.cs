using System;
using System.Collections.Generic;
using XRL;
using XRL.Language;
using XRL.UI;
using XRL.Wish;
using XRL.World;
using XRL.World.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// In-game check of the French language provider, run with the wish "frgrammar".
    ///
    /// The tests in tests/FrenchGrammar.Tests cover the French rules without the game.
    /// This covers what they cannot reach: real game objects going through the game's
    /// own tokens and display-name code into the provider. Each case is written to
    /// Player.log ("[QudFR] Self-test"), and a popup gives the totals.
    ///
    /// The expected texts quote the names of the object tables as they are today:
    /// a case fails when one of these names is retranslated, and is then updated here.
    /// </summary>
    [HasWishCommand]
    public static class FrenchGrammarSelfTest
    {
        private const string LogPrefix = FrenchGrammarData.LogPrefix + "Self-test: ";

        private static int passed;
        private static int failed;

        [WishCommand("frgrammar", null)]
        public static bool Run()
        {
            passed = 0;
            failed = 0;

            GameObject axe = GameObject.CreateSample("Hand Axe");
            GameObject armor = GameObject.CreateSample("Leather Armor");
            GameObject gloves = GameObject.CreateSample("Leather Gloves");
            GameObject snapjaw = GameObject.CreateSample("Snapjaw");
            GameObject moth = GameObject.CreateSample("Glowmoth");
            GameObject mehmet = GameObject.CreateSample("Mehmet");
            GameObject player = The.Player;

            // Articles: declared gender, aspirated h, elision.
            Token("definite, feminine", "=subject.the.name=", axe, "la hache à main");
            Token("indefinite, feminine", "=subject.a.name=", axe, "une hache à main");
            Token("definite, masculine", "=subject.the.name=", snapjaw, "le claquemâchoire");
            Token("definite, elided", "=subject.the.name=", armor, "l\u2019armure en cuir");
            Token("countable armor", "=subject.a.name=", armor, "une armure en cuir");
            Token("proper name", "=subject.the.name=", mehmet, "Mehmet");
            Token("adjunct noun", "=subject.a.name=", gloves, "une paire de gants en cuir");

            // Contractions.
            Check("elided zone article", "l’Escalier de la Lune", () =>
            {
                using TextBuilder zone = TextBuilder.Get();
                zone.Append("Escalier de la Lune");
                return zone.AddArticle("l’").ToString();
            });
            Token("de + le", "=subject.the.name|de=", snapjaw, "du claquemâchoire");
            Token("de + la", "=subject.the.name|de=", moth, "de la phalène-lueur");
            Token("de + proper name", "=subject.the.name|de=", mehmet, "de Mehmet");
            Token("de + indefinite", "=subject.a.name|de=", armor, "d\u2019une armure en cuir");
            Token("à + le", "=subject.the.name|au=", snapjaw, "au claquemâchoire");
            Token("à + la", "=subject.the.name|au=", axe, "à la hache à main");

            // Sentence start, and the player addressed in the second person.
            Check("capitalised article", "La hache à main",
                () => axe.GetDisplayName(Stripped: true, Short: true, WithDefiniteArticle: true, Capitalize: true));
            if (player != null)
            {
                Token("player, inside a sentence", "=subject.the.name=", player, "vous");
                Check("possessed by the player", "votre hache à main",
                    () => axe.GetDisplayName(Stripped: true, Short: true, WithDefiniteArticle: true, SecondPerson: true, AsPossessed: true, AsPossessedBy: player));
            }

            // Possessed form: the possessor follows the name.
            Check("possessed by a creature", "la hache à main du claquemâchoire",
                () => axe.GetDisplayName(Stripped: true, Short: true, WithDefiniteArticle: true, AsPossessed: true, AsPossessedBy: snapjaw));
            Check("possessed by a named creature", "la hache à main de Mehmet",
                () => axe.GetDisplayName(Stripped: true, Short: true, WithDefiniteArticle: true, AsPossessed: true, AsPossessedBy: mehmet));
            Check("possessed, indefinite request", "la paire de gants en cuir de Mehmet",
                () => gloves.GetDisplayName(Stripped: true, Short: true, WithIndefiniteArticle: true, AsPossessed: true, AsPossessedBy: mehmet));
            Check("proper name keeps no possessor", "Mehmet",
                () => mehmet.GetDisplayName(Stripped: true, Short: true, WithDefiniteArticle: true, AsPossessed: true, AsPossessedBy: snapjaw));

            // Lists and numbers. The game asks for a serial comma, which French does not use.
            Check("list", "a, b et c", () => Translator.MakeAndList(new List<string> { "a", "b", "c" }, true));
            Check("cardinal", "vingt et un", () => Translator.Cardinal(21));
            Check("ordinal", "premier", () => Translator.Ordinal(1));

            string summary = "French grammar self-test: " + passed + " passed, " + failed + " failed.";
            UnityEngine.Debug.Log(LogPrefix + summary);
            Popup.Show(summary + (failed > 0 ? " See Player.log (tools/dev.sh log)." : ""));
            return true;
        }

        private static void Token(string label, string template, GameObject subject, string expected)
        {
            Check(label + " " + template, expected, () => GameText.VariableReplace(template, subject, null, true));
        }

        private static void Check(string label, string expected, Func<string> render)
        {
            string actual;
            try
            {
                actual = render();
            }
            catch (Exception error)
            {
                actual = "(" + error.GetType().Name + ": " + error.Message + ")";
            }

            if (actual == expected)
            {
                passed++;
                UnityEngine.Debug.Log(LogPrefix + "ok      " + label + " -> \"" + actual + "\"");
            }
            else
            {
                failed++;
                UnityEngine.Debug.LogWarning(LogPrefix + "FAILED  " + label + ": expected \"" + expected + "\", got \"" + actual + "\"");
            }
        }
    }
}
