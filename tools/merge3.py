#!/usr/bin/env python3
"""Reconcile a translation with two English exports. Write a report by default;
--write also stages complete XML tables and review queues outside the inputs.
"""
import argparse
import difflib
import hashlib
import json
import re
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path

from table_xml import KEYS, indexed_nodes, rewrite

MARK = "▶"
TOKEN = re.compile(r"=[A-Za-z^][^=\n]*?=")


def roots_in(directory, suffix):
    families = defaultdict(list)
    for path in sorted(Path(directory).glob(f"*{suffix}")):
        root = ET.parse(path).getroot()
        families[root.tag.lower()].append((path, root))
    return families


def string_keys(files):
    keys = defaultdict(list)
    for path, root in files:
        for elem in root.iter("string"):
            if "ID" in elem.attrib:
                keys[elem.get("Context", ""), elem.get("ID")].append((path.name, elem))
    return keys


def tokens(text):
    return Counter(TOKEN.findall(text))


def loose(text):
    return " ".join(text.translate(str.maketrans("’‘“”", "''\"\"")).split())


def pair_renames(removed, added, threshold, margin):
    """Only pair IDs with a unique, mutual best match in the same context."""
    forward, reverse = defaultdict(list), defaultdict(list)
    for old in removed:
        for new in added:
            ratio = (1.0 if loose(old) == loose(new) else
                     difflib.SequenceMatcher(None, old, new, autojunk=False).ratio())
            if ratio >= threshold:
                forward[old].append((ratio, new))
                reverse[new].append((ratio, old))
    for old, candidates in forward.items():
        candidates.sort(reverse=True)
        score, new = candidates[0]
        if (any(score - other < margin or score == other for other, _ in candidates[1:]) or
                any(other >= score or score - other < margin
                    for other, name in reverse[new] if name != old)):
            yield old, None, [name for _, name in candidates]
        else:
            yield old, new, []


def migrate_tokens(old, new, value, overrides):
    """Substitute complete tokens simultaneously, preserving French word order.

    For multiple changes require identical English literals around tokens and
    a consistent mapping for repeated tokens. Otherwise require reviewed data.
    """
    if not overrides and tokens(value) == tokens(new):
        return value
    if tokens(value) != tokens(old):
        return None
    if overrides:
        for before, after in overrides.items():
            if before not in value:
                return None
            value = value.replace(before, after)
    else:
        removed = tokens(old) - tokens(new)
        added = tokens(new) - tokens(old)
        if removed.total() == added.total() == 1:
            source, target = next(iter(removed)), next(iter(added))
            if source in tokens(new):
                return None
            mapping = {source: target}
        elif TOKEN.split(old) == TOKEN.split(new):
            pairs = list(zip(TOKEN.findall(old), TOKEN.findall(new), strict=True))
            mapping = dict(pairs)
            if any(mapping[a] != b for a, b in pairs):
                return None
        else:
            return None
        for before, after in mapping.items():
            if before.endswith(("|spaceBefore=", "|before: =")) and " " + after in new:
                mapping[before] = " " + after
            if before.endswith("|spaceAfter=") and after + " " in new:
                mapping[before] = after + " "
        value = TOKEN.sub(lambda match: mapping.get(match[0], match[0]), value)
    return value if tokens(value) == tokens(new) else None


def translation(elem):
    return elem.get("Value", elem.text or "")


