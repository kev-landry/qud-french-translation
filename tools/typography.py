#!/usr/bin/env python3
"""Typography of the displayed French text: the checks P1 and P2, and their fixer.

Displayed text is what the player reads: the value of a <string>, the attributes
that the English export marks as translatable, the text between tags, and the values
of HistorySpice.jsonc. IDs, contexts, keys, tokens (=subject.the.name=) and markup
names (the "W" of {{W|...}}) are not displayed text: nothing here reads or changes them.
One exception: a token that chooses between two texts shows them as they are written
(=subject.ifPlural:ils n'ont rien:il n'a rien=), so their apostrophes are corrected.

  P1  straight apostrophe where French takes a typographic one (l'homme -> l’homme),
      or an elided word cut off from the next one (d' un -> d’un)
  P2  no space before ? ! : ;  (Bonjour! -> Bonjour !)

Quotation marks written with apostrophes ('ami') are left alone. So are the words
that the player types to confirm, and the search keywords of the options.

Usage, from the repository root:

  tools/typography.py EXPORT_DIR            list what --fix would change
  tools/typography.py EXPORT_DIR --fix      rewrite the tables in place

EXPORT_DIR is the English export (tools/dev.sh export prints its path). The rewrite
changes the characters named above and nothing else: every other byte of a file
stays as it is, and a second run changes nothing. A CDATA section, and a text cut in
two by a comment, are reported by the checks but not rewritten: no table has any.
"""
import argparse
import html
import json
import os
import re
import sys
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from merge3 import MARK, TOKEN, roots_in  # noqa: E402
from table_xml import ENGINE_LOOKUPS, indexed_nodes, structural_slots  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
LANG = ROOT / "languages" / "lang-fr"
SPICE = "HistorySpice.jsonc"
APOSTROPHE = "\u2019"
TEXT, TAIL = "text()", "tail()"

# Words that elide before a vowel. A straight apostrophe after one of them, at the
# end of a value or before a stray space, is an elision and not a closing quote.
ELIDED = {"c", "d", "j", "l", "m", "n", "s", "t", "qu", "jusqu", "lorsqu", "puisqu", "quoiqu", "presqu", "quelqu"}
VOWELS = set("aeiouyhàâäéèêëîïôöùûüœæ")
# A token as the game reads it (2.0.212.33, XRL/GameText.cs:599-650): no space nor
# line break in its name or in the name of a post-processor, any text in a
# parameter: =@tagList.join: |pluralize=, =messages.join:\n=. A space added before
# the colon of such a token would make the game print the token itself.
_NAME, _PARAMETERS = r"[^=\s:#|]+", r"(?:[:#][^=|:#]*)*"
ENGINE_TOKEN = re.compile(f"={_NAME}{_PARAMETERS}(?:\\|{_NAME}{_PARAMETERS})*=")
# Never read or changed: tokens (also what the other tools take for one), markup
# names, and <...> references.
PROTECTED = re.compile(f"{ENGINE_TOKEN.pattern}|{TOKEN.pattern}" + r"|\{\{[^|{}\n]*\||<[^<>\n]*>")
HIGH = "?!:;"
QUOTES = "'\u2019\"\u00ab"
# Naming fragments are syllables that build procedural names, not words.
FRAGMENTS = {"prefix", "infix", "postfix"}
# Compared with what the player types in the options search, never displayed
# (Qud.UI/OptionsDataRow.cs, 2.0.212.33): a typed apostrophe is a straight one.
TYPED = {"SearchKeywords"}
# Words that the player types to confirm, compared with the typed text
# (XRL.World.Parts/ArkCore.cs:102, XRL.Core/XRLCore.cs:1035,1096, XRL/CodaSystem.cs:69,
# XRL/CheckpointingSystem.cs:150, XRL.World.Parts/ShevaStarshipControl.cs:15,93).
TYPED_STRINGS = {"ArkCore Prompt", "Core Quit Prompt", "Core Abandon Prompt", "CheckpointingSystem RETIRE",
                 "CodaSystem - Prompt to leave village - Required Response", "ShevaStarshipControl Prompt"}


