"""Canonical form of a text token, for comparing a translation with its English source.

The differences a French translation may have with the source are described in
tools/token-equivalences.json. Two tokens
are equivalent when their canonical forms are equal:

  =subject.Does:miss=          =subject.Does:*=
  =subject.Does:vous manquer=  =subject.Does:*=
  =subject.its:f=              =subject.its=
  =subject.the.name's:tête=    =subject.the.name's=

token_difference() compares whole texts and also accepts the additions and
substitutions of that file, which need both sides.
"""
import json
import re
from collections import Counter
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
        "flags": set(data["flags"]),
        "free_defaults": [key.split(".") for key in data["free_defaults"]],
        "possessive_keys": [key.split(".") for key in data["possessive_forms"]["keys"]],
        "possessive_forms": set(data["possessive_forms"]["forms"]),
        "demonstratives": [key.split(".") for key in data["demonstratives"]],
        "genitives": [key.split(".") for key in data["genitives"]],
        # |of#object, |Of#subject:withTitles: the post-processor, its parameters and its possessor.
        "possessor": re.compile(r"\|[%s%s]%s(?::[^:#|=]*)*#([^:#|=]+)(?::[^:#|=]*)*(?=[|=])"
                                % (data["possessor_postprocessor"][0].lower(), data["possessor_postprocessor"][0].upper(),
                                   re.escape(data["possessor_postprocessor"][1:]))),
        "possessive_postprocessors": {"|" + key for key in data["possessive_postprocessors"]},
        "word_first": [key.split(".") for key in data["word_first"]],
        "free_capitals": set(data["free_capitals"]),
        "addable_tokens": set(data["addable_tokens"]),
        "contraction": "=" + data["contractions"],
        "french_only": [key.split(".") for key in data["french_only"]],
        "optional_second": [key.split(".") for key in data["optional_second"]],
        "free_postprocessors": {"|" + key for key in data["free_postprocessors"]},
        "movable_postprocessors": ["|" + key for key in data["movable_postprocessors"]],
        "addable": [key.split(".") for key in data["addable"]],
        "droppable": [key.split(".") for key in data["droppable"]],
        "droppable_in_gestures": [key.split(".") for key in data["droppable_in_gestures"]],
        "droppable_in_questions": [key.split(".") for key in data["droppable_in_questions"]],
        "substitutions": [(_subject_pattern(source), french) for source, french in data["substitutions"]],
    }


def _subject_pattern(source):
    """A substitution source as a pattern whose group is the subject {x}, empty when it names none."""
    if "{x}" not in source:
        return re.compile(re.escape(source) + "()")
    before, after = source.split("{x}")
    return re.compile(re.escape(before) + r"([\w.@$]+)" + re.escape(after))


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
    # =pronouns.Possessive= and =pronouns.possessive= are the same token of a rebuilt sentence.
    subject, dot, rest = name.partition(".")
    if dot and subject in rules["free_capitals"]:
        name = subject + dot + ".".join(_lower_initial(word) for word in rest.split("."))
    # Indexes of the token's own parameters: those before any post-processor.
    own = []
    for index, segment in enumerate(segments):
        if segment[0] == "|":
            break
        if segment[0] == ":":
            own.append(index)

    if _matches(name, rules["free"]):
        # The first parameter of a verb is the verb, whatever it spells: "long" is a flag elsewhere.
        word_first = own[0] if own and _matches(name, rules["word_first"]) else None
        for index in own:
            if index == word_first \
                    or segments[index][1:] not in rules["flags"] and not segments[index][1:].isdigit():
                segments[index] = ":*"
        # The second word of "tour restant:tours restants" is an irregular plural.
        if len(own) == 2 and segments[own[0]] == segments[own[1]] == ":*" \
                and _matches(name, rules["optional_second"]):
            del segments[own[1]]
    elif _matches(name, rules["free_defaults"]):
        # =object.tag:FallPreposition:down=: the name of the tag stays, its default is text.
        for index in own[1:]:
            segments[index] = ":*"
    elif _matches(name, rules["possessive_keys"]) and len(own) == 1 \
            and segments[own[0]][1:] in rules["possessive_forms"]:
        del segments[own[0]]
    elif _matches(name, rules["possessive_keys"]) and not own and len(segments) == 1 \
            and segments[0][0] == "#":
        del segments[0]
    elif _matches(name, rules["demonstratives"]):
        nouns = [index for index in own if segments[index][1:] not in rules["flags"]]
        if len(nouns) == 1:
            del segments[nouns[0]]
    elif _matches(name, rules["genitives"]):
        # The thing possessed, then its colour.
        things = [index for index in own if segments[index][1:] not in rules["flags"]]
        if len(things) <= 2:
            for index in reversed(things):
                del segments[index]
    # The parameters of a post-processor are those that follow it, up to the next one.
    # One without a letter is punctuation, which stays: |wrap:(:) is not |wrap:[:].
    free = False
    for index, segment in enumerate(segments):
        if segment[0] == "|":
            free = segment in rules["free_postprocessors"]
        elif segment[0] == ":" and free and any(character.isalpha() for character in segment):
            segments[index] = ":*"
    return "=" + name + "".join(segments) + "="


