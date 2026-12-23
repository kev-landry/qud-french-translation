using System;
using System.Collections.Generic;
using System.Reflection;
using ConsoleLib.Console;
using HarmonyLib;
using XRL.World;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Names of factions. Factions.fr.xml gives them without an article and in lower
    /// case ("antilopes", "tribu des Issachari"); FormatWithArticle says whether a
    /// sentence puts one before them. English has none before "antelopes", French has
    /// one before every group.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class FactionReplacers
    {
        // The people of a village that took the name of its cult ("Culte du Sel"): the
        // game leaves the marks of "villagers of …", a plural without an article.
        private static bool IsVillageCult(Faction faction)
        {
            return !faction.FormatWithArticle && faction.HasProperty("Village");
        }

        /// <summary>Whether the verb and the adjectives that follow the name are in the plural.</summary>
        public static bool IsPlural(Faction faction)
        {
            return faction.Plural && !IsVillageCult(faction);
        }

        /// <summary>The article that a sentence puts before the name of the faction, with its space.</summary>
        public static string Article(Faction faction)
        {
            string article, rest;
            if (!faction.FormatWithArticle && !IsVillageCult(faction)) return "";
            // A name that brings its own: a world made before the names lost theirs.
            if (FrenchTitles.TryStripArticle(faction.DisplayName, out article, out rest)) return "";
            return FrenchGrammar.DefiniteArticle(FrenchGrammar.GenderOfPhrase(faction.DisplayName, FrenchGrammarData.Lexicon),
                IsPlural(faction), FrenchGrammar.Elides(faction.DisplayName, FrenchGrammarData.Lexicon));
        }

        /// <summary>The name in a sentence: "les antilopes", "la tribu des Issachari", "Chavvah, l’Arbre de la Vie".</summary>
        public static string FormattedName(Faction faction)
        {
            return Article(faction) + FrenchTitles.LowerArticle(faction.DisplayName);
        }

        /// <summary>=faction.the.name#color=: the article stays out of the colour.</summary>
        [VariableReplacer(new string[] { "the.name" }, Override = true, Capitalization = true)]
        public static string ColouredName(VariableContext Context, Faction Faction, string Color)
        {
            string name = Article(Faction) + FrenchTitles.LowerArticle(Faction.DisplayName).Color(Color);
            return Context.Capitalize ? ColorUtility.CapitalizeExceptFormatting(name) : name;
        }

        /// <summary>=faction:Birds=: English needs no article before the name of a group, French does.</summary>
        [VariableReplacer(new string[] { "faction", "faction.t" }, Default = "la faction", Override = true)]
        public static string FactionById(VariableContext Context)
        {
            Faction faction = Context.Parameters.Count == 0 ? null : Factions.GetIfExists(Context.Parameters[0]);
            return faction == null ? "la faction" : faction.GetFormattedName();
        }

        /// <summary>
        /// =SEEKERENEMY=: the faction that the Seekers of the Sightless Way hate in this
        /// world. The game keeps only its display name, drawn when the world is made,
        /// and shows it bare; a sentence needs the article ("les antilopes"), as for
        /// any other faction. A name that matches no faction is shown as it is.
        /// </summary>
        [VariableReplacer(new string[] { "SEEKERENEMY" }, Default = "*SEEKER ENEMY FACTION MISSING*", Override = true)]
        public static string SeekerEnemy(VariableContext Context)
        {
            string name = XRL.The.Game == null ? null : XRL.The.Game.GetStringGameState("SeekerEnemyFaction");
            if (string.IsNullOrEmpty(name)) return Context.Default;
            Faction faction = Factions.GetByDisplayName(name);
            return faction == null ? name : FormattedName(faction);
        }

        /// <summary>=faction.agree:hostile=: an adjective agreed with the name of the faction.</summary>
        [VariableReplacer(new string[] { "agree" })]
        public static string Agree(VariableContext Context, Faction Faction)
        {
            return FrenchInflection.AgreePhrase(Context.GetParameter(0, ""), FrenchGrammar.GenderOfPhrase(Faction.DisplayName, FrenchGrammarData.Lexicon),
                IsPlural(Faction), FrenchGrammarData.Lexicon);
        }

        /// <summary>=faction.ifPlural:sont:est=, with a village cult in the singular.</summary>
        [VariableReplacer(new string[] { "ifPlural" }, Override = true)]
        public static string IfPlural(VariableContext Context, Faction Faction)
        {
            return Context.FetchParameter(IsPlural(Faction) ? 0 : 1);
        }
    }

    /// <summary>Faction.GetFormattedName: the name of a faction in every sentence and on the reputation screen.</summary>
    [HarmonyPatch]
    public static class FrenchFactionNamePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(Faction), "GetFormattedName", Type.EmptyTypes);
            if (method != null) yield return method;
        }

        public static bool Prefix(Faction __instance, ref string __result)
        {
            if (!FrenchRoutes.Active || string.IsNullOrEmpty(__instance.DisplayName)) return true;
            __result = FactionReplacers.FormattedName(__instance);
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Faction", original, exception);
        }
    }
}