# Tokens that display one of their parameters as it is written: the choice tokens
# of the "free_parameters" of tools/token-equivalences.json (is..., if...).
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "token-equivalences.json"), encoding="utf-8") as _rules:
    CHOICES = {name.casefold() for name in json.load(_rules)["free_parameters"] if name[:2].casefold() in ("is", "if")}


def _spans(value):
    return [match.span() for match in PROTECTED.finditer(value)]


def _choice_texts(value, spans):
    """Spans of the parameters of the choice tokens: displayed text inside a token."""
    found = []
    for start, end in spans:
        token = value[start:end]
        if token[0] != "=" or "|" in token or "#" in token:
            continue
        name, colon, _ = token[1:-1].partition(":")
        if colon and name.rpartition(".")[2].casefold() in CHOICES:
            found.append((start + 1 + len(name), end - 1))
    return found


def _inside(spans, index):
    return any(start <= index < end for start, end in spans)


def _after_markup(value, index):
    """Index of the first character after any }} that closes markup at index."""
    while value.startswith("}}", index):
        index += 2
    return index


def _elided_word(value, index):
    """Whether the letters that end at index form an elided word (l, d, qu...)."""
    start = index
    while start > 0 and value[start - 1].isalpha():
        start -= 1
    return value[start:index].casefold() in ELIDED and value[start - 1:start] not in tuple(QUOTES)


def edits(value, punctuation=True):
    """Typographic corrections of a displayed value, as (index, length, replacement, code).

    The edits are sorted and do not overlap. Applying them gives a value that has none.
    """
    spans = _spans(value)
    starts = {start for start, _ in spans}
    choices = _choice_texts(value, spans)
    found = []
    for index, char in enumerate(value):
        before = value[index - 1:index]
        if _inside(spans, index):
            # In a choice token, only the plainest case: an apostrophe between two letters.
            if char == "'" and before.isalpha() and value[index + 1:index + 2].isalpha() and _inside(choices, index):
                found.append((index, 1, APOSTROPHE, "P1"))
            continue
        if char == "'" and before.isalpha():
            after = value[index + 1:index + 2]
            if after.isalpha() or value.startswith("{{", index + 1) or index + 1 in starts:
                found.append((index, 1, APOSTROPHE, "P1"))
            elif _elided_word(value, index):
                rest = value[index + 1:]
                gap = len(rest) - len(rest.lstrip(" "))
                follower = rest[gap:gap + 1]
                if _after_markup(value, index + 1) == len(value):
                    found.append((index, 1, APOSTROPHE, "P1"))
                elif gap and (follower.casefold() in VOWELS or index + 1 + gap in starts):
                    found.append((index, 1 + gap, APOSTROPHE, "P1"))
        elif punctuation and char in HIGH and _lacks_space(value, index, spans):
            found.append((index, 0, " ", "P2"))
    return found


def _lacks_space(value, index, spans):
    """Whether the ? ! : or ; at index ends a word and has no space before it."""
    before = value[index - 1:index]
    ends_token = any(end == index and value[start] == "=" for start, end in spans)
    if not (before.isalpha() or before in ("\u00bb", ")", "%", "}") or ends_token):
        return False
    after = value[index + 1:index + 2]
    if value[index] == ":":
        # A colon inside a word, a time or an address is not punctuation.
        return after == "" or after.isspace() or value.startswith("}}", index + 1)
    return after == "" or after.isspace() or after in "?!\u00bb\")]}"


def same_text(value, source):
    """Whether a value is still its English source, whatever its apostrophes."""
    return value.replace(APOSTROPHE, "'").strip() == source.replace(APOSTROPHE, "'").strip()


def apply(value, found):
    out, position = [], 0
    for index, length, replacement, _ in found:
        out.extend((value[position:index], replacement))
        position = index + length
    out.append(value[position:])
    return "".join(out)


def fix(value, punctuation=True):
    return apply(value, edits(value, punctuation))


# ---------------------------------------------------------------------------
# Which values are displayed text
# ---------------------------------------------------------------------------