def without_possessors(token, rules):
    """A token of a translation without |of#possessor, and the possessors it named."""
    possessors = [match.group(1) for match in rules["possessor"].finditer(token)]
    return (rules["possessor"].sub("", token), possessors) if possessors else (token, [])


def token_difference(source, target, rules, gestures=(), possessors=(), questions=()):
    """Tokens missing from a translation and tokens it adds, as two sorted lists.

    Both arguments are lists of canonical tokens. The additions, omissions and
    substitutions that token-equivalences.json allows are not reported. gestures lists
    the tokens of the source that are written in a gesture (*shakes his head*).
    possessors lists the possessors that the translation names with |of: each stands
    for one possessive token of the source.
    questions lists the tokens of the source that are written in a question.
    """
    missing = Counter(source) - Counter(target)
    extra = Counter(target) - Counter(source)
    # |of#object stands for the possessive of "object", whatever its form. What
    # followed that possessive (|colorSafe) may follow the token that takes its place.
    for possessor in possessors:
        named = next((token for token in missing.elements() if _is_possessive_of(token, possessor, rules)), None)
        if named is None:
            continue
        missing[named] -= 1
        tail = "".join(segment for segment in _split(named)[1] if segment[0] == "|"
                       and segment not in rules["possessive_postprocessors"])
        if tail:
            carried = next((token for token in extra.elements()
                            if token.endswith(tail + "=") and missing[token[:-len(tail) - 1] + "="] > 0), None)
            if carried is not None:
                extra[carried] -= 1
                missing[carried[:-len(tail) - 1] + "="] -= 1
    # |article goes with the word that French writes first: one token of the source
    # loses it and another takes it, and nothing else of the two tokens changes.
    for segment in rules["movable_postprocessors"]:
        while True:
            lost = next((token for token in missing.elements()
                         if extra[_without_segment(token, segment)] > 0), None)
            taken = next((token for token in extra.elements()
                          if missing[_without_segment(token, segment)] > 0), None)
            if lost is None or taken is None:
                break
            missing[lost] -= 1
            extra[_without_segment(lost, segment)] -= 1
            extra[taken] -= 1
            missing[_without_segment(taken, segment)] -= 1
    for token in list(missing.elements()):
        for pattern, french in rules["substitutions"]:
            match = pattern.fullmatch(token)
            if match and extra[french.replace("{x}", match.group(1))] > 0:
                extra[french.replace("{x}", match.group(1))] -= 1
                missing[token] -= 1
                break
    missing -= Counter(token for token in gestures if _is_listed(token, rules["droppable_in_gestures"]))
    missing -= Counter(token for token in questions if _is_listed(token, rules["droppable_in_questions"]))
    lost = [token for token in missing.elements() if not _is_listed(token, rules["droppable"])]
    kept = [token for token in extra.elements()
            if not _is_listed(token, rules["addable"]) and token not in rules["addable_tokens"]]
    return sorted(lost), sorted(kept)


def _without_segment(token, segment):
    """The token without one of its segments ("|article"), or None if it does not have it."""
    parts = _split(token)
    if not parts or segment not in parts[1]:
        return None
    segments = list(parts[1])
    segments.remove(segment)
    return "=" + parts[0] + "".join(segments) + "="


def _subject(token):
    """What a token speaks of: "part" for =part.ordinalName=, "quillsName" for =quillsName=."""
    parts = _split(token)
    return parts[0].split(".")[0] if parts else None


def _is_possessive_of(token, possessor, rules):
    """True for =object.the.name's:withTitles= and for =name|'s=, when the possessor is "object" or "name"."""
    if _subject(token) != possessor:
        return False
    return _is_listed(token, rules["genitives"]) \
        or any(segment in rules["possessive_postprocessors"] for segment in _split(token)[1])


def _is_listed(token, keys):
    parts = _split(token)
    return bool(parts) and _matches(parts[0], keys)


def is_contraction(token, rules):
    """A verb that English glues to its pronoun: =verb:'re:afterpronoun= after =pronouns.Subjective=."""
    return token.startswith(rules["contraction"])

