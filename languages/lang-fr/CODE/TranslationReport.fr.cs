using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;
using XRL;
using XRL.Language;
using XRL.Messages;
using XRL.UI;
using XRL.World;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// A key to report a translation without leaving the game.
    ///
    /// The player sees a text that reads wrong, on any screen, and presses the key of the
    /// command "CmdQudFRReport" (F8 by default, Commands.fr.xml). The mod writes to
    /// Player.log every text that is on screen at that moment, with the place of each in
    /// the scene, the zone, the last lines of the message log and the last sentences that a
    /// route rule rewrote. It then asks for one line that says what is wrong, in a prompt
    /// at the top of the screen: the text in question is most often in the middle, where
    /// the game centres its popups.
    /// "CmdQudFRReportQuick" (Shift+F8) writes the same report and asks nothing.
    ///
    /// Nothing is written to the game or to the save: the screen is read, the log is written.
    /// The scene is only read when a key is pressed. The first error stops the feature for
    /// the session and leaves the rest of the mod alone.
    ///
    /// A report is a block of lines, each starting with "[QudFR] Report N ", then a kind:
    ///
    ///   begin  time=... command=...
    ///   zone   zone id TAB displayed name
    ///   text   path in the scene TAB the text, with the markup of the game
    ///   tmp    the same for a text that no UITextSkin holds, with the markup of TextMeshPro
    ///   log    a line of the message log, oldest first
    ///   route  [route] rule TAB what the game wrote TAB what the rule made of it
    ///   shot   the picture of the screen, when it could be asked for
    ///   end    texts=...
    ///   note   what the player wrote (a line of its own, written later)
    ///
    /// Line breaks, tabulations and backslashes of a text are escaped (\n, \t, \\).
    ///
    /// The game hides a window by disabling its canvas and leaves its objects active
    /// (Qud.UI.WindowBase.Hide), so a text is kept only when no canvas above it is disabled.
    /// TextMeshPro and the canvas are reached by reflection: the mod then compiles against
    /// the game assemblies alone.
    /// </summary>
    public static class FrenchTranslationReport
    {
        public const string Command = "CmdQudFRReport";
        public const string QuickCommand = "CmdQudFRReportQuick";
        public const string LogPrefix = FrenchGrammarData.LogPrefix + "Report ";
        public const string StringContext = "QudFR Translation Report";
        private const string WindowsRoot = "UI Manager/";

        private const int MaxTexts = 600;
        private const int MaxLogLines = 15;
        private const int MaxRoutes = 30;
        private const int MaxNoteLength = 300;
        private const float MinSecondsBetweenReports = 0.5f;
        private const int MillisecondsBeforeNote = 150;

        /// <summary>Share of the height of the screen that is left free above the prompt.</summary>
        private const float NoteTopMargin = 0.04f;

        private sealed class RouteEntry
        {
            public string Route, Rule, Text, Result;
        }

        private sealed class ScreenText
        {
            public string Kind, Path, Text;
            public float X, Y;
        }

        private static readonly object Sync = new object();
        private static readonly Queue<RouteEntry> Routes = new Queue<RouteEntry>();
        private static int count;
        private static float lastTime = -10f;
        private static bool busy;
        private static bool broken;
        private static bool placeNote;
        private static bool typesResolved;
        private static Type textType;
        private static PropertyInfo textProperty;
        private static Type canvasType;

        /// <summary>
        /// Keeps a sentence that a route rule rewrote, for the next report. Called for every
        /// such sentence, from the thread of the game: it must stay cheap and never throw.
        /// </summary>
        public static void Remember(string route, string rule, string text, string result)
        {
            lock (Sync)
            {
                if (Routes.Count >= MaxRoutes) Routes.Dequeue();
                Routes.Enqueue(new RouteEntry { Route = route, Rule = rule, Text = text, Result = result });
            }
        }

        /// <summary>Reads the two commands. Called once per frame, on the thread of the interface.</summary>
        public static void Poll()
        {
            if (broken || busy) return;
            try
            {
                // 1 is a key that went down in this frame, 2 a key held down that repeats.
                bool quick = ControlManager.isCommandDownValue(QuickCommand) == 1;
                if (!quick && ControlManager.isCommandDownValue(Command) != 1) return;
                float now = Time.unscaledTime;
                if (now - lastTime < MinSecondsBetweenReports) return;
                lastTime = now;
                int number = Write(quick ? QuickCommand : Command);
                if (!quick) AskNote(number);
            }
            catch (Exception error)
            {
                Stop(error);
            }
        }

        private static void Stop(Exception error)
        {
            broken = true;
            busy = false;
            Debug.LogError(LogPrefix + "failed, no further report in this session: " + error);
        }

        private static int Write(string command)
        {
            int number = ++count;
            string prefix = LogPrefix + number + " ";
            StringBuilder block = new StringBuilder(4096);
            block.Append(prefix).Append("begin time=").Append(DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"))
                .Append(" command=").Append(command).Append('\n');
            AppendZone(block, prefix);

            List<ScreenText> texts = ScreenTexts();
            foreach (ScreenText text in texts)
                block.Append(prefix).Append(text.Kind).Append(' ').Append(text.Path).Append('\t').Append(Escape(text.Text)).Append('\n');

            AppendMessageLog(block, prefix);
            lock (Sync)
            {
                foreach (RouteEntry entry in Routes)
                    block.Append(prefix).Append("route [").Append(entry.Route).Append("] ").Append(entry.Rule)
                        .Append('\t').Append(Escape(entry.Text)).Append('\t').Append(Escape(entry.Result)).Append('\n');
            }

            string shot = Screenshot(number);
            if (shot != null) block.Append(prefix).Append("shot ").Append(shot).Append('\n');
            block.Append(prefix).Append("end texts=").Append(texts.Count);
            Debug.Log(block.ToString());
            Confirm(number);
            return number;
        }

        private static void AppendZone(StringBuilder block, string prefix)
        {
            try
            {
                Zone zone = The.Game == null ? null : The.ActiveZone;
                if (zone == null) return;
                block.Append(prefix).Append("zone ").Append(zone.ZoneID).Append('\t').Append(Escape(zone.DisplayName ?? "")).Append('\n');
            }
            catch (Exception)
            {
                // The thread of the game owns the zone: a report without its zone is still a report.
            }
        }

        private static void AppendMessageLog(StringBuilder block, string prefix)
        {
            try
            {
                List<string> messages = The.Game == null || The.Game.Player == null || The.Game.Player.Messages == null
                    ? null : The.Game.Player.Messages.Messages;
                if (messages == null) return;
                int end = messages.Count;
                for (int i = Math.Max(0, end - MaxLogLines); i < end && i < messages.Count; i++)
                    block.Append(prefix).Append("log ").Append(Escape(messages[i] ?? "")).Append('\n');
            }
            catch (Exception)
            {
                // The thread of the game may be adding a line: the texts of the screen hold the log too.
            }
        }

        /// <summary>The texts that are on screen, each window apart, top to bottom and left to right.</summary>
        private static List<ScreenText> ScreenTexts()
        {
            ResolveTypes();
            List<ScreenText> texts = new List<ScreenText>();
            HashSet<string> seen = new HashSet<string>();
            Dictionary<Transform, bool> shown = new Dictionary<Transform, bool>();

            UnityEngine.Object[] found = UnityEngine.Object.FindObjectsByType(
                textType ?? typeof(UITextSkin), FindObjectsSortMode.None);
            foreach (UnityEngine.Object item in found)
            {
                Behaviour component = item as Behaviour;
                if (component == null || !component.isActiveAndEnabled || !Shown(component.transform, shown)) continue;

                UITextSkin skin = component as UITextSkin ?? component.GetComponent<UITextSkin>();
                string kind = "text", text = skin == null ? null : skin.text;
                if (string.IsNullOrWhiteSpace(text) && textProperty != null && textType != null && textType.IsInstanceOfType(component))
                {
                    kind = "tmp";
                    text = textProperty.GetValue(component, null) as string;
                }
                if (string.IsNullOrWhiteSpace(text)) continue;

                string path = PathOf(component.transform);
                if (!seen.Add(path + "\t" + text)) continue;
                Vector3 position = component.transform.position;
                texts.Add(new ScreenText { Kind = kind, Path = path, Text = text, X = position.x, Y = position.y });
                if (texts.Count >= MaxTexts) break;
            }

            texts.Sort(Compare);
            return texts;
        }

        private static int Compare(ScreenText a, ScreenText b)
        {
            int byWindow = string.CompareOrdinal(Root(a.Path), Root(b.Path));
            if (byWindow != 0) return byWindow;
            if (Math.Abs(a.Y - b.Y) > 0.5f) return b.Y.CompareTo(a.Y);
            if (Math.Abs(a.X - b.X) > 0.5f) return a.X.CompareTo(b.X);
            return string.CompareOrdinal(a.Path, b.Path);
        }

        /// <summary>
        /// The window of a text: every window of the game hangs under one object, "UI Manager",
        /// so the window is the name after it.
        /// </summary>
        private static string Root(string path)
        {
            int slash = path.IndexOf('/');
            if (slash < 0) return path;
            int next = path.IndexOf('/', slash + 1);
            return path.StartsWith(WindowsRoot, StringComparison.Ordinal) && next > 0 ? path.Substring(0, next) : path.Substring(0, slash);
        }

        private static void ResolveTypes()
        {
            if (typesResolved) return;
            typesResolved = true;
            textType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro");
            textProperty = textType == null ? null : textType.GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
            canvasType = Type.GetType("UnityEngine.Canvas, UnityEngine.UIModule");
            if (textType == null || textProperty == null || canvasType == null)
                Debug.Log(LogPrefix + "types: TMP_Text " + (textType != null) + ", its text " + (textProperty != null)
                    + ", Canvas " + (canvasType != null) + ". A report may hold hidden texts, or miss some.");
        }

        /// <summary>Whether no canvas above <paramref name="transform"/> is disabled.</summary>
        private static bool Shown(Transform transform, Dictionary<Transform, bool> known)
        {
            if (transform == null || canvasType == null) return true;
            bool result;
            if (known.TryGetValue(transform, out result)) return result;
            Behaviour canvas = transform.GetComponent(canvasType) as Behaviour;
            result = (canvas == null || canvas.enabled) && Shown(transform.parent, known);
            known[transform] = result;
            return result;
        }

        private static string PathOf(Transform transform)
        {
            List<string> names = new List<string>();
            for (Transform current = transform; current != null; current = current.parent)
                names.Add(current.name.Replace("/", "_").Replace("\t", " ").Replace("\n", " "));
            names.Reverse();
            return string.Join("/", names);
        }

        /// <summary>
        /// Asks Unity for a picture of the screen, next to Player.log. The game never uses
        /// that module, so it is reached by reflection; without it a report has its texts only.
        /// </summary>
        private static string Screenshot(int number)
        {
            try
            {
                Type capture = Type.GetType("UnityEngine.ScreenCapture, UnityEngine.ScreenCaptureModule");
                MethodInfo method = capture == null ? null : capture.GetMethod("CaptureScreenshot", new[] { typeof(string) });
                if (method == null) return null;
                string folder = Path.Combine(Application.persistentDataPath, "QudFR-reports");
                Directory.CreateDirectory(folder);
                string file = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + number + ".png");
                method.Invoke(null, new object[] { file });
                return file;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Confirm(int number)
        {
            try
            {
                if (The.Game == null || The.Player == null) return;
                MessageQueue.AddPlayerMessage(Strings._S(StringContext, "Translation report saved:") + " " + number);
            }
            catch (Exception)
            {
                // The report is in the log whether the message shows or not.
            }
        }

        /// <summary>
        /// Asks what is wrong, a moment later: the picture of the screen is taken at the end
        /// of the frame of the report, before the prompt opens.
        /// </summary>
        private static async void AskNote(int number)
        {
            busy = true;
            try
            {
                await Task.Delay(MillisecondsBeforeNote);
                placeNote = true;
                string note;
                try
                {
                    note = await Popup.AskStringAsync(
                        Strings._S(StringContext, "What is wrong with this text? (Enter to skip)"), "", MaxNoteLength, 0, null, ReturnNullForEscape: true);
                }
                finally
                {
                    placeNote = false;
                }
                if (!string.IsNullOrWhiteSpace(note)) Debug.Log(LogPrefix + number + " note " + Escape(note.Trim()));
                busy = false;
            }
            catch (Exception error)
            {
                Stop(error);
            }
        }

        /// <summary>
        /// Moves the prompt of a report to the top of the screen. Called each time the game
        /// has laid a popup out, and does nothing for any other popup. The game does the
        /// same for a popup that has a location (PopupMessage.ShowPopup): it turns the
        /// centring off, then sets the corner that holds and its point on screen. The next
        /// popup that reuses the window is centred again by the game.
        /// </summary>
        public static void PlaceNote(Qud.UI.PopupMessage popup)
        {
            if (!placeNote) return;
            placeNote = false;
            try
            {
                RectTransform box = popup == null ? null : popup.popupPositionTransform;
                FieldInfo field = AccessTools.Field(typeof(Qud.UI.PopupMessage), "centringLayoutGroup");
                Behaviour centring = field == null || popup == null ? null : field.GetValue(popup) as Behaviour;
                if (box == null || centring == null) return;
                centring.enabled = false;
                box.pivot = new Vector2(0.5f, 1f);
                box.position = new Vector3(Screen.width / 2f, Screen.height * (1f - NoteTopMargin), 0f);
                popup.ClampPopupPosition();
            }
            catch (Exception error)
            {
                // The prompt then stays where the game put it.
                Debug.Log(LogPrefix + "prompt left in the middle of the screen: " + error.Message);
            }
        }

        private static string Escape(string text)
        {
            return text.Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n").Replace("\t", "\\t");
        }
    }

    /// <summary>
    /// The game reads its own polled commands in GameManager.UpdateInput, once per frame
    /// and on every screen; the commands of the translation report are read right after.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchTranslationReportPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.Method(typeof(GameManager), "UpdateInput", Type.EmptyTypes);
            if (method != null) yield return method;
        }

        public static void Postfix()
        {
            FrenchTranslationReport.Poll();
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("TranslationReport", original, exception);
        }
    }

    /// <summary>
    /// The game lays every popup out in PopupMessage.ShowPopup, and centres it unless it
    /// has a location; the prompt of a translation report is moved right after.
    /// </summary>
    [HarmonyPatch]
    public static class FrenchTranslationReportNotePatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            MethodInfo method = FrenchRoutes.DeclaredMethod(typeof(Qud.UI.PopupMessage), "ShowPopup", null);
            if (method != null) yield return method;
        }

        public static void Postfix(Qud.UI.PopupMessage __instance)
        {
            FrenchTranslationReport.PlaceNote(__instance);
        }

        public static Exception Cleanup(MethodBase original, Exception exception)
        {
            return FrenchRoutes.Report("TranslationReportNote", original, exception);
        }
    }
}
