# Translation status

French tables follow the English export of Caves of Qud `lang-experimental`
2.0.212.33 (`tools/export-revision`). The translation is not complete, and most of
it has not been proofread in game.

Figures of 2026-12-22, from the tools named in each line:

| What | Figure | How to get it |
|---|---:|---|
| Exported tables with a French file | 42 of 42 | `translations/todo/missing-table.jsonl` (empty) |
| Exported strings without a French entry | 1 of 10,673 (`CrungleGaze Ability Name`) | `Context` and `ID` of the export compared with the tables |
| Displayed values in the French tables | 24,090 | `tools/typography.py` (`displayed_values`) |
| Values identical to their English source | 2,249, of which 2,158 hold at least one letter; names and values that need no translation are included | same, with `same_text` |
| Strings seen untranslated in game | 3 | `tools/dev.sh todo` |
| Conversations rewritten by hand | 108 of 207; about 1,740 lines are still machine translation | comparison with `b4497cc` |
| Chronicle fragments (`HistorySpice.jsonc`) | 5,765 texts | `tools/typography.py` (`spice_values`) |
| Sentences built by the game's code | 141 rules, 124 of them not yet captured in game | `tools/dev.sh check` |
| Known defects kept for later | 89 (T2 4, M1 7, N1 78) | `tools/check-baseline.jsonl` |

An entry is not a proofread one: outside the rewritten conversations and chronicles, much
of the text is still a first machine translation.

`tools/dev.sh todo` lists what to translate first: the strings that a player has
seen in English. The other lists of `translations/todo/` were written by the last merge
with the game (`tools/merge3.py`) and lose no line as the work advances: the 839 lines of
`new-strings.jsonl` and the 284 of `new-fields.jsonl` are done, except the string above.
The 190 lines of `review.jsonl` (English changed) and the 130 of `tokens.jsonl` have not
been counted again. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to translate a string.

Not measured here: the quality of the French. In 35 of the 153 characters whose lines
address someone, « tu » and « vous » both appear; most are in the conversations still to
rewrite, and a few are intended. The possessives of about 380 values still follow the
English pronoun (`translations/todo/possessives.jsonl`).