def _shape(family, key):
    """A key without its identifiers: objects/object/part/@DisplayName."""
    return family, re.sub(r"\[[^\]]*\]#\d+", "", key)


class Displayed:
    """Tells, for the tables of one translation, which slots hold displayed text."""

    def __init__(self, export):
        self.source, marked, unmarked = {}, set(), set()
        for family, files in export.items():
            slots = self.source.setdefault(family, {})
            for _, root in files:
                for key, value in structural_slots(root):
                    slots[key] = value
                    (marked if MARK in value else unmarked).add(_shape(family, key))
        # Used for a slot the export does not have under the same key (an article
        # added to a zone, a relic name that is its own key): displayed only when the
        # export marks every slot of that shape as translatable.
        self.shapes = marked - unmarked

    def table(self, root):
        """(predicate, key of each element) for one parsed table."""
        family = root.tag.lower()
        source = self.source.get(family, {})
        keys, parents = {}, {}
        for key, child, parent, _ in indexed_nodes(root):
            keys[child], parents[child] = key, parent

        def displayed(elem, field):
            if elem is root:
                return False
            if field == TAIL:
                elem, field = parents[elem], TEXT
                if elem is root:
                    return False
            if family == "strings":
                return (elem.tag == "string" and elem.get("ID") is not None and field in (TEXT, "Value")
                        and elem.get("Context") not in TYPED_STRINGS)
            if family == "naming" and elem.tag in FRAGMENTS:
                return False
            if field == TEXT:
                return True
            key = f"{keys[elem]}/@{field}"
            if field in TYPED or ENGINE_LOOKUPS.search(key):
                return False
            if key in source:
                return MARK in source[key]
            return _shape(family, key) in self.shapes

        return displayed, keys

    def english(self, family, key):
        """The English text of a slot, or None when the export has no such slot."""
        value = self.source.get(family, {}).get(key)
        return None if value is None else value.replace(MARK, "").strip()


def displayed_values(export, lang):
    """Yield (file, location, English source or None, value) for every displayed value.

    location is {"context", "id"} for a string and {"key"} elsewhere.
    """
    rules = Displayed(export)
    for family, files in sorted(lang.items()):
        for path, root in files:
            name = os.path.basename(path)
            displayed, keys = rules.table(root)
            for elem in root.iter():
                if elem is root:
                    continue
                if family == "strings":
                    field = "Value" if elem.get("Value") is not None else TEXT
                    if displayed(elem, field):
                        value = elem.get("Value") if field == "Value" else (elem.text or "")
                        yield name, {"context": elem.get("Context") or "", "id": elem.get("ID")}, elem.get("ID"), value
                    continue
                for field, value in elem.attrib.items():
                    if displayed(elem, field):
                        key = f"{keys[elem]}/@{field}"
                        yield name, {"key": key}, rules.english(family, key), value
                if elem.text and elem.text.strip() and displayed(elem, TEXT):
                    key = f"{keys[elem]}/{TEXT}"
                    yield name, {"key": key}, rules.english(family, key), elem.text
                if elem.tail and elem.tail.strip() and displayed(elem, TAIL):
                    yield name, {"key": f"{keys[elem]}/{TAIL}"}, None, elem.tail


def spice_values(path):
    """Yield (location, value) for every text of HistorySpice.jsonc, keys excluded."""
    data = json.loads(re.sub(r"^\s*//.*$", "", Path(path).read_text(encoding="utf-8-sig"), flags=re.M))

    def walk(node, key):
        if isinstance(node, dict):
            for name, child in node.items():
                # "_failureredirect" and its like hold a path, not a text
                # (HistoryKit/HistoricStringExpander.cs:306).
                if not name.startswith("_"):
                    yield from walk(child, f"{key}.{name}" if key else name)
        elif isinstance(node, list):
            for child in node:
                yield from walk(child, key)
        elif isinstance(node, str):
            yield {"key": key}, node

    yield from walk(data, "")


