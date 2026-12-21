#!/usr/bin/env python3
"""Three-way merge of a Caves of Qud language mod against a new game export.

Inputs: the previous English export (the one the translation was made from),
the new English export, and the validated translation. Nothing is written in
place: the merged tables go to --out, and only when --write is given.

Two key models are used:
  * strings family (root <strings>): key = (Context, ID). The ID is the English
    source text, so an edited source shows up as one key removed and one key
    added under the same Context; they are paired by similarity.
  * every other family: structural key = element path with the engine key
    attributes (Name / ID / Key / ...) plus the attribute or text slot. The
    translatable slots are the ones the export marks with U+25B6.

Statuses reported:
  kept          key unchanged between exports, translation kept
  rekeyed       source changed only by whitespace / typographic quotes: the
                translation is moved to the new key automatically
  review        source text changed: translation moved to the new key and
                listed for human review (never silently trusted)
  token-change  as review, and the =token= multiset of the source changed
  added         new key without translation (falls back to English in game)
  deleted       key removed from the game: translation dropped from the table
  ambiguous     several plausible pairings: nothing is changed, human decision
  fr-only       translated key unknown to both exports: kept, listed

Usage:
  merge3.py --old DIR --new DIR --fr DIR --out DIR [--suffix .fr.xml] [--write]
"""
import argparse
import difflib
import hashlib
import json
import os
import re
import sys
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict

MARK = "\u25b6"
TOKEN = re.compile(r"=[A-Za-z^][^=\n]*?=")
KEY_ATTRS = ("Name", "ID", "Key", "Type", "Command", "Class", "Value", "Tile")
# Composite keys, as declared by the engine itself in its [LanguageXml] schema
# (attributes flagged IsKey), e.g. WorldFactory.GetLanguageXml() for <zone>.
TAG_KEYS = {"zone": ("Level", "x", "y")}
START_TAG = re.compile(r"<string\b((?:[^>\"']|\"[^\"]*\"|'[^']*')*?)(/?)>", re.S)
ATTR = re.compile(r"([A-Za-z_:][\w:.-]*)\s*=\s*(\"[^\"]*\"|'[^']*')", re.S)


def xml_unescape(value):
    value = re.sub(r"&#x([0-9A-Fa-f]+);", lambda m: chr(int(m.group(1), 16)), value)
    value = re.sub(r"&#([0-9]+);", lambda m: chr(int(m.group(1))), value)
    for entity, char in (("&lt;", "<"), ("&gt;", ">"), ("&quot;", '"'), ("&apos;", "'"), ("&amp;", "&")):
        value = value.replace(entity, char)
    return value


def xml_escape_attr(value):
    value = value.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace('"', "&quot;")
    return value.replace("\n", "&#10;").replace("\t", "&#9;")


def tokens(text):
    return Counter(TOKEN.findall(text or ""))


def loose(text):
    """Normalisation used to recognise purely cosmetic source edits."""
    text = (text or "").replace("\u2019", "'").replace("\u2018", "'").replace("\u201c", '"').replace("\u201d", '"')
    return re.sub(r"\s+", " ", text).strip()


def roots_in(directory, suffix):
    """Map root element name -> list of (path, parsed root) for one directory."""
    families = defaultdict(list)
    for name in sorted(os.listdir(directory)):
        if not name.endswith(suffix):
            continue
        path = os.path.join(directory, name)
        root = ET.parse(path).getroot()
        families[root.tag.lower()].append((path, root))
    return families


# ---------------------------------------------------------------- strings

def string_keys(files):
    keys = {}
    for path, root in files:
        for elem in root.iter("string"):
            if elem.get("ID") is None:
                continue
            keys[(elem.get("Context") or "", elem.get("ID"))] = os.path.basename(path)
    return keys


