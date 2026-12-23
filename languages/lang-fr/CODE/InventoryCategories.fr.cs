using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Qud.UI;
using XRL.UI;
using XRL.UI.Framework;
using XRL.World.Parts;
using XRL.World.Text.Attributes;
using XRL.World.Text.Delegates;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Categories of objects ("Books", "Water Containers"). Strings.fr.xml translates them
    /// under "Physics (Inventory) Category", which the inventory reads; the trade screen
    /// writes the English key.
    /// </summary>
    [HasVariableReplacer(Lang = "fr")]
    public static class InventoryCategories
    {
        public const string All = "*All";

        /// <summary>
        /// =category|category=: a category that the game gives by its English key, as the
        /// screen that lists it names it. A category of objects ("Water Containers") is
        /// named by the inventory; a tab of the journal ("Locations"), which the game also
        /// keeps as a category, is named by JournalScreen.GetTabDisplayName.
        /// </summary>
        [VariablePostProcessor(new string[] { "category" })]
        public static void Category(VariableContext Context)
        {
            if (Context.Value.Length == 0) return;
            string key = Context.Value.ToString();
            string name = Physics.Categories.GetDisplayName(key);
            if (name == key) name = JournalScreen.GetTabDisplayName(key);
            Context.Value.Rebase(name);
        }
    }

    /// <summary>
    /// The row of filters above a list. TradeScreen gives the categories without their
    /// names, and the first button, which shows everything, has a fixed English word.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchFilterBarPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo bar = FrenchRoutes.Method(typeof(FilterBar), "SetCategories", new[] { typeof(IEnumerable<string>), typeof(Func<string, string>) });
            if (bar != null) yield return bar;
            MethodInfo button = FrenchRoutes.Method(typeof(FilterBarCategoryButton), "SetCategory", new[] { typeof(string), typeof(string) });
            if (button != null) yield return button;
        }

        public static void Prefix(object[] __args, MethodBase __originalMethod)
        {
            if (FrenchRoutes.Active && __originalMethod.Name == "SetCategories" && __args[1] == null)
                __args[1] = new Func<string, string>(Physics.Categories.GetDisplayName);
        }

        public static void Postfix(object __instance, object[] __args, MethodBase __originalMethod)
        {
            if (!FrenchRoutes.Active || __originalMethod.Name != "SetCategory" || (string)__args[0] != InventoryCategories.All) return;
            UITextSkin label = ((FilterBarCategoryButton)__instance).text;
            if (label != null) label.SetText(Physics.Categories.GetDisplayName(InventoryCategories.All).ToUpperInvariant());
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("FilterBar", original, exception);
        }
    }

    /// <summary>The title of the trade screen, a word fixed in the scene of the game.</summary>
    [HarmonyPatch]
    public static class FrenchTradeTitlePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(TradeScreen), "UpdateTitleBars", Type.EmptyTypes);
            if (method != null) yield return method;
        }

        public static void Postfix(TradeScreen __instance)
        {
            if (!FrenchRoutes.Active || __instance.titleText == null) return;
            foreach (UITextSkin title in __instance.titleText)
            {
                if (title == null) continue;
                string french = FrenchRoutes.Translate("ScreenTitle", title.text);
                if (french != title.text) title.SetText(french);
            }
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ScreenTitle", original, exception);
        }
    }
}
