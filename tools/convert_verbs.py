#!/usr/bin/env python3
"""Convert the English verbs of verb tokens to French in the translated tables.

  =subject.Does:miss= vous avec    ->  =subject.Does:vous manquer= avec
  =subject.Doesly:gently:shake=    ->  =subject.Doesly:doucement:secouer=

The French verb tokens (languages/lang-fr/CODE/VerbReplacers.fr.cs) conjugate a
French verb phrase; GRAMMAR/english-verbs.tsv gives the phrase for each English
verb, GRAMMAR/english-adverbs.tsv the adverbs.

Only values that are already translated are converted: a string whose value differs
from its English ID, an object attribute that differs from the English export.
An untranslated value keeps its English verbs, which the tokens still translate.

Not converted, and listed in the report for a translator:
  - negative, contracted and past forms (don't, cannot, aren't, were), and "do"
    followed by a French negation ("=subject.Does:do= ne semble pas"): the French
    sentence around them was written without them and has to be rewritten;
  - verbs missing from english-verbs.tsv.

A "vous" right after the token is the object of the verb, which French puts first:
it moves into the phrase, unless it is the subject of the next verb ("vous
fermez"). Other words are left where they are.

Usage: tools/convert_verbs.py [--dry-run] [--report FILE]
"""
import argparse
import json
import os
import re
import sys
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from merge3 import MARK, TOKEN, roots_in  # noqa: E402
from table_xml import nodes, rewrite  # noqa: E402
from token_equivalence import _split  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
LANG = ROOT / "languages" / "lang-fr"
GRAMMAR = LANG / "GRAMMAR"

# Verb parameter positions, among the token's own parameters, and adverb position.
VERB_PARAMETERS = {
    "verb": [0], "does": [0], "did": [0], "it.does": [0], "ternaryVerb": [0, 1],
    "doesly": [1], "didly": [1], "doesly.if": [1], "didly.if": [1],
}
ADVERB_PARAMETER = {"doesly": 0, "didly": 0, "doesly.if": 0, "didly.if": 0}
FLAGS = {"afterpronoun", "adverb", "avoidPronoun", "withTitles", "long", "single", "asIfKnown",
         "notAsPossessed", "includeAdjunctNoun", "withIndefiniteArticle"}
# English pronouns compared by avoidPronoun, and the French subject pronoun the token
# now compares with.
PRONOUNS = {"it": "il", "he": "il", "she": "elle", "they": "ils", "you": "vous"}
# Forms whose French sentence has to be rewritten by hand.
MANUAL = {"'re", "'ve", "aren't", "cannot", "can't", "don't", "doesn't", "won't",
          "were", "was", "already"}
FRENCH_INFINITIVE = re.compile(r"(?:er|ir|re|oir)$")
FOLLOWING_VOUS = re.compile(r" vous(?=[\s,.;:!?)]|$)")
# "vous" followed by a verb in the "vous" form is the subject of that verb.
VOUS_SUBJECT = re.compile(r" vous \w+ez\b")
# A French negation after "do": the translation turned "do not" into its own verb.
FOLLOWING_NEGATION = re.compile(r"\s+(?:ne|n[’']|pas)\b")


def read_table(path):
    table = {}
    for line in Path(path).read_text(encoding="utf-8").splitlines():
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        fields = [field.strip() for field in line.split("\t")]
        table[fields[0].lower()] = fields[1]
    return table


def verb_key(name):
    """The verb token key that ends the token name, or None."""
    segments = name.split(".")
    for key in sorted(VERB_PARAMETERS, key=lambda k: -k.count(".")):
        parts = key.split(".")
        if len(segments) < len(parts):
            continue
        tail = segments[len(segments) - len(parts):]
        tail[0] = tail[0][:1].lower() + tail[0][1:]
        if tail == parts:
            return key
    return None