def pair_renames(removed, added, threshold, margin):
    """Pair removed and added IDs of one Context. Returns (pairs, ambiguous)."""
    pairs, ambiguous = [], []
    scores = []
    for old in removed:
        for new in added:
            if loose(old) == loose(new):
                ratio = 1.0
            else:
                ratio = difflib.SequenceMatcher(None, old, new, autojunk=False).ratio()
            if ratio >= threshold:
                scores.append((ratio, old, new))
    by_old, by_new = defaultdict(list), defaultdict(list)
    for ratio, old, new in scores:
        by_old[old].append((ratio, new))
        by_new[new].append((ratio, old))
    used_new = set()
    for old, candidates in by_old.items():
        candidates.sort(reverse=True)
        best_ratio, best_new = candidates[0]
        rivals = [c for c in candidates[1:] if best_ratio - c[0] < margin]
        reverse = sorted(by_new[best_new], reverse=True)
        reverse_rivals = [c for c in reverse if c[1] != old and best_ratio - c[0] < margin]
        if rivals or reverse_rivals or best_new in used_new:
            ambiguous.append({"old": old, "candidates": [new for _, new in candidates[:4]]})
        else:
            used_new.add(best_new)
            pairs.append((old, best_new, best_ratio))
    return pairs, ambiguous


def merge_strings(old_files, new_files, fr_files, args, report):
    old_keys, new_keys = string_keys(old_files), string_keys(new_files)
    fr_keys = string_keys(fr_files)
    removed, added = defaultdict(list), defaultdict(list)
    for context, ident in old_keys:
        if (context, ident) not in new_keys:
            removed[context].append(ident)
    for context, ident in new_keys:
        if (context, ident) not in old_keys:
            added[context].append(ident)

    rekey, drop = {}, set()
    for context in sorted(set(removed) | set(added)):
        pairs, ambiguous = pair_renames(removed.get(context, []), added.get(context, []),
                                        args.threshold, args.margin)
        paired_old = {old for old, _, _ in pairs}
        paired_new = {new for _, new, _ in pairs}
        ambiguous_old = {item["old"] for item in ambiguous}
        for old, new, ratio in pairs:
            if (context, old) not in fr_keys or (context, new) in fr_keys:
                continue  # nothing to carry, or already carried by a previous run
            if loose(old) == loose(new):
                status = "rekeyed"
            elif tokens(old) != tokens(new):
                status = "token-change"
            else:
                status = "review"
            rekey[(context, old)] = new
            report[status].append({"context": context, "old": old, "new": new, "similarity": round(ratio, 3)})
        for item in ambiguous:
            if (context, item["old"]) in fr_keys:
                report["ambiguous"].append({"context": context, **item})
        for old in removed.get(context, []):
            if old not in paired_old and old not in ambiguous_old and (context, old) in fr_keys:
                drop.add((context, old))
                report["deleted"].append({"context": context, "old": old})
        for new in added.get(context, []):
            if new not in paired_new and (context, new) not in fr_keys:
                report["added"].append({"context": context, "new": new})
    for key in new_keys:
        if key in old_keys and key not in fr_keys:
            report["added"].append({"context": key[0], "new": key[1], "note": "already missing before"})
    for key in fr_keys:
        if key not in old_keys and key not in new_keys:
            report["fr-only"].append({"context": key[0], "id": key[1]})
    report["kept"] = sum(1 for key in fr_keys if key in new_keys and key not in rekey)

    outputs = {}
    for path, _ in fr_files:
        text = open(path, encoding="utf-8-sig", newline="").read()
        outputs[os.path.basename(path)] = rewrite_strings(text, rekey, drop)
    return outputs


def rewrite_strings(text, rekey, drop):
    """Edit <string> elements textually so that untouched bytes stay identical."""
    out, position = [], 0
    for match in START_TAG.finditer(text):
        attrs = {m.group(1): m for m in ATTR.finditer(match.group(1))}
        if "ID" not in attrs:
            continue
        ident = xml_unescape(attrs["ID"].group(2)[1:-1])
        context = xml_unescape(attrs["Context"].group(2)[1:-1]) if "Context" in attrs else ""
        key = (context, ident)
        if key in drop:
            end = match.end()
            if not match.group(2):
                end = text.index("</string>", end) + len("</string>")
            line_start = text.rfind("\n", 0, match.start()) + 1
            start = line_start if text[line_start:match.start()].strip() == "" else match.start()
            if text[end:end + 2] == "\r\n":
                end += 2
            elif text[end:end + 1] == "\n":
                end += 1
            out.append(text[position:start])
            position = end
        elif key in rekey:
            value = attrs["ID"]
            start = match.start(1) + value.start(2)
            end = match.start(1) + value.end(2)
            out.append(text[position:start])
            out.append('"' + xml_escape_attr(rekey[key]) + '"')
            position = end
    out.append(text[position:])
    return "".join(out)


