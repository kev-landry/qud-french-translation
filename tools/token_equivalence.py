"""Canonical form of a text token, for comparing a translation with its English source.

The differences a French translation may have with the source are described in
tools/token-equivalences.json; tools/Validate-Mod.ps1 reads the same file. Two tokens
are equivalent when their canonical forms are equal:

  =subject.Does:miss=          =subject.Does:*=
  =subject.Does:vous manquer=  =subject.Does:*=
  =subject.its:f=              =subject.its=
"""
import json
import re
from pathlib import Path

RULES_FILE = Path(__file__).resolve().parent / "token-equivalences.json"
# A token is its name followed by segments, each led by its delimiter: ":param",
# "#argument" or "|postprocessor", in any order (=subject.ternaryVerb#test:a:b=).
# Parameters after a post-processor belong to it.
SEGMENT = re.compile(r"[:#|][^:#|]*")


def load_rules(path=RULES_FILE):
    with open(path, encoding="utf-8") as handle:
        data = json.load(handle)
    return {
        "free": [key.split(".") for key in data["free_parameters"]],
        "not_free": [key.split(".") for key in data["not_free"]],
        "flags": set(data["flags"]),
        "possessive_keys": [key.split(".") for key in data["possessive_forms"]["keys"]],
        "possessive_forms": set(data["possessive_forms"]["forms"]),
        "french_only": [key.split(".") for key in data["french_only"]],
    }


def _lower_initial(word):
    return word[:1].lower() + word[1:]


def _ends_with(name, key):
    """Whether the token name ends with the key, with or without a capital initial."""
    segments = name.split(".")
    if len(segments) < len(key):
        return False
    tail = segments[len(segments) - len(key):]
    tail[0] = _lower_initial(tail[0])
    return tail == key


def _matches(name, keys):
    return any(_ends_with(name, key) for key in keys)


def _split(token):
    """Name and segments of a token, or None if it is not one."""
    if len(token) < 2 or token[0] != "=" or token[-1] != "=":
        return None
    body = token[1:-1]
    end = len(body)
    for delimiter in ":#|":
        index = body.find(delimiter)
        if index != -1:
            end = min(end, index)
    return body[:end], SEGMENT.findall(body[end:])


def is_french_only(token, rules):
    """A token that only exists in French (=subject.agree:étourdi=)."""
    parts = _split(token)
    return bool(parts) and _matches(parts[0], rules["french_only"])


def canonical(token, rules):
    """The token with the parts a translation may change replaced or removed."""
    parts = _split(token)
    if not parts:
        return token
    name, segments = parts
    # Indexes of the token's own parameters: those before any post-processor.
    own = []
    for index, segment in enumerate(segments):
        if segment[0] == "|":
            break
        if segment[0] == ":":
            own.append(index)

    if _matches(name, rules["free"]) and not _matches(name, rules["not_free"]):
        for index in own:
            if segments[index][1:] not in rules["flags"]:
                segments[index] = ":*"
    elif _matches(name, rules["possessive_keys"]) and len(own) == 1 \
            and segments[own[0]][1:] in rules["possessive_forms"]:
        del segments[own[0]]
    return "=" + name + "".join(segments) + "="
