using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using Genkit;
using HarmonyLib;
using Qud.API;
using XRL;
using XRL.Annals;
using XRL.Language;
using XRL.World;
using XRL.World.Conversations;
using XRL.World.Conversations.Parts;
using XRL.World.Parts;
using XRL.World.QuestManagers;
using XRL.World.Quests.GolemQuest;
using XRL.World.Text;
using XRL.World.ZoneBuilders;
using XRL.World.ZoneParts;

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
    ///   ChoiceTag     a tag after a choice of a conversation ("[Accept Quest]");
    ///   Dialogue      what the water ritual adds under a line of dialogue;
    ///   Statue        the name of the statue of a creature, and the start of its description;
    ///   ParticleText  a text that floats above a creature;
    ///   ScreenTitle   the title of the trade screen (InventoryCategories.fr.cs);
    ///   Ability       the name and the description of an activated ability;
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

        /// <summary>
        /// Rewrites what a method of the game added to <paramref name="builder"/> after
        /// <paramref name="start"/>: each line apart, or the whole when a colour or a
        /// sentence covers several lines.
        /// </summary>
        public static void TranslateAdded(string route, TextBuilder builder, int start, bool byLine)
        {
            if (builder == null || builder.Length <= start || !Active) return;
            string text = builder.ToString();
            string added = text.Substring(start), french;
            if (byLine)
            {
                string[] lines = added.Split('\n');
                for (int i = 0; i < lines.Length; i++) lines[i] = Translate(route, lines[i]);
                french = string.Join("\n", lines);
            }
            else french = Translate(route, added);
            if (french != added) builder.Clear().Append(text.Substring(0, start)).Append(french);
        }

        /// <summary>
        /// The French of a word that the game writes in a sentence of a table, or the word
        /// unchanged (<see cref="FrenchRouteRules.TranslateWord"/>). Never throws.
        /// </summary>
        public static string TranslateWord(string map, string text)
        {
            try
            {
                return Active ? Current.Rules.TranslateWord(map, text) : text;
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "Map " + map + " failed: " + error);
                return text;
            }
        }

        /// <summary>
        /// A name that the game searches for an English word, followed by the English of what
        /// it holds (<see cref="FrenchRouteRules.AppendEnglish"/>). Never throws.
        /// </summary>
        public static string AppendEnglish(string map, string text)
        {
            try
            {
                return Active ? Current.Rules.AppendEnglish(map, text) : text;
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "Map " + map + " failed: " + error);
                return text;
            }
        }

        /// <summary>
        /// Writes a landmark after its preposition, in French (see
        /// <see cref="FrenchGenitive.Landmark"/>). False when nothing was written: the game
        /// then writes it itself. Never throws.
        /// </summary>
        public static bool AppendLandmark(IZoneLandmark landmark, TextBuilder builder, GameObject about)
        {
            try
            {
                if (landmark == null || builder == null || !Active) return false;
                FrenchLexicon lexicon = FrenchGrammarData.Lexicon;
                GameObject holder = landmark.ParentObject;
                string place = landmark.GetDisplayName();
                if (holder == null || string.IsNullOrEmpty(place)) return false;

                // Same owner as the game looks for: the one the sentence is about, else who is in the zone.
                bool own = about != null && (landmark.OwnerBlueprint == about.Blueprint || (about.HasID && landmark.OwnerID == about.BaseID));
                string owner = null;
                if (!own)
                {
                    Zone zone = holder.CurrentZone;
                    GameObject found = null;
                    if (zone != null && landmark.OwnerID != 0) found = zone.FindObjectByID(landmark.OwnerID);
                    if (zone != null && found == null && !string.IsNullOrEmpty(landmark.OwnerBlueprint)) found = zone.FindObject(landmark.OwnerBlueprint);
                    if (found != null)
                    {
                        owner = found.GetReferenceDisplayName(int.MaxValue, null, null, NoColor: false, Stripped: true, ColorOnly: false, WithoutTitles: true, Short: true);
                        if (!found.HasProperName) owner = FrenchGrammar.Le(owner, lexicon);
                    }
                }

                FrenchGender gender;
                if (!FrenchGrammarData.TryGetDeclaredGender(holder, false, out gender)) gender = FrenchGrammar.GenderOfPhrase(place, lexicon);
                builder.Compound(FrenchGenitive.Landmark(landmark.Preposition, place, gender, holder.IsPlural, owner, own,
                    own ? FrenchGrammarData.PersonOf(about) : FrenchPerson.ThirdSingular, landmark.Indefinite, lexicon));
                return true;
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "Landmark failed: " + error);
                return false;
            }
        }

        /// <summary>
        /// Contexts of the string tables whose sentences the village of the end of the game
        /// (VillageCoda, VillageCodaBase) writes again in its code, in English.
        /// </summary>
        private static readonly string[] TwinContexts =
        {
            "Village Warden Conversation response", "Village Mayor conversation prompt", "Village merchant conversation intro",
            "Village merchant conversation prompt", "Village apothecary conversation intro low tier", "Village apothecary conversation prompt",
            "Village apothecary conversation intro", "Village tinker conversation intro", "Village tinker conversation prompt",
            "Village immigrant conversation intro", "Village pet conversation intro", "Village pet conversation prompt",
            "Village colonist conversation intro texts", "Village villager conversation intro", "VillageBase AddVillagerConversation default response",
            "VillageBase generateVillager default SimpleConversation Prompts", "VillageBase placeStories crier conversation default",
            "VillageBase placeStories robot default conversation",
        };

        /// <summary>
        /// The French of a text that the code hands over in English when it is, letter for
        /// letter, the English of a table string of <see cref="TwinContexts"/>; else the
        /// text unchanged. Never throws, and never logs a miss: most texts have no twin.
        /// </summary>
        public static string Twin(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            bool debug = XRL.Language.Strings.DebugMisses;
            try
            {
                if (!Active) return text;
                XRL.Language.Strings.DebugMisses = false;
                foreach (string context in TwinContexts)
                {
                    string french;
                    if (XRL.Language.Strings.TryGetString(context, text, out french) && !string.IsNullOrEmpty(french)) return french;
                }
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "Twin failed: " + error);
            }
            finally
            {
                XRL.Language.Strings.DebugMisses = debug;
            }
            return text;
        }

        /// <summary>
        /// What the tables give for one string, or <paramref name="fallback"/> when the mod is
        /// off or the tables have nothing. Never throws, and never logs a miss.
        /// </summary>
        public static string TableText(string context, string id, string fallback)
        {
            bool debug = XRL.Language.Strings.DebugMisses;
            try
            {
                if (!Active) return fallback;
                XRL.Language.Strings.DebugMisses = false;
                string french;
                if (XRL.Language.Strings.TryGetString(context, id, out french) && !string.IsNullOrEmpty(french)) return french;
            }
            catch (Exception error)
            {
                LogOnce(FrenchGrammarData.LogPrefix + "TableText failed: " + error);
            }
            finally
            {
                XRL.Language.Strings.DebugMisses = debug;
            }
            return fallback;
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
            loaded.Rules.AgreeWithPlayer = AgreeWithPlayer;

            string grammar = FrenchGrammarData.FindDataDirectory("GRAMMAR");
            if (grammar == null) errors.Add("GRAMMAR folder not found");
            loaded.BodyParts = grammar == null ? new FrenchBodyParts(lexicon) : FrenchBodyParts.Load(grammar, lexicon, errors);

            foreach (string error in errors)
                UnityEngine.Debug.LogWarning(FrenchGrammarData.LogPrefix + "Route data: " + error);
            UnityEngine.Debug.Log(FrenchGrammarData.LogPrefix + "Route data loaded: " + loaded.Rules.Count + " rules, "
                + loaded.BodyParts.PartCount + " body parts, " + errors.Count + " error(s).");
            return loaded;
        }

        private static string AgreeWithPlayer(string participle)
        {
            GameObject player = The.Player;
            return player == null ? participle : FrenchInflection.AgreePhrase(participle,
                FrenchGrammarData.GenderForAgreement(player), false, FrenchGrammarData.Lexicon);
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
    /// Descriptions: a part or an effect adds its own lines to the description of its
    /// object in HandleEvent(GetShortDescriptionEvent). Chat adds the text of a sign, "\nIt
    /// reads, 'Herbs and Tonics'.\n", the Note… parts say what is unusual in an improved
    /// item, Brain how a creature behaves, BroadcastPowerReceiver what hides the satellites.
    /// Every class of the game that declares the method is patched, so that a new rule of
    /// the route needs no code. Only the lines that the method added go through the route.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchDescriptionPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] types;
            try { types = typeof(GetShortDescriptionEvent).Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException partial) { types = partial.Types; }
            Type[] signature = { typeof(GetShortDescriptionEvent) };
            foreach (Type type in types)
            {
                if (type == null || !type.IsClass || type.ContainsGenericParameters) continue;
                MethodInfo method;
                try { method = AccessTools.DeclaredMethod(type, "HandleEvent", signature); }
                catch (Exception) { continue; }
                if (method != null && !method.IsAbstract && !method.IsStatic) yield return method;
            }
        }

        public static void Prefix(GetShortDescriptionEvent __0, out int[] __state)
        {
            __state = __0 == null ? null : new[] { __0.Infix.Length, __0.Postfix.Length };
        }

        public static void Postfix(GetShortDescriptionEvent __0, int[] __state)
        {
            if (__0 == null || __state == null) return;
            FrenchRoutes.TranslateAdded("Description", __0.Infix, __state[0], byLine: true);
            FrenchRoutes.TranslateAdded("Description", __0.Postfix, __state[1], byLine: true);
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
    /// Conversations: GetChoiceTagEvent.For gives the tag that follows a choice,
    /// "[begin water ritual; 1 dram of water]". A tag that comes from a table is
    /// already French, and no rule matches it.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchChoiceTagPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(GetChoiceTagEvent), "For", new[] { typeof(IConversationElement), typeof(string) });
            if (method != null) yield return method;
        }

        public static void Postfix(ref string __result)
        {
            __result = FrenchRoutes.Translate("ChoiceTag", __result);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ChoiceTag", original, exception);
        }
    }

    /// <summary>
    /// Conversations: WaterRitual.HandleEvent(DisplayTextEvent) adds the reputation under
    /// the line of the speaker, after a separator. One colour covers its two sentences, so
    /// they are rewritten together.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchDialoguePatch
    {
        private const string Separator = "\n\n{{C|-----}}\n";

        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.DeclaredMethod(typeof(WaterRitual), "HandleEvent", new[] { typeof(DisplayTextEvent) });
            if (method != null) yield return method;
        }

        public static void Prefix(DisplayTextEvent __0, out int __state)
        {
            __state = __0 == null || __0.Text == null ? int.MaxValue : __0.Text.Length;
        }

        public static void Postfix(DisplayTextEvent __0, int __state)
        {
            if (__0 == null || __0.Text == null || __0.Text.Length <= __state) return;
            string added = __0.Text.ToString().Substring(__state);
            if (added.StartsWith(Separator, StringComparison.Ordinal)) __state += Separator.Length;
            FrenchRoutes.TranslateAdded("Dialogue", __0.Text, __state, byLine: false);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Dialogue", original, exception);
        }
    }

    /// <summary>
    /// Statues: RandomStatue.SetCreature writes the name of the object, "stone statue of
    /// Mehmet", and the first line of its description, followed by the description of the
    /// creature. The result is saved with the object: a statue of an older game keeps the
    /// name it was given.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchStatuePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(RandomStatue), "SetCreature", new[] { typeof(GameObject) });
            if (method != null) yield return method;
        }

        public static void Postfix(RandomStatue __instance)
        {
            GameObject statue = __instance == null ? null : __instance.ParentObject;
            if (statue == null || !FrenchRoutes.Active) return;
            if (statue.Render != null) statue.Render.DisplayName = FrenchRoutes.Translate("Statue", statue.Render.DisplayName);

            Description description = statue.GetPart<Description>();
            if (description == null || description._Short == null) return;
            int end = description._Short.IndexOf('\n');
            if (end > 0) description._Short = FrenchRoutes.Translate("Statue", description._Short.Substring(0, end)) + description._Short.Substring(end);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Statue", original, exception);
        }
    }

    /// <summary>
    /// Murals of the player, engraved at the end of the game:
    /// PlayerMuralController.updatePlayerMural writes "mural of " and the name of the player,
    /// where the murals of the sultans take theirs from Strings.fr.xml.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchPlayerMuralPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(PlayerMuralController), "updatePlayerMural",
                new[] { typeof(List<Location2D>), typeof(JournalAccomplishment), typeof(int) });
            if (method != null) yield return method;
        }

        public static void Postfix(PlayerMuralController __instance, List<Location2D> __0, int __2)
        {
            if (!FrenchRoutes.Active || __0 == null || __2 < 0 || __2 >= __0.Count) return;
            Zone zone = __instance.ParentObject == null ? null : __instance.ParentObject.CurrentZone;
            GameObject mural = zone == null ? null : zone.GetCell(__0[__2]).GetFirstObjectWithPart("SultanMural");
            if (mural != null && mural.Render != null) mural.Render.DisplayName = FrenchRoutes.Translate("Statue", mural.Render.DisplayName);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("PlayerMural", original, exception);
        }
    }

    /// <summary>
    /// The end of the game: EndGame.RunCredits writes on the tombstone the sentence that the
    /// summary screen takes from Strings.fr.xml, under "GameSummary …". The tombstone reads
    /// the same entries, just before the credits start.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchEndgameTombstonePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(EndgameCredits), "PrepSizes", Type.EmptyTypes);
            if (method != null) yield return method;
        }

        public static void Prefix(EndgameCredits __instance)
        {
            string context = FrenchRoutes.Active && The.Game != null ? Context() : null;
            if (context == null || __instance.tombstoneText == null || __instance.tombstoneText.text == null) return;
            // One of the sentences of the code has two spaces where the table has one.
            string english = __instance.tombstoneText.text.Trim().Replace("  ", " "), french;
            if (Strings.TryGetString(context, english, out french)) __instance.tombstoneText.SetText("\n" + french);
        }

        // In the order of EndGame.RunCredits.
        private static string Context()
        {
            string ending = EndGame.IsBrightsheol ? "Brightsheol"
                : EndGame.IsMarooned ? "Marooned"
                : EndGame.IsCovenant ? "Covenant"
                : EndGame.IsReturn ? (EndGame.IsArkOpened ? "Return OpenArk" : "Return NotOpenArk")
                : EndGame.IsAccede ? "Accede"
                : EndGame.IsLaunch ? (EndGame.IsArkOpened ? "Launch ArkOpen " : "Launch ArkNotOpen ")
                    + (EndGame.IsWithBarathrum ? "WithBarathrum" : "WithoutBarathrum")
                : null;
            return ending == null ? null : "GameSummary " + (EndGame.IsUltimate ? "Ultimate " : "NonUltimate ") + ending;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("EndgameTombstone", original, exception);
        }
    }

    /// <summary>Texts that float above a creature: the ParticleText methods of GameObject.</summary>
    [HarmonyPatch]
    public static class FrenchParticleTextPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(GameObject).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (method.Name == "ParticleText" && parameters.Length > 0 && parameters[0].ParameterType == typeof(string)) yield return method;
            }
        }

        public static void Prefix(ref string __0)
        {
            __0 = FrenchRoutes.Translate("ParticleText", __0);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ParticleText", original, exception);
        }
    }

    /// <summary>
    /// Activated abilities whose name is written in the code ("Prowl"), where they are
    /// given to a creature or renamed.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchAbilityPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(ActivatedAbilities).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (method.Name == "AddAbility" && parameters.Length > 3 && parameters[0].ParameterType == typeof(string) && parameters[3].Name == "Description") yield return method;
            }
        }

        public static void Prefix(ref string __0, ref string __3)
        {
            __0 = FrenchRoutes.Translate("Ability", __0);
            __3 = FrenchRoutes.Translate("Ability", __3);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Ability", original, exception);
        }
    }

    [HarmonyPatch]
    public static class FrenchAbilityNamePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(GameObject), "SetActivatedAbilityDisplayName", new[] { typeof(Guid), typeof(string) });
            if (method != null) yield return method;
        }

        public static void Prefix(ref string __1)
        {
            __1 = FrenchRoutes.Translate("Ability", __1);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("AbilityName", original, exception);
        }
    }

    /// <summary>The abilities of a saved game keep the name they had: translate it when the game is loaded.</summary>
    [HarmonyPatch]
    public static class FrenchSavedAbilityPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(ActivatedAbilityEntry).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                if (method.Name == "Read") yield return method;
        }

        public static void Postfix(ActivatedAbilityEntry __instance)
        {
            __instance.DisplayName = FrenchRoutes.Translate("Ability", __instance.DisplayName);
            __instance.Description = FrenchRoutes.Translate("Ability", __instance.Description);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("SavedAbility", original, exception);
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

    /// <summary>
    /// Severed limbs: Body.Dismember names the limb with the English possessive of the
    /// creature, "fouilleur's {{c|left arm}}". The name is saved with the object, so that a
    /// limb cut before this patch keeps its name. In French the limb is a common noun
    /// followed by its owner ("le bras gauche de Mehmet"): it takes an article even when
    /// the owner has a proper name.
    /// </summary>
    [HarmonyPatch(typeof(Body), nameof(Body.Dismember))]
    public static class FrenchSeveredLimbPatch
    {
        public static void Postfix(XRL.World.Anatomy.BodyPart __0, GameObject __result)
        {
            if (__0 == null || __result == null || __result.Render == null || !FrenchRoutes.Active) return;
            string french = FrenchGenitive.SeveredLimb(__result.Render.DisplayName, __0.Name, FrenchRoutes.TranslateBodyPart, FrenchGrammarData.Lexicon);
            if (french == null) return;
            __result.Render.DisplayName = french;
            __result.HasProperName = false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("SeveredLimb", original, exception);
        }
    }

    /// <summary>
    /// Landmarks: IZoneLandmark.Append adds where someone stands to the directions that a
    /// villager gives ("speak to Argyve, in his workshop"). It writes a preposition from
    /// the table, then "his", an English possessive ("Argyve's") or "the", then the name of
    /// the place. The French is written here in one piece, so that the article contracts
    /// and the possessor follows the place.
    /// </summary>
    [HarmonyPatch(typeof(IZoneLandmark), nameof(IZoneLandmark.Append))]
    public static class FrenchZoneLandmarkPatch
    {
        public static bool Prefix(IZoneLandmark __instance, TextBuilder __0, GameObject __1)
        {
            return !FrenchRoutes.AppendLandmark(__instance, __0, __1);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ZoneLandmark", original, exception);
        }
    }

    /// <summary>
    /// Simple conversations: the village of the end of the game (VillageCoda,
    /// VillageCodaBase) hands over in English the greetings that an ordinary village reads
    /// in the string tables ("Live and drink.", "Welcome, =player.species=. What do you
    /// desire?"). Such a text takes the French of its twin (<see cref="FrenchRoutes.Twin"/>).
    /// What the town crier offers to tell, "Tell me about {{C|…}}...", goes through the
    /// Dialogue route.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchSimpleConversationPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(ConversationsAPI).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (method.Name != "addSimpleConversationToObject" && method.Name != "appendSimpleConversationToObject" && method.Name != "addSimpleRootInformationOption") continue;
                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length > 2 && parameters[1].ParameterType == typeof(string) && parameters[2].ParameterType == typeof(string)) yield return method;
            }
        }

        public static void Prefix(MethodBase __originalMethod, ref string __1, ref string __2)
        {
            if (__originalMethod.Name == "addSimpleRootInformationOption")
            {
                __1 = FrenchRoutes.Translate("Dialogue", __1);
                return;
            }
            __1 = FrenchRoutes.Twin(__1);
            __2 = FrenchRoutes.Twin(__2);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("SimpleConversation", original, exception);
        }
    }

    /// <summary>
    /// A choice that the code adds to a conversation with its text in English ("I have more
    /// to ask.", under what the town crier of the last village tells): ConversationsAPI.AddChoice
    /// receives it, and a text that comes from the tables finds no rule and stays as it is.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchAddedChoicePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(ConversationsAPI).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (method.Name != "AddChoice") continue;
                if (Array.Exists(method.GetParameters(), p => p.Name == "Text" && p.ParameterType == typeof(string))) yield return method;
            }
        }

        public static void Prefix(ref string Text)
        {
            Text = FrenchRoutes.Translate("Dialogue", Text);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("AddedChoice", original, exception);
        }
    }

    /// <summary>
    /// The shrine of the player in the village of the end of the game: VillageCoda writes
    /// "shrine to " before the name, where the shrines of the sultans take theirs from the
    /// tables.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchCodaShrinePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(VillageCoda), "SetStatueVisuals", new[] { typeof(GameObject) });
            if (method != null) yield return method;
        }

        public static void Postfix(GameObject __0)
        {
            if (!FrenchRoutes.Active || __0 == null || __0.Render == null) return;
            __0.Render.DisplayName = FrenchRoutes.Translate("Statue", __0.Render.DisplayName);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("CodaShrine", original, exception);
        }
    }

    /// <summary>
    /// A soup sludge that takes a liquid: SoupSludge.CatalyzeName names it after the number
    /// of its liquids, "trisludge", or replaces that word inside the name of a named sludge.
    /// The French word comes from the rule of the same route, and replaces the English word
    /// or the French one of the step before, which the game no longer finds.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchSludgeNamePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(SoupSludge), "CatalyzeName", Type.EmptyTypes);
            if (method != null) yield return method;
        }

        public static void Postfix(SoupSludge __instance)
        {
            GameObject sludge = __instance == null ? null : __instance.ParentObject;
            if (!FrenchRoutes.Active || sludge == null || sludge.Render == null) return;
            int count = __instance.ComponentLiquids.Count;
            if (count == 0) return;
            string english = SoupSludge.GetPrefix(count) + "sludge";
            string french = FrenchRoutes.Translate("Statue", english);
            string before = FrenchRoutes.Translate("Statue", SoupSludge.GetPrefix(count - 1) + "sludge");
            string name = sludge.Render.DisplayName;
            if (string.IsNullOrEmpty(name)) return;
            name = name.Replace(english, french, StringComparison.OrdinalIgnoreCase, RespectTitleCase: true);
            if (count > 1 && before != french) name = name.Replace(before, french, StringComparison.OrdinalIgnoreCase, RespectTitleCase: true);
            sludge.Render.DisplayName = name;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("SludgeName", original, exception);
        }
    }

    /// <summary>
    /// Sentences that a method of the game writes as a text literal with tokens and expands
    /// itself, out of reach of the tables and of every route ("In =event.year=, =subject.name=
    /// cleansed…", how the game ended in the history of the last village), or glues to a name
    /// ("…the favorite dish of " + villageName). Each literal of the
    /// methods listed here that holds a sentence goes through the rules of the Journal route
    /// before the method uses it; a literal without a rule stays as it is. To cover another
    /// method, add it to <see cref="Methods"/> and write its rules.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchLiteralPatch
    {
        private static readonly KeyValuePair<Type, string>[] Methods =
        {
            new KeyValuePair<Type, string>(typeof(VillageCoda), "GenerateEndEvent"),
            new KeyValuePair<Type, string>(typeof(VillageCoda), "SetStatueDescription"),
            new KeyValuePair<Type, string>(typeof(VillageCoda), "generateWarden"),
            new KeyValuePair<Type, string>(typeof(VillageCoda), "generateMayor"),
        };

        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (KeyValuePair<Type, string> entry in Methods)
            {
                MethodInfo method = AccessTools.DeclaredMethod(entry.Key, entry.Value);
                if (method != null) yield return method;
            }
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo translate = AccessTools.Method(typeof(FrenchLiteralPatch), "Literal");
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                string text = instruction.opcode == OpCodes.Ldstr ? instruction.operand as string : null;
                // A key, a blueprint or the name of an argument has no space.
                if (text != null && text.IndexOf(' ') >= 0) yield return new CodeInstruction(OpCodes.Call, translate);
            }
        }

        public static string Literal(string text)
        {
            return FrenchRoutes.Translate("Journal", text);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Literal", original, exception);
        }
    }

    /// <summary>
    /// English words that a method of the game compares with a text it took from the tables:
    /// a container is opened, not examined, when its preposition equals "in", and that
    /// preposition is the table string "dans". Each literal listed here is replaced, where the
    /// method loads it, by what the tables give for the string named beside it, so that both
    /// sides of the comparison come from the same entry, whatever its French. To cover
    /// another comparison, add a line to <see cref="Compared"/>.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchComparedLiteralPatch
    {
        private sealed class Entry
        {
            public Type Type;
            public string Method, Literal, Context, Id;
        }

        private static readonly Entry[] Compared =
        {
            new Entry { Type = typeof(Container), Method = "AttemptOpen", Literal = "in", Context = "Container part - default =preposition=", Id = "in" },
        };

        public static IEnumerable<MethodBase> TargetMethods()
        {
            HashSet<MethodBase> seen = new HashSet<MethodBase>();
            foreach (Entry entry in Compared)
            {
                MethodInfo method = AccessTools.DeclaredMethod(entry.Type, entry.Method);
                if (method != null && seen.Add(method)) yield return method;
            }
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            MethodInfo tableText = AccessTools.Method(typeof(FrenchRoutes), "TableText");
            foreach (CodeInstruction instruction in instructions)
            {
                Entry found = null;
                string text = instruction.opcode == OpCodes.Ldstr ? instruction.operand as string : null;
                if (text != null)
                {
                    foreach (Entry entry in Compared)
                    {
                        if (entry.Literal == text && entry.Type == original.DeclaringType && entry.Method == original.Name) found = entry;
                    }
                }
                if (found == null)
                {
                    yield return instruction;
                    continue;
                }
                // TableText(context, id, fallback): the literal itself is the fallback.
                CodeInstruction context = new CodeInstruction(OpCodes.Ldstr, found.Context);
                context.labels.AddRange(instruction.labels);
                context.blocks.AddRange(instruction.blocks);
                yield return context;
                yield return new CodeInstruction(OpCodes.Ldstr, found.Id);
                yield return new CodeInstruction(OpCodes.Ldstr, text);
                yield return new CodeInstruction(OpCodes.Call, tableText);
            }
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ComparedLiteral", original, exception);
        }
    }

    /// <summary>
    /// An object brought to life stops being a thing: the game gives it the gender
    /// "nonspecific" when its pronoun is "it". In French the pronoun of a thing is « il », like
    /// that of a man, so the game's test fails and the creature would keep the pronouns of a
    /// thing (« le » after a preposition). The gender is recognised here by its name: the
    /// two genders that say "it" in English.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchAnimatedGenderPatch
    {
        private static readonly string[] GendersOfThings = { "neuter", "neuterperson" };

        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(AnimateObject), "Animate", new[] { typeof(GameObject), typeof(GameObject), typeof(GameObject) });
            if (method != null) yield return method;
        }

        public static void Postfix(GameObject __0)
        {
            if (!FrenchRoutes.Active || __0 == null) return;
            Gender gender = __0.GetGender();
            if (gender != null && Array.IndexOf(GendersOfThings, gender.Name) >= 0) __0.SetGender("nonspecific");
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("AnimatedGender", original, exception);
        }
    }

    /// <summary>The cult of the player, which the same village names "Cult of " and the name.</summary>
    [HarmonyPatch]
    public static class FrenchCodaCultPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(VillageCoda), "GenerateSultanEntity", new[] { typeof(GameObject) });
            if (method != null) yield return method;
        }

        public static void Postfix()
        {
            if (!FrenchRoutes.Active) return;
            Faction cult = Factions.GetIfExists("PlayerCult");
            if (cult != null) cult.DisplayName = FrenchRoutes.Translate("Statue", cult.DisplayName);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("CodaCult", original, exception);
        }
    }

    /// <summary>
    /// The chronicle of the player: many sentences are written in the code ("You journeyed
    /// to Red Rock."). The text is saved with the game, so that an entry written before
    /// this patch stays as it is.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchJournalPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(JournalAPI).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (method.Name == "AddAccomplishment" && parameters.Length > 0 && parameters[0].ParameterType == typeof(string)) yield return method;
            }
        }

        public static void Prefix(ref string __0)
        {
            __0 = FrenchRoutes.Translate("Journal", __0);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Journal", original, exception);
        }
    }

    /// <summary>
    /// What a mural and a gospel say of a deed of the player, which JournalAPI.AddAccomplishment
    /// receives with the entry of the chronicle ("=name= trekked to the frozen sauna at Bethesda
    /// Susa…"). They go through the rules of the same route. The game expands their tokens
    /// afterwards (=name=, &lt;spice…&gt;): a rule keeps them as they are.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchJournalMuralPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(JournalAPI).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (method.Name != "AddAccomplishment") continue;
                ParameterInfo[] parameters = method.GetParameters();
                if (Array.Exists(parameters, p => p.Name == "muralText" && p.ParameterType == typeof(string))
                    && Array.Exists(parameters, p => p.Name == "gospelText" && p.ParameterType == typeof(string))) yield return method;
            }
        }

        public static void Prefix(ref string muralText, ref string gospelText)
        {
            muralText = FrenchRoutes.Translate("Journal", muralText);
            gospelText = FrenchRoutes.Translate("Journal", gospelText);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("JournalMural", original, exception);
        }
    }

    /// <summary>
    /// What killed the player ("You were bitten to death by un babouin."). GameObject.Die
    /// sends it to KilledPlayerEvent, which may change it, then shows it in a popup, writes
    /// it in the chronicle and keeps it for the summary of the game: it goes through the
    /// rules once, before all three.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchDeathReasonPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(typeof(KilledPlayerEvent)))
            {
                ParameterInfo reason = Array.Find(method.GetParameters(), p => p.Name == "Reason");
                if (method.Name == "Send" && reason != null && reason.ParameterType.IsByRef) yield return method;
            }
        }

        public static void Postfix(ref string Reason)
        {
            Reason = FrenchRoutes.Translate("Journal", Reason);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("DeathReason", original, exception);
        }
    }

    /// <summary>
    /// The names of the tabs of the journal. The game uses the English ones as identifiers,
    /// and asks JournalScreen.GetTabDisplayName for the one that it displays.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchJournalTabPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("XRL.UI.JournalScreen");
            MethodInfo method = type == null ? null : AccessTools.Method(type, "GetTabDisplayName", new[] { typeof(string) });
            if (method != null) yield return method;
        }

        public static void Postfix(ref string __result)
        {
            __result = FrenchRoutes.TranslateWord("journal-tab", __result);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("JournalTab", original, exception);
        }
    }

    /// <summary>
    /// The quest of Pax Klanq, which SpreadPax writes in the code. The game recognizes a
    /// step by its Target ("Place:Red Rock"), so that the name and the text are free.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchQuestPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo steps = AccessTools.Method(typeof(SpreadPax), "Init", Type.EmptyTypes);
            if (steps != null) yield return steps;
            MethodInfo start = AccessTools.Method(typeof(XRLGame), "StartQuest", new[] { typeof(Quest), typeof(string), typeof(string), typeof(string) });
            if (start != null) yield return start;
        }

        public static void Prefix(object[] __args)
        {
            Quest quest = __args.Length == 0 ? null : __args[0] as Quest;
            if (quest == null || !(quest.System is SpreadPax)) return;
            quest.Name = FrenchRoutes.Translate("Quest", quest.Name);
            quest.Accomplishment = FrenchRoutes.Translate("Quest", quest.Accomplishment);
            quest.Hagiograph = FrenchRoutes.Translate("Quest", quest.Hagiograph);
        }

        // The name has the capitals of an English title ("Spread Klanq onto Une Hache"):
        // a rule reads both lines, and takes the thing from the text.
        public static void Postfix(object __instance)
        {
            SpreadPax quest = __instance as SpreadPax;
            if (quest == null || quest.Steps == null || !FrenchRoutes.Active) return;
            foreach (PaxQuestStep step in quest.Steps)
            {
                string text = step.Text;
                if (step.Target.StartsWith("Faction:", StringComparison.Ordinal))
                {
                    Faction faction = Factions.GetIfExists(step.Target.Substring("Faction:".Length));
                    if (faction != null) text = text.Replace(faction.DisplayName, faction.GetFormattedName());
                }
                string[] lines = FrenchRoutes.Translate("Quest", step.Name + "\n" + text).Split('\n');
                if (lines.Length != 2 || lines[1] == text) continue;
                step.Name = lines[0];
                step.Text = lines[1];
            }
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Quest", original, exception);
        }
    }

    /// <summary>
    /// The inquiry of Bey Lah: the sentences come from the conversation table, and the game
    /// puts the English name of a cause in them ("Signs of trade", "violence and craft").
    /// The same words select the outcome and the reward, so only the sentence is changed.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchInquiryPatch
    {
        private const string Map = "inquiry";
        private static readonly MethodInfo Circumstance = AccessTools.PropertyGetter(typeof(IKithAndKinPart), "CircumstanceInfluence");
        private static readonly MethodInfo Motive = AccessTools.PropertyGetter(typeof(IKithAndKinPart), "MotiveInfluence");

        public static IEnumerable<MethodBase> TargetMethods()
        {
            if (Circumstance == null || Motive == null) yield break;
            foreach (Type part in new[] { typeof(KithAndKinMotive), typeof(KithAndKinAccusation), typeof(KithAndKinFinale) })
            {
                MethodInfo method = AccessTools.DeclaredMethod(part, "HandleEvent", new[] { typeof(PrepareTextEvent) });
                if (method != null) yield return method;
            }
        }

        // KithAndKinMotive writes the word in the text itself: the French goes there first.
        public static void Prefix(IKithAndKinPart __instance, PrepareTextEvent __0)
        {
            if (FrenchRoutes.Active && __instance is KithAndKinMotive)
                __0.Text.Replace("=circumstance.influence=", Cause(Circumstance, __instance));
        }

        // The two others give the words as arguments, which may be given again.
        public static void Postfix(IKithAndKinPart __instance, PrepareTextEvent __0)
        {
            if (!FrenchRoutes.Active || __instance is KithAndKinMotive) return;
            string circumstance = Cause(Circumstance, __instance), motive = Cause(Motive, __instance);
            __0.Replace.SetArgument("allInfluence", circumstance == motive ? motive : circumstance + " et de " + motive);
            __0.Replace.SetArgument("motiveInfluence", motive);
        }

        private static string Cause(MethodInfo getter, IKithAndKinPart part)
        {
            return FrenchRoutes.TranslateWord(Map, (string)getter.Invoke(part, null));
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Inquiry", original, exception);
        }
    }

    /// <summary>
    /// After the inquiry of Bey Lah, HindrenQuestOutcome names Eskhind "Hindriarch Esk" and
    /// gives the culprit the title "Hindren Pariah". Both are saved with the creature.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchInquiryOutcomePatch
    {
        private const string Map = "inquiry";

        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo leader = AccessTools.Method(typeof(HindrenQuestOutcome), "KehIsReplacedByEskhind", Type.EmptyTypes);
            if (leader != null) yield return leader;
            MethodInfo exile = AccessTools.Method(typeof(HindrenQuestOutcome), "Exile", new[] { typeof(GameObject), typeof(GlobalLocation) });
            if (exile != null) yield return exile;
        }

        public static void Postfix(object[] __args)
        {
            if (!FrenchRoutes.Active) return;
            if (__args.Length == 0)
            {
                Zone zone = KithAndKinGameState.Instance == null ? null : KithAndKinGameState.Instance.getBeyLahZone();
                GameObject leader = zone == null ? null : zone.FindObject("Eskhind");
                if (leader != null) leader.DisplayName = FrenchRoutes.TranslateWord(Map, "Hindriarch Esk");
                return;
            }
            SocialRoles roles = ((GameObject)__args[0]).GetPart<SocialRoles>();
            if (roles != null && roles.Roles != null)
                roles.Roles = roles.Roles.Replace("Hindren Pariah", FrenchRoutes.TranslateWord(Map, "Hindren Pariah"));
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("InquiryOutcome", original, exception);
        }
    }

    /// <summary>
    /// The cherubim, whose spawners write the name, the description and the powers in the
    /// code (<see cref="FrenchCherubs"/>). All are saved with the creature.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchCherubPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type spawner in new[] { typeof(CherubimSpawner), typeof(HexacherubimSpawner) })
            {
                MethodInfo spawn = AccessTools.Method(spawner, "HandleEvent", new[] { typeof(BeforeObjectCreatedEvent) });
                if (spawn != null) yield return spawn;
            }
        }

        public static void Postfix(IPart __instance, BeforeObjectCreatedEvent __0)
        {
            GameObject cherub = __0.ReplacementObject;
            if (cherub == null || cherub.Render == null || !FrenchRoutes.Active) return;
            string name = FrenchCherubs.Name(cherub.Render.DisplayName, word => FrenchRoutes.TranslateWord("cherub-caste", word));
            // The game puts "hexacherub" in place of the English "cherub".
            if (__instance is HexacherubimSpawner && name.StartsWith("chérubin", StringComparison.Ordinal)) name = "hexa" + name;
            cherub.Render.DisplayName = name;
            foreach (RulesDescription rules in cherub.GetPartsDescendedFrom<RulesDescription>())
            {
                if (rules.Text == null) continue;
                string[] lines = rules.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++) lines[i] = FrenchRoutes.TranslateWord("cherub-power", lines[i]);
                rules.Text = string.Join("\n", lines);
            }
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("Cherub", original, exception);
        }
    }

    /// <summary>
    /// The description of a cherub. The game's method takes the first word of the name for
    /// the creature, and fails on a name of one word.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchCherubDescriptionPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo replace = AccessTools.Method(typeof(CherubimSpawner), "ReplaceDescription", new[] { typeof(GameObject), typeof(string), typeof(string) });
            if (replace != null) yield return replace;
        }

        public static bool Prefix(GameObject __0, string __1)
        {
            string template = FrenchRoutes.TranslateWord("cherub-text", __1);
            string skin = __0.GetxTag("TextFragments", "Skin");
            if (template == __1 || string.IsNullOrEmpty(skin)) return true;
            string kind = __0.HasTag("AlternateCreatureType")
                ? FrenchRoutes.TranslateWord("cherub-kind", __0.GetTag("AlternateCreatureType"))
                : FrenchCherubs.Kind(__0.Render.DisplayName);
            __0.GetPart<Description>()._Short = FrenchCherubs.Describe(template, skin, kind,
                __0.GetxTag("TextFragments", "PoeticFeatures"), FrenchGrammarData.Lexicon);
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("CherubDescription", original, exception);
        }
    }

    /// <summary>
    /// The kind of a creature that is an animated object. GameObject.GetCreatureType writes
    /// "animated" before its name, out of reach of the name builder, and the title of a
    /// hero quotes the result: "animated porte" becomes "porte animée"
    /// (FrenchNames.WithEnglishPrefix).
    /// </summary>
    [HarmonyPatch]
    public static class FrenchCreatureTypePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo kind = AccessTools.Method(typeof(GameObject), "GetCreatureType", new[] { typeof(bool), typeof(bool) });
            if (kind != null) yield return kind;
        }

        public static void Postfix(ref string __result, bool __0)
        {
            if (!FrenchRoutes.Active) return;
            string french = FrenchNames.WithEnglishPrefix(__result, "animated", FrenchGrammarData.Lexicon);
            if (french != __result) __result = __0 ? FrenchTitles.TitleCase(french, FrenchGrammarData.Lexicon) : french;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("CreatureType", original, exception);
        }
    }

    /// <summary>
    /// The golem that the village of the end of the game keeps: VillageCoda names it
    /// "mechanical" and the name of a creature, "mechanical babouin".
    /// </summary>
    [HarmonyPatch]
    public static class FrenchMechanicalGolemPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type coda = AccessTools.TypeByName("XRL.World.ZoneBuilders.VillageCoda");
            MethodInfo golem = coda == null ? null : AccessTools.Method(coda, "GenerateMechanicalGolem", Type.EmptyTypes);
            if (golem != null) yield return golem;
        }

        public static void Postfix(GameObject __result)
        {
            if (!FrenchRoutes.Active || __result == null || __result.Render == null) return;
            __result.Render.DisplayName = FrenchNames.WithEnglishPrefix(__result.Render.DisplayName, "mechanical", FrenchGrammarData.Lexicon);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("MechanicalGolem", original, exception);
        }
    }

    /// <summary>
    /// What the place of a village quest lies along: WorldInfo names it "road" or "river"
    /// in the code, and the step of the quest quotes it (=path=). Map "path-type".
    /// </summary>
    [HarmonyPatch]
    public static class FrenchPathTypePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type world = AccessTools.TypeByName("XRL.World.WorldBuilders.WorldInfo");
            if (world == null) yield break;
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(world))
            {
                if (method.Name == "FindLocationAlongPathFromLandmark") yield return method;
            }
        }

        public static void Postfix(ref string pathType)
        {
            if (FrenchRoutes.Active) pathType = FrenchRoutes.TranslateWord("path-type", pathType);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("PathType", original, exception);
        }
    }

    /// <summary>
    /// What the Barathrumites are called in the epilogue. EndGame.EvaluateSpecific writes
    /// the name in the code, after the ending that the player reached. Map
    /// "epilogue-faction"; the article comes from the name, as for any faction.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchEpilogueFactionPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo evaluate = AccessTools.Method(typeof(EndGame), "EvaluateSpecific", Type.EmptyTypes);
            if (evaluate != null) yield return evaluate;
        }

        public static void Postfix()
        {
            if (!FrenchRoutes.Active) return;
            Faction faction = Factions.Get("Barathrumites");
            if (faction != null) faction.DisplayName = FrenchRoutes.TranslateWord("epilogue-faction", faction.DisplayName);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("EpilogueFaction", original, exception);
        }
    }

    /// <summary>
    /// What made a temporary copy of a creature. TemporalFugue.CreateFugueCopyOf quotes it
    /// in the description of a copy of the player ("one of your space inverter clones"); the
    /// mutation reads its own name in the string table, SwapOnHit writes "space inverter"
    /// in the code. Map "fugue-context". No code compares the texts of that map.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchFugueContextPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            Type fugue = AccessTools.TypeByName("XRL.World.Parts.Mutation.TemporalFugue");
            if (fugue == null) yield break;
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(fugue))
            {
                if (method.Name == "CreateFugueCopyOf" && Array.Exists(method.GetParameters(), p => p.Name == "Context" && p.ParameterType == typeof(string)))
                    yield return method;
            }
        }

        public static void Prefix(ref string Context)
        {
            if (FrenchRoutes.Active) Context = FrenchRoutes.TranslateWord("fugue-context", Context);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("FugueContext", original, exception);
        }
    }

    /// <summary>
    /// The picture of a recipe. CookingRecipe.GenerateRecipeTile looks in the name of the
    /// recipe for the English word of a dish ("bread", "stew"…) and draws a picture at
    /// random when it finds none, which is every time for a French name. The French word of
    /// the same dish counts as well: map "recipe-tile", kept equal to the dishes of
    /// cooking.recipeNames.foods by tests/test_recipe_tiles.py.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchRecipeTilePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo like = AccessTools.Method(typeof(XRL.World.Skills.Cooking.CookingRecipe), "RecipeNameIsLike", new[] { typeof(string), typeof(string) });
            if (like != null) yield return like;
        }

        public static void Postfix(ref bool __result, string __0, string __1)
        {
            if (__result || __0 == null || __1 == null || !FrenchRoutes.Active) return;
            string french = FrenchRoutes.TranslateWord("recipe-tile", __1);
            if (french != __1) __result = __0.ToLowerInvariant().Contains(french);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("RecipeTile", original, exception);
        }
    }

    /// <summary>
    /// The village that turns to anarchy. NewGovernment.Generate names its governor "the
    /// people" in the code, where the other governments read the string table; a later
    /// chronicle of the village may quote it. The table has the same text for direct
    /// democracy ("HistoricEvent NewGovernment governor").
    /// </summary>
    [HarmonyPatch]
    public static class FrenchNewGovernmentPatch
    {
        private const string Governor = "governor";
        private const string English = "the people";

        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo generate = AccessTools.Method(typeof(NewGovernment), "Generate", Type.EmptyTypes);
            if (generate != null) yield return generate;
        }

        public static void Postfix(NewGovernment __instance)
        {
            if (!FrenchRoutes.Active || __instance.GetEntityProperty(Governor) != English) return;
            __instance.SetEntityProperty(Governor, Strings._S("HistoricEvent NewGovernment governor", English));
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("NewGovernment", original, exception);
        }
    }

    /// <summary>
    /// Grammar.MakeTheList, "the a, the b, the c": the features of a golem. French lists
    /// them without an article, as the description of a cherub does. The features that the
    /// game's code holds for a body that has none are in the map "golem-feature".
    /// </summary>
    [HarmonyPatch]
    public static class FrenchTheListPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo list = AccessTools.Method(typeof(Grammar), "MakeTheList", new[] { typeof(IReadOnlyList<string>), typeof(bool) });
            if (list != null) yield return list;
        }

        public static bool Prefix(IReadOnlyList<string> __0, bool __1, ref string __result)
        {
            if (!FrenchRoutes.Active || __0 == null) return true;
            string[] items = new string[__0.Count];
            for (int i = 0; i < items.Length; i++) items[i] = FrenchRoutes.TranslateWord("golem-feature", __0[i]);
            __result = FrenchGrammar.BareList(items, __1);
            return false;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("TheList", original, exception);
        }
    }

    /// <summary>
    /// The creature and the object that the description of a golem names. Those that the
    /// player chose are kept with their French article. For the others the game draws a
    /// blueprint and writes "a" or "an" before its name: they are drawn here first, and
    /// written with the article that the name takes (<see cref="FrenchGolems"/>).
    /// </summary>
    [HarmonyPatch]
    public static class FrenchGolemDescriptionPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo process = AccessTools.Method(typeof(GolemQuestSelection), "ProcessDescription", new[] { typeof(GameObject), typeof(GameObject) });
            if (process != null) yield return process;
        }

        public static void Prefix(GameObject __0, GameObject __1)
        {
            if (!FrenchRoutes.Active || __0 == null) return;
            Description description = __0.GetPart<Description>();
            if (description == null || string.IsNullOrEmpty(description._Short)) return;
            GameObject source = __1 ?? __0;
            string text = description._Short;
            if (source.GetStringProperty("AtzmusSourceDisplayName").IsNullOrEmpty())
                text = Fill(text, "atzmus.creature", EncountersAPI.GetACreatureBlueprintModel());
            if (source.GetStringProperty("HamsaDisplayName").IsNullOrEmpty())
                text = Fill(text, "hamsa", EncountersAPI.GetAnItemBlueprintModel());
            description._Short = text;
        }

        private static string Fill(string text, string token, GameObjectBlueprint model)
        {
            return model == null ? text : FrenchGolems.Fill(text, token, model.DisplayName(), model.HasProperName(), FrenchGrammarData.Lexicon);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("GolemDescription", original, exception);
        }
    }

    /// <summary>
    /// Places that the game recognizes by their displayed name. ZoneManager.SetActiveZone
    /// writes a journal entry the first time that the player enters a zone whose name holds
    /// "Asphalt Mines", and SpreadPax.Check completes a step of the quest of Pax Klanq in the
    /// same way: with a French name, neither ever happens.
    ///
    /// Both read the name from WorldFactory.ZoneDisplayName. While one of them runs, the name
    /// is followed by the English of the places it holds (map "zone-name" of ROUTES/maps.tsv).
    /// The other callers, which display the name, get it unchanged.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchZoneSearchPatch
    {
        // How many searches are running on this thread: a zone may be entered from another.
        [ThreadStatic]
        private static int depth;

        public static bool Searching { get { return depth > 0; } }

        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo enter = AccessTools.Method(typeof(ZoneManager), "SetActiveZone", new[] { typeof(Zone) });
            if (enter != null) yield return enter;
            MethodInfo quest = AccessTools.Method(typeof(SpreadPax), "Check", Type.EmptyTypes);
            if (quest != null) yield return quest;
        }

        public static void Prefix()
        {
            depth++;
        }

        // A finalizer runs even when the method throws.
        public static void Finalizer()
        {
            if (depth > 0) depth--;
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ZoneSearch", original, exception);
        }
    }

    [HarmonyPatch]
    public static class FrenchZoneNamePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = AccessTools.Method(typeof(WorldFactory), "ZoneDisplayName", new[] { typeof(string) });
            if (method != null) yield return method;
        }

        public static void Postfix(ref string __result)
        {
            if (FrenchZoneSearchPatch.Searching) __result = FrenchRoutes.AppendEnglish("zone-name", __result);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("ZoneName", original, exception);
        }
    }
}
