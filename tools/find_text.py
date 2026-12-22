"""Find where a text seen in game is translated: tools/dev.sh find "a few words".

Usage: tools/find_text.py EXPORT_DIR [--lang LANG_DIR] [--limit N] WORDS...

The words are looked for, whatever their case, accents and apostrophes, in the
French text, in the English source and in the Context of every displayed value: the
tables of languages/lang-fr, HistorySpice.jsonc, and the strings of the English
export that have no French entry yet. Colour markup is ignored.

A token (=subject.Does:roll=) is not text: the game puts a name or a verb there. When
the words are not found as they are, up to three words at their start or at their end
are taken as what a token gave: "the snapjaw rolls on the ground" finds
"=subject.Does:roll= on the ground!". The results that needed no such guess come first.

Each result gives the file and the line to edit, with the part of the English source
and of the French text where the words are. A field of a table that has no French
value yet is named by its path in the table. For a string without French, the result
gives the line to add: the game looks a string up by Context and ID, then by ID among the
entries that have no Context (2.0.212.33, XRL.Language/Strings.cs:150).
"""
import argparse
import json
import os
import re
import sys
import unicodedata
from pathlib import Path
from xml.parsers import expat
from xml.sax.saxutils import escape, quoteattr

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from merge3 import MARK, TOKEN, roots_in  # noqa: E402
from table_xml import nodes, structural_slots  # noqa: E402
from typography import APOSTROPHE, displayed_values, same_text, spice_values  # noqa: E402

MARKUP = re.compile(r"\{\{[^|{}\n]*\||\}\}|[&^][A-Za-z]")


def plain(text):
    """Text as a player would type it: no markup, case, accent or apostrophe style."""
    text = MARKUP.sub("", text).replace(APOSTROPHE, "'").replace("\u00a0", " ")
    text = "".join(char for char in unicodedata.normalize("NFD", text) if not unicodedata.combining(char))
    return " ".join(text.casefold().split())


def rank(words, text):
    """How well a text holds the words: 0 as they are, n without n words at one end
    that a token of the text would give, None when it does not hold them."""
    if " ".join(words) in plain(text):
        return 0
    parts = [plain(part) for part in TOKEN.split(MARKUP.sub("", text))]
    for skipped in range(1, 4):
        # What remains must be long enough not to match everywhere ("the ground").
        if len(words) - skipped < (2 if skipped == 1 else 3):
            break
        rest, head = " ".join(words[skipped:]), " ".join(words[:-skipped])
        if any(part.startswith(rest) for part in parts[1:]) or any(part.endswith(head) for part in parts[:-1]):
            return skipped
    return None


def best(words, *texts):
    ranks = [found for found in (rank(words, text) for text in texts if text) if found is not None]
    return min(ranks) if ranks else None


