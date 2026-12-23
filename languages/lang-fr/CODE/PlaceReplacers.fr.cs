using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using XRL;
using XRL.Language;
using XRL.Rules;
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
            return ProsaicName(The.Player.CurrentZone);
        }

        /// <summary>
        /// A zone as a sentence names it: its own name, the surroundings of the place it
        /// belongs to, or the terrain under it. Grammar.GetProsaicZoneName writes "the
        /// outskirts of" and "an unnamed place" itself.
        /// </summary>
        public static string ProsaicName(Zone zone)
        {
            if (zone == null) return "un lieu sans nom";
            if (zone.HasProperName) return zone.DisplayName;
            if (zone.NameContext != null)
                return "les environs " + FrenchGrammar.De(FrenchTitles.LowerArticle(zone.NameContext), FrenchGrammarData.Lexicon);
            GameObject terrain = zone.GetTerrainObject();
            string name = terrain == null ? null : terrain.an(int.MaxValue, null, null, AsIfKnown: false, Single: false, NoConfusion: false, NoColor: false, Stripped: true);
            return string.IsNullOrEmpty(name) ? "un lieu sans nom" : name;
        }
    }

    /// <summary>
    /// Grammar.GetProsaicZoneName, for the sentences that the game's code builds with it (the
    /// murals and gospels of a place that the player names, of a thing given life): the same
    /// name as =zone.prosaic=.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchProsaicZonePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(Grammar), "GetProsaicZoneName", new[] { typeof(Zone) });
            if (method != null) yield return method;
        }

        public static bool Prefix(Zone __0, ref string __result)
        {
            if (!FrenchRoutes.Active) return true;
            __result = PlaceReplacers.ProsaicName(__0);
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ProsaicZone", original, exception);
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
                MethodInfo method = FrenchRoutes.Method(typeof(Grammar), name, new[] { typeof(string) });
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

    /// <summary>
    /// Grammar.ConvertAtoAn, behind =x|scanForAn= and =x|a.to.an=, which the chronicles
    /// and the quests of a village also call without a token: it turns "a" into "an"
    /// before a vowel. In a French text "a" is a verb: « Iseppa a appris » must not become
    /// « Iseppa an appris ».
    /// </summary>
    [HarmonyPatch]
    public static class FrenchAToAnPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(Grammar), "ConvertAtoAn", new[] { typeof(string) });
            if (method != null) yield return method;
        }

        public static bool Prefix(string __0, ref string __result)
        {
            if (!FrenchRoutes.Active) return true;
            __result = __0;
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("AToAn", original, exception);
        }
    }

    /// <summary>
    /// The word that the game draws from a phrase to make up a name, behind
    /// =x|randomMeaningfulWord= and =x|wordRoot=. The game only sets English function
    /// words aside, so that "la sieste" could give "la"; and it draws again for as long
    /// as it gets one, without end for a phrase that has nothing else ("or", gold).
    /// </summary>
    [HarmonyPatch]
    public static class FrenchMeaningfulWordPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(Grammar), "GetRandomMeaningfulWord", new[] { typeof(string) });
            if (method != null) yield return method;
        }

        public static bool Prefix(string __0, ref string __result)
        {
            if (!FrenchRoutes.Active) return true;
            __result = FrenchGrammar.MeaningfulWord(__0, count => Stat.Random(0, count - 1));
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("MeaningfulWord", original, exception);
        }
    }
}
