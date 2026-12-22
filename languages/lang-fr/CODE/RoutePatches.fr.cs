using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using XRL;
using XRL.Language;
using XRL.World;
using XRL.World.Parts;
using XRL.World.Text;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// The sentences that the game assembles in code never reach a translation table.
    /// The Harmony patches of this file hand them to the rules of
    /// <see cref="FrenchRouteRules"/> (ROUTES/rules.tsv) and to
    /// <see cref="FrenchBodyParts"/> (GRAMMAR/body-parts.tsv) on their way to the screen:
    ///
    ///   MessageLog    a line added to the message log;
    ///   Popup         the message, title or introduction of a popup;
    ///   PopupOption   a choice of a popup menu;
    ///   Landmark      the directions to a place, in the journal;
    ///   Description   what is written on a sign, or noted of an improved item, in its description;
    ///   Interruption  what stops an automatic action ("you are under attack by…");
    ///   NameTag       a tag after a name ("[swimming]"), handed over by
    ///                 <see cref="FrenchDescriptionBuilder"/> and not by a patch;
    ///   body parts    the name of a body part or equipment slot.
    ///
    /// The game compiles this file with the rest of the mod and applies the patches
    /// itself (ModInfo.ApplyHarmonyPatches). Each patch class reports to Player.log
    /// how many methods it patched ("[QudFR] Route patch summary"), and a patch that
    /// fails leaves the others in place. Nothing is rewritten unless French is the
    /// active language.
    ///
    /// With the game option "log string table misses" (tools/dev.sh debug on), the
    /// texts that go through a route are written once each to Player.log, with the
    /// rule that rewrote them or as unmatched: tools/dev.sh routes turns these lines
    /// into test cases. Texts too long for a rule are not written.
    /// </summary>
    [HasModSensitiveStaticCache]
    public static class FrenchRoutes
    {
        public const string AppliedLogPrefix = FrenchGrammarData.LogPrefix + "Route applied ";
        public const string UnmatchedLogPrefix = FrenchGrammarData.LogPrefix + "Route unmatched ";
        public const string BodyPartLogPrefix = FrenchGrammarData.LogPrefix + "Body part unknown: ";
        public const string PatchLogPrefix = FrenchGrammarData.LogPrefix + "Route patch ";

        private const int MaxRemembered = 4096;
        private const int MaxLogged = 20000;

        private sealed class Data
        {
            public FrenchRouteRules Rules;
            public FrenchBodyParts BodyParts;
        }

        private static readonly object Sync = new object();
        private static readonly HashSet<string> Logged = new HashSet<string>();
        private static readonly Dictionary<string, string> BodyPartNames = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> NameTags = new Dictionary<string, string>();
        private static readonly Dictionary<string, int[]> PatchCounts = new Dictionary<string, int[]>();
        private static volatile Data data;

        /// <summary>Whether French is the active language.</summary>
        public static bool Active
        {
            get { return string.Equals(LanguageLoader.ActiveLanguage, "fr", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>
        /// Runs when the game (re)builds its mod-dependent caches: the data is read
        /// again on next use.
        /// </summary>
        [ModSensitiveCacheInit]
        public static void Reset()
        {
            lock (Sync)
            {
                data = null;
                Logged.Clear();
                BodyPartNames.Clear();
                NameTags.Clear();
            }
        }

        /// <summary>
        /// <paramref name="text"/> rewritten by the rules of <paramref name="route"/>,
        /// or unchanged. Never throws: a text is displayed whatever happens here.
        /// </summary>
        public static string Translate(string route, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            try
            {
                if (!Active) return text;
                string result, ruleId;
                bool applied = Current.Rules.TryApply(route, text, out result, out ruleId);
                if (XRL.Language.Strings.DebugMisses)
                {
                    if (applied) LogOnce(AppliedLogPrefix + "[" + route + "] " + ruleId + ": " + Escape(text) + "\t=> " + Escape(result));
                    else if (text.Length <= FrenchRouteRules.MaxTextLength) LogOnce(UnmatchedLogPrefix + "[" + route + "]: " + Escape(text));
                }
                return result;
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "Route " + route + " failed: " + error);
                return text;
            }
        }

        /// <summary>
        /// A tag that follows a name, or the same tag. Names are built all the time and
        /// their tags repeat, so the outcome is remembered.
        /// </summary>
        public static string TranslateNameTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return tag;
            lock (Sync)
            {
                string known;
                if (NameTags.TryGetValue(tag, out known)) return known ?? tag;
            }
            string french = Translate("NameTag", tag);
            lock (Sync)
            {
                if (NameTags.Count >= MaxRemembered) NameTags.Clear();
                NameTags[tag] = french == tag ? null : french;
            }
            return french;
        }

        /// <summary>The French name of a body part or equipment slot, or the name unchanged.</summary>
        public static string TranslateBodyPart(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            try
            {
                if (!Active) return name;
                lock (Sync)
                {
                    string known;
                    if (BodyPartNames.TryGetValue(name, out known)) return known;
                }

                string french;
                if (!Current.BodyParts.TryTranslate(name, out french)) LogOnce(BodyPartLogPrefix + name);
                lock (Sync)
                {
                    if (BodyPartNames.Count >= MaxRemembered) BodyPartNames.Clear();
                    BodyPartNames[name] = french;
                }
                return french;
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "Body part translation failed: " + error);
                return name;
            }
        }

        /// <summary>
        /// Called by the Cleanup method of a patch class. Harmony runs it after each
        /// method it patched (<paramref name="original"/>), then once for the class
        /// (null). The outcome goes to Player.log; a failure is not passed on, so that
        /// the other methods and patch classes of the mod are still patched.
        /// </summary>
        public static Exception Report(string route, MethodBase original, Exception failure)
        {
            lock (Sync)
            {
                int[] counts;
                if (!PatchCounts.TryGetValue(route, out counts)) PatchCounts[route] = counts = new int[2];
                if (failure != null)
                {
                    counts[1]++;
                    UnityEngine.Debug.LogError(PatchLogPrefix + "failed: " + route
                        + (original == null ? "" : " (" + original.Name + ")") + ": " + failure);
                }
                else if (original != null) counts[0]++;

                if (original == null)
                {
                    UnityEngine.Debug.Log(PatchLogPrefix + "summary: " + route + ", " + counts[0] + " method(s) patched, " + counts[1] + " failure(s).");
                    PatchCounts.Remove(route);
                }
            }
            return null;
        }

        private static Data Current
        {
            get
            {
                Data current = data;
                if (current != null) return current;
                lock (Sync)
                {
                    if (data == null) data = Load();
                    return data;
                }
            }
        }

        private static Data Load()
        {
            FrenchLexicon lexicon = FrenchGrammarData.Lexicon;
            List<string> errors = new List<string>();
            Data loaded = new Data();

            string routes = FrenchGrammarData.FindDataDirectory("ROUTES");
            if (routes == null) errors.Add("ROUTES folder not found");
            loaded.Rules = routes == null ? new FrenchRouteRules(lexicon) : FrenchRouteRules.Load(routes, lexicon, errors);

            string grammar = FrenchGrammarData.FindDataDirectory("GRAMMAR");
            if (grammar == null) errors.Add("GRAMMAR folder not found");
            loaded.BodyParts = grammar == null ? new FrenchBodyParts(lexicon) : FrenchBodyParts.Load(grammar, lexicon, errors);

            foreach (string error in errors)
                UnityEngine.Debug.LogWarning(FrenchGrammarData.LogPrefix + "Route data: " + error);
            UnityEngine.Debug.Log(FrenchGrammarData.LogPrefix + "Route data loaded: " + loaded.Rules.Count + " rules, "
                + loaded.BodyParts.PartCount + " body parts, " + errors.Count + " error(s).");
            return loaded;
        }

        private static void LogOnce(string line)
        {
            lock (Sync)
            {
                if (Logged.Count > MaxLogged || !Logged.Add(line)) return;
                // Say once that the session log stops here, instead of going silent.
                if (Logged.Count > MaxLogged) line = FrenchGrammarData.LogPrefix + "Route log full: no further route or body part line in this session.";
            }
            UnityEngine.Debug.Log(line);
        }

        // One log line per text, without tabulation: a tabulation separates the text
        // from its result.
        private static string Escape(string text)
        {
            return text.Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n").Replace("\t", "\\t");
        }
    }

    /// <summary>Message log: every line passes through MessageQueue.AddPlayerMessage(string, string, bool).</summary>
    [HarmonyPatch]
    public static class FrenchMessageLogPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("XRL.Messages.MessageQueue");
            MethodInfo method = type == null ? null : AccessTools.Method(type, "AddPlayerMessage", new[] { typeof(string), typeof(string), typeof(bool) });
            if (method != null) yield return method;
        }

        public static void Prefix(ref string __0)
        {
            __0 = FrenchRoutes.Translate("MessageLog", __0);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("MessageLog", original, exception);
        }
    }

    /// <summary>
    /// Popups: the text parameters of the public entry points of XRL.UI.Popup, found
    /// by their name ("Message", "Title", "Intro"), and the choices of a menu (an
    /// "Options" parameter of type IReadOnlyList&lt;string&gt;). The other string
    /// parameters are sounds and identifiers. Conversation choices
    /// (ShowConversation) come from the conversation tables and are left alone.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchPopupPatch
    {
        private static readonly string[] TextParameters = { "message", "title", "intro" };

        private sealed class Target
        {
            public int[] Texts;
            public int Options = -1;
        }

        private static readonly Dictionary<MethodBase, Target> Targets = new Dictionary<MethodBase, Target>();

        public static IEnumerable<MethodBase> TargetMethods()
        {
            List<MethodBase> methods = new List<MethodBase>();
            Type type = AccessTools.TypeByName("XRL.UI.Popup");
            if (type == null) return methods;

            lock (Targets)
            {
                Targets.Clear();
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    Target target = Describe(method);
                    if (target == null) continue;
                    Targets[method] = target;
                    methods.Add(method);
                }
            }
            return methods;
        }

        // The parameters of a method that hold text, or null when it has none.
        private static Target Describe(MethodBase method)
        {
            // The Render methods draw a popup that is already on screen.
            if (method.IsGenericMethodDefinition || method.Name.StartsWith("Render", StringComparison.Ordinal)) return null;

            List<int> texts = new List<int>();
            Target target = new Target();
            ParameterInfo[] parameters = method.GetParameters();
            for (int i = 0; i < parameters.Length; i++)
            {
                Type parameter = parameters[i].ParameterType;
                string name = (parameters[i].Name ?? "").ToLowerInvariant();
                if (parameter == typeof(string) && Array.IndexOf(TextParameters, name) >= 0) texts.Add(i);
                else if (name == "options" && parameter == typeof(IReadOnlyList<string>)) target.Options = i;
            }
            // A method with choices and no text builds part of a menu that another
            // method shows: GetPopupOption makes one item, and is called once per
            // choice with the whole list, which PickOption has already translated.
            if (texts.Count == 0) return null;
            target.Texts = texts.ToArray();
            return target;
        }

        public static void Prefix(object[] __args, MethodBase __originalMethod)
        {
            if (__args == null || __originalMethod == null || !FrenchRoutes.Active) return;
            Target target;
            lock (Targets)
            {
                // The method is normally the very object that TargetMethods returned.
                if (!Targets.TryGetValue(__originalMethod, out target))
                    Targets[__originalMethod] = target = Describe(__originalMethod);
            }
            if (target == null) return;

            foreach (int index in target.Texts)
            {
                string text = __args[index] as string;
                if (text != null) __args[index] = FrenchRoutes.Translate("Popup", text);
            }

            IReadOnlyList<string> options = target.Options < 0 ? null : __args[target.Options] as IReadOnlyList<string>;
            if (options == null) return;
            string[] translated = null;
            for (int i = 0; i < options.Count; i++)
            {
                string option = FrenchRoutes.Translate("PopupOption", options[i]);
                if (translated == null && !ReferenceEquals(option, options[i]))
                {
                    translated = new string[options.Count];
                    for (int j = 0; j < i; j++) translated[j] = options[j];
                }
                if (translated != null) translated[i] = option;
            }
            if (translated != null) __args[target.Options] = translated;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Popup", original, exception);
        }
    }

    /// <summary>
    /// Journal: LoreGenerator.GenerateLandmarkDirectionsTo(string, bool) builds
    /// "3 parasangs west and 1 parasang north of Red Rock".
    /// </summary>
    [HarmonyPatch]
    public static class FrenchLandmarkPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("XRL.LoreGenerator");
            MethodInfo method = type == null ? null : AccessTools.Method(type, "GenerateLandmarkDirectionsTo", new[] { typeof(string), typeof(bool) });
            if (method != null) yield return method;
        }

        public static void Postfix(ref string __result)
        {
            __result = FrenchRoutes.Translate("Landmark", __result);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Landmark", original, exception);
        }
    }

    /// <summary>
    /// Descriptions: Chat.HandleEvent(GetShortDescriptionEvent) adds the text of a sign
    /// to its description, "\nIt reads, 'Herbs and Tonics'.\n", and the Note… parts say
    /// what is unusual in an improved item. Only the lines that the method added go
    /// through the route.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchDescriptionPatch
    {
        private static readonly Type[] Parts =
        {
            typeof(Chat), typeof(NoteExpandedSlots), typeof(NoteReducedLicensePoints), typeof(NoteReducedWeight),
            typeof(NoteImprovedDodgeValue), typeof(NoteImprovedArmorValue), typeof(NoteImprovedSpeedPenalty)
        };

        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type part in Parts)
            {
                MethodInfo method = AccessTools.DeclaredMethod(part, "HandleEvent", new[] { typeof(GetShortDescriptionEvent) });
                if (method != null) yield return method;
            }
        }

        public static void Prefix(GetShortDescriptionEvent __0, out int[] __state)
        {
            __state = __0 == null ? null : new[] { __0.Infix.Length, __0.Postfix.Length };
        }

        public static void Postfix(GetShortDescriptionEvent __0, int[] __state)
        {
            if (__0 == null || __state == null || !FrenchRoutes.Active) return;
            TranslateFrom(__0.Infix, __state[0]);
            TranslateFrom(__0.Postfix, __state[1]);
        }

        private static void TranslateFrom(TextBuilder builder, int start)
        {
            if (builder.Length <= start) return;
            string text = builder.ToString();
            string[] lines = text.Substring(start).Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = FrenchRoutes.Translate("Description", lines[i]);
            builder.Clear().Append(text.Substring(0, start)).Append(string.Join("\n", lines));
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Description", original, exception);
        }
    }

    /// <summary>
    /// Automatic actions: AutoAct.Interrupt(string, …) puts the cause into the table
    /// sentence "You stop =autoActDescription= because =because=.". A cause that comes from
    /// a table is already French, and no rule matches it.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchInterruptionPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("XRL.World.Capabilities.AutoAct");
            if (type == null) yield break;
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (method.Name == "Interrupt" && parameters.Length > 0 && parameters[0].ParameterType == typeof(string)) yield return method;
            }
        }

        public static void Prefix(ref string __0)
        {
            __0 = FrenchRoutes.Translate("Interruption", __0);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Interruption", original, exception);
        }
    }

    /// <summary>
    /// Body parts: the four methods of BodyPart that build a name for display, from
    /// the part type, its position and its rank among parts of the same name.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchBodyPartPatch
    {
        private static readonly string[] Names = { "GetCardinalName", "GetOrdinalName", "GetCardinalDescription", "GetOrdinalDescription" };

        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("XRL.World.Anatomy.BodyPart");
            if (type == null) yield break;
            foreach (string name in Names)
            {
                MethodInfo method = AccessTools.Method(type, name, Type.EmptyTypes);
                if (method != null && method.ReturnType == typeof(string)) yield return method;
            }
        }

        public static void Postfix(ref string __result)
        {
            __result = FrenchRoutes.TranslateBodyPart(__result);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("BodyPart", original, exception);
        }
    }
}
