#!/usr/bin/env python3
"""List the bare possessive tokens that do not say the form of the thing possessed.

A French possessive agrees with the thing possessed (son, sa, ses; leur, leurs;
votre, vos), which a bare token such as =subject.its= does not know. Without a form
parameter the token gives the masculine singular. Each line of the output is one
translated value to review: add :f or :pl where needed (=subject.its:f= dague), or
use =subject.its.item#item= when the object is a token argument.

See docs/french-tokens.md. Usage: tools/list_possessives.py > translations/todo/possessives.jsonl
"""
import json
import os
import sys
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from merge3 import TOKEN, roots_in  # noqa: E402
from table_xml import nodes  # noqa: E402
from token_equivalence import _split, _matches, load_rules  # noqa: E402

LANG = Path(__file__).resolve().parent.parent / "languages" / "lang-fr"


def bare_possessives(value, rules):
    found = []
    for token in TOKEN.findall(value):
        parts = _split(token)
        if not parts or not _matches(parts[0], rules["possessive_keys"]):
            continue
        params = [s for s in parts[1] if s[0] == ":"]
        if not params:
            found.append(token)
    return found


def main():
    rules = load_rules()
    for family, files in sorted(roots_in(LANG, ".fr.xml").items()):
        for path, root in files:
            for key, elem in nodes(root):
                values = [(a, v) for a, v in elem.attrib.items() if a != "ID"]
                if elem.text and elem.text.strip():
                    values.append(("text()", elem.text.strip()))
                for field, value in values:
                    tokens = bare_possessives(value, rules)
                    if tokens:
                        record = {"file": path.name, "key": key + "/" + field, "tokens": tokens, "value": value}
                        if elem.get("Context") is not None:
                            record["context"] = elem.get("Context")
                        print(json.dumps(record, ensure_ascii=False))


if __name__ == "__main__":
    main()
