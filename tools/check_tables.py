#!/usr/bin/env python3
"""Table and route checks, runnable without the game.

  T1  token multiset parity between a string ID (English source) and its value,
      including adjacent tokens such as =article|spaceAfter==name=; one French
      post-processor, |de or |au, may be added to a token, and the differences
      listed in tools/token-equivalences.json are allowed (translated verb and
      plural parameters, possessive form, thing possessed, French-only tokens)
  T2  literal text changed between two adjacent tokens (e.g. an added space)
  B1  boolean exported as U+25B6 true/false but translated (vrai, faux, ...)
  K1  attribute that the export does not mark as translatable but whose value
      differs from the export (identifier or technical value edited)
  E1  engine lookup fields that the export wrongly marks as translatable
  M1  unbalanced {{ }} colour markup in a translated value
  N1  exported line breaks missing entirely from the translation
  A1  leading French article in a display name
  A2  leading colour block followed by more words (possible modifier)
  A3  unexplained upper-case initial on an object
  A4  article embedded in a zone name
  A5  obsolete name review decision
  G2  missing or ambiguous gender declaration on a named object
  G3  pronoun set that the game cannot read: not an explicit list of forms such as
      il/lui/son, or a list with too many or empty forms
  G1  grammatical gender that the game ignores: xtagGrammar attribute not spelled
      "gender" in lower case, or value that is neither "m" nor "f"
  R1  unknown runtime route
  S1  canonical example matched by an earlier rule
  P1  straight apostrophe in displayed French text (tools/typography.py fixes it)
  P2  no space before ? ! : ; in displayed French text (same)
  L1  glossary term of the English source not translated as translations/glossary.json says
  L2  protected name of the glossary missing from the translation

Exit 1 for new findings. Without --baseline all findings count as new.
"""
import argparse
import json
import os
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from check_routes import check_routes
from glossary import check_glossary
from merge3 import MARK, TOKEN, roots_in, string_keys
from review_names import ARTICLE, named_objects, visible_name
from table_xml import ENGINE_LOOKUPS, structural_slots
from token_equivalence import (canonical, is_contraction, is_french_only, load_rules, token_difference,
                               without_possessors)
from typography import check_typography, displayed_values

BOOLEAN = {"true", "false"}
# Post-processors that only exist in French (VariableReplacers.fr.cs): a translation
# may add one of them to a token, as in =object.the.name|de=. Two on the same token
# would apply one after the other ("à du fouilleur") and are reported.
FRENCH_POSTPROCESSORS = re.compile(r"\|(?:le|de|au|bodypart|category)(?=[|=])")
# Capitals of titles follow other rules in French ("Activate Force Bracelet", « Activer
# le bracelet »), and an article must be in lower case to be contracted
# ("=note.text|initLowerIfArticle|de="): left out of the comparison on both sides.
TITLE_CAPITALS = re.compile(r"\|(?:title|titleCaseWithArticle|initLowerIfArticle)(?=[|=])", re.IGNORECASE)
TOKEN_RULES = load_rules()
# What a character does while speaking: "*shakes =pronouns.possessive= head*".
GESTURE = re.compile(r"\*[^*]+\*")
# A sentence of a source text; a token holds no full stop followed by a space.
SENTENCE = re.compile(r"(?<=[.!?])\s+")
# Read by the French language provider. The game looks the attribute up under this
# exact name, so another spelling ("Gender") or another value is ignored in game.
GENDER = re.compile(r"/xtagGrammar\[\]#\d+/@(gender)$", re.I)
GENDERS = {"m", "f"}
# PronounSet.Get throws on a name without "/" that is not registered, and
# PronounSet.ConstructFromName reads at most eleven forms after these prefixes.
PRONOUN_SET = re.compile(r"/tag\[Name=PronounSet\]#\d+/@Value$")
PRONOUN_SET_PREFIXES = ("plural", "pseudo-plural", "nonperson")
PRONOUN_SET_FORMS = 11
LABELS = {
    "T1": "token multiset mismatch", "T2": "literal changed between adjacent tokens",
    "B1": "translated boolean", "E1": "engine lookup field translated",
    "K1": "non-translatable attribute edited", "M1": "unbalanced colour markup",
    "N1": "lost line breaks", "A1": "leading article in DisplayName",
    "A2": "possible leading colour modifier", "A3": "unexpected upper-case initial",
    "A4": "article in zone name", "A5": "obsolete name decision",
    "G1": "invalid grammatical gender", "G2": "missing or ambiguous gender declaration",
    "G3": "unreadable pronoun set",
    "R1": "unknown route", "S1": "shadowed rule example",
    "P1": "straight apostrophe in displayed text", "P2": "no space before ? ! : ;",
    "L1": "glossary term not followed", "L2": "protected name changed",
}


def leading_colour(value):
    """Only a complete first block, not a nested closing brace, ends the prefix."""
    value = value.strip()
    if not value.startswith('{{'):
        return False
    depth = 0
    for match in re.finditer(r'\{\{|\}\}', value):
        depth += 1 if match[0] == '{{' else -1
        if depth == 0:
            tail = value[match.end():]
            return bool(tail[:1].isspace() and visible_name(tail))
    return False