def merge_strings(old, new, fr, args, report, edits):
    removed, added = defaultdict(list), defaultdict(list)
    for context, ident in old:
        if (context, ident) not in new:
            removed[context].append(ident)
    for context, ident in new:
        if (context, ident) not in old:
            added[context].append(ident)

    covered = set(fr)
    retired = defaultdict(list)
    reserved = set()
    for context, ids in removed.items():
        pending = set(ids)
        for before, after, candidates in pair_renames(ids, added[context], args.threshold, args.margin):
            pending.remove(before)
            copies = fr.get((context, before))
            if not copies:
                continue
            entry = {"context": context, "old": before}
            if after is None or (context, after) in fr:
                report["ambiguous"].append({**entry, "candidates": candidates or [after]})
                reserved.update((context, name) for name in candidates)
                continue
            entry["new"] = after
            status = "rekeyed" if loose(before) == loose(after) else "review"
            if tokens(before) != tokens(after):
                status = "token-change"
            for filename, elem in copies:
                value = translation(elem)
                updated = value
                rule = args.rules.get(context)
                # Rules can be scoped to one old ID when a context is shared.
                if isinstance(rule, list):
                    rule = next((r["replace"] for r in rule if r["old"] == before), None)
                if rule and not all(literal in value for literal in rule):
                    rule = None
                if status == "token-change" or rule:
                    updated = migrate_tokens(before, after, value, rule)
                elif before.strip() == after and before != after:
                    updated = value.strip()
                if updated is None or (updated != value and "Value" not in elem.attrib and len(elem)):
                    report["blocked"].append({**entry, "file": filename, "value": value})
                    continue
                edits[elem] = {"ID": after}
                if updated != value:
                    edits[elem]["Value" if "Value" in elem.attrib else None] = updated
            covered.add((context, after))
            report[status].append(entry)
        for ident in sorted(pending):
            retired[ident].append(context)

    # A moved context must have exactly one source and one free destination.
    # Never steal a candidate from an ambiguous same-context rename.
    destinations = defaultdict(list)
    for context, ident in new:
        if (context, ident) not in old:
            destinations[ident].append(context)
    suggestions = defaultdict(list)
    for ident, contexts in retired.items():
        targets = destinations[ident]
        for context in contexts:
            copies = fr.get((context, ident), [])
            move = (len(contexts) == len(targets) == 1 and (targets[0], ident) not in covered
                    and (targets[0], ident) not in reserved and bool(copies))
            for filename, elem in copies:
                row = {"context": context, "old": ident, "file": filename, "value": translation(elem)}
                if move:
                    edits[elem] = {"Context": targets[0] or None}
                    report["moved"].append({**row, "newContext": targets[0]})
                else:
                    edits[elem] = None
                    report["deleted"].append(row)
                    suggestions[ident].append({"context": context, "value": row["value"]})
            if move:
                covered.add((targets[0], ident))

    for key in new:
        context, ident = key
        if key not in covered:
            entry = {"context": context, "new": ident}
            if ident in suggestions:
                entry["previous"] = suggestions[ident]
            report["added"].append(entry)
    for context, ident in fr:
        if (context, ident) not in old and (context, ident) not in new:
            report["fr-only"].append({"context": context, "id": ident})


def body(elem):
    """Keep inline markup and its tails together as one translation unit."""
    return ((elem.text or "") + "".join(ET.tostring(child, encoding="unicode")
                                        for child in elem)).strip()


class Structure:
    def __init__(self, files):
        self.elements = defaultdict(list)
        self.slots = defaultdict(list)
        self.translatable = set()
        self.unsafe = set()
        self.parents = {}
        for filename, root in files:
            marked = set()
            inline = set()
            for path, elem, parent, stable in indexed_nodes(root):
                self.elements[path].append(elem)
                self.parents[elem] = parent
                if not stable:
                    self.unsafe.add(path)
                for field, value in elem.attrib.items():
                    key = f"{path}/@{field}"
                    self.slots[key].append((filename.name, elem, value))
                    if MARK in value:
                        self.translatable.add(key)

                text = (elem.text or "").strip()
                if MARK in text or parent in marked:
                    marked.add(elem)
                if parent in inline:
                    inline.add(elem)
                    continue
                # A paragraph may start with a stat and have only a tail.
                # Keep nested paragraphs separate from their layout container.
                if elem.tag == "p" or any((c.tail or "").strip() for c in elem):
                    inline.add(elem)
                    text = body(elem)
                if text.removeprefix(MARK).strip():
                    key = f"{path}/text()"
                    self.slots[key].append((filename.name, elem, text))
                    if elem in marked:
                        self.translatable.add(key)

    def values(self, key):
        return {value for _, _, value in self.slots.get(key, [])}


def merge_structural(family, old_files, new_files, fr_files, report, edits):
    old, new, fr = map(Structure, (old_files, new_files, fr_files))
    unsafe = old.unsafe | new.unsafe | fr.unsafe
    # Follow real parent references: key values can themselves contain slashes.
    deleted = set()
    deferred = set()
    for path, elements in fr.elements.items():
        for elem in elements:
            parent = fr.parents[elem]
            if parent in deleted:
                deleted.add(elem)
            elif parent in deferred:
                deferred.add(elem)
            elif path in old.elements and path not in new.elements and elem.tag in KEYS[family]:
                entry = {"family": family, "key": path}
                if path in unsafe:
                    deferred.add(elem)
                    report["ambiguous"].append({**entry, "reason": "positional or non-unique path"})
                else:
                    deleted.add(elem)
                    edits[elem] = None
                    report["deleted"].append(entry)

    for key in sorted(old.translatable - new.slots.keys()):
        if key not in fr.slots:
            continue
        path, field = key.rsplit("/", 1)
        for filename, elem, value in fr.slots[key]:
            if elem in deleted or elem in deferred:
                continue
            entry = {"family": family, "key": key, "file": filename, "fr": value}
            if path in unsafe or field == "text()" or path not in new.elements:
                report["ambiguous"].append({**entry, "old": sorted(old.values(key)),
                                            "reason": "unconfirmed removal"})
            else:
                edits.setdefault(elem, {})[field[1:]] = None
                report["deleted"].append(entry)

    for key in sorted(new.translatable):
        previous, current = old.values(key), new.values(key)
        if previous == current:
            continue
        if len(current) > 1 or len(previous) > 1:
            report["ambiguous"].append({"family": family, "key": key, "old": sorted(previous),
                                        "new": sorted(current), "reason": "conflicting export copies"})
            continue
        after = next(iter(current))
        entry = {"family": family, "key": key, "new": after}
        if key not in fr.slots:
            report["added"].append(entry)
            continue
        before = next(iter(previous), "")
        for filename, elem, value in fr.slots[key]:
            row = {**entry, "file": filename, "old": before, "fr": value}
            report["review"].append(row)
            if not previous or tokens(before) == tokens(after) or tokens(value) == tokens(after):
                continue
            path, field = key.rsplit("/", 1)
            if field == "text()" and len(elem):
                report["blocked"].append({**row, "reason": "token change in mixed XML content"})
                continue
            updated = migrate_tokens(before, after, value, None)
            if updated is None:
                report["blocked"].append(row)
            elif updated != value:
                if field == "text()":
                    updated = elem.text.replace(value, updated, 1)
                    field = None
                else:
                    field = field[1:]
                edits.setdefault(elem, {})[field] = updated
                report["structural-tokens"].append(row)


