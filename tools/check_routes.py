"""Replay FrenchRouteTranslator.TranslateCore (FrenchRuntimePostprocessor.cs:159).

Generate one canonical input per pattern on each real route.
Losing that example indicates overlap, not proof that the
rule is unreachable. This checks ordering, not replacement or OuterColor.
Python re.search mirrors Regex.Match for the current subset. Named groups
are converted; Unicode classes, flags and .NET-only constructs may differ.
Fail on unsupported examples rather than silently skipping a rule.
"""
import json
import re
from collections import defaultdict
from re import _parser  # CPython 3.11+; used only to generate examples

ROUTES = {"MessageLog", "Popup", "GameSummary", "MenuOption", "BodyPart", "Possessive"}


def example(tree):
    parts = []
    for op, arg in tree:
        if op == _parser.LITERAL:
            parts.append(chr(arg))
        elif op == _parser.ANY:
            parts.append("x")
        elif op == _parser.NOT_LITERAL:
            parts.append("x" if arg != ord("x") else "y")
        elif op == _parser.IN:
            kind, value = arg[0]
            if kind == _parser.RANGE:
                parts.append(chr(value[0]))
            elif kind == _parser.NEGATE:
                parts.append("x")
            else:
                parts.append(example(arg[:1]))
        elif op == _parser.CATEGORY:
            parts.append({_parser.CATEGORY_DIGIT: "7", _parser.CATEGORY_SPACE: " "}.get(arg, "x"))
        elif op in (_parser.MAX_REPEAT, _parser.MIN_REPEAT):
            minimum, _, subtree = arg
            if minimum:
                sample = example(subtree)
                parts.append("Zed" if sample == "x" and minimum == 1 else sample * minimum)
        elif op == _parser.SUBPATTERN:
            parts.append(example(arg[3]))
        elif op == _parser.BRANCH:
            parts.append(example(arg[1][0]))
        elif op != _parser.AT:
            raise ValueError(f"unsupported regex operation: {op}")
    return "".join(parts)


def check_routes(path, findings):
    rules = json.loads(path.read_text(encoding="utf-8-sig"))["patterns"]
    seen = set()
    earlier = defaultdict(list)
    for rule in rules:
        name = rule["id"]
        if name in seen or not rule["pattern"] or rule["replacement"] is None:
            raise ValueError(f"duplicate or incomplete rule: {name}")
        seen.add(name)
        routes = set(rule.get("routes") or ROUTES)
        for route in sorted(routes - ROUTES):
            findings["R1"].append({"rule": name, "route": route})

        pattern = re.sub(r"\(\?<([A-Za-z_]\w*)>", r"(?P<\1>", rule["pattern"])
        try:
            regex = re.compile(pattern)
            text = example(_parser.parse(pattern))
            if not regex.search(text):
                raise ValueError(f"generated input does not match: {text!r}")
        except (ValueError, re.error) as error:
            raise ValueError(f"{name}: {error}") from error

        winners = {}
        for route in sorted(routes & ROUTES):
            for other, expression in earlier[route]:
                if expression.search(text):
                    winners[route] = other
                    break
            earlier[route].append((name, regex))
        if winners:
            findings["S1"].append({"rule": name, "winners": winners, "example": text})
