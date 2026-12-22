using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using XRL.World;
using XRL.World.Parts;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Names of mixed liquids. The game writes one adjective for each minor liquid before
    /// the name of the main one ("salty water"); French writes them after it, in agreement
    /// ("eau salée"). The words come from Liquids.fr.xml, the order from
    /// <see cref="FrenchNames.LiquidName"/>.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class LiquidReplacers
    {
        /// <summary>=volume.liquid.name=</summary>
        [VariableReplacer(new string[] { "liquid.name" }, Override = true, Capitalization = true)]
        public static string LiquidName(VariableContext Context, LiquidVolume LV)
        {
            string name = NameOf(LV);
            return Context.Capitalize ? FrenchGrammar.Capitalize(name) : name;
        }

        public static string NameOf(LiquidVolume volume)
        {
            if (volume.ComponentLiquids.Count == 0) return "";
            if (volume.Primary == null) volume.RecalculatePrimary();
            List<string> liquids = volume.GetSortedComponentLiquidKeys();
            string main = volume.Primary ?? liquids[0];
            List<string> adjectives = new List<string>();
            foreach (string liquid in liquids)
            {
                if (liquid == main) continue;
                string adjective = LiquidVolume.Liquids[liquid].GetAdjective(volume);
                if (!string.IsNullOrEmpty(adjective)) adjectives.Add(adjective);
            }
            return FrenchNames.LiquidName(adjectives, LiquidVolume.Liquids[main].GetName(volume), FrenchGrammarData.Lexicon);
        }
    }

    /// <summary>LiquidVolume.GetLiquidName: the same name, where the game's code writes the sentence.</summary>
    [HarmonyPatch]
    public static class FrenchLiquidNamePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(LiquidVolume), "GetLiquidName", Type.EmptyTypes);
            if (method != null) yield return method;
        }

        public static bool Prefix(LiquidVolume __instance, ref string __result)
        {
            if (!FrenchRoutes.Active) return true;
            __result = LiquidReplacers.NameOf(__instance);
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("LiquidName", original, exception);
        }
    }
}
