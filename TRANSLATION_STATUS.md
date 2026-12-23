# Translation status

French tables follow the English export of Caves of Qud `lang-experimental`
2.0.212.33 (`tools/export-revision`). The translation is not complete, and most of
it has not been proofread in game.

Figures of 2026-12-23, from the tools named in each line:

| What | Figure | How to get it |
|---|---:|---|
| Exported tables with a French file | 42 of 42 | `translations/todo/missing-table.jsonl` (empty) |
| Exported strings without a French entry | 0 of 10,673 | `Context` and `ID` of the export compared with the tables |
| Displayed values in the French tables | 24,100 | `tools/typography.py` (`displayed_values`) |
| Values identical to their English source | 2,181, of which 2,090 hold at least one letter; names and values that need no translation are included | same, with `same_text` |
| Strings seen untranslated in game | 2, *Impossible* and *Trivial*, which are the same words in French | `tools/dev.sh todo` |
| Conversations | all 208 gone through line by line: 3,892 of 4,567 lines rewritten; most of the others are names or answers of a few words | comparison with `b4497cc` |
| Creature descriptions (`Creatures.fr.xml`) | 489 of 492 rewritten | same |
| Other descriptions (items, hidden objects, furniture, walls, foods) | 1,556 of 1,638 rewritten: 812 of the 824 of the items, 279 of the 283 of the furniture, 127 of the 132 of the walls, 261 of the 263 of the hidden objects, 77 of the 136 of the foods (the 59 others were read and kept). A description counts as not rewritten when 95 % of its letters are those of the first machine translation | same |
| Chronicle fragments (`HistorySpice.jsonc`) | 5,773 texts, 801 of them unchanged since the first machine translation (read and kept, for most of them) | `tools/typography.py` (`spice_values`) |
| Books (`Books.fr.xml`) | all 53 gone through and rewritten from the English, except seven that were read and kept as they were or retouched by a word (`Sonnet`, `FearinBeyLah`, `LoveinBeyLah`, `BloodandFear`, `TemplarDomesticant`, `FaunsoftheMeadow`, `Klanq`) | comparison with the English, book by book |
| Interface strings (`Strings.fr.xml`) | 6,106 entries, all compared with the English by context family; 1,495 are unchanged since the first machine translation: they were read and kept, most are short labels | comparison with `b4497cc` |
| Sentences built by the game's code | 415 rules, 388 of them not yet captured in game | `tools/dev.sh check` |
| Known defects kept for later | 41 (T2 2, M1 5, N1 34) | `tools/check-baseline.jsonl` |

An entry is not a proofread one. Rewritten from the English: the conversations, the creature
descriptions, the item descriptions, the chronicles of the sultans, the stories, welcomes,
books, quests and titles of the villages, the names of mayors and legendary creatures, the
names of dishes, the 28 main quests (`Quests.fr.xml`), the word lists of the chronicles, the
descriptions of furniture, walls, foods, hidden objects and terrain, with about 250 of their
names, the names of 19 mutations and of those who bear them, the books, the names of the
zones (`Worlds.fr.xml`), the *Wilderness Lore* powers, and the murals and gospels that tell
the deeds of the player, the tables that a player reads when creating a character
(`Subtypes`, `Skills`, `Statistics`, `Genotypes`, `EmbarkModules`), the 185 abilities
(`ActivatedAbilities.fr.xml`), the gases, the creature-only mutations and the interface
strings, tutorial included. Still mostly a first machine translation: the descriptions of
`Mutations.fr.xml`, some forty of them cut by stray line breaks.
Little of the rewritten text has been read in game, and nothing of the villages, of the
dishes, of the items of tier 3 and above, nor of what was rewritten on 2026-12-23. The same
holds for the code written that day: the description lines of every part, the name of a
severed limb, the landmarks of a village, the window of a mutation, the greetings, the
shrine, the cult and the closing sentences of the final village, the liquids of the cures,
the name of a soup sludge, the 73 rules of the murals, the title of a container's window
and the gender of an object brought to life compile against the game but were not run in it.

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
