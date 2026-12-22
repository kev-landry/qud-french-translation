"""Static checks of the route rules (languages/lang-fr/ROUTES/rules.tsv).

R1  a rule names a route that the mod does not feed.
S1  a rule is hidden by an earlier rule of the same route.

The game tries the rules of a route in file order and the first one that applies
wins (languages/lang-fr/CODE/FrenchRoutes.cs). For S1, one canonical input is
generated from each pattern and replayed on the earlier patterns. Losing that
example indicates overlap, not proof that the rule is unreachable; the cases of
tests/routes.tsv, run by the C# tests, name the rule that must win on real texts.

Python re.search mirrors Regex.Match for the subset used by the rules. Named
groups are converted; Unicode classes, flags and .NET-only constructs may differ.
An unsupported construct fails the check rather than silently skipping a rule.
"""
import re
from collections import defaultdict
from re import _parser  # CPython 3.11+; used only to generate examples

# The routes of FrenchRouteRules.Routes.
ROUTES = {"MessageLog", "Popup", "PopupOption", "Landmark", "Description", "NameTag", "Interruption",
          "ChoiceTag", "Dialogue", "Statue", "ParticleText", "ScreenTitle", "Ability", "Journal", "Quest"}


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
        elif op not in (_parser.AT, _parser.ASSERT, _parser.ASSERT_NOT):
            # Anchors and lookarounds consume nothing.
            raise ValueError(f"unsupported regex operation: {op}")
    return "".join(parts)


def read_rules(path):
    """The rules of a rules.tsv file, in order: (id, routes, pattern, replacement)."""
    rules = []
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        fields = [field.strip() for field in line.split("\t")]
        if len(fields) != 4 or not all(fields):
            raise ValueError(f"{path.name}:{number}: expected 4 non-empty tab-separated fields")
        rules.append((fields[0], {route.strip() for route in fields[1].split(",")}, fields[2], fields[3]))
    if not rules:
        raise ValueError(f"{path}: expected at least one route rule")
    return rules


def read_cases(path):
    """The cases of tests/routes.tsv: route, text, expected, rule, source."""
    cases = []
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        fields = [field.strip() for field in line.split("\t")]
        if len(fields) != 5:
            raise ValueError(f"{path.name}:{number}: expected 5 tab-separated fields")
        cases.append(dict(zip(("route", "text", "expected", "rule", "source"), fields)))
    return cases


def check_routes(path, findings):
    seen = set()
    earlier = defaultdict(list)
    for name, routes, source, _ in read_rules(path):
        if name.casefold() in seen:
            raise ValueError(f"duplicate rule: {name}")
        seen.add(name.casefold())
        for route in sorted(routes - ROUTES):
            findings["R1"].append({"rule": name, "route": route})

        pattern = re.sub(r"\(\?<([A-Za-z_]\w*)>", r"(?P<\1>", source)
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


def main():
    """Print how many rules have a test case that was captured in game."""
    import sys
    from pathlib import Path
    rules = [rule[0] for rule in read_rules(Path(sys.argv[1]))]
    cases = read_cases(Path(sys.argv[2]))
    seen_in_game = {case["rule"] for case in cases if not case["source"].startswith("code:")}
    pending = [rule for rule in rules if rule not in seen_in_game]
    print(f"Routes: {len(rules)} rule(s), {len(cases)} test case(s); "
          f"{len(pending)} rule(s) have no case captured in game yet (tools/dev.sh routes).")


if __name__ == "__main__":
    main()
