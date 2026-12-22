using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using XRL;
using XRL.Language;
using XRL.World;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Names of places in sentences. The game keeps the article of a zone apart from
    /// its name (Worlds.fr.xml) and writes "the" itself in two tokens.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class PlaceReplacers
    {
        /// <summary>=zone.relic.name=: a place in the name of a relic, with its article.</summary>
        [VariableReplacer(new string[] { "relic.name" }, Override = true, Capitalization = true)]
        public static string RelicName(VariableContext Context, string ZoneID = null)
        {
            ZoneManager zones = The.ZoneManager;
            string name = zones.GetZoneHasProperName(ZoneID) ? zones.GetZoneBaseDisplayName(ZoneID) : zones.GetZoneNameContext(ZoneID);
            if (name.IsNullOrEmpty() || zones.GetZoneHasProperName(ZoneID))
            {
                if (name.IsNullOrEmpty())
                    name = zones.GetZoneDisplayName(ZoneID, WithIndefiniteArticle: false, WithDefiniteArticle: false, WithStratum: false);
                name = FrenchTitles.ArticleBefore(zones.GetZoneDefiniteArticle(ZoneID), name, FrenchGrammarData.Lexicon) + name;
            }
            return Context.Capitalize ? FrenchGrammar.Capitalize(name) : name;
        }

        /// <summary>=zone.prosaic=: the place where the player is: "Joppa", "les environs de Joppa", "une jungle".</summary>
        [VariableReplacer(new string[] { "zone.prosaic" }, Override = true)]
        public static string Prosaic(VariableContext Context)
        {
            Zone zone = The.Player.CurrentZone;
            if (!zone.HasProperName && zone.NameContext != null)
                return "les environs " + FrenchGrammar.De(FrenchTitles.LowerArticle(zone.NameContext), FrenchGrammarData.Lexicon);
            string name = Grammar.GetProsaicZoneName(zone);
            return name == "an unnamed place" ? "un lieu sans nom" : name;
        }
    }

    /// <summary>
    /// Capitals of titles and articles of names: the functions of the game's Grammar
    /// behind =x|title=, =x|titleCaseWithArticle=, =x|initLowerIfArticle= and
    /// =x|lowerArticles=, which some screens also call without a token.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchTitlePatch
    {
        private static readonly string[] Names = { "MakeTitleCase", "MakeTitleCaseWithArticle", "InitLowerIfArticle", "LowerArticles" };

        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string name in Names)
            {
                MethodInfo method = AccessTools.Method(typeof(Grammar), name, new[] { typeof(string) });
                if (method != null) yield return method;
            }
        }

        public static bool Prefix(MethodBase __originalMethod, string __0, ref string __result)
        {
            if (!FrenchRoutes.Active) return true;
            switch (__originalMethod.Name)
            {
                case "MakeTitleCase":
                    __result = FrenchTitles.TitleCase(__0, FrenchGrammarData.Lexicon);
                    return false;
                case "MakeTitleCaseWithArticle":
                    __result = FrenchTitles.TitleCaseWithArticle(__0, FrenchGrammarData.Lexicon);
                    return false;
                default:
                    __result = FrenchTitles.LowerArticle(__0);
                    return false;
            }
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Title", original, exception);
        }
    }
}
