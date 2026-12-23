using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using UnityEngine;
using XRL;
using XRL.Language;
using XRL.UI;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// A key to read the English of the texts that are on screen, without leaving the game.
    ///
    /// The player presses the key of the command "CmdQudFRCompare" (F7 by default,
    /// Commands.fr.xml). A list opens over the screen: each text that was on screen, the
    /// front window first, with its English under it. Enter shows one text in full, with
    /// the table it comes from; Escape closes the list and the screen is as it was.
    ///
    /// The English is not asked from the game, which cannot change language while it runs.
    /// It is read once per session from the English tables that the game ships
    /// (Base/ExampleLanguage), paired with the French tables of the mod (FrenchSources.cs),
    /// and from the last sentences that a route rule rewrote. A text that the code
    /// assembled or that the world generated has no English: the list says so.
    ///
    /// Nothing is written to the game or to the save. The texts are read by the
    /// translation report (TranslationReport.fr.cs), whose first error stops both.
    /// </summary>
    public static class FrenchTranslationCompare
    {
        private const string StringContext = FrenchTranslationReport.StringContext;
        private const string EnglishFolder = "ExampleLanguage";
        private const string FrenchSuffix = ".fr.xml";
        private const string EnglishSuffix = ".example.xml";

        private const int MaxListed = 60;
        private const int MaxLineLength = 150;
        private const int MaxSources = 3;
        private const int ListWidth = 74;

        private sealed class Line
        {
            public string French, Window;
            public List<FrenchSourceMatch> Sources;
        }

        private static readonly object Sync = new object();
        private static FrenchSourceIndex index;
        private static string indexProblem;

        /// <summary>
        /// Shows the texts with their English. Called on the thread of the interface, with
        /// the texts already read: the list that opens would otherwise be read too.
        /// </summary>
        internal static async void Open(List<FrenchTranslationReport.ScreenText> texts, List<string[]> routes)
        {
            FrenchTranslationReport.Busy = true;
            try
            {
                // Unity and the game answer on this thread only: the two folders are asked here.
                string grammar = FrenchGrammarData.FindDataDirectory("GRAMMAR");
                string frenchFolder = grammar == null ? null : Path.GetDirectoryName(grammar);
                string englishFolder = DataManager.FilePath(EnglishFolder);

                List<Line> lines = await Task.Run(() => Lines(texts, routes, frenchFolder, englishFolder));
                if (lines.Count == 0)
                {
                    await Quote(() => Popup.ShowAsync(Say("No text on screen."), CopyScrap: false, Capitalize: false, LogMessage: false));
                    return;
                }

                List<string> options = new List<string>(lines.Count);
                foreach (Line line in lines) options.Add(Option(line));
                string intro = Say("Texts on screen, the front window first:") + " " + lines.Count
                    + "\n" + Say("Enter shows a text in full, Escape closes.")
                    + (indexProblem == null ? "" : "\n{{R|" + Safe(indexProblem) + "}}");

                for (int choice = 0; ;)
                {
                    int selected = choice;
                    choice = await Quote(() => Popup.PickOptionAsync(
                        Title: Say("Compare with the English"), Intro: intro, Options: options,
                        MaxWidth: ListWidth, DefaultSelected: selected, RespectOptionNewlines: true, AllowEscape: true));
                    if (choice < 0 || choice >= lines.Count) break;
                    Line line = lines[choice];
                    await Quote(() => Popup.ShowAsync(Detail(line), CopyScrap: false, Capitalize: false, LogMessage: false));
                }
            }
            catch (Exception error)
            {
                FrenchTranslationReport.Stop(error);
            }
            finally
            {
                FrenchTranslationReport.Busy = false;
            }
        }

        /// <summary>
        /// Opens a window whose text quotes the game: the rules of the mod leave it alone.
        /// The game reads the text of a popup before its first pause, so the mark is set
        /// for that long only.
        /// </summary>
        private static Task<T> Quote<T>(Func<Task<T>> show)
        {
            FrenchRoutes.Verbatim = true;
            try
            {
                return show();
            }
            finally
            {
                FrenchRoutes.Verbatim = false;
            }
        }

        private static Task Quote(Func<Task> show)
        {
            return Quote(async () =>
            {
                await show();
                return true;
            });
        }

        /// <summary>The texts to list, each with its sources. Runs off the thread of the interface.</summary>
        private static List<Line> Lines(List<FrenchTranslationReport.ScreenText> texts, List<string[]> routes, string frenchFolder, string englishFolder)
        {
            FrenchSourceIndex tables = Index(frenchFolder, englishFolder);
            FrenchSourceIndex rewritten = new FrenchSourceIndex();
            foreach (string[] route in routes) rewritten.Add(route[0], route[2], route[1]);

            // The front window first; inside a window, the order of the report: top to
            // bottom, left to right.
            List<FrenchTranslationReport.ScreenText> ordered = new List<FrenchTranslationReport.ScreenText>(texts);
            Dictionary<FrenchTranslationReport.ScreenText, int> place = new Dictionary<FrenchTranslationReport.ScreenText, int>();
            for (int i = 0; i < texts.Count; i++) place[texts[i]] = i;
            ordered.Sort((a, b) => a.Front != b.Front ? b.Front.CompareTo(a.Front) : place[a].CompareTo(place[b]));

            List<Line> lines = new List<Line>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FrenchTranslationReport.ScreenText text in ordered)
            {
                string french = FrenchSourceIndex.Plain(text.Text);
                if (Letters(french) < 2 || !seen.Add(french)) continue;
                List<FrenchSourceMatch> sources = rewritten.Find(text.Text, MaxSources);
                if (sources.Count == 0) sources = tables.Find(text.Text, MaxSources);
                lines.Add(new Line { French = french, Window = Window(text.Path), Sources = sources });
                if (lines.Count >= MaxListed) break;
            }
            return lines;
        }

        /// <summary>
        /// Every pair of the French tables of the mod and of the English tables of the
        /// game. Read once: the tables do not change while the game runs. A table that
        /// cannot be read is named in the list and leaves the others usable.
        /// </summary>
        private static FrenchSourceIndex Index(string frenchFolder, string englishFolder)
        {
            lock (Sync)
            {
                if (index != null) return index;
                FrenchSourceIndex built = new FrenchSourceIndex();
                try
                {
                    if (frenchFolder == null || !Directory.Exists(frenchFolder))
                        throw new DirectoryNotFoundException(Say("The French tables of the mod were not found."));
                    if (englishFolder == null || !Directory.Exists(englishFolder))
                        indexProblem = Say("The English tables of the game were not found:") + " " + englishFolder;
                    string[] files = Directory.GetFiles(frenchFolder, "*" + FrenchSuffix);
                    Array.Sort(files, StringComparer.Ordinal);
                    foreach (string file in files)
                    {
                        string name = Path.GetFileName(file);
                        string table = name.Substring(0, name.Length - FrenchSuffix.Length);
                        try
                        {
                            string english = englishFolder == null ? null : Path.Combine(englishFolder, table + EnglishSuffix);
                            XmlElement englishRoot = english != null && File.Exists(english) ? Read(english) : null;
                            built.AddTables(table, englishRoot, Read(file));
                        }
                        catch (Exception error)
                        {
                            indexProblem = name + ": " + error.Message;
                        }
                    }
                }
                catch (Exception error)
                {
                    indexProblem = error.Message;
                }
                Debug.Log(FrenchTranslationReport.LogPrefix + "compare: " + built.Count + " pairs of French and English read"
                    + (indexProblem == null ? "." : "; " + indexProblem));
                return index = built;
            }
        }

        private static XmlElement Read(string path)
        {
            XmlDocument document = new XmlDocument();
            document.Load(path);
            return document.DocumentElement;
        }

        /// <summary>One line of the list: the French, and under it the English or its absence.</summary>
        private static string Option(Line line)
        {
            string english = line.Sources.Count == 0
                ? "{{K|" + Say("no English found") + "}}"
                : "{{c|" + Safe(Short(FrenchSourceIndex.Plain(line.Sources[0].English))) + "}}"
                    + (line.Sources[0].How == FrenchSourceIndex.Whole ? "" : " {{K|(" + How(line.Sources[0].How) + ")}}");
            return "{{y|" + Safe(Short(line.French)) + "}}\n" + english;
        }

        /// <summary>One text in full: the French of the screen, then each source with its table.</summary>
        private static string Detail(Line line)
        {
            StringBuilder text = new StringBuilder();
            text.Append("{{W|").Append(Say("French")).Append("}} {{K|").Append(Safe(line.Window)).Append("}}\n")
                .Append(Safe(line.French)).Append("\n\n");
            if (line.Sources.Count == 0)
            {
                text.Append("{{W|").Append(Say("English")).Append("}}\n{{K|").Append(Say("no English found")).Append("}}\n\n")
                    .Append(Say("The code assembled this text, or the world generated it."));
                return text.ToString();
            }
            foreach (FrenchSourceMatch source in line.Sources)
            {
                text.Append("{{W|").Append(Say("English")).Append("}} {{K|").Append(Safe(source.Table))
                    .Append(", ").Append(How(source.How)).Append("}}\n")
                    .Append("{{c|").Append(Safe(FrenchSourceIndex.Plain(source.English))).Append("}}\n");
                if (source.How != FrenchSourceIndex.Whole)
                    text.Append("{{K|").Append(Say("In the table:")).Append(' ').Append(Safe(FrenchSourceIndex.Plain(source.French))).Append("}}\n");
                text.Append('\n');
            }
            return text.ToString().TrimEnd('\n');
        }

        private static string How(string how)
        {
            if (how == FrenchSourceIndex.Whole) return Say("whole text");
            if (how == FrenchSourceIndex.Contained) return Say("part of the text");
            if (how == FrenchSourceIndex.Template) return Say("text with tokens");
            return Say("a label of the line");
        }

        private static string Say(string english)
        {
            return Strings._S(StringContext, english);
        }

        /// <summary>The window of a text: the name after "UI Manager", where every window of the game hangs.</summary>
        private static string Window(string path)
        {
            string[] names = path.Split('/');
            return names.Length > 1 && names[0] == "UI Manager" ? names[1] : names[0];
        }

        private static string Short(string text)
        {
            return text.Length <= MaxLineLength ? text : text.Substring(0, MaxLineLength) + "…";
        }

        /// <summary>A quoted text for a popup: the game reads &amp; and ^ as the start of a colour.</summary>
        private static string Safe(string text)
        {
            return (text ?? "").Replace("&", "&&").Replace("^", "^^").Replace("{{", "{ {").Replace("}}", "} }");
        }

        private static int Letters(string text)
        {
            int count = 0;
            foreach (char letter in text)
                if (char.IsLetter(letter)) count++;
            return count;
        }
    }
}
