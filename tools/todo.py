"""What to translate first: the strings that a player has seen untranslated.

Usage: tools/todo.py [--record PLAYER_LOG [--session TEXT] [--game VERSION]] [--all]

translations/todo/ holds the lists written when the tables were realigned on a new
game version (docs/updating-to-a-new-game-version.md). They say what is missing, not
what matters. translations/todo/seen-in-game.jsonl adds that: each line is a string
that the game asked for and did not find during a game session, with where it comes
from:

  {"context": ..., "id": ..., "first_seen": "YYYY-MM-DD", "game": "2.0.212.33",
   "session": "start, combat and inventory", "list": "new-strings" or null}

"list" names the realignment list that also holds the string; null means that the
English export does not have it, so that only a game session can find it.

Without option, prints the strings seen in game that still have no French, then the
size of each list. --record adds the misses of a Player.log (tools/dev.sh debug on)
and drops the lines that have been translated since. The other lists are never
changed here.
"""
import argparse
import datetime
import html
import json
import os
import re
import sys
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from merge3 import TOKEN, roots_in  # noqa: E402
from typography import same_text  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
TODO = ROOT / "translations" / "todo"
SEEN = TODO / "seen-in-game.jsonl"
MISS = re.compile(r'String table miss - Lang fr - (?:Context="([^"]*)" )?ID="([^"]*)"')
FIELDS = ("context", "id", "first_seen", "game", "session", "list")


def log_misses(path):
    """[(context, id)] in the order of the log, each once. The log escapes them as XML."""
    found = {}
    with open(path, encoding="utf-8-sig", errors="replace") as log:
        for line in log:
            match = MISS.search(line)
            if match and match.group(2):
                found[(html.unescape(match.group(1) or ""), html.unescape(match.group(2)))] = None
    return list(found)


def game_version(path):
    """The game version a Player.log states, or ""."""
    with open(path, encoding="utf-8-sig", errors="replace") as log:
        for line in log:
            match = re.match(r"Version: (\d+(?:\.\d+)+)\s*$", line)
            if match:
                return match.group(1)
    return ""


def translated(lang_dir):
    """A predicate: whether the game finds a French text for (context, id).

    The game looks for Context and ID, then for ID among the entries without Context
    (2.0.212.33, XRL.Language/Strings.cs:150). An entry that still holds the English
    text is not a translation, unless the text has no word of its own (=term|title=).
    """
    exact, bare = set(), set()
    for _, root in roots_in(lang_dir, ".fr.xml").get("strings", []):
        for elem in root.iter("string"):
            ident = elem.get("ID") or ""
            value = elem.get("Value") if elem.get("Value") is not None else (elem.text or "")
            if same_text(value, ident) and any(char.isalpha() for char in TOKEN.sub("", ident)):
                continue
            exact.add((elem.get("Context") or "", ident))
            if not elem.get("Context"):
                bare.add(ident)
    return lambda context, ident: (context, ident) in exact or ident in bare


def read(path):
    if not Path(path).exists():
        return []
    return [json.loads(line) for line in Path(path).read_text(encoding="utf-8").splitlines() if line.strip()]


def write(path, rows):
    text = "".join(json.dumps({name: row.get(name) for name in FIELDS}, ensure_ascii=False) + "\n" for row in rows)
    Path(path).write_text(text, encoding="utf-8")


def record(rows, misses, is_translated, new_strings, date, game, session):
    """The list with the misses of one session added and the translated lines dropped.

    A string already listed keeps its first line: where it was first seen.
    """
    known = {(row["context"], row["id"]) for row in rows}
    for context, ident in misses:
        if (context, ident) not in known:
            known.add((context, ident))
            rows.append({"context": context, "id": ident, "first_seen": date, "game": game, "session": session,
                         "list": "new-strings" if (context, ident) in new_strings else None})
    return [row for row in rows if not is_translated(row["context"], row["id"])]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--record", type=Path, metavar="PLAYER_LOG")
    parser.add_argument("--session", default="", help="what was played: start, combat, inventory...")
    parser.add_argument("--game", default=None, help="game version of the session (default: the one the log states)")
    parser.add_argument("--all", action="store_true", help="print every string seen, not the first 40")
    args = parser.parse_args()

    is_translated = translated(ROOT / "languages" / "lang-fr")
    rows = read(SEEN)
    if args.record:
        new_strings = {(row["context"], row["new"]) for row in read(TODO / "new-strings.jsonl")}
        before = len(rows)
        rows = record(rows, log_misses(args.record), is_translated, new_strings,
                      datetime.date.today().isoformat(),
                      game_version(args.record) if args.game is None else args.game, args.session)
        write(SEEN, rows)
        print(f"{SEEN.relative_to(ROOT)}: {len(rows)} line(s), {before} before.")

    waiting = [row for row in rows if not is_translated(row["context"], row["id"])]
    print(f"Seen in game, no French yet: {len(waiting)}"
          + (f" ({sum(row['list'] is None for row in waiting)} are not in the English export)" if waiting else ""))
    for row in waiting if args.all else waiting[:40]:
        context = f'Context="{row["context"]}" ' if row["context"] else ""
        mark = " *" if row["list"] is None else ""
        print(f'  {row["first_seen"]}  {context}ID={json.dumps(row["id"], ensure_ascii=False)}{mark}')
    if len(waiting) > 40 and not args.all:
        print(f"  ... {len(waiting) - 40} more: --all")
    print("To translate one: tools/dev.sh find WORDS gives the file and the line to add.")
    if any(row["list"] is None for row in waiting):
        print('* Not in the English export, so "find" does not know it: add to Strings.fr.xml')
        print('  <string Context="..." ID="...">your translation</string>, with this Context and this ID.')
    print()
    print("Lists of the last realignment (translations/todo/):")
    for path in sorted(TODO.glob("*.jsonl")):
        if path != SEEN:
            print(f"  {len(read(path)):5}  {path.name}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
