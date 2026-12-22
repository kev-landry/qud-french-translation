using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LanguagesOfQudFrench
{
    /// <summary>
    /// Rewrites the English sentences that the game still assembles in code, and that
    /// therefore never pass through a translation table.
    ///
    /// The rules are data, read from languages/lang-fr/ROUTES:
    ///
    ///   rules.tsv   id, routes, pattern, replacement
    ///   maps.tsv    map, English text, French text
    ///
    /// A route names the place where the game hands over a text ("MessageLog",
    /// "Popup"...). The rules of a route are tried in file order, and the first one
    /// that applies rewrites the whole text.
    ///
    /// The pattern is a regular expression anchored at both ends. It is matched against
    /// the text as displayed, without its colour markup, so that a rule does not depend
    /// on where the game puts colours: "{{C|paralyzed}}" matches "paralyzed".
    ///
    /// The replacement is French text with tokens that refer to the named groups of the
    /// pattern:
    ///
    ///   {name}                 the captured text, with the colours it had;
    ///   {name:map}             the captured text translated by a map of maps.tsv;
    ///   {name:de}, {name:a}    the captured text after "de" or "à", contracted
    ///                          ("du fouilleur", "aux ruines"); also {name:map:de};
    ///   {name:map:player}      the translation of the map agreed with the player
    ///                          ("tué", "tuée");
    ///   {name:dégât|dégâts}    the captured number followed by the singular or plural;
    ///   {? et {name}}          a part written only when the groups it uses matched.
    ///
    /// A rule never loses information: it does not apply, and the text stays as the
    /// game wrote it, when a map has no entry for the captured text, or when a colour
    /// of the original text would be lost because it covers words that the replacement
    /// rewrites. A whole text wrapped in one colour keeps it.
    ///
    /// This file has no reference to the game, so that the rules are tested outside it
    /// (tests/routes.tsv).
    /// </summary>
    public sealed class FrenchRouteRules
    {
        public const string RulesFile = "rules.tsv";
        public const string MapsFile = "maps.tsv";

        /// <summary>The routes that the game-side patches feed.</summary>
        public static readonly string[] Routes = { "MessageLog", "Popup", "PopupOption", "Landmark", "Description", "NameTag", "Interruption",
            "ChoiceTag", "Dialogue", "Statue", "ParticleText", "ScreenTitle", "Ability",
            "Journal", "Quest" };

        /// <summary>Longer texts (books, conversations) are never rule-built sentences.</summary>
        public const int MaxTextLength = 600;

        private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(50);

        private enum PieceKind { Literal, Capture, Count, Optional }

        // What is done to a capture once translated: contracted, or agreed with the player.
        private enum Contraction { None, De, A, Player }

        private sealed class Piece
        {
            public PieceKind Kind;
            public string Text;              // literal text, or name of the capture
            public string Map;               // name of the map that translates the capture, if any
            public Contraction Contraction;
            public string Singular;
            public string Plural;
            public Piece[] Parts;            // content of an optional part
        }

        private sealed class Rule
        {
            public string Id;
            public Regex Pattern;
            public Piece[] Template;
        }

        private readonly Dictionary<string, List<Rule>> rulesByRoute = new Dictionary<string, List<Rule>>(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<string, string>> maps = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        private readonly List<string> ruleIds = new List<string>();
        private readonly FrenchLexicon lexicon;

        public FrenchRouteRules(FrenchLexicon lexicon)
        {
            this.lexicon = lexicon;
        }

        /// <summary>
        /// Agrees a French participle with the player, whom the sentence addresses as "vous".
        /// The game side sets it; without it the participle stays masculine.
        /// </summary>
        public Func<string, string> AgreeWithPlayer { get; set; }

        public int Count { get { return ruleIds.Count; } }

        /// <summary>The identifiers of the rules, in file order.</summary>
        public IList<string> RuleIds { get { return ruleIds; } }

        /// <summary>
        /// Reads the rules from <paramref name="directory"/>. A missing file or an
        /// invalid line is reported in <paramref name="errors"/> and skipped, so that
        /// one bad rule never disables the others.
        /// </summary>
        public static FrenchRouteRules Load(string directory, FrenchLexicon lexicon, ICollection<string> errors)
        {
            FrenchRouteRules rules = new FrenchRouteRules(lexicon);
            FrenchLexicon.ReadFile(Path.Combine(directory, MapsFile), errors, 3, 3, rules.AddMapEntry);
            FrenchLexicon.ReadFile(Path.Combine(directory, RulesFile), errors, 4, 4, rules.AddRule);
            return rules;
        }

        /// <summary>Adds one "map, English, French" entry. Returns null, or the reason it is invalid.</summary>
        public string AddMapEntry(string[] fields)
        {
            string name = fields[0];
            if (!IsIdentifier(name)) return "invalid map name \"" + name + "\"";
            if (name == "de" || name == "a" || name == "player") return "\"" + name + "\" is a built-in transformation, not a map";
            Dictionary<string, string> map;
            if (!maps.TryGetValue(name, out map))
            {
                map = new Dictionary<string, string>(StringComparer.Ordinal);
                maps.Add(name, map);
            }
            if (map.ContainsKey(fields[1])) return "duplicate entry \"" + fields[1] + "\" in map \"" + name + "\"";
            map.Add(fields[1], Unescape(fields[2]));
            return null;
        }

        /// <summary>Adds one "id, routes, pattern, replacement" rule. Returns null, or the reason it is invalid.</summary>
        public string AddRule(string[] fields)
        {
            string id = fields[0];
            if (ruleIds.Contains(id)) return "duplicate rule \"" + id + "\"";

            string[] routes = fields[1].Split(',');
            for (int i = 0; i < routes.Length; i++)
            {
                routes[i] = routes[i].Trim();
                if (Array.IndexOf(Routes, routes[i]) < 0) return "unknown route \"" + routes[i] + "\"";
            }

            string pattern = fields[2];
            if (!pattern.StartsWith("^", StringComparison.Ordinal) || !pattern.EndsWith("$", StringComparison.Ordinal))
                return "the pattern must be anchored with ^ and $";

            Regex regex;
            try
            {
                regex = new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, MatchTimeout);
            }
            catch (ArgumentException error)
            {
                return "invalid pattern: " + error.Message;
            }

            string replacement = Unescape(fields[3]);
            int parsed = 0;
            List<Piece> pieces = new List<Piece>();
            string problem = ParseTemplate(replacement, ref parsed, false, pieces);
            if (problem != null) return problem;
            Piece[] template = pieces.ToArray();

            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            problem = CheckCaptures(template, regex, used);
            if (problem != null) return problem;
            foreach (string group in regex.GetGroupNames())
            {
                int number;
                if (int.TryParse(group, NumberStyles.None, CultureInfo.InvariantCulture, out number)) continue;
                if (!used.Contains(group)) return "the pattern captures \"" + group + "\", which the replacement drops";
            }

            Rule rule = new Rule { Id = id, Pattern = regex, Template = template };
            foreach (string route in routes)
            {
                List<Rule> list;
                if (!rulesByRoute.TryGetValue(route, out list))
                {
                    list = new List<Rule>();
                    rulesByRoute.Add(route, list);
                }
                list.Add(rule);
            }
            ruleIds.Add(id);
            return null;
        }

        /// <summary>
        /// Rewrites <paramref name="text"/> with the first rule of <paramref name="route"/>
        /// that applies. Returns false, and the text unchanged, when none does.
        /// </summary>
        public bool TryApply(string route, string text, out string result, out string ruleId)
        {
            result = text;
            ruleId = null;
            if (string.IsNullOrEmpty(text) || text.Length > MaxTextLength) return false;
            List<Rule> rules;
            if (!rulesByRoute.TryGetValue(route, out rules)) return false;

            MarkedText marked = null;
            foreach (Rule rule in rules)
            {
                if (marked == null)
                {
                    marked = MarkedText.Parse(text);
                    if (marked.Plain.Length == 0) return false;
                }

                Match match;
                try
                {
                    match = rule.Pattern.Match(marked.Plain);
                }
                catch (RegexMatchTimeoutException)
                {
                    continue;
                }
                // "$" also matches before a final line break: the rule must cover the
                // whole text, or the rest would be dropped.
                if (!match.Success || match.Index != 0 || match.Length != marked.Plain.Length) continue;

                string body;
                if (!TryRender(rule, match, marked, out body)) continue;
                string rewritten = marked.Prefix + body + marked.Suffix;
                if (rewritten == text) return false;
                result = rewritten;
                ruleId = rule.Id;
                return true;
            }
            return false;
        }

        /// <summary>Same as <see cref="TryApply"/>, when the rule that applied does not matter.</summary>
        public string Apply(string route, string text)
        {
            string result, ruleId;
            TryApply(route, text, out result, out ruleId);
            return result;
        }

        /// <summary>
        /// <paramref name="text"/> followed by the English of each entry of
        /// <paramref name="map"/> whose French it contains, in any case. For a text that the
        /// game searches for an English name and does not display.
        /// </summary>
        public string AppendEnglish(string map, string text)
        {
            Dictionary<string, string> entries;
            if (string.IsNullOrEmpty(text) || !maps.TryGetValue(map, out entries)) return text;
            StringBuilder builder = new StringBuilder(text);
            foreach (KeyValuePair<string, string> entry in entries)
            {
                if (text.IndexOf(entry.Value, StringComparison.OrdinalIgnoreCase) >= 0) builder.Append('\n').Append(entry.Key);
            }
            return builder.ToString();
        }

        /// <summary>The French of <paramref name="text"/> in <paramref name="map"/>, or the text unchanged.</summary>
        public string TranslateWord(string map, string text)
        {
            Dictionary<string, string> entries;
            string french;
            return text != null && maps.TryGetValue(map, out entries) && entries.TryGetValue(text, out french) ? french : text;
        }

        private string CheckCaptures(Piece[] template, Regex regex, HashSet<string> used)
        {
            foreach (Piece piece in template)
            {
                if (piece.Kind == PieceKind.Literal) continue;
                if (piece.Kind == PieceKind.Optional)
                {
                    string problem = CheckCaptures(piece.Parts, regex, used);
                    if (problem != null) return problem;
                    continue;
                }
                if (regex.GroupNumberFromName(piece.Text) < 0) return "the replacement uses {" + piece.Text + "}, which the pattern does not capture";
                if (piece.Map != null && !maps.ContainsKey(piece.Map)) return "unknown map \"" + piece.Map + "\"";
                used.Add(piece.Text);
            }
            return null;
        }

        private bool TryRender(Rule rule, Match match, MarkedText marked, out string body)
        {
            body = null;
            marked.BeginRender();
            bool[] rewritten = new bool[marked.Plain.Length];
            for (int i = 0; i < rewritten.Length; i++) rewritten[i] = true;

            StringBuilder builder = new StringBuilder(marked.Plain.Length + 32);
            if (!TryRender(rule.Template, match, marked, rewritten, builder)) return false;
            if (!marked.ColoursSurvive(rewritten)) return false;
            body = builder.ToString();
            return true;
        }

        private bool TryRender(Piece[] template, Match match, MarkedText marked, bool[] rewritten, StringBuilder builder)
        {
            foreach (Piece piece in template)
            {
                if (piece.Kind == PieceKind.Literal)
                {
                    builder.Append(piece.Text);
                    continue;
                }
                if (piece.Kind == PieceKind.Optional)
                {
                    if (AllMatched(piece.Parts, match) && !TryRender(piece.Parts, match, marked, rewritten, builder)) return false;
                    continue;
                }

                // Outside an optional part, a group that matched nothing is a rule that
                // does not fit the text.
                Group group = match.Groups[piece.Text];
                if (!group.Success || group.Length == 0) return false;
                // A group repeated by a quantifier only keeps its last capture.
                if (group.Captures.Count > 1) return false;
                int start = group.Index, end = group.Index + group.Length;
                for (int i = start; i < end; i++) rewritten[i] = false;

                string text;
                if (piece.Map != null)
                {
                    string translated;
                    if (!maps[piece.Map].TryGetValue(group.Value, out translated)) return false;
                    // The translation takes the colour of the text it replaces, which
                    // must then have a single one.
                    if (!marked.HasSingleColour(start, end)) return false;
                    text = marked.Wrap(start, translated);
                }
                else text = marked.Slice(start, end);

                if (piece.Kind == PieceKind.Count)
                {
                    long count;
                    if (!long.TryParse(group.Value, NumberStyles.None, CultureInfo.InvariantCulture, out count)) return false;
                    text += " " + (FrenchInflection.IsPluralCount(count) ? piece.Plural : piece.Singular);
                }
                // A name that opened the English sentence loses its capital inside the French one.
                if (start == 0 && (piece.Contraction == Contraction.De || piece.Contraction == Contraction.A)) text = FrenchGrammar.LowerArticle(text);

                if (piece.Contraction == Contraction.De) text = FrenchGrammar.De(text, lexicon);
                else if (piece.Contraction == Contraction.A) text = FrenchGrammar.A(text);
                else if (piece.Contraction == Contraction.Player && AgreeWithPlayer != null) text = AgreeWithPlayer(text);
                builder.Append(text);
            }
            return true;
        }

        private static bool AllMatched(Piece[] template, Match match)
        {
            foreach (Piece piece in template)
            {
                if (piece.Kind == PieceKind.Literal) continue;
                if (piece.Kind == PieceKind.Optional) continue;
                Group group = match.Groups[piece.Text];
                if (!group.Success || group.Length == 0) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------
        // Replacement templates
        // ------------------------------------------------------------------

        // Reads the replacement from index, up to its end or, in an optional part, up
        // to the brace that closes it.
        private static string ParseTemplate(string replacement, ref int index, bool optional, List<Piece> pieces)
        {
            StringBuilder literal = new StringBuilder();
            while (index < replacement.Length)
            {
                char c = replacement[index];
                char next = index + 1 < replacement.Length ? replacement[index + 1] : '\0';

                if (c == '}' && optional && next != '}')
                {
                    index++;
                    Flush(literal, pieces);
                    return null;
                }
                if (c == '{' && next == '{' || c == '}' && next == '}')
                {
                    // Colour markup is literal text.
                    literal.Append(c).Append(next);
                    index += 2;
                    continue;
                }
                if (c != '{')
                {
                    literal.Append(c);
                    index++;
                    continue;
                }

                Flush(literal, pieces);
                if (next == '?')
                {
                    if (optional) return "an optional part cannot contain another";
                    index += 2;
                    Piece part = new Piece { Kind = PieceKind.Optional };
                    List<Piece> parts = new List<Piece>();
                    string problem = ParseTemplate(replacement, ref index, true, parts);
                    if (problem != null) return problem;
                    part.Parts = parts.ToArray();
                    pieces.Add(part);
                    continue;
                }

                int close = replacement.IndexOf('}', index);
                if (close < 0) return "unclosed token in the replacement";
                string token = replacement.Substring(index + 1, close - index - 1);
                index = close + 1;
                Piece piece;
                if (!TryParseToken(token, out piece)) return "invalid token {" + token + "}";
                pieces.Add(piece);
            }
            if (optional) return "unclosed optional part in the replacement";
            Flush(literal, pieces);
            return null;
        }

        private static void Flush(StringBuilder literal, List<Piece> pieces)
        {
            if (literal.Length == 0) return;
            pieces.Add(new Piece { Kind = PieceKind.Literal, Text = literal.ToString() });
            literal.Length = 0;
        }

        // "name", "name:map", "name:de", "name:map:de", "name:map:player", "name:singular|plural".
        private static bool TryParseToken(string token, out Piece piece)
        {
            piece = new Piece { Kind = PieceKind.Capture };
            int colon = token.IndexOf(':');
            piece.Text = colon < 0 ? token : token.Substring(0, colon);
            if (!IsIdentifier(piece.Text)) return false;
            if (colon < 0) return true;

            string transformation = token.Substring(colon + 1);
            int bar = transformation.IndexOf('|');
            if (bar >= 0)
            {
                piece.Kind = PieceKind.Count;
                piece.Singular = transformation.Substring(0, bar);
                piece.Plural = transformation.Substring(bar + 1);
                return piece.Singular.Length > 0 && piece.Plural.Length > 0;
            }

            string[] steps = transformation.Split(':');
            if (steps.Length > 2) return false;
            string last = steps[steps.Length - 1];
            if (last == "de") piece.Contraction = Contraction.De;
            else if (last == "a") piece.Contraction = Contraction.A;
            else if (last == "player") piece.Contraction = Contraction.Player;
            int mapSteps = piece.Contraction == Contraction.None ? steps.Length : steps.Length - 1;
            if (mapSteps > 1) return false;
            if (mapSteps == 1)
            {
                if (!IsIdentifier(steps[0])) return false;
                piece.Map = steps[0];
            }
            return true;
        }

        private static bool IsIdentifier(string value)
        {
            if (value.Length == 0 || char.IsDigit(value[0])) return false;
            foreach (char c in value)
                if (!(c == '_' || c == '-' || (c < 128 && char.IsLetterOrDigit(c)))) return false;
            return true;
        }

        // "\n" in a data file is a line break.
        private static string Unescape(string value)
        {
            return value.Replace("\\n", "\n");
        }

        // ------------------------------------------------------------------
        // Text and its colour markup
        // ------------------------------------------------------------------

        /// <summary>
        /// A text split into what is displayed and the colour markup around it:
        /// "{{name|text}}" spans, and the older "&amp;X" and "^X" codes.
        /// </summary>
        private sealed class MarkedText
        {
            /// <summary>Markup that wraps the whole text: kept as it is around the result.</summary>
            public string Prefix = "";
            public string Suffix = "";

            /// <summary>The displayed characters between <see cref="Prefix"/> and <see cref="Suffix"/>.</summary>
            public string Plain;

            private string source;
            private int[] position;        // index in source of each displayed character
            private int[] width;           // its length in source: 2 for "&&" and "^^"
            private int[] colour;          // colour state of each displayed character
            private readonly List<string> opening = new List<string> { "" };   // markup that opens a colour state
            private readonly List<int> depth = new List<int> { 0 };
            private readonly List<int> parent = new List<int> { 0 };
            private readonly List<int> codes = new List<int>();                // index in source of each "&X" code
            private readonly List<int> kept = new List<int>();                 // source ranges copied to the result

            public static MarkedText Parse(string text)
            {
                MarkedText marked = new MarkedText { source = text };
                int start = 0, end = text.Length;

                // Peel the markup that wraps the whole text.
                while (true)
                {
                    int afterTag;
                    if (IsCode(text, start, end))
                    {
                        marked.Prefix += text.Substring(start, 2);
                        start += 2;
                    }
                    else if (IsOpening(text, start, end, out afterTag) && ClosingOf(text, afterTag, end) == end - 2)
                    {
                        marked.Prefix += text.Substring(start, afterTag - start);
                        marked.Suffix = "}}" + marked.Suffix;
                        start = afterTag;
                        end -= 2;
                    }
                    else break;
                }
                while (end - 2 >= start && IsCode(text, end - 2, end) && !(end - 3 >= start && text[end - 3] == text[end - 2]))
                {
                    marked.Suffix = text.Substring(end - 2, 2) + marked.Suffix;
                    end -= 2;
                }

                StringBuilder plain = new StringBuilder(end - start);
                List<int> positions = new List<int>(end - start);
                List<int> colours = new List<int>(end - start);
                List<int> widths = new List<int>(end - start);
                int state = 0;
                int index = start;
                while (index < end)
                {
                    int afterTag;
                    if (IsOpening(text, index, end, out afterTag))
                    {
                        marked.opening.Add(marked.opening[state] + text.Substring(index, afterTag - index));
                        marked.depth.Add(marked.depth[state] + 1);
                        marked.parent.Add(state);
                        state = marked.opening.Count - 1;
                        index = afterTag;
                    }
                    else if (marked.depth[state] > 0 && text[index] == '}' && index + 1 < end && text[index + 1] == '}')
                    {
                        state = marked.parent[state];
                        index += 2;
                    }
                    else if (IsCode(text, index, end))
                    {
                        marked.codes.Add(index);
                        index += 2;
                    }
                    else
                    {
                        int length = IsEscaped(text, index, end) ? 2 : 1;
                        plain.Append(text[index]);
                        positions.Add(index);
                        colours.Add(state);
                        widths.Add(length);
                        index += length;
                    }
                }
                marked.Plain = plain.ToString();
                marked.position = positions.ToArray();
                marked.width = widths.ToArray();
                marked.colour = colours.ToArray();
                return marked;
            }

            /// <summary>Starts a new result: nothing of the source is copied yet.</summary>
            public void BeginRender()
            {
                kept.Clear();
            }

            /// <summary>
            /// The displayed characters [start, end) with their colours: the markup found
            /// between them, and the spans that were open around them.
            /// </summary>
            public string Slice(int start, int end)
            {
                int from, to;
                SourceRange(start, end, out from, out to);
                kept.Add(from);
                kept.Add(to);
                StringBuilder slice = new StringBuilder(to - from + 16);
                slice.Append(opening[colour[start]]);
                slice.Append(source, from, to - from);
                for (int i = depth[colour[end - 1]]; i > 0; i--) slice.Append("}}");
                return slice.ToString();
            }

            /// <summary>Another text, in the colour of the displayed character at <paramref name="at"/>.</summary>
            public string Wrap(int at, string text)
            {
                StringBuilder wrapped = new StringBuilder(text.Length + 16);
                wrapped.Append(opening[colour[at]]).Append(text);
                for (int i = depth[colour[at]]; i > 0; i--) wrapped.Append("}}");
                return wrapped.ToString();
            }

            /// <summary>Whether the displayed characters [start, end) share one colour, with no markup between them.</summary>
            public bool HasSingleColour(int start, int end)
            {
                for (int i = start + 1; i < end; i++)
                    if (colour[i] != colour[start] || position[i] != position[i - 1] + width[i - 1]) return false;
                return true;
            }

            /// <summary>
            /// Whether no colour is lost when the displayed characters flagged in
            /// <paramref name="rewritten"/> are replaced: none of them is coloured, except
            /// spaces, whose colour does not show, and
            /// every colour code was copied to the result by <see cref="Slice"/>, in the
            /// order of the source (a code colours all the text that follows it).
            /// </summary>
            public bool ColoursSurvive(bool[] rewritten)
            {
                for (int i = 0; i < rewritten.Length; i++)
                    if (rewritten[i] && depth[colour[i]] > 0 && Plain[i] != ' ') return false;

                if (codes.Count > 0)
                    for (int i = 2; i < kept.Count; i += 2)
                        if (kept[i] < kept[i - 1]) return false;

                foreach (int code in codes)
                {
                    bool copied = false;
                    for (int i = 0; i < kept.Count && !copied; i += 2)
                        copied = code >= kept[i] && code < kept[i + 1];
                    if (!copied) return false;
                }
                return true;
            }

            // The range of the source that holds the displayed characters [start, end),
            // extended to the colour codes that touch it ("&Rname&y").
            private void SourceRange(int start, int end, out int from, out int to)
            {
                from = position[start];
                to = position[end - 1] + width[end - 1];
                int floor = start > 0 ? position[start - 1] + width[start - 1] : 0;
                while (from - 2 >= floor && IsCode(source, from - 2, from) && codes.Contains(from - 2)) from -= 2;
                int ceiling = end < position.Length ? position[end] : source.Length - Suffix.Length;
                while (to + 2 <= ceiling && codes.Contains(to)) to += 2;
            }

            // "&X" or "^X", where X is a letter. "&&" and "^^" display the character itself.
            private static bool IsCode(string text, int index, int end)
            {
                if (index + 1 >= end) return false;
                char c = text[index];
                if (c != '&' && c != '^') return false;
                char next = text[index + 1];
                return (next >= 'a' && next <= 'z') || (next >= 'A' && next <= 'Z');
            }

            // "&&" or "^^".
            private static bool IsEscaped(string text, int index, int end)
            {
                return index + 1 < end && (text[index] == '&' || text[index] == '^') && text[index + 1] == text[index];
            }

            // "{{name|": the name runs up to the pipe.
            private static bool IsOpening(string text, int index, int end, out int afterTag)
            {
                afterTag = index;
                if (index + 2 >= end || text[index] != '{' || text[index + 1] != '{') return false;
                for (int i = index + 2; i < end; i++)
                {
                    char c = text[i];
                    if (c == '|')
                    {
                        afterTag = i + 1;
                        return i > index + 2;
                    }
                    if (c == '{' || c == '}' || c == '\n') return false;
                }
                return false;
            }

            // Index of the "}}" that closes the span whose text starts at index, or -1.
            private static int ClosingOf(string text, int index, int end)
            {
                int open = 1;
                while (index < end)
                {
                    int afterTag;
                    if (IsOpening(text, index, end, out afterTag))
                    {
                        open++;
                        index = afterTag;
                    }
                    else if (text[index] == '}' && index + 1 < end && text[index + 1] == '}')
                    {
                        if (--open == 0) return index;
                        index += 2;
                    }
                    else index++;
                }
                return -1;
            }
        }
    }
}
