"""Glossary checks: a term of translations/glossary.json found in the English source
must be translated as the glossary says.

  L1  English term of "terminology" in the source, none of its French forms in the value
  L2  name of "protected_terms" in the source, missing from the value (never translated)

The glossary sections read here:

  terminology                 English term -> French term
  terminology_variants        English term -> every accepted French form (plural, feminine)
  terminology_casefold_exact  terms that only count when they are the whole source text
                              (a faction named "Molds", not the common noun)
  protected_terms             names that stay as they are in French
  terminology_ignores         term -> [{"source_contains": ..., "reason": ...}]: the term is
                              not checked in a source that contains this text. A reason is
                              required; "context_contains" is a note for the reader.

A term matches whole words, whatever its case; a French form is looked for whatever
its case and its apostrophes. Tokens and markup names are not text. A value that is
still the English source is a missing translation and is not reported here.
"""
import json
import re
from pathlib import Path

from typography import PROTECTED, same_text

GLOSSARY = Path(__file__).resolve().parents[1] / "translations" / "glossary.json"
COLOUR_CODE = re.compile(r"\{\{[^|{}\n]*\||\}\}|[&^][A-Za-z]")


def load(path=GLOSSARY):
    with open(path, encoding="utf-8-sig") as handle:
        data = json.load(handle)
    whole = {term.casefold() for term in data.get("terminology_casefold_exact", [])}
    ignores = data.get("terminology_ignores", {})
    for term, entries in ignores.items():
        for entry in entries:
            if not entry.get("source_contains") or not entry.get("reason", "").strip():
                raise ValueError(f"glossary: an exception for {term!r} needs source_contains and a reason")
    terms = []
    for code, entries in (("L1", data.get("terminology", {})), ("L2", {name: name for name in data.get("protected_terms", [])})):
        for term, french in entries.items():
            forms = data.get("terminology_variants", {}).get(term, [french]) if code == "L1" else [french]
            terms.append({
                "code": code, "term": term, "forms": [_fold(form) for form in forms],
                "whole": term.casefold() in whole,
                # A hyphen joins a compound (Tot-eater), which is another word.
                "pattern": re.compile(r"(?<![\w-])" + re.escape(term) + r"(?![\w-])", 0 if code == "L2" else re.I),
                "ignores": [entry["source_contains"] for entry in ignores.get(term, [])],
            })
    return terms


def _fold(text):
    return text.replace("'", "\u2019").casefold()


def _plain(text):
    """Text without tokens, markup names and colour codes.

    Markup leaves nothing behind, so that a term coloured in part is still the term:
    vigne d’{{B|eau}}. A token or a reference leaves a space: it stands for a word.
    """
    return PROTECTED.sub(" ", COLOUR_CODE.sub("", text))


def check_glossary(values, findings, terms=None):
    """values: (file, location, English source or None, French value), as typography.displayed_values."""
    terms = load() if terms is None else terms
    for name, location, source, value in values:
        if source is None or not value.strip() or same_text(value, source):
            continue
        english, french = _plain(source), _fold(_plain(value))
        for term in terms:
            found = english.strip().casefold() == term["term"].casefold() if term["whole"] else term["pattern"].search(english)
            if not found or any(text in source for text in term["ignores"]):
                continue
            if not any(form in french for form in term["forms"]):
                findings[term["code"]].append({"file": name, **location, "term": term["term"]})
