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
    ///   {name's:lueur}         the thing that the captured possessor owns: "votre lueur"
    ///                          when the capture is the game's "Your", "la lueur du
    ///                          fouilleur" when it is a name with its English "'s", "sa
    ///                          lueur" for the determiner of a pronoun set, "la lueur"
    ///                          for "the";
    ///   {part:of:name}         the same, for a thing that another group captured; both
    ///                          also take a map for the thing and ":de" or ":a" at the end;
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

        /// <summary>Longest text that is tried line by line.</summary>
        public const int MaxByLineLength = 8000;

        /// <summary>
        /// Routes whose text may be several sentences, one per line: the window of a
        /// mutation gives its description, then one reason per line, then a question.
        /// </summary>
        public static readonly HashSet<string> ByLineRoutes = new HashSet<string> { "Popup" };

        private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(50);

        private enum PieceKind { Literal, Capture, Count, Optional, Genitive, Belonging }

        // What is done to a capture once translated: contracted, or agreed with the player.
        private enum Contraction { None, De, A, Player }

        private sealed class Piece
        {
            public PieceKind Kind;
            public string Text;              // literal text, or name of the capture
            public string Owner;             // name of the capture that holds the possessor of a Belonging
            public string Thing;             // French noun that a Genitive gives to its possessor
            public string Map;               // name of the map that translates the capture, if any
            public bool Definite;            // the capture takes the definite article of its noun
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
            if (name == "de" || name == "a" || name == "player" || name == "of") return "\"" + name + "\" is a built-in transformation, not a map";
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
        /// On a route of <see cref="ByLineRoutes"/>, a text of several lines that no rule
        /// takes whole is rewritten line by line: <paramref name="ruleId"/> then joins the
        /// rules that applied with "+".
        /// </summary>
        public bool TryApply(string route, string text, out string result, out string ruleId)
        {
            if (TryApplyWhole(route, text, out result, out ruleId)) return true;
            if (string.IsNullOrEmpty(text) || text.Length > MaxByLineLength || text.IndexOf('\n') < 0 || !ByLineRoutes.Contains(route)) return false;

            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line, id;
                if (!TryApplyWhole(route, lines[i], out line, out id)) continue;
                lines[i] = line;
                ruleId = ruleId == null ? id : ruleId + "+" + id;
            }
            if (ruleId == null) return false;
            result = string.Join("\n", lines);
            return true;
        }

        private bool TryApplyWhole(string route, string text, out string result, out string ruleId)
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
                if (piece.Kind == PieceKind.Belonging)
                {
                    if (regex.GroupNumberFromName(piece.Owner) < 0) return "the replacement uses {" + piece.Owner + "}, which the pattern does not capture";
                    used.Add(piece.Owner);
                }
                if (piece.Kind == PieceKind.Genitive && lexicon != null)
                {
                    // Without its gender the thing would take "le" and "votre" whatever it is.
                    FrenchGender gender;
                    bool plural;
                    if (!lexicon.TryGetNoun(FrenchNames.HeadNoun(piece.Thing, lexicon), out gender, out plural))
                        return "the lexicon has no gender for \"" + piece.Thing + "\"";
                }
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

                if (piece.Kind == PieceKind.Genitive || piece.Kind == PieceKind.Belonging)
                {
                    string owned;
                    if (!TryRenderOwned(piece, match, marked, rewritten, out owned)) return false;
                    builder.Append(OpensSentence(builder) ? FrenchGrammar.Capitalize(owned) : owned);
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

                // A bare noun that the game wrote after a possessive ("your left arm").
                if (piece.Definite) text = FrenchGrammar.Le(text, lexicon);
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
                if (piece.Kind != PieceKind.Belonging) continue;
                group = match.Groups[piece.Owner];
                if (!group.Success || group.Length == 0) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------
        // The possessive that the game writes in code
        // ------------------------------------------------------------------

        // The game writes the possessor first: "Your glow", "le fouilleur's glow" (the
        // name is already French, its possessive mark is English). French needs the
        // thing possessed to choose between "votre lueur" and "la lueur du fouilleur",
        // so one piece writes both. It also reads what the game writes there for a
        // creature already named ("son") and for a thing that nobody owns ("the"). The thing is a French noun written in the rule
        // (Genitive), or what another group captured (Belonging): a body part, the name
        // of an object.
        private bool TryRenderOwned(Piece piece, Match match, MarkedText marked, bool[] rewritten, out string owned)
        {
            owned = null;
            Group owner = match.Groups[piece.Kind == PieceKind.Genitive ? piece.Text : piece.Owner];
            if (!owner.Success || owner.Length == 0 || owner.Captures.Count > 1) return false;
            // What the game puts in the place of the possessor: "your" for the player, the
            // determiner of a pronoun set ("son", already French) for a creature that the
            // sentence has just named, "the" when nobody owns the thing, else a name.
            FrenchPerson person = FrenchPerson.SecondPlural;
            bool nobody = string.Equals(owner.Value, "the", StringComparison.OrdinalIgnoreCase);
            bool determiner = !nobody && (string.Equals(owner.Value, "your", StringComparison.OrdinalIgnoreCase)
                || FrenchGrammar.TryGetPossessor(owner.Value, out person));

            string thing = piece.Thing;
            if (piece.Kind == PieceKind.Belonging)
            {
                Group group = match.Groups[piece.Text];
                if (!group.Success || group.Length == 0 || group.Captures.Count > 1) return false;
                int from = group.Index, to = group.Index + group.Length;
                for (int i = from; i < to; i++) rewritten[i] = false;
                if (piece.Map != null)
                {
                    string translated;
                    if (!maps[piece.Map].TryGetValue(group.Value, out translated)) return false;
                    if (!marked.HasSingleColour(from, to)) return false;
                    thing = marked.Wrap(from, translated);
                }
                else thing = marked.Slice(from, to);
            }

            // "Your", "son" and "the" stay flagged as rewritten: a colour that covers one of
            // them alone would be lost, and the rule then does not apply.
            if (nobody)
            {
                owned = piece.Kind == PieceKind.Genitive
                    ? FrenchGenitive.OfNamed(thing, null, null, lexicon)
                    : FrenchGenitive.Belonging(thing, (string)null, lexicon);
            }
            else if (determiner)
            {
                owned = piece.Kind == PieceKind.Genitive
                    ? FrenchGenitive.OfPerson(thing, null, person, lexicon)
                    : FrenchGenitive.Belonging(thing, person, lexicon);
            }
            else
            {
                // The English mark is dropped on purpose, whatever its colour: "'s", or
                // the apostrophe alone after a plural ("les fouilleurs'").
                int start = owner.Index, end = owner.Index + owner.Length, nameEnd = end;
                string value = owner.Value;
                if (value.EndsWith("'s", StringComparison.Ordinal)) nameEnd = end - 2;
                else if (value.EndsWith("s'", StringComparison.Ordinal)) nameEnd = end - 1;
                if (nameEnd <= start) return false;
                for (int i = start; i < end; i++) rewritten[i] = false;
                string name = marked.Slice(start, nameEnd);
                // A name that opened the English sentence loses its capital inside the French one.
                if (start == 0) name = FrenchGrammar.LowerArticle(name);
                owned = piece.Kind == PieceKind.Genitive
                    ? FrenchGenitive.OfNamed(thing, null, name, lexicon)
                    : FrenchGenitive.Belonging(thing, name, lexicon);
            }

            if (piece.Contraction == Contraction.De) owned = FrenchGrammar.De(owned, lexicon);
            else if (piece.Contraction == Contraction.A) owned = FrenchGrammar.A(owned);
            return true;
        }

        // Whether what is written next opens a sentence: nothing before it, or the end
        // of another sentence.
        private static bool OpensSentence(StringBuilder builder)
        {
            for (int i = builder.Length - 1; i >= 0; i--)
            {
                char c = builder[i];
                if (c == ' ' || c == '\u00a0' || c == '\u202f') continue;
                return c == '.' || c == '!' || c == '?' || c == '\n';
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

        // "name", "name:map", "name:de", "name:map:de", "name:map:player", "name:singular|plural",
        // "name:le", "name:le:a", "name:map:le:de",
        // "name's:chose", "name's:chose:de", "name:of:owner", "name:map:of:owner:de".
        private static bool TryParseToken(string token, out Piece piece)
        {
            piece = new Piece { Kind = PieceKind.Capture };
            int colon = token.IndexOf(':');
            piece.Text = colon < 0 ? token : token.Substring(0, colon);
            if (piece.Text.EndsWith("'s", StringComparison.Ordinal))
            {
                piece.Kind = PieceKind.Genitive;
                piece.Text = piece.Text.Substring(0, piece.Text.Length - 2);
                if (!IsIdentifier(piece.Text) || colon < 0) return false;
                string[] parts = token.Substring(colon + 1).Split(':');
                if (parts.Length > 2 || parts[0].Trim().Length == 0 || parts[0].IndexOf('|') >= 0) return false;
                piece.Thing = parts[0];
                return parts.Length == 1 || TryParseContraction(parts[1], out piece.Contraction);
            }
            if (!IsIdentifier(piece.Text)) return false;
            if (colon < 0) return true;

            string transformation = token.Substring(colon + 1);
            string[] owned = transformation.Split(':');
            int of = Array.IndexOf(owned, "of");
            if (of >= 0)
            {
                // [map:]of:owner[:de|:a]
                piece.Kind = PieceKind.Belonging;
                if (of > 1 || owned.Length < of + 2 || owned.Length > of + 3) return false;
                if (of == 1)
                {
                    if (!IsIdentifier(owned[0])) return false;
                    piece.Map = owned[0];
                }
                piece.Owner = owned[of + 1];
                if (!IsIdentifier(piece.Owner)) return false;
                return owned.Length == of + 2 || TryParseContraction(owned[of + 2], out piece.Contraction);
            }
            int bar = transformation.IndexOf('|');
            if (bar >= 0)
            {
                piece.Kind = PieceKind.Count;
                piece.Singular = transformation.Substring(0, bar);
                piece.Plural = transformation.Substring(bar + 1);
                return piece.Singular.Length > 0 && piece.Plural.Length > 0;
            }

            // [map][:le][:de|:a|:player]
            string[] steps = transformation.Split(':');
            string last = steps[steps.Length - 1];
            if (last == "de") piece.Contraction = Contraction.De;
            else if (last == "a") piece.Contraction = Contraction.A;
            else if (last == "player") piece.Contraction = Contraction.Player;
            int mapSteps = piece.Contraction == Contraction.None ? steps.Length : steps.Length - 1;
            if (mapSteps > 0 && steps[mapSteps - 1] == "le")
            {
                piece.Definite = true;
                mapSteps--;
            }
            if (mapSteps > 1) return false;
            if (mapSteps == 1)
            {
                if (!IsIdentifier(steps[0])) return false;
                piece.Map = steps[0];
            }
            return true;
        }

        private static bool TryParseContraction(string step, out Contraction contraction)
        {
            contraction = step == "de" ? Contraction.De : step == "a" ? Contraction.A : Contraction.None;
            return contraction != Contraction.None;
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

                // Peel the markup that wraps the whole text. A line cut out of a colour that
                // covers several lines keeps one end of it, "{{rules|first line" or
                // "last line}}": that end wraps the line as well.
                while (true)
                {
                    int afterTag, closing;
                    if (IsCode(text, start, end))
                    {
                        marked.Prefix += text.Substring(start, 2);
                        start += 2;
                    }
                    else if (IsOpening(text, start, end, out afterTag) && ((closing = ClosingOf(text, afterTag, end)) == end - 2 || closing < 0))
                    {
                        marked.Prefix += text.Substring(start, afterTag - start);
                        start = afterTag;
                        if (closing < 0) continue;
                        marked.Suffix = "}}" + marked.Suffix;
                        end -= 2;
                    }
                    else if (ClosesNothing(text, start, end))
                    {
                        marked.Suffix = "}}" + marked.Suffix;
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

            // Whether the text ends with a "}}" that closes no span opened in it.
            private static bool ClosesNothing(string text, int start, int end)
            {
                if (end - 2 < start || text[end - 2] != '}' || text[end - 1] != '}') return false;
                int open = 0, index = start;
                while (index < end - 2)
                {
                    int afterTag;
                    if (IsOpening(text, index, end - 2, out afterTag))
                    {
                        open++;
                        index = afterTag;
                    }
                    else if (text[index] == '}' && index + 1 < end && text[index + 1] == '}')
                    {
                        if (index + 1 == end - 2) return false;   // an odd run of braces: not ours to cut
                        if (open > 0) open--;
                        index += 2;
                    }
                    else index++;
                }
                return open == 0;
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