class Converter:
    def __init__(self, verbs, adverbs):
        self.verbs = verbs
        self.adverbs = adverbs

    def token(self, token, notes, following=""):
        """The token with its English verbs in French, and whether it takes one verb.

        following is the text after the token in the value.
        """
        parts = _split(token)
        key = parts and verb_key(parts[0])
        if not key:
            return token, False
        name, segments = parts
        own = []
        for index, segment in enumerate(segments):
            if segment[0] == "|":
                break
            if segment[0] == ":":
                own.append(index)

        for position in VERB_PARAMETERS[key]:
            if position >= len(own):
                continue
            index = own[position]
            english = segments[index][1:]
            if english in FLAGS or not english:
                continue
            lower = english.lower()
            if lower in MANUAL or (lower == "do" and FOLLOWING_NEGATION.match(following)):
                notes.append(("manual", english))
            elif lower in self.verbs:
                segments[index] = ":" + self.verbs[lower]
            elif re.fullmatch(r"[a-z]+", english) and not FRENCH_INFINITIVE.search(english):
                # Already French ("manquer") once converted; otherwise an English verb
                # missing from the table.
                notes.append(("unknown", english))

        adverb = ADVERB_PARAMETER.get(key)
        params = [segments[i][1:] for i in own]
        for i, value in enumerate(params):
            index = None
            if adverb is not None and i == adverb:
                index = own[i]
            elif value == "adverb" and i + 1 < len(params):
                index = own[i + 1]
            elif value == "avoidPronoun" and i + 1 < len(params) and params[i + 1] in PRONOUNS:
                segments[own[i + 1]] = ":" + PRONOUNS[params[i + 1]]
            if index is not None and segments[index][1:].lower() in self.adverbs:
                segments[index] = ":" + self.adverbs[segments[index][1:].lower()]

        single = len(VERB_PARAMETERS[key]) == 1 and key not in ADVERB_PARAMETER and bool(own)
        return "=" + name + "".join(segments) + "=", single

    def value(self, text, notes):
        """A translated value with its verb tokens converted."""
        out, offset = [], 0
        for match in TOKEN.finditer(text):
            converted, single = self.token(match.group(0), notes, text[match.end():])
            out.append(text[offset:match.start()])
            offset = match.end()
            following = FOLLOWING_VOUS.match(text, offset)
            if single and converted != match.group(0) and following \
                    and not text.startswith(" vous vous", offset) and not VOUS_SUBJECT.match(text, offset):
                parts = _split(converted)
                own = [i for i, s in enumerate(parts[1]) if s[0] == ":"]
                segments = parts[1]
                segments[own[0]] = ":vous " + segments[own[0]][1:]
                converted = "=" + parts[0] + "".join(segments) + "="
                offset = following.end()
                notes.append(("moved", "vous"))
            out.append(converted)
        out.append(text[offset:])
        return "".join(out)


def translated_slots(export, lang):
    """(path, root, element, field, value) of every translated value with a token."""
    for path, root in lang.get("strings", []):
        for elem in root.iter("string"):
            field = "Value" if "Value" in elem.attrib else None
            value = elem.get("Value") if field else (elem.text or "")
            if TOKEN.search(value) and value.strip() and value != elem.get("ID"):
                yield path, root, elem, field, value
    for family, files in lang.items():
        if family == "strings":
            continue
        source = {}
        for _, root in export.get(family, []):
            for key, elem in nodes(root):
                for attribute, value in elem.attrib.items():
                    source[f"{key}/@{attribute}"] = value
                if elem.text and elem.text.strip():
                    source[f"{key}/text()"] = elem.text.strip()
        for path, root in files:
            for key, elem in nodes(root):
                fields = [(f"{key}/@{a}", a, v) for a, v in elem.attrib.items()]
                if elem.text and elem.text.strip() and len(elem) == 0:
                    fields.append((f"{key}/text()", None, elem.text))
                for slot, field, value in fields:
                    original = source.get(slot)
                    if original is None or not TOKEN.search(value):
                        continue
                    if value.strip() != original.lstrip(MARK).strip():
                        yield path, root, elem, field, value


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--export", default=None, help="English export (ExampleLanguage)")
    parser.add_argument("--lang", default=str(LANG))
    parser.add_argument("--dry-run", action="store_true")
    parser.add_argument("--report", help="write what was not converted, one JSON object per line")
    args = parser.parse_args()
    if args.export is None:
        revision = (ROOT / "tools" / "export-revision").read_text().strip()
        args.export = str(ROOT / ".translation-cache" / revision / "ExampleLanguage")
    if not Path(args.export).is_dir():
        sys.exit(f"English export not found: {args.export} (run tools/dev.sh export)")

    converter = Converter(read_table(GRAMMAR / "english-verbs.tsv"), read_table(GRAMMAR / "english-adverbs.tsv"))
    export, lang = roots_in(args.export, ".xml"), roots_in(args.lang, ".fr.xml")

    edits, report = {}, []
    counts = {"values": 0, "moved": 0, "manual": 0, "unknown": 0}
    for path, root, elem, field, value in translated_slots(export, lang):
        notes = []
        converted = converter.value(value, notes)
        for kind, word in notes:
            counts[kind] += 1
            if kind != "moved":
                report.append({"file": path.name, "kind": kind, "verb": word,
                               "context": elem.get("Context", ""), "value": value})
        if converted != value:
            counts["values"] += 1
            edits.setdefault(path, (root, {}))[1].setdefault(elem, {})[field] = converted

    for path, (root, changes) in sorted(edits.items()):
        data = rewrite(path, root, changes)
        if not args.dry_run:
            Path(path).write_bytes(data)
    if args.report:
        with open(args.report, "w", encoding="utf-8") as handle:
            for record in report:
                handle.write(json.dumps(record, ensure_ascii=False) + "\n")
    action = "would convert" if args.dry_run else "converted"
    print(f"{action} {counts['values']} value(s) in {len(edits)} file(s); "
          f"{counts['moved']} object 'vous' moved into the verb phrase; "
          f"{counts['manual']} negative, contracted or past form(s) and "
          f"{counts['unknown']} unknown verb(s) left for a translator.")


if __name__ == "__main__":
    main()
