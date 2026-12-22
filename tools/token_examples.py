"""The token table of CONTRIBUTING.md, written from tests/token-examples.tsv.

Usage: tools/token_examples.py [--write]

Without --write, prints the table. With it, replaces the text between the two
"token-examples" comment lines of CONTRIBUTING.md.

Every line of tests/token-examples.tsv is computed with the mod's grammar code by
tests/FrenchGrammar.Tests/TokenExampleTests.cs, so the guide only shows results that
the tests have checked.
"""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
EXAMPLES = ROOT / "tests" / "token-examples.tsv"
GUIDE = ROOT / "CONTRIBUTING.md"
START, END = "<!-- token-examples:start -->", "<!-- token-examples:end -->"


def examples(path=EXAMPLES):
    """[(need, token, subject, argument, expected)] in file order."""
    rows = []
    for number, line in enumerate(Path(path).read_text(encoding="utf-8").splitlines(), 1):
        if not line or line.startswith("#"):
            continue
        fields = line.split("\t")
        if len(fields) != 5:
            raise ValueError(f"{path}:{number}: expected 5 tab-separated fields")
        rows.append(tuple(fields))
    return rows


def _given(subject, argument):
    if subject.startswith('"'):
        text = "«\u00a0" + subject.strip('"') + "\u00a0»"
        return f"{text} + {argument}" if argument else text
    if not subject:
        return argument
    return f"{subject} + {argument}" if argument else subject


def table(rows):
    """Markdown: one line per token, its results side by side."""
    grouped = {}
    for need, token, subject, argument, expected in rows:
        grouped.setdefault((need, token), []).append(f"{_given(subject, argument)} → {expected}")
    lines = ["| Besoin | Jeton | Résultat |", "|---|---|---|"]
    previous = None
    for (need, token), results in grouped.items():
        # GitHub needs \| inside a table, even in code.
        code = "`" + token.replace("|", "\\|") + "`"
        lines.append(f"| {need if need != previous else ''} | {code} | {' ; '.join(results)} |")
        previous = need
    return "\n".join(lines)


def updated(guide, rows):
    """The guide's text with its token table rewritten."""
    start, end = guide.index(START), guide.index(END)
    return guide[:start + len(START)] + "\n" + table(rows) + "\n" + guide[end:]


def main():
    rows = examples()
    if "--write" not in sys.argv[1:]:
        print(table(rows))
        return 0
    text = GUIDE.read_text(encoding="utf-8")
    new = updated(text, rows)
    if new != text:
        GUIDE.write_text(new, encoding="utf-8")
        print(f"Updated: {GUIDE}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