def name_decisions():
    path = Path(__file__).with_name('reviewed-names.tsv')
    decisions = set()
    for line in path.read_text(encoding='utf-8').splitlines():
        if not line or line.startswith('#'):
            continue
        code, blueprint, name, reason = line.split('\t')
        if code not in ('A1', 'A2', 'A3') or not reason.strip():
            raise ValueError(f'Invalid name decision: {line}')
        if (code, blueprint, name) in decisions:
            raise ValueError(f'Duplicate name decision: {line}')
        decisions.add((code, blueprint, name))
    return decisions


def check_names(lang, findings, decisions):
    unused = decisions.copy()
    # An A1 decision names the table key, not a blueprint: the article belongs to a
    # name the engine never prefixes (a title, a faction, a world).
    kept = []
    for record in findings.get('A1', []):
        key = ('A1', record['key'], record['value'])
        if key in decisions:
            unused.discard(key)
        else:
            kept.append(record)
    if kept:
        findings['A1'] = kept
    else:
        findings.pop('A1', None)
    for path, root in lang.get('objects', []):
        for obj, value in named_objects(root):
            blueprint = obj.get('Name')
            record = {'file': os.path.basename(path), 'blueprint': blueprint, 'value': value}
            grammar = obj.findall('xtagGrammar')
            if len(grammar) != 1 or 'gender' not in grammar[0].attrib:
                findings['G2'].append(record)
            proper = any(tag.get('Proper') == 'true' for tag in grammar)
            checks = {'A2': leading_colour(value), 'A3': visible_name(value)[:1].isupper() and not proper}
            for code, flagged in checks.items():
                if flagged:
                    key = (code, blueprint, value)
                    if key in decisions:
                        unused.discard(key)
                    else:
                        findings[code].append(record)
    for code, blueprint, name in sorted(unused):
        findings['A5'].append({'rule': code, 'blueprint': blueprint, 'value': name})
    for path, root in lang.get('worlds', []):
        for zone in root.iter('zone'):
            value = zone.get('Name', '')
            if ARTICLE.match(visible_name(value)):
                findings['A4'].append({'file': os.path.basename(path), 'value': value})


def string_entries(files):
    for path, root in files:
        for elem in root.iter("string"):
            ident = elem.get("ID")
            if ident is None:
                continue
            value = elem.get("Value") if elem.get("Value") is not None else (elem.text or "")
            yield os.path.basename(path), elem.get("Context") or "", ident, value


def glue(text, source=False):
    """Literal text found between two consecutive tokens, in order.

    In a source, a verb that English glues to its pronoun (They're) counts as written
    after a space, which is how French writes it.
    """
    found = list(TOKEN.finditer(text))
    gaps = []
    for before, after in zip(found, found[1:]):
        gap = text[before.end():after.start()]
        if len(gap) <= 1:
            gaps.append(" " if source and not gap and is_contraction(after.group(), TOKEN_RULES) else gap)
    return gaps


def ident_tokens(ident):
    """Tokens of an English source, in the form they are compared in."""
    return [canonical(TITLE_CAPITALS.sub("", token), TOKEN_RULES) for token in TOKEN.findall(ident)]


def source_tokens(value, possessors=None):
    """Tokens of a translated value as the English source writes them.

    The possessors that the value names with |of are added to possessors.
    """
    tokens = []
    for token in TOKEN.findall(value):
        token, named = without_possessors(token, TOKEN_RULES)
        if possessors is not None:
            possessors.extend(named)
        token = FRENCH_POSTPROCESSORS.sub("", TITLE_CAPITALS.sub("", token))
        if not is_french_only(token, TOKEN_RULES):
            tokens.append(canonical(token, TOKEN_RULES))
    return tokens


def stray_delimiter(text):
    """An extra '=' touches a token; adjacent tokens like =a==b= are valid."""
    literals = TOKEN.split(text)
    return any(s.endswith('=') for s in literals[:-1]) or any(s.startswith('=') for s in literals[1:])


def check_tokens(source, value, location, findings):
    possessors = []
    tokens = source_tokens(value, possessors)
    gestures = [token for gesture in GESTURE.findall(source) for token in ident_tokens(gesture)]
    questions = [token for sentence in SENTENCE.split(source) if sentence.rstrip().endswith("?")
                 for token in ident_tokens(sentence)]
    missing, extra = token_difference(ident_tokens(source), tokens, TOKEN_RULES, gestures, possessors, questions)
    if missing or extra:
        findings["T1"].append({**location, "missing": missing, "extra": extra})
    elif tokens and stray_delimiter(value) and not stray_delimiter(source):
        findings["T1"].append({**location, "extra": ["="]})
    elif not value.strip():
        return
    elif ident_tokens(source) == tokens and glue(source, True) != glue(value) \
            and any(g == "" for g in glue(source, True)):
        findings["T2"].append({**location, "value": value})