def queues(report):
    yield "deleted", [row for row in report["deleted"] if "context" in row]
    yield "moved", report["moved"]
    yield "review", report["review"] + report["token-change"]
    changes = report["token-change"] + report["structural-tokens"]
    yield "tokens", [{**{k: item[k] for k in ("context", "key") if k in item},
                      "source": item["new"],
                      "old": TOKEN.findall(item["old"]), "new": TOKEN.findall(item["new"]),
                      "status": "applied"} for item in changes]
    yield "new-strings", [entry for entry in report["added"] if "context" in entry]
    yield "new-fields", [entry for entry in report["added"] if "family" in entry]
    yield "ambiguous", [row for row in report["ambiguous"] if "context" in row]
    yield "ambiguous-fields", [row for row in report["ambiguous"] if "family" in row]
    for name in ("fr-only", "missing-table"):
        yield name, report[name]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("old", "new", "fr", "out"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--suffix", default=".fr.xml")
    parser.add_argument("--export-suffix", default=".example.xml")
    parser.add_argument("--threshold", type=float, default=0.80)
    parser.add_argument("--margin", type=float, default=0.05)
    parser.add_argument("--rules", type=Path, help="reviewed literal replacements by context (JSON)")
    parser.add_argument("--write", action="store_true", help="stage XML and work lists in --out")
    args = parser.parse_args()
    args.rules = json.loads(args.rules.read_text(encoding="utf-8")) if args.rules else {}
    for path in (args.old, args.new, args.fr):
        if args.out.resolve().is_relative_to(path.resolve()) or path.resolve().is_relative_to(args.out.resolve()):
            parser.error("use an output directory separate from all inputs")
    old, new = (roots_in(path, args.export_suffix) for path in (args.old, args.new))
    fr = roots_in(args.fr, args.suffix)
    if not all(tables.get("strings") for tables in (old, new, fr)):
        parser.error("expected string tables in all three input directories")
    report, edits = defaultdict(list), {}
    merge_strings(*(string_keys(group["strings"]) for group in (old, new, fr)), args, report, edits)
    string_edits = len(edits)
    for family in sorted((set(old) | set(new)) - {"strings"}):
        if family not in fr:
            if family in new:
                report["missing-table"].append({"family": family, "files": [p.name for p, _ in new[family]]})
        elif family not in new or family not in KEYS:
            report["blocked"].append({"family": family, "reason": "missing family or unknown schema"})
        else:
            merge_structural(family, old[family], new[family], fr[family], report, edits)

    outputs = {}
    for files in fr.values():
        for path, root in files:
            changes = {elem: edits[elem] for elem in root.iter() if elem in edits}
            try:
                data = rewrite(path, root, changes)
                ET.fromstring(data)
            except (ValueError, ET.ParseError) as error:
                report["blocked"].append({"file": path.name, "reason": str(error)})
                continue
            outputs[path.name] = data
    summary = {k: len(v) for k, v in sorted(report.items())}
    digests = {name: hashlib.sha256(data).hexdigest() for name, data in outputs.items()}
    args.out.mkdir(parents=True, exist_ok=True)
    result = {"summary": summary, "sha256": digests, "details": report}
    (args.out / "merge-report.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("summary:", summary)
    print(f"XML edits: {len(edits)} (strings: {string_edits}, structural: {len(edits)-string_edits})")
    if report["blocked"]:
        parser.error("unresolved changes: see blocked in merge-report.json; no tables written")
    if args.write:
        for name, data in outputs.items():
            (args.out / name).write_bytes(data)
        todo = args.out / "todo"
        todo.mkdir(exist_ok=True)
        for name, rows in queues(report):
            with (todo / (name + ".jsonl")).open("w", encoding="utf-8") as handle:
                for row in rows:
                    print(json.dumps(row, ensure_ascii=False), file=handle)


if __name__ == "__main__":
    main()
