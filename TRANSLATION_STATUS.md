# Translation status

French tables follow the English export of Caves of Qud `lang-experimental`
2.0.212.33 (`tools/export-revision`). The translation is not complete, and most of
it has not been proofread in game.

Figures of 2026-12-22, from the tools named in each line:

| What | Figure | How to get it |
|---|---:|---|
| Exported tables with a French file | 40 of 42; `DamageTypes` and `PropertyDescriptions` have none | `translations/todo/missing-table.jsonl` |
| Displayed values in the French tables | 22,833 | `tools/typography.py` (`displayed_values`) |
| Values identical to their English source | 2,219, of which 2,131 hold at least one letter; names and values that need no translation are included | same, with `same_text` |
| Exported strings without a French entry | 839 | `translations/todo/new-strings.jsonl` |
| Exported table fields without a French value | 284 | `translations/todo/new-fields.jsonl` |
| Translations whose English source changed | 190 to review, 130 with changed tokens | `review.jsonl`, `tokens.jsonl` |
| Strings seen untranslated in game | 54 | `tools/dev.sh todo` |
| Chronicle fragments (`HistorySpice.jsonc`) | 5,765 texts | `tools/typography.py` (`spice_values`) |
| Sentences built by the game's code | 61 rules, 55 of them not yet captured in game | `tools/dev.sh check` |
| Known defects kept for later | 99 (T2 12, M1 8, N1 79) | `tools/check-baseline.jsonl` |

`tools/dev.sh todo` lists what to translate first: the strings that a player has
seen in English. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to translate one.

Not measured here: the quality of the French. About half of the characters who
speak to the player mix « tu » and « vous » from one line to the next (82 of 170 on
2026-12-21), and the possessives of 468 values still follow the English pronoun
(`translations/todo/possessives.jsonl`).
