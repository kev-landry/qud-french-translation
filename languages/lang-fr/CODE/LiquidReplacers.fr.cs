using System;
using System.Collections.Generic;
using System.Reflection;
using ConsoleLib.Console;
using HarmonyLib;
using XRL;
using XRL.World;
using XRL.World.Parts;
using XRL.World.Text;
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

    /// <summary>
    /// =subject.from.container.direction#volume#direction=: where a liquid is taken from.
    /// The game writes "from " and the bare name of the container ("from waterskin to the
    /// north"). French needs "de" contracted with the article of the name: "de la gourde",
    /// "du tonneau au nord", "de vous-même". An open volume has no container: the direction
    /// alone, which the tables give, as the game does.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class ContainerReplacers
    {
        [VariableReplacer(new string[] { "from.container.direction" }, Override = true)]
        public static void CollectFrom(VariableContext Context, GameObject Actor, LiquidVolume Liquid, string Direction = null)
        {
            GameObject container = Liquid.ParentObject;
            if (Liquid.IsOpenVolume())
            {
                string toward = Actor.GetDirectionToward(container);
                Context.Value.Append(Direction != null && toward == "?"
                    ? XRL.Rules.Directions.GetIncomingDirectionDescription(Direction)
                    : Actor.DescribeDirectionFrom(container));
                return;
            }
            string source = Actor != container ? "=object.the.name=".StartReplace().SetObject(container).ToString()
                : Actor.IsPlayer() ? "vous-même" : Actor.GetPronounProvider().Reflexive;
            Context.Value.Append(FrenchGrammar.De(source, FrenchGrammarData.Lexicon));
            if (container.CurrentCell != null && Actor != container) Context.Value.Compound(Actor.DescribeDirectionToward(container));
        }
    }

    /// <summary>
    /// =IS1=, =MC1= and =GR1= to =GR3=: the liquids of the cures that the physician's
    /// treatise gives. The game keeps the identifier of each liquid ("honey") and writes
    /// it as it is, which reads as English in the middle of the remedy. The name is the one
    /// of the liquid, without its colour: "un dram =IS1|de=" gives "un dram de miel".
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class CureLiquidReplacers
    {
        [VariableReplacer(new string[] { "GR1" }, Override = true, Default = "*GLOTROT CURE LIQUID 1 MISSING*")]
        public static string GlotrotCure1(VariableContext Context) { return Named(Context, "GlotrotCure1"); }

        [VariableReplacer(new string[] { "GR2" }, Override = true, Default = "*GLOTROT CURE LIQUID 2 MISSING*")]
        public static string GlotrotCure2(VariableContext Context) { return Named(Context, "GlotrotCure2"); }

        [VariableReplacer(new string[] { "GR3" }, Override = true, Default = "*GLOTROT CURE LIQUID 3 MISSING*")]
        public static string GlotrotCure3(VariableContext Context) { return Named(Context, "GlotrotCure3"); }

        [VariableReplacer(new string[] { "IS1" }, Override = true, Default = "*IRONSHANK CURE MISSING*")]
        public static string IronshankCure(VariableContext Context) { return Named(Context, "IronshankCure"); }

        [VariableReplacer(new string[] { "MC1" }, Override = true, Default = "*MONOCHROME CURE MISSING*")]
        public static string MonochromeCure(VariableContext Context) { return Named(Context, "MonochromeCure"); }

        /// <summary>The name of the liquid that a game state keeps by its identifier.</summary>
        private static string Named(VariableContext Context, string state)
        {
            string id = The.Game?.GetStringGameState(state);
            if (string.IsNullOrEmpty(id)) return Context.Default;
            string name = LiquidVolume.isValidLiquid(id) ? LiquidVolume.GetLiquid(id).GetName() : null;
            return string.IsNullOrEmpty(name) ? id : ColorUtility.StripFormatting(name);
        }
    }

    /// <summary>LiquidVolume.GetLiquidName: the same name, where the game's code writes the sentence.</summary>
    [HarmonyPatch]
    public static class FrenchLiquidNamePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(LiquidVolume), "GetLiquidName", Type.EmptyTypes);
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
