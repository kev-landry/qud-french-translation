using System;
using System.Collections.Generic;
using XRL;
using XRL.Language;
using XRL.UI;
using XRL.Wish;
using XRL.World;
using XRL.World.Anatomy;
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
            GameObject dagger = GameObject.CreateSample("Dagger");
            GameObject remains = GameObject.CreateSample("FossilizedRemains");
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

            // Verbs: French phrase, English verb translated, persons, negation, pronouns.
            Token("verb phrase", "=subject.Does:vous manquer=", snapjaw, "Le claquemâchoire vous manque");
            Token("English verb", "=subject.does:miss=", snapjaw, "le claquemâchoire manque");
            Token("plural subject", "=subject.Does:se décomposer=", remains, "Les restes fossiles se décomposent");
            Token("negation", "=subject.it.does:ne pas pouvoir=", mehmet, "il ne peut pas");
            Token("adverb", "=subject.Doesly:simplement:cliquer=", mehmet, "Mehmet clique simplement");
            Token("être", "=subject.Itis=", mehmet, "Il est");
            Token("agreement", "=subject.agree:étourdi=", moth, "étourdie");
            if (player != null)
            {
                Token("player verb", "=subject.Does:se glisser=", player, "Vous vous glissez");
                Token("player être", "=subject.is=", player, "êtes");
            }

            // Possessive determiners agree with the thing possessed.
            Pair("its.item, feminine", "=subject.its.item#item=", snapjaw, axe, "sa hache à main");
            Pair("its.item, elided", "=subject.its.item#item=", snapjaw, armor, "son armure en cuir");
            Pair("its.item, capitalised", "=subject.Its.item#item=", snapjaw, dagger, "Son poignard en bronze");
            Pair("its.item, plural possessor", "=subject.its.item#item=", remains, axe, "leur hache à main");
            if (player != null) Pair("its.item, player", "=subject.its.item#item=", player, axe, "votre hache à main");
            Token("bare possessive", "=subject.its:f=", snapjaw, "sa");

            // Words that address a person, according to their pronouns.
            Token("form of address", "=subject.formalAddressTerm=", mehmet, "ami");
            Token("form of address, thing", "=subject.formalAddressTerm=", axe, "ami");

            // "This" agrees with the noun that follows.
            Token("this, noun", "=subject.this:arme=", axe, "cette");
            Token("this, person", "=subject.this:personTerm= =subject.personTerm=", mehmet, "cet homme");
            Token("this, alone", "=subject.This=", axe, "Cet objet");
            Token("this, name", "=subject.the.name:withIndicativeProximal=", axe, "cette hache à main");

            // Parts of the body: the name, and the words that agree with it.
            BodyPart head = mehmet.Body == null ? null : mehmet.Body.GetFirstPart("Head");
            Check("body part", "sa tête tranchée, une tête", () => "=subject.its#part= =part.name= =part.agree:tranché=, =part.a.name="
                .StartReplace().SetSubject(mehmet).SetArgument("part", head).ToString());

            // Names of factions: Factions.fr.xml gives them without an article.
            Check("faction", "les antilopes, de la tribu des Issachari, Chavvah", () => "=a.formattedName=, =b.the.name|de=, =c.the.name="
                .StartReplace().SetArgument("a", Factions.Get("Antelopes")).SetArgument("b", Factions.Get("Issachari"))
                .SetArgument("c", Factions.Get("Chavvah")).ToString().Replace(", l\u2019Arbre de la Vie", ""));

            // Capitals of titles, articles of names, and the participle of a verb given as a value.
            Check("title", "Les Puits de rouille, à côté des Puits de rouille", () => "=x|title=, à côté =x|titleCaseWithArticle|de="
                .StartReplace().SetArgument("x", "les puits de rouille").ToString());
            Check("article of a name", "Tombe des sultans", () => "=x.stripArticle="
                .StartReplace().SetArgument("x", "la Tombe des sultans").ToString());
            Check("past participle", "prié devant", () => "=x.pastTense="
                .StartReplace().SetArgument("x", "prier devant").ToString());

            // "A" before a word, and counted names.
            Token("a, name", "=subject.name|article=", axe, "une hache à main");
            Token("counted, plural name", "=subject.pluralName=", axe, "haches à main");
            Token("counted, plural object", "=subject.countable.name:asIfKnown:plural=", gloves, "paires de gants en cuir");

            // Plurals, and 0 and 1 in the singular.
            Check("plural of a name", "haches à main", () => "=word|pluralize=".StartReplace().SetArgument("word", "hache à main").ToString());
            Check("number, zero", "0 tour", () => "=n.things:tour=".StartReplace().SetArgument("n", 0).ToString());
            Check("number, plural", "3 cristaux", () => "=n.things:cristal=".StartReplace().SetArgument("n", 3).ToString());

            // What the game adds to a name: French order and agreement, tags, honorific.
            Name("adjective and tag", axe, "hache à main tachée de vase [à la nage]", builder =>
            {
                builder.AddAdjective("taché de vase", -20);
                builder.AddTag("[swimming]");
            });
            Name("adjectives, one before the noun", moth, "petite phalène-lueur gravée aiguisée", builder =>
            {
                builder.AddAdjective("petit", -20);
                builder.AddAdjective("aiguisé", -20);
                builder.AddAdjective("gravé");
            });
            Name("honorific with an article", mehmet, "Mehmet l’Ancien", builder => builder.AddHonorific("l’Ancien"));
            Check("builders kept by the game", "French", () =>
            {
                GetDisplayNameEvent kept = GetDisplayNameEvent.FromPool();
                string kind = kept.DB is FrenchDescriptionBuilder ? "French" : "English";
                GetDisplayNameEvent.ResetTo(ref kept);
                return kind;
            });

            // Lists and numbers. The game asks for a serial comma, which French does not use.
            Check("list", "a, b et c", () => Translator.MakeAndList(new List<string> { "a", "b", "c" }, true));
            Check("cardinal", "vingt et un", () => Translator.Cardinal(21));
            Check("ordinal", "premier", () => Translator.Ordinal(1));
            Check("day of a date", "19", () => "=n.displayDate=".StartReplace().SetArgument("n", 19).ToString());
            Check("day of a date, first", "1er", () => "=n.displayDate=".StartReplace().SetArgument("n", 1).ToString());

            string summary = "French grammar self-test: " + passed + " passed, " + failed + " failed.";
            UnityEngine.Debug.Log(LogPrefix + summary);
            Popup.Show(summary + (failed > 0 ? " See Player.log (tools/dev.sh log)." : ""));
            return true;
        }

        private static void Token(string label, string template, GameObject subject, string expected)
        {
            Check(label + " " + template, expected, () => GameText.VariableReplace(template, subject, null, true));
        }

        private static void Pair(string label, string template, GameObject subject, GameObject item, string expected)
        {
            Check(label + " " + template, expected,
                () => template.StartReplace().SetSubject(subject).SetArgument("item", item).StripColors().ToString());
        }

        private static void Name(string label, GameObject subject, string expected, Action<DescriptionBuilder> add)
        {
            Check(label, expected, () =>
            {
                DescriptionBuilder builder = DescriptionBuilder.Create();
                builder.Object = subject;
                builder.AddBase(subject.DisplayNameBase.Strip());
                add(builder);
                return builder.ToString();
            });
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