def check_strings(export, lang, findings):
    exported = string_keys(export.get("strings", []))
    for name, context, ident, value in string_entries(lang.get("strings", [])):
        location = {"file": name, "context": context, "id": ident}
        check_tokens(ident, value, location, findings)
        if not value.strip():
            continue
        # Compare with the source: a few English IDs are unbalanced themselves.
        if value.count("{{") - value.count("}}") != ident.count("{{") - ident.count("}}"):
            findings["M1"].append({**location, "value": value})
        if "\n" in ident and "\n" not in value and (context, ident) in exported:
            findings["N1"].append(location)


def readable_pronoun_set(value):
    """An explicit list of forms, the only kind that a translation has to write."""
    forms = value.split("/")
    for prefix in PRONOUN_SET_PREFIXES:
        if forms[0] == prefix:
            forms = forms[1:]
    return 2 <= len(forms) <= PRONOUN_SET_FORMS and all(form.strip() for form in forms)


def check_structural(export, lang, findings):
    for family, files in sorted(lang.items()):
        if family == "strings":
            continue
        source = {}
        for _, root in export.get(family, []):
            source.update(dict(structural_slots(root)))
        for path, root in files:
            for key, value in structural_slots(root):
                location = {"file": os.path.basename(path), "key": key}
                if key.endswith("/@DisplayName") and ARTICLE.match(visible_name(value)):
                    findings["A1"].append({**location, "value": value})
                gender = GENDER.search(key)
                if gender and (gender.group(1) != "gender" or value not in GENDERS):
                    findings["G1"].append({**location, "value": value})
                if PRONOUN_SET.search(key) and not readable_pronoun_set(value):
                    findings["G3"].append({**location, "value": value})
                if key.endswith("/@Load") or key not in source:
                    continue
                original = source[key]
                # A token of a description or of a name is compared with the English
                # export, as those of a string are with its ID.
                if TOKEN.search(original) or TOKEN.search(value):
                    check_tokens(original.removeprefix(MARK), value, location, findings)
                record = {**location, "export": original[:80], "value": value[:80]}
                # Body text often starts with a marker on its own indented line.
                # Count only internal breaks there, not the XML formatting.
                text = original.removeprefix(MARK).strip() if key.endswith("/text()") else original
                if "\n" in text and "\n" not in value:
                    findings["N1"].append(location)
                if original.lstrip(MARK).lower() in BOOLEAN and original.startswith(MARK):
                    if value.lower() not in BOOLEAN:
                        findings["B1"].append(record)
                elif ENGINE_LOOKUPS.search(key):
                    if value != original.lstrip(MARK):
                        findings["E1"].append(record)
                elif MARK not in original and value != original and "/@" in key:
                    # Attributes only: text nodes are translatable without a marker in some families.
                    findings["K1"].append(record)
                # Compare with the source, as for the strings: a text may leave a colour open
                # for the code to close (the prefix of a sermon, closed by its postfix).
                if MARK in original and value.count("{{") - value.count("}}") != original.count("{{") - original.count("}}"):
                    findings["M1"].append(record)


def serialize(item):
    return json.dumps(item, ensure_ascii=False, sort_keys=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("export")
    parser.add_argument("lang", type=Path)
    parser.add_argument("--suffix", default=".fr.xml")
    parser.add_argument("--export-suffix", default=".example.xml")
    parser.add_argument("--json")
    parser.add_argument("--baseline", type=Path, help="reviewed findings, one JSON object per line")
    parser.add_argument("--report", type=Path, help="write current findings in baseline format for review")
    args = parser.parse_args()
    export, lang = roots_in(args.export, args.export_suffix), roots_in(args.lang, args.suffix)
    if not export or not lang:
        parser.error("no tables found in export or translation directory")
    findings = defaultdict(list)
    check_strings(export, lang, findings)
    check_structural(export, lang, findings)
    check_names(lang, findings, name_decisions())
    check_routes(args.lang / "ROUTES/rules.tsv", findings)
    check_typography(export, lang, args.lang, findings)
    check_glossary(displayed_values(export, lang), findings)

    for code, label in LABELS.items():
        print(f"{code} {label}: {len(findings.get(code, []))}")
    if args.json:
        with open(args.json, "w", encoding="utf-8") as handle:
            json.dump(findings, handle, ensure_ascii=False, indent=1)
    current = Counter(serialize({"code": code, **item})
                      for code, items in findings.items() for item in items)
    known = Counter()
    if args.baseline:
        with args.baseline.open(encoding="utf-8") as handle:
            known.update(serialize(json.loads(line)) for line in handle if line.strip())
    if args.report:
        with args.report.open("w", encoding="utf-8") as handle:
            for line in sorted(current.elements()):
                print(line, file=handle)
    new, resolved = current - known, known - current
    for status, records in (("NEW", new), ("REMOVE FROM BASELINE", resolved)):
        for line in sorted(records.elements()):
            print(f"{status}: {line}")
    print(f"Findings: {current.total()} total, {new.total()} new, {resolved.total()} resolved.")
    if any(json.loads(line)["code"] in ("P1", "P2") for line in new):
        print("P1 and P2 are corrected by: tools/dev.sh typography --fix")
    sys.exit(1 if new else 0)


if __name__ == "__main__":
    main()
