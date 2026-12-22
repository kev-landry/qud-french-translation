# Translation status

French tables follow the English export of Caves of Qud `lang-experimental`
2.0.212.33 (`tools/export-revision`). The translation is not complete, and most of
it has not been proofread in game.

Figures of 2026-12-22, from the tools named in each line:

| What | Figure | How to get it |
|---|---:|---|
| Exported tables with a French file | 42 of 42 | `translations/todo/missing-table.jsonl` (empty) |
| Exported strings without a French entry | 1 of 10,673 (`CrungleGaze Ability Name`) | `Context` and `ID` of the export compared with the tables |
| Displayed values in the French tables | 24,092 | `tools/typography.py` (`displayed_values`) |
| Values identical to their English source | 2,220, of which 2,129 hold at least one letter; names and values that need no translation are included | same, with `same_text` |
| Strings seen untranslated in game | 3, of which *Impossible* and *Trivial* are the same words in French | `tools/dev.sh todo` |
| Conversations | all 208 gone through line by line: 3,891 of 4,567 lines rewritten; most of the others are names or answers of a few words | comparison with `b4497cc` |
| Creature descriptions (`Creatures.fr.xml`) | 489 of 492 rewritten | same |
| Other descriptions (items, hidden objects, furniture, walls, foods) | 82 of 1,626 rewritten; the other 1,544 have not changed since the first machine translation | same |
| Chronicle fragments (`HistorySpice.jsonc`) | 5,765 texts | `tools/typography.py` (`spice_values`) |
| Sentences built by the game's code | 199 rules, 173 of them not yet captured in game | `tools/dev.sh check` |
| Known defects kept for later | 82 (T2 4, M1 5, N1 73) | `tools/check-baseline.jsonl` |

An entry is not a proofread one. Rewritten from the English: the conversations, the creature
descriptions, the chronicles of the sultans, and the stories, welcomes and books of the
villages. Still mostly a first machine translation: the descriptions counted above, the
other books, the quests that villages give and the names of dishes (`quests` and `cooking`
in `HistorySpice.jsonc`), and the titles of mayors and legendary creatures (`Naming.fr.xml`).
Little of the rewritten text has been read in game, and nothing of the villages.

`tools/dev.sh todo` lists what to translate first: the strings that a player has
seen in English. The other lists of `translations/todo/` were written by the last merge
with the game (`tools/merge3.py`) and lose no line as the work advances: the 839 lines of
`new-strings.jsonl` and the 284 of `new-fields.jsonl` are done, except the string above.
The 190 lines of `review.jsonl` (English changed) and the 130 of `tokens.jsonl` have not
been counted again. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to translate a string.

Not measured here: the quality of the French. In 15 of the 151 characters whose lines
address someone, « tu » and « vous » both appear; some are intended (the mopango say « tu »
to one person and « vous » to several), and the others have not been checked again. The
possessives of 110 values still follow the English pronoun
(`translations/todo/possessives.jsonl`).
