# Translation status

French tables follow the English export of Caves of Qud `lang-experimental`
2.0.212.33 (`tools/export-revision`). The translation is not complete, and most of
it has not been proofread in game.

Figures of 2026-12-22, from the tools named in each line:

| What | Figure | How to get it |
|---|---:|---|
| Exported tables with a French file | 42 of 42 | `translations/todo/missing-table.jsonl` (empty) |
| Exported strings without a French entry | 1 of 10,673 (`CrungleGaze Ability Name`) | `Context` and `ID` of the export compared with the tables |
| Displayed values in the French tables | 24,076 | `tools/typography.py` (`displayed_values`) |
| Values identical to their English source | 2,186, of which 2,096 hold at least one letter; names and values that need no translation are included | same, with `same_text` |
| Strings seen untranslated in game | 3, of which *Impossible* and *Trivial* are the same words in French | `tools/dev.sh todo` |
| Conversations | all 208 gone through line by line: 3,892 of 4,567 lines rewritten; most of the others are names or answers of a few words | comparison with `b4497cc` |
| Creature descriptions (`Creatures.fr.xml`) | 489 of 492 rewritten | same |
| Other descriptions (items, hidden objects, furniture, walls, foods) | 838 of 1,638 rewritten: 812 of the 824 of the items, 26 of the 814 others. A description counts as not rewritten when 95 % of its letters are those of the first machine translation | same |
| Chronicle fragments (`HistorySpice.jsonc`) | 5,773 texts, 1,038 of them unchanged since the first machine translation (some are right as they are) | `tools/typography.py` (`spice_values`) |
| Sentences built by the game's code | 200 rules, 174 of them not yet captured in game | `tools/dev.sh check` |
| Known defects kept for later | 81 (T2 4, M1 5, N1 72) | `tools/check-baseline.jsonl` |

An entry is not a proofread one. Rewritten from the English: the conversations, the creature
descriptions, the item descriptions, the chronicles of the sultans, the stories, welcomes,
books, quests and titles of the villages, the names of mayors and legendary creatures, and
the names of dishes. Still mostly a first machine translation: the descriptions of furniture,
walls, foods and hidden objects, the other books, 9 of the 28 main quests (`Quests.fr.xml`),
and the lists of `HistorySpice.jsonc` counted above. Little of the rewritten text has been
read in game, and nothing of the villages, of the dishes or of the items of tier 3 and above.

`tools/dev.sh todo` lists what to translate first: the strings that a player has
seen in English. The other lists of `translations/todo/` were written by the last merge
with the game (`tools/merge3.py`) and lose no line as the work advances: the 839 lines of
`new-strings.jsonl` and the 284 of `new-fields.jsonl` are done, except the string above.
The 190 lines of `review.jsonl` (English changed) and the 130 of `tokens.jsonl` have not
been counted again. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to translate a string.

Not measured here: the quality of the French. The characters whose lines hold both « tu »
and « vous » were checked one by one on 2026-12-22: three lines were corrected, and the
others are intended (the mopango say « tu » to one person and « vous » to several) or are
quotations that the count cannot tell from the character's own voice. The
possessives of 110 values still follow the English pronoun
(`translations/todo/possessives.jsonl`).
