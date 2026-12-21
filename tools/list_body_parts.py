"""List the body part names that have no French.

usage: list_body_parts.py Bodies.xml GRAMMAR-directory Player.log

Compares the part types of the installed game (Bodies.xml) with
languages/lang-fr/GRAMMAR/body-parts.tsv and body-part-modifiers.tsv, then lists
the names that the game displayed without a French form in the last session
("[QudFR] Body part unknown" in Player.log), such as the parts added by another mod.
"""
import pathlib
import re
import sys
import xml.etree.ElementTree as ET


def keys(path):
    lines = (line.strip() for line in path.read_text(encoding="utf-8").splitlines())
    return {line.split("\t")[0].strip().lower() for line in lines if line and not line.startswith("#")}


def main():
    bodies, grammar, player = sys.argv[1], pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3])
    parts, modifiers = keys(grammar / "body-parts.tsv"), keys(grammar / "body-part-modifiers.tsv")

    names, prefixes = set(), set()
    for element in ET.parse(bodies).getroot().iter():
        # A type is displayed by its Name (the type in lower case by default) and
        # its Description (the type by default). An anatomy part can rename both.
        if element.tag in ("bodyparttype", "bodyparttypevariant"):
            attributes = ("Type", "Name", "Description")
        elif element.tag == "part":
            attributes = ("Name", "Description")
        else:
            continue
        names.update(element.get(name).lower() for name in attributes if element.get(name))
        if element.get("DescriptionPrefix"):
            prefixes.add(element.get("DescriptionPrefix").lower())

    missing = sorted(names - parts)
    for name in missing:
        print(f"missing in body-parts.tsv: {name}")
    for prefix in sorted(prefixes - modifiers):
        print(f"missing in body-part-modifiers.tsv: {prefix}")

    unknown = set()
    if player.exists():
        with player.open(encoding="utf-8-sig", errors="replace") as log:
            for line in log:
                match = re.search(r"\[QudFR\] Body part unknown: (.*)$", line.rstrip("\r\n"))
                if match:
                    unknown.add(match.group(1))
    for name in sorted(unknown):
        print(f"displayed in game without French: {name}")

    print(f"Body parts: {len(names)} name(s) in the game data, {len(missing)} missing, "
          f"{len(prefixes - modifiers)} prefix(es) missing, {len(unknown)} unknown name(s) in the last game session.")


if __name__ == "__main__":
    main()