def excerpt(text, wanted, width=160):
    """One line of at most width characters, around the words when they are there."""
    text = " ".join(text.split())
    if len(text) <= width:
        return text
    # plain() keeps the length of a text without markup or decomposed accents closely
    # enough to centre the excerpt.
    at = max(plain(text).find(wanted), 0)
    start = max(0, min(at - width // 3, len(text) - width))
    return ("…" if start else "") + text[start:start + width].strip() + ("…" if start + width < len(text) else "")


def element_lines(path):
    """[start tag line, text line, tail line] of each element of a file, in document order.

    The lines are those of the parser, so that two values with the same text, or a
    text that starts like another, get their own line.
    """
    lines, open_elements, closed = [], [], [None]
    parser = expat.ParserCreate()

    def start(name, attributes):
        lines.append([parser.CurrentLineNumber, None, None])
        open_elements.append(len(lines) - 1)
        closed[0] = None

    def end(name):
        closed[0] = open_elements.pop()

    def data(text):
        if not text.strip():
            return
        if closed[0] is not None:
            lines[closed[0]][2] = lines[closed[0]][2] or parser.CurrentLineNumber
        elif open_elements:
            lines[open_elements[-1]][1] = lines[open_elements[-1]][1] or parser.CurrentLineNumber

    parser.StartElementHandler, parser.EndElementHandler, parser.CharacterDataHandler = start, end, data
    parser.Parse(Path(path).read_bytes(), True)
    return lines


class Lines:
    """Where each displayed value of the French tables is written."""

    def __init__(self, lang):
        self.keys, self.strings = {}, {}
        for files in lang.values():
            for path, root in files:
                name = os.path.basename(path)
                # nodes() walks the elements in document order, the root left out.
                for (key, elem), found in zip(nodes(root), element_lines(path)[1:], strict=True):
                    self.keys[name, key] = found
                    if elem.tag == "string":
                        self.strings.setdefault((name, elem.get("Context") or "", elem.get("ID")), found[0])

    def of(self, name, location):
        if "id" in location:
            return self.strings.get((name, location["context"], location["id"]))
        key, _, field = location["key"].rpartition("/")
        found = self.keys.get((name, key))
        if found is None:
            return None
        return {"text()": found[1], "tail()": found[2]}.get(field, found[0]) or found[0]


def results(export_dir, lang_dir, query):
    """The results, those that hold the words as they are first."""
    found = list(_results(export_dir, lang_dir, plain(query).split()))
    return sorted(found, key=lambda item: item["skipped"])


def _results(export_dir, lang_dir, words):
    export, lang = roots_in(export_dir, ".example.xml"), roots_in(lang_dir, ".fr.xml")
    wanted = " ".join(words)
    lines = Lines(lang)

    for name, location, source, value in displayed_values(export, lang):
        skipped = 0 if wanted in plain(location.get("context", "")) else best(words, value, source)
        if skipped is None:
            continue
        where = lines.of(name, location)
        if "id" in location:
            label = f'Context="{location["context"]}"' if location["context"] else ""
        else:
            label = location["key"]
        state = "not translated: still the English text" if source is not None and same_text(value, source) else "translated"
        yield {"file": name, "line": where, "state": state, "label": label, "english": source, "french": value,
               "skipped": skipped}

    spice = Path(lang_dir) / "HistorySpice.jsonc"
    if spice.exists():
        text = spice.read_text(encoding="utf-8-sig").splitlines()
        seen = set()
        for location, value in spice_values(spice):
            if wanted in plain(value) and value not in seen:
                seen.add(value)
                # A fragment is one JSON string on its own line.
                literal = json.dumps(value, ensure_ascii=False)
                where = next((number for number, line in enumerate(text, 1) if line.strip().rstrip(",") == literal), None)
                yield {"file": spice.name, "line": where, "state": "translated",
                       "label": location["key"], "english": None, "french": value, "skipped": 0}

    # Strings of the export without French: by Context and ID, then by ID alone,
    # as the game looks them up.
    french, anywhere = set(), set()
    for _, root in lang.get("strings", []):
        for _, elem in nodes(root):
            if elem.tag == "string":
                french.add((elem.get("Context") or "", elem.get("ID")))
                if not elem.get("Context"):
                    anywhere.add(elem.get("ID"))
    for path, root in export.get("strings", []):
        table = os.path.basename(path).replace(".example.xml", ".fr.xml")
        for _, elem in nodes(root):
            ident, context = elem.get("ID"), elem.get("Context") or ""
            if elem.tag != "string" or ident is None or (context, ident) in french or ident in anywhere:
                continue
            skipped = 0 if wanted in plain(context) else rank(words, ident)
            if skipped is None:
                continue
            attributes = (f"Context={quoteattr(context)} " if context else "") + f"ID={quoteattr(ident)}"
            # The line to add holds the English text: its tokens are there to keep, and
            # a line left as it is shows what the game shows today.
            yield {"file": table, "line": None, "state": "missing: no French entry", "label": f'Context="{context}"',
                   "english": ident, "french": None, "skipped": skipped,
                   "add": f"<string {attributes}>{escape(ident)}</string>"}

    # Fields of the other exported tables that the French table does not have.
    for family, files in sorted(export.items()):
        if family == "strings":
            continue
        french = {key for _, root in lang.get(family, []) for key, _ in structural_slots(root)}
        for path, root in files:
            table = os.path.basename(path).replace(".example.xml", ".fr.xml")
            for key, value in structural_slots(root):
                # The export marks the attributes to translate; a text always is one.
                english = value.replace(MARK, "").strip()
                if not english or key in french or not (MARK in value or key.endswith("/text()")):
                    continue
                skipped = rank(words, english)
                if skipped is not None:
                    yield {"file": table, "line": None, "state": "missing: no French value in this table",
                           "label": key, "english": english, "french": None, "skipped": skipped}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("export", type=Path)
    parser.add_argument("--lang", type=Path, default=Path(__file__).resolve().parents[1] / "languages" / "lang-fr")
    parser.add_argument("--limit", type=int, default=15)
    parser.add_argument("words", nargs="+")
    args = parser.parse_args()
    query = " ".join(args.words)
    if len(plain(query)) < 3:
        sys.exit("find: give at least three characters.")

    root = Path(__file__).resolve().parents[1]
    try:
        shown_dir = args.lang.resolve().relative_to(root)
    except ValueError:
        shown_dir = args.lang
    count = 0
    for count, found in enumerate(results(args.export, args.lang, query), 1):
        if count > args.limit:
            continue
        where = f"{shown_dir}/{found['file']}" + (f":{found['line']}" if found["line"] else "")
        guess = f"; without {found['skipped']} word(s) that a token gives" if found["skipped"] else ""
        print(f"{where}  [{found['state']}{guess}]")
        if found["label"]:
            print(f"  where    {found['label']}")
        if found["english"] is not None:
            print(f"  English  {excerpt(found['english'], plain(query))}")
        if found["french"] is not None:
            print(f"  French   {excerpt(found['french'], plain(query))}")
        if "add" in found:
            print(f"  add      {found['add']}")
        print()
    if not count:
        print(f'Nothing found for "{query}". Try fewer words that follow each other, without the name of a creature')
        print("or of an object and without the verb that follows it: the game puts them in the sentence.")
        print("A sentence that the game builds in its code is not in a table (docs/route-rules.md).")
        return 1
    if count > args.limit:
        print(f"{count - args.limit} more result(s): give more words, or --limit {count}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
