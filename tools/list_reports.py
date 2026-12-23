"""Read the translation reports that the player wrote with the report key (F8), and find where
each text of the screen comes from.

  list_reports.py EXPORT [LOG ...]            every report of the log(s): time, zone, note,
                                              picture, and each text of the screen with its
                                              table, its key and its English
  list_reports.py EXPORT -n 3 [LOG ...]       report number 3 only
  list_reports.py EXPORT --brief [LOG ...]    one line per report
  list_reports.py EXPORT --unknown [LOG ...]  only the texts whose source was not found

EXPORT is the folder of the English tables (tools/dev.sh passes it). LOG defaults to
Player.log of the game (QUD_DATA_DIR, as in tools/dev.sh). The format of a report is
described in docs/translation-report.md.

A source is looked for as the game does it for the comparison window (FrenchSources.cs), in
this order: the whole text; a table text with tokens (=subject.T=) that can produce the
whole text, and the table texts that the text contains (a description followed by lines
that the code adds, the name of a thing in a sentence); a table text with tokens that can
produce a part of it; the labels of a line that the code assembles. Markup, case,
typographic apostrophes and the kind of a space are ignored. A text without source was
assembled by the code or generated: search it with tools/dev.sh find, or tools/dev.sh routes.
"""
import os
import re
import sys
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from merge3 import roots_in  # noqa: E402
from typography import displayed_values  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
LANG = ROOT / "languages/lang-fr"
LINE = re.compile(r"\[QudFR\] Report (\d+) (begin|zone|text|tmp|log|route|shot|end|note) ?(.*)$")
TOKEN = re.compile(r"=[^=\s]+=")
TMP_TAG = re.compile(
    r"</?(?:color|b|i|u|s|size|sprite|mark|noparse|font|align|line-height|voffset|cspace|indent|nobr|alpha|material|sub|sup)"
    r"(?:[ =][^>]*)?>", re.I)
LABEL_BREAK = re.compile(r"\n|\s[»|]\s|\s::\s")
LABEL_VALUE = re.compile(r"[\s:\d/+\-%#$°.,()\[\]]+$")
EDGE = r"[^\w]*"
MIN_PART = 20
MIN_LITERAL = 8
WHOLE, PART, TEMPLATE, LABEL = "=", "part", "template", "label"


def plain(text):
    """The text as the player reads it: no markup, straight apostrophes, single spaces."""
    text = TMP_TAG.sub("", text or "")
    previous = None
    while previous != text:
        previous, text = text, re.sub(r"\{\{[^|{}]*\|([^{}]*)\}\}", r"\1", text)
    text = re.sub(r"[&^]([&^]|[a-zA-Z](?=\S))", lambda m: m.group(1) if m.group(1) in "&^" else "", text)
    text = text.replace("’", "'").replace("\u00a0", " ").replace("\u202f", " ")
    return re.sub(r"\s+", " ", text).strip()


def fold(text):
    """The form two texts are compared in: plain, and in capitals."""
    return plain(text).upper()


def unescape(text):
    return re.sub(r"\\(.)", lambda m: {"n": "\n", "t": "\t"}.get(m.group(1), m.group(1)), text)


def read_reports(paths):
    """The reports of the logs, in order: a list of dicts."""
    reports = []
    for path in paths:
        current = {}
        with open(path, encoding="utf-8-sig", errors="replace") as log:
            for line in log:
                match = LINE.search(line.rstrip("\n"))
                if not match:
                    continue
                number, kind, rest = int(match.group(1)), match.group(2), match.group(3)
                if kind == "begin":
                    current[number] = {"log": str(path), "number": number, "begin": rest, "texts": [],
                                       "lines": [], "routes": [], "zone": "", "note": "", "shot": ""}
                    reports.append(current[number])
                report = current.get(number)
                if report is None:
                    continue
                if kind in ("text", "tmp"):
                    where, _, text = rest.partition("\t")
                    report["texts"].append((kind, where, unescape(text)))
                elif kind == "log":
                    report["lines"].append(unescape(rest))
                elif kind == "route":
                    report["routes"].append(tuple(unescape(field) for field in rest.split("\t")))
                elif kind in ("zone", "note", "shot"):
                    report[kind] = unescape(rest).replace("\t", " | ")
    return reports