# ------------------------------------------------------ structural families

def structural_slots(root):
    """Yield (key, value) for every translatable or keyed slot of a document."""
    def walk(elem, path):
        counts = Counter()
        for child in elem:
            if child.tag in TAG_KEYS:
                ident = ",".join(f"{a}={child.get(a)}" for a in TAG_KEYS[child.tag])
            else:
                ident = next((f"{a}={child.get(a)}" for a in KEY_ATTRS
                              if child.get(a) and not child.get(a).startswith(MARK)), "")
            label = f"{child.tag}[{ident}]"
            counts[label] += 1
            child_path = f"{path}/{label}#{counts[label]}"
            for name, value in child.attrib.items():
                yield f"{child_path}/@{name}", value
            if child.text and child.text.strip():
                yield f"{child_path}/text()", child.text.strip()
            yield from walk(child, child_path)
    yield from walk(root, root.tag.lower())


def merge_structural(family, old_files, new_files, fr_files, report):
    def collect(files):
        slots = {}
        for _, root in files:
            slots.update(dict(structural_slots(root)))
        return slots
    old, new, fr = collect(old_files), collect(new_files), collect(fr_files)
    for key, value in new.items():
        if not value.startswith(MARK) and MARK not in value:
            continue
        if key in old and old[key] != value and key in fr:
            report["review"].append({"family": family, "key": key, "old": old[key], "new": value, "fr": fr[key]})
        elif key not in old and key not in fr:
            report["added"].append({"family": family, "key": key, "new": value})
    for key, value in old.items():
        if MARK in value and key not in new and key in fr:
            report["deleted"].append({"family": family, "key": key, "old": value})


# ------------------------------------------------------------------- main

def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--old", required=True, help="previous English export directory")
    parser.add_argument("--new", required=True, help="new English export directory")
    parser.add_argument("--fr", required=True, help="translated tables directory (never modified)")
    parser.add_argument("--out", required=True, help="output directory for the report and merged tables")
    parser.add_argument("--suffix", default=".fr.xml")
    parser.add_argument("--export-suffix", default=".example.xml")
    parser.add_argument("--threshold", type=float, default=0.80, help="minimum similarity to pair two IDs")
    parser.add_argument("--margin", type=float, default=0.05, help="closer rivals than this make a pairing ambiguous")
    parser.add_argument("--write", action="store_true", help="write merged tables (default: dry run, report only)")
    args = parser.parse_args()

    if os.path.realpath(args.out) == os.path.realpath(args.fr):
        sys.exit("refusing to write into the translation directory")
    old, new = roots_in(args.old, args.export_suffix), roots_in(args.new, args.export_suffix)
    fr = roots_in(args.fr, args.suffix)
    report = defaultdict(list)
    outputs = merge_strings(old.get("strings", []), new.get("strings", []), fr.get("strings", []), args, report)
    for family in sorted(set(new) | set(old)):
        if family == "strings":
            continue
        if family not in fr:
            report["missing-table"].append({"family": family, "in_old_export": family in old})
            continue
        merge_structural(family, old.get(family, []), new[family], fr[family], report)

    os.makedirs(args.out, exist_ok=True)
    summary = {name: (value if isinstance(value, int) else len(value)) for name, value in sorted(report.items())}
    digests = {}
    for name, text in sorted(outputs.items()):
        digests[name] = hashlib.sha256(text.encode("utf-8")).hexdigest()
        if args.write:
            with open(os.path.join(args.out, name), "w", encoding="utf-8", newline="") as handle:
                handle.write(text)
    with open(os.path.join(args.out, "merge-report.json"), "w", encoding="utf-8") as handle:
        json.dump({"summary": summary, "sha256": digests, "details": report}, handle, ensure_ascii=False, indent=1)
    print("mode:", "write" if args.write else "dry run")
    print("summary:", json.dumps(summary, ensure_ascii=False))
    for name, digest in digests.items():
        print(f"  {name}: sha256 {digest[:16]}")
    changed = [item for s in ("rekeyed", "review", "token-change", "deleted") for item in report[s]]
    # Only the strings family is rewritten; other families are reported for manual handling.
    edits = sum(1 for item in changed if "context" in item)
    print(f"changes detected: {len(changed)} (string table edits: {edits}, reported only: {len(changed) - edits})")


if __name__ == "__main__":
    main()