def check_typography(export, lang, lang_dir, findings):
    """Add the P1 and P2 findings of the tables and of HistorySpice.jsonc."""
    def report(name, location, value, punctuation):
        for code in sorted({edit[3] for edit in edits(value, punctuation)}):
            findings[code].append({"file": name, **location, "value": value.strip()[:80]})

    for name, location, source, value in displayed_values(export, lang):
        # English punctuation takes no space: a value left in English is a missing
        # translation, not a P2 finding. Its apostrophes are still typographic, so
        # that a proper name is written the same way everywhere (Moghra’yi).
        report(name, location, value, source is None or not same_text(value, source))
    spice = Path(lang_dir) / SPICE
    if spice.is_file():
        for location, value in spice_values(spice):
            report(SPICE, location, value, True)


# ---------------------------------------------------------------------------
# Rewriting files without touching anything else
# ---------------------------------------------------------------------------

XML_LEX = re.compile(r"""<!--.*?-->|<!\[CDATA\[.*?\]\]>|<\?.*?\?>|<![^>]*>|<(?:[^>"']|"[^"]*"|'[^']*')*>""", re.S)
XML_ATTRIBUTE = re.compile(r"""(\s)([\w:.-]+)(\s*=\s*)("[^"]*"|'[^']*')""")
XML_UNIT = re.compile(r"&#x[0-9A-Fa-f]+;|&#[0-9]+;|&\w+;|.", re.S)
JSON_LEX = re.compile(r'"(?:[^"\\]|\\.)*"|//[^\n]*')
JSON_UNIT = re.compile(r"\\u[0-9A-Fa-f]{4}|\\.|.", re.S)
JSON_KEY = re.compile(r"\s*:")


def _rewrite_units(units, decoded, punctuation):
    """Apply the edits of the decoded text to the raw units it was read from."""
    value = "".join(decoded)
    found = edits(value, punctuation)
    if not found:
        return None
    offsets, position = {}, 0
    for index, text in enumerate(decoded):
        offsets[position] = index
        position += len(text)
    offsets[position] = len(units)
    out, unit = [], 0
    for index, length, replacement, _ in found:
        # An edit always starts and ends on a character written as one unit.
        first, last = offsets[index], offsets[index + length]
        out.extend(units[unit:first])
        out.append(replacement)
        unit = last
    out.extend(units[unit:])
    return "".join(out)


def _fix_xml_text(raw, punctuation, attribute=False):
    units = XML_UNIT.findall(raw)
    decoded = [html.unescape(unit) if unit[0] == "&" else unit for unit in units]
    if attribute:
        # The parser reads a literal line break or tab of an attribute as a space;
        # one written as a character reference (&#10;) stays a line break.
        decoded = [" " if unit in ("\n", "\r", "\t") else text for unit, text in zip(units, decoded)]
    fixed = _rewrite_units(units, decoded, punctuation)
    return raw if fixed is None else fixed


def fix_xml(text, root, displayed, punctuation=lambda elem, field: True):
    """The text of an XML table with its displayed values corrected.

    root is the parsed table and displayed(element, field) the predicate of
    Displayed.table(); punctuation(element, field) tells whether the spaces before
    ? ! : ; are corrected too. Tags are matched to elements in document order.
    """
    elements = iter(root.iter())
    out, position, stack, slot = [], 0, [], None
    for match in XML_LEX.finditer(text):
        run = text[position:match.start()]
        out.append(_fix_xml_text(run, punctuation(*slot)) if slot and run.strip() and displayed(*slot) else run)
        tag = match.group()
        position = match.end()
        if tag.startswith(("<!", "<?")):
            out.append(tag)
        elif tag.startswith("</"):
            slot = (stack.pop(), TAIL)
            out.append(tag)
        else:
            elem = next(elements)
            if re.match(r"<([^\s/>]+)", tag).group(1) != elem.tag:
                raise ValueError(f"unexpected tag {tag[:40]!r} for element {elem.tag!r}")

            def attribute(found, elem=elem):
                if not displayed(elem, found.group(2)):
                    return found.group()
                quoted = found.group(4)
                value = _fix_xml_text(quoted[1:-1], punctuation(elem, found.group(2)), attribute=True)
                return found.group(1) + found.group(2) + found.group(3) + quoted[0] + value + quoted[-1]

            out.append(XML_ATTRIBUTE.sub(attribute, tag))
            if tag.endswith("/>"):
                slot = (elem, TAIL)
            else:
                stack.append(elem)
                slot = (elem, TEXT)
    if next(elements, None) is not None or stack:
        raise ValueError("the tags and the parsed elements do not line up")
    out.append(text[position:])
    return "".join(out)