class Sources:
    """Pairs of French and English, to find a text of the screen in them."""

    def __init__(self, entries=()):
        self.whole = defaultdict(list)
        self.parts = []
        self.templates = []
        for table, key, english, french in entries:
            self.add(table, key, english, french)

    @classmethod
    def from_tables(cls, export_dir):
        """The displayed values of the French tables, each with the English of the export."""
        sources = cls()
        export = roots_in(export_dir, ".example.xml")
        for name, where, source, value in displayed_values(export, roots_in(LANG, ".fr.xml")):
            key = where.get("key") or f'{where.get("context") or ""} | {(where.get("id") or "")[:50]}'
            table = name.replace(".fr.xml", "")
            sources.add(table, key, source, value)
            # An attribute may hold several texts between tildes, one of which the game picks.
            if "/@" in key and "~" in (value or "") and (source or "").count("~") == value.count("~"):
                for french, english in zip(value.split("~"), source.split("~")):
                    sources.add(table, key, english, french)
        return sources

    def add(self, table, key, english, french):
        folded = fold(french)
        if not folded or not (english or "").strip():
            return
        entry = (table, key, plain(english), plain(french), folded)
        translated = folded != fold(english)
        if TOKEN.search(folded):
            pieces = [piece.strip() for piece in TOKEN.split(folded)]
            literal = max(pieces, key=len)
            if translated and len(literal) >= MIN_LITERAL:
                pattern = ".+?".join(re.escape(piece) for piece in TOKEN.split(folded))
                self.templates.append((literal, re.compile(pattern, re.S), re.compile(EDGE + pattern + EDGE + "$", re.S),
                                       sum(map(len, pieces)), entry))
            return
        # A text still in English is only found whole; a translated one is the better answer.
        if translated:
            self.whole[folded].insert(0, entry)
            if len(folded) >= MIN_PART:
                self.parts.append(entry)
        else:
            self.whole[folded].append(entry)

    def find(self, text, limit=5):
        """(how, table, key, English, French) for each source found, the surest first."""
        folded = fold(text)
        if not folded:
            return []
        found = [(WHOLE, entry) for entry in self.whole.get(folded, ())]
        if not found:
            sentences, pieces = [], []
            for literal, pattern, whole, fixed, entry in self.templates:
                if literal not in folded:
                    continue
                if whole.match(folded):
                    sentences.append((fixed, entry))
                elif pattern.search(folded):
                    pieces.append((fixed, entry))
            # The template with the most text of its own is the closest.
            best = max((fixed for fixed, _ in sentences), default=0)
            found = [(TEMPLATE, entry) for fixed, entry in sentences if fixed == best]
            inside = [entry for entry in self.parts if len(entry[4]) < len(folded) and entry[4] in folded]
            found += [(PART, entry) for entry in sorted(inside, key=lambda entry: -len(entry[4]))]
            if not found:
                found = [(TEMPLATE, entry) for _, entry in sorted(pieces, key=lambda item: -item[0])]
        if not found:
            lines = "\n".join(plain(line) for line in (text or "").replace("\r", "").split("\n"))
            for piece in LABEL_BREAK.split(lines):
                label = LABEL_VALUE.sub("", piece.strip()).upper()
                if label != folded and sum(map(str.isalpha, label)) >= 2 and label in self.whole:
                    found.append((LABEL, self.whole[label][0]))
        unique, seen = [], set()
        for how, entry in found:
            if entry[2] not in seen:
                seen.add(entry[2])
                unique.append((how, *entry[:4]))
        return unique[:limit]


def short(text, limit=220):
    text = re.sub(r"\s+", " ", text).strip()
    return text if len(text) <= limit else text[:limit] + "…"


def main():
    arguments = sys.argv[1:]
    if not arguments or "-h" in arguments or "--help" in arguments:
        print(__doc__)
        return
    export_dir, arguments = arguments[0], arguments[1:]
    brief, unknown = "--brief" in arguments, "--unknown" in arguments
    only = int(arguments[arguments.index("-n") + 1]) if "-n" in arguments else None
    skip = {arguments.index("-n") + 1} if "-n" in arguments else set()
    paths = [a for i, a in enumerate(arguments) if not a.startswith("-") and i not in skip]
    if not paths:
        data = os.environ.get("QUD_DATA_DIR", os.path.expanduser("~/.config/unity3d/Freehold Games/CavesOfQud"))
        paths = [os.path.join(data, "Player.log")]
    reports = [r for r in read_reports(paths) if only is None or r["number"] == only]
    if not reports:
        print("No translation report in", ", ".join(paths))
        return
    sources = None if brief else Sources.from_tables(export_dir)
    for report in reports:
        print(f'== Report {report["number"]} | {report["begin"]} | {len(report["texts"])} texts'
              + (f' | zone {report["zone"]}' if report["zone"] else ""))
        if report["note"]:
            print(f'   NOTE: {report["note"]}')
        if report["shot"]:
            print(f'   picture: {report["shot"]}')
        if brief:
            continue
        # The sentences that a rule rewrote are sources too: the report holds the last ones.
        rewritten = Sources((f"route {fields[0]}", "", fields[1], fields[2]) for fields in report["routes"] if len(fields) == 3)
        window = None
        for kind, where, text in report["texts"]:
            found = rewritten.find(text) or sources.find(text)
            if unknown and found:
                continue
            # Every window of the game hangs under "UI Manager": the window is the next name.
            parts = where.split("/")
            depth = 2 if parts[0] == "UI Manager" and len(parts) > 2 else 1
            root, rest = "/".join(parts[:depth]), "/".join(parts[depth:])
            if root != window:
                window = root
                print(f"\n  [{window}]")
            print(f'   {"…/" + "/".join(rest.split("/")[-3:]) if rest else root}{" (tmp)" if kind == "tmp" else ""}')
            print(f"     FR {short(plain(text))}")
            for how, table, key, english, french in found:
                print(f"     {how} {table}{' | ' + short(key, 90) if key else ''}")
                if how != WHOLE:
                    print(f"        fr {short(french)}")
                print(f"        EN {short(english)}")
            if not found:
                print("     ? no source in the tables")
        if report["routes"] and not unknown:
            print("\n  [last sentences rewritten by a rule]")
            for fields in report["routes"]:
                print("   " + " | ".join(short(field, 160) for field in fields))
        if report["lines"] and not unknown:
            print("\n  [message log]")
            for line in report["lines"]:
                print("   " + short(plain(line)))
        print()


if __name__ == "__main__":
    main()
