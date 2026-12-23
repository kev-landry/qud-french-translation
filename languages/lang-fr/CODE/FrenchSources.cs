using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace LanguagesOfQudFrench
{
    /// <summary>One English source found for a French text that was read on screen.</summary>
    public sealed class FrenchSourceMatch
    {
        /// <summary>How the text was found: one of the constants of <see cref="FrenchSourceIndex"/>.</summary>
        public string How;

        /// <summary>The table the pair comes from ("Creatures", "Strings"), or the route of a rule.</summary>
        public string Table;

        public string English;

        /// <summary>The French of the table, as the table writes it.</summary>
        public string French;
    }

    /// <summary>
    /// Finds the English of a French text that is on screen.
    ///
    /// The game ships its English texts as tables that have the shape of the French ones
    /// (ExampleLanguage/*.example.xml), where every text to translate starts with a mark.
    /// <see cref="AddTables"/> walks an English table and its French table together and
    /// keeps each pair. It needs no list of tables and no list of identifiers: a French
    /// element is the English one that has the same name and the same values in the
    /// attributes that the English does not mark.
    ///
    /// <see cref="Find"/> then looks for a text of the screen, from the surest to the
    /// loosest: the whole text; a table text with tokens (=subject.T=) that can produce
    /// the whole screen text, and the table texts that the screen text contains (a
    /// description followed by lines that the code adds, the name of a thing in a
    /// sentence); a table text with tokens that can produce a part of it; the labels of
    /// a line that the code assembles ("Niveau : 4 » PV : 26/28"). Markup, case,
    /// typographic apostrophes and the kind of a space are ignored.
    ///
    /// No dependency on the game: the tests build an index from the real tables.
    /// </summary>
    public sealed class FrenchSourceIndex
    {
        /// <summary>What the English tables write before a text to translate.</summary>
        public const char Mark = '\u25B6';

        public const string Whole = "=";
        public const string Contained = "part";
        public const string Template = "template";
        public const string Label = "label";

        /// <summary>A table text shorter than this is not looked for inside a longer text.</summary>
        private const int MinContainedLength = 20;

        /// <summary>A template whose longest fixed part is shorter than this is not used.</summary>
        private const int MinTemplateLiteral = 8;

        private static readonly Regex TextMeshProTag = new Regex(
            @"</?(?:color|b|i|u|s|size|sprite|mark|noparse|font|align|line-height|voffset|cspace|indent|nobr|alpha|material|sub|sup)(?:[ =][^>]*)?>",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex MarkupBlock = new Regex(@"\{\{[^|{}]*\|([^{}]*)\}\}", RegexOptions.CultureInvariant);
        private static readonly Regex ColorCode = new Regex(@"[&^]([&^]|[a-zA-Z](?=\S))", RegexOptions.CultureInvariant);
        private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.CultureInvariant);
        private static readonly Regex Token = new Regex(@"=[^=\s]+=", RegexOptions.CultureInvariant);

        /// <summary>What separates two labels of an assembled line.</summary>
        private static readonly Regex LabelBreak = new Regex(@"\n|\s[»|]\s|\s::\s|\s{2,}", RegexOptions.CultureInvariant);

        /// <summary>The value that follows a label: a colon, numbers, units, brackets.</summary>
        private static readonly Regex LabelValue = new Regex(@"[\s:\d/+\-%#$°.,()\[\]]+$", RegexOptions.CultureInvariant);

        private sealed class Entry
        {
            public string Table, French, English, Key;
        }

        private sealed class TemplateEntry
        {
            public Entry Entry;
            public string Literal;
            public Regex Pattern, WholePattern;
            public int FixedLength;
        }

        private readonly Dictionary<string, List<Entry>> whole = new Dictionary<string, List<Entry>>(StringComparer.Ordinal);
        private readonly List<Entry> contained = new List<Entry>();
        private readonly List<TemplateEntry> templates = new List<TemplateEntry>();
        private readonly HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Number of pairs kept whose French differs from the English.</summary>
        public int Count { get; private set; }

        /// <summary>
        /// The text as the player reads it: without the markup of the game or of
        /// TextMeshPro, with straight apostrophes and single plain spaces.
        /// </summary>
        public static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = TextMeshProTag.Replace(text, "");
            for (string previous = null; previous != text;)
            {
                previous = text;
                text = MarkupBlock.Replace(text, "$1");
            }
            text = ColorCode.Replace(text, match => match.Groups[1].Value == "&" || match.Groups[1].Value == "^" ? match.Groups[1].Value : "");
            text = text.Replace('\u2019', '\'').Replace('\u00A0', ' ').Replace('\u202F', ' ');
            return Spaces.Replace(text, " ").Trim();
        }

        /// <summary>The form two texts are compared in: plain, and in capitals.</summary>
        private static string Key(string text)
        {
            return Plain(text).ToUpperInvariant();
        }

        /// <summary>
        /// Keeps one pair. A French text that is still its English (a proper name, a word
        /// the two languages share) is only found as a whole text: inside a longer text it
        /// would tell nothing.
        /// </summary>
        public void Add(string table, string french, string english)
        {
            if (string.IsNullOrWhiteSpace(french) || string.IsNullOrWhiteSpace(english)) return;
            string key = Key(french);
            if (key.Length == 0 || !known.Add(table + "\n" + key + "\n" + english)) return;

            Entry entry = new Entry { Table = table, French = french.Trim(), English = english.Trim(), Key = key };
            bool translated = key != Key(english);
            if (translated) Count++;
            if (Token.IsMatch(key))
            {
                if (translated) AddTemplate(entry);
                return;
            }
            List<Entry> same;
            if (!whole.TryGetValue(key, out same)) whole[key] = same = new List<Entry>();
            // A translated text is the better answer when the same French comes from two tables.
            if (translated) same.Insert(0, entry);
            else same.Add(entry);
            if (translated && key.Length >= MinContainedLength) contained.Add(entry);
        }

        private void AddTemplate(Entry entry)
        {
            string[] parts = Token.Split(entry.Key);
            string literal = "";
            int length = 0;
            StringBuilder pattern = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) pattern.Append(".+?");
                pattern.Append(Regex.Escape(parts[i]));
                length += parts[i].Trim().Length;
                if (parts[i].Trim().Length > literal.Length) literal = parts[i].Trim();
            }
            if (literal.Length < MinTemplateLiteral) return;
            templates.Add(new TemplateEntry
            {
                Entry = entry,
                Literal = literal,
                Pattern = new Regex(pattern.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline),
                // The whole text, but for what is not a letter or a digit at its ends
                // (the bullet of a line of the message log).
                WholePattern = new Regex(@"^[^\p{L}\p{Nd}]*" + pattern + @"[^\p{L}\p{Nd}]*$", RegexOptions.CultureInvariant | RegexOptions.Singleline),
                FixedLength = length,
            });
        }

        /// <summary>
        /// Keeps every pair of an English table and of its French table. Without the
        /// English table (<paramref name="english"/> null), the strings of the French
        /// table are still kept: the identifier of a string is its English.
        /// </summary>
        public void AddTables(string table, XmlElement english, XmlElement french)
        {
            if (french == null) return;
            if (english != null)
            {
                foreach (XmlAttribute attribute in english.Attributes)
                {
                    if (attribute.Value.Length == 0 || attribute.Value[0] != Mark) continue;
                    XmlAttribute translated = french.Attributes[attribute.Name];
                    if (translated != null) AddValue(table, translated.Value, attribute.Value);
                }
                AddText(table, LeadingText(french), LeadingText(english));
            }
            else if (french.Name == "string" && french.HasAttribute("ID"))
            {
                AddText(table, french.HasAttribute("Value") ? french.GetAttribute("Value") : LeadingText(french), french.GetAttribute("ID"));
            }

            // Each French child takes the first English child, not taken yet, that has
            // its name and its values in the attributes the English does not mark.
            List<XmlElement> candidates = english == null ? null : Children(english);
            bool[] taken = candidates == null ? null : new bool[candidates.Count];
            foreach (XmlElement child in Children(french))
            {
                XmlElement match = null;
                for (int i = 0; candidates != null && i < candidates.Count; i++)
                {
                    if (taken[i] || candidates[i].Name != child.Name || !SameIdentity(candidates[i], child)) continue;
                    taken[i] = true;
                    match = candidates[i];
                    break;
                }
                AddTables(table, match, child);
                if (match != null) AddText(table, TailText(child), TailText(match));
            }
        }

        private static bool SameIdentity(XmlElement english, XmlElement french)
        {
            foreach (XmlAttribute attribute in english.Attributes)
            {
                if (attribute.Value.Length > 0 && attribute.Value[0] == Mark) continue;
                XmlAttribute other = french.Attributes[attribute.Name];
                if (other == null || other.Value != attribute.Value) return false;
            }
            return true;
        }

        /// <summary>
        /// An attribute may hold several texts between tildes, one of which the game picks
        /// (the lines of a simple conversation): each is kept, and the whole too.
        /// </summary>
        private void AddValue(string table, string french, string english)
        {
            english = english.Substring(1);
            Add(table, french, english);
            if (french.IndexOf('~') < 0) return;
            string[] frenchPieces = french.Split('~'), englishPieces = english.Split('~');
            if (frenchPieces.Length != englishPieces.Length) return;
            for (int i = 0; i < frenchPieces.Length; i++)
                Add(table, frenchPieces[i], englishPieces[i].TrimStart(Mark));
        }

        private void AddText(string table, string french, string english)
        {
            if (french == null || english == null) return;
            Add(table, french, english.Replace(Mark.ToString(), ""));
        }

        private static List<XmlElement> Children(XmlElement element)
        {
            List<XmlElement> children = new List<XmlElement>();
            foreach (XmlNode node in element.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child != null) children.Add(child);
            }
            return children;
        }

        /// <summary>The text of an element before its first child element.</summary>
        private static string LeadingText(XmlElement element)
        {
            return TextFrom(element.FirstChild);
        }

        /// <summary>The text that follows an element, up to the next element.</summary>
        private static string TailText(XmlElement element)
        {
            return TextFrom(element.NextSibling);
        }

        private static string TextFrom(XmlNode node)
        {
            StringBuilder text = null;
            for (; node != null && !(node is XmlElement); node = node.NextSibling)
            {
                if (!(node is XmlCharacterData) || node is XmlComment) continue;
                if (text == null) text = new StringBuilder();
                text.Append(node.Value);
            }
            return text == null || text.ToString().Trim().Length == 0 ? null : text.ToString();
        }

        /// <summary>
        /// The sources of a text of the screen, the surest first, at most
        /// <paramref name="max"/>. Empty when none is found: the code assembled the text,
        /// or the world generated it.
        /// </summary>
        public List<FrenchSourceMatch> Find(string text, int max = 3)
        {
            List<FrenchSourceMatch> found = new List<FrenchSourceMatch>();
            string key = Key(text);
            if (key.Length == 0) return found;

            List<Entry> same;
            if (whole.TryGetValue(key, out same))
            {
                foreach (Entry entry in same) Keep(found, Whole, entry, max);
                return found;
            }

            // The template with the most text of its own is the closest. One that
            // produces the whole text is the sentence itself; one that produces a part of
            // it is only looked at when nothing surer was found.
            List<TemplateEntry> sentences = new List<TemplateEntry>(), pieces = new List<TemplateEntry>();
            foreach (TemplateEntry template in templates)
            {
                if (!key.Contains(template.Literal)) continue;
                if (template.WholePattern.IsMatch(key)) sentences.Add(template);
                else if (template.Pattern.IsMatch(key)) pieces.Add(template);
            }
            sentences.Sort((a, b) => b.FixedLength.CompareTo(a.FixedLength));
            foreach (TemplateEntry template in sentences)
                if (template.FixedLength == sentences[0].FixedLength) Keep(found, Template, template.Entry, max);

            List<Entry> inside = new List<Entry>();
            foreach (Entry entry in contained)
                if (entry.Key.Length < key.Length && key.Contains(entry.Key)) inside.Add(entry);
            inside.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            foreach (Entry entry in inside) Keep(found, Contained, entry, max);
            if (found.Count > 0) return found;

            pieces.Sort((a, b) => b.FixedLength.CompareTo(a.FixedLength));
            foreach (TemplateEntry template in pieces) Keep(found, Template, template.Entry, max);
            if (found.Count > 0) return found;

            foreach (string piece in LabelBreak.Split(PlainLines(text)))
            {
                string label = LabelValue.Replace(piece.Trim(), "");
                string labelKey = label.ToUpperInvariant();
                if (labelKey == key || CountLetters(label) < 2 || !whole.TryGetValue(labelKey, out same)) continue;
                Keep(found, Label, same[0], max);
            }
            return found;
        }

        /// <summary><see cref="Plain"/>, with the line breaks kept: they separate labels.</summary>
        private static string PlainLines(string text)
        {
            string[] lines = (text ?? "").Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = Plain(lines[i]);
            return string.Join("\n", lines);
        }

        private static int CountLetters(string text)
        {
            int count = 0;
            foreach (char letter in text)
                if (char.IsLetter(letter)) count++;
            return count;
        }

        private static void Keep(List<FrenchSourceMatch> found, string how, Entry entry, int max)
        {
            if (found.Count >= max) return;
            foreach (FrenchSourceMatch match in found)
                if (match.English == entry.English) return;
            found.Add(new FrenchSourceMatch { How = how, Table = entry.Table, English = entry.English, French = entry.French });
        }
    }
}
