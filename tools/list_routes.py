"""List the sentences that went through the route rules in a game session.

usage: list_routes.py Player.log [1 to list every text]

With the game option "log string table misses" (tools/dev.sh debug on), the mod
writes to Player.log every text that passes through a route, once, with the rule
that rewrote it or as unmatched (languages/lang-fr/CODE/RoutePatches.fr.cs).

The output is in the format of tests/routes.tsv:

    route <TAB> text <TAB> expected <TAB> rule <TAB> log:<date of the log>

Most unmatched texts are French that came from a table and need nothing. Only
those that look English are listed, unless every text is asked for: a text with
a common English word, or with a lower-case word that the French tables of the
mod never use ("Le fouilleur yawns.").
"""
import datetime
import os
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

APPLIED = re.compile(r"\[QudFR\] Route applied \[(\w+)\] ([\w-]+): ([^\t]*)\t=> ([^\t]*)$")
UNMATCHED = re.compile(r"\[QudFR\] Route unmatched \[(\w+)\]: (.*)$")
MARKUP = re.compile(r"\{\{[^|{}]*\||\}\}|[&^][A-Za-z]")
# Words that French text does not contain: a sentence with one of them was
# assembled in English by the game.
ENGLISH = re.compile(
    r"\b(the|you|your|yours|is|are|was|were|with|from|and|for|has|have|not|this|that|it|its|"
    r"there|can|cannot|will|would|by|into|onto|of|to|at)\b", re.I)
WORD = re.compile(r"[^\W\d_]+(?:[-’'][^\W\d_]+)*")
LANG = Path(__file__).resolve().parent.parent / "languages" / "lang-fr"


def french_words():
    """The words of the French tables and grammar data of the mod, in lower case.

    Identifiers are left out, and so are the values that are still English: a
    string equal to its ID.
    """
    words = set()

    def add(text):
        for word in WORD.findall(text or ""):
            for part in re.split(r"[-’']", word.lower()):
                words.add(part)

    for path in sorted(LANG.glob("*.xml")):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        for element in root.iter():
            text = (element.text or "").strip()
            if text and text != element.get("ID"):
                add(MARKUP.sub("", text))
            for name, value in element.attrib.items():
                if name not in ("ID", "Context", "Name", "Load") and value != element.get("ID"):
                    add(MARKUP.sub("", value))
    for path in sorted(LANG.glob("GRAMMAR/*.tsv")) + sorted(LANG.glob("ROUTES/*.tsv")):
        for line in path.read_text(encoding="utf-8-sig").splitlines():
            if not line.startswith("#"):
                add(" ".join(line.split("\t")[1:]))
    return words


def looks_english(text, french):
    """Whether a text that no rule rewrote has English words left."""
    plain = re.sub(r"=[^=\s]+=", " ", MARKUP.sub("", text))
    if ENGLISH.search(plain):
        return True
    for match in WORD.finditer(plain):
        word = match.group()
        # A capitalised word is a name, which the game may have generated.
        if len(word) < 3 or not word.islower():
            continue
        if any(part and part not in french for part in re.split(r"[-’']", word)):
            return True
    return False


def main():
    path = sys.argv[1]
    show_all = len(sys.argv) > 2 and sys.argv[2] == "1"
    source = "log:" + datetime.date.fromtimestamp(os.path.getmtime(path)).isoformat()
    rewritten, left, other = [], [], 0
    french = None if show_all else french_words()
    with open(path, encoding="utf-8-sig", errors="replace") as log:
        for line in log:
            line = line.rstrip("\r\n")
            match = APPLIED.search(line)
            if match:
                route, rule, text, result = match.groups()
                rewritten.append("\t".join((route, text, result, rule, source)))
                continue
            match = UNMATCHED.search(line)
            if not match:
                continue
            route, text = match.groups()
            if show_all or looks_english(text, french):
                left.append("\t".join((route, text, text, "-", source)))
            else:
                other += 1
    if rewritten:
        print("# Rewritten by a rule: check the French, then keep the line as a test case.")
        print("\n".join(rewritten))
    if left:
        print("# Left as the game wrote them. A sentence that is not in the English export is built")
        print("# in code: write a rule, then put the expected French in the third field and the")
        print("# rule in place of \"-\". A sentence found in the export is translated in its table.")
        print("\n".join(left))
    summary = (f"# {len(rewritten)} sentence(s) rewritten, {len(left)} listed as {'left alone' if show_all else 'left in English'}, "
               f"{other} other text(s) not listed{'' if show_all else ' (--all lists them)'}.")
    if not rewritten and not left and not other:
        summary = "# Nothing logged: run 'tools/dev.sh debug on' with the game closed, then play."
    print(summary, file=sys.stderr)


if __name__ == "__main__":
    main()