def fix_json(text, punctuation=True):
    """The text of HistorySpice.jsonc with its values corrected; keys are left alone."""
    out, position, key = [], 0, None
    for match in JSON_LEX.finditer(text):
        literal = match.group()
        if literal.startswith("//"):
            continue
        if JSON_KEY.match(text, match.end()):
            key = match
            continue
        # The value of a key that starts with "_" is a path (see spice_values).
        if key is not None and key.group().startswith('"_') and not text[key.end():match.start()].strip(": \t\r\n"):
            continue
        units = JSON_UNIT.findall(literal[1:-1])
        decoded = [json.loads(f'"{unit}"') if unit[0] == "\\" else unit for unit in units]
        fixed = _rewrite_units(units, decoded, punctuation)
        if fixed is not None:
            out.extend((text[position:match.start()], '"', fixed, '"'))
            position = match.end()
    out.append(text[position:])
    return "".join(out)


def fixed_files(export, lang_dir, punctuation=True):
    """Yield (path, current text, corrected text) for every table and HistorySpice.jsonc."""
    rules = Displayed(export)
    for _, files in sorted(roots_in(lang_dir, ".fr.xml").items()):
        for path, root in files:
            # newline="" keeps the line endings; the encoding keeps a byte order mark.
            with open(path, encoding="utf-8", newline="") as handle:
                text = handle.read()
            displayed, _ = rules.table(root)
            english = _untranslated(rules, root)
            yield path, text, fix_xml(text, root, displayed,
                                      lambda elem, field: punctuation and (elem, field) not in english)
    spice = Path(lang_dir) / SPICE
    if spice.is_file():
        with open(spice, encoding="utf-8", newline="") as handle:
            text = handle.read()
        yield spice, text, fix_json(text, punctuation)


def _untranslated(rules, root):
    """Slots whose value is still the English source: their punctuation is English."""
    family = root.tag.lower()
    _, keys = rules.table(root)
    same = set()
    for elem in root.iter():
        if elem is root:
            continue
        if family == "strings":
            value = elem.get("Value") if elem.get("Value") is not None else (elem.text or "")
            if same_text(value, elem.get("ID") or ""):
                same.update(((elem, TEXT), (elem, "Value")))
            continue
        for field, value in list(elem.attrib.items()) + [(TEXT, elem.text or "")]:
            source = rules.english(family, f"{keys[elem]}/{'@' + field if field != TEXT else TEXT}")
            if source is not None and same_text(value, source):
                same.add((elem, field))
    return same


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("export", help="directory of the English export (*.example.xml)")
    parser.add_argument("lang", nargs="?", type=Path, default=LANG, help="translation directory (default: languages/lang-fr)")
    parser.add_argument("--fix", action="store_true", help="rewrite the files in place")
    parser.add_argument("--apostrophes-only", action="store_true", help="leave the spaces before ? ! : ; alone")
    args = parser.parse_args()
    export = roots_in(args.export, ".example.xml")
    if not export:
        parser.error("no table found in the export directory")
    if not list(Path(args.lang).glob("*.fr.xml")):
        parser.error(f"no French table in {args.lang} (to correct the tables: --fix)")
    changed = 0
    for path, text, fixed in fixed_files(export, args.lang, not args.apostrophes_only):
        if fixed == text:
            continue
        changed += 1
        print(f"{'Fixed' if args.fix else 'Would fix'}: {path}")
        if args.fix:
            with open(path, "w", encoding="utf-8", newline="") as handle:
                handle.write(fixed)
    if not changed:
        print("Typography: nothing to correct.")
    else:
        print(f"{changed} file(s) {'rewritten' if args.fix else 'to rewrite; run again with --fix'}.")


if __name__ == "__main__":
    main()
