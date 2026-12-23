# Translation status

French tables follow the English export of Caves of Qud `lang-experimental`
2.0.212.33 (`tools/export-revision`). The translation is not complete, and most of
it has not been proofread in game.

Figures of 2026-12-23, from the tools named in each line:

| What | Figure | How to get it |
|---|---:|---|
| Exported tables with a French file | 42 of 42 | `translations/todo/missing-table.jsonl` (empty) |
| Exported strings without a French entry | 0 of 10,673 | `Context` and `ID` of the export compared with the tables |
| Displayed values in the French tables | 24,232 | `tools/typography.py` (`displayed_values`) |
| Values identical to their English source | 2,138, of which 2,048 hold at least one letter; names and values that need no translation are included | same, with `same_text` |
| Strings seen untranslated in game | 2, *Impossible* and *Trivial*, which are the same words in French | `tools/dev.sh todo` |
| Conversations | all 208 gone through line by line: 3,892 of 4,567 lines rewritten; most of the others are names or answers of a few words | comparison with `b4497cc` |
| Creature descriptions (`Creatures.fr.xml`) | 549 of 564 rewritten (the 15 others were read and kept) | same |
| Other descriptions (items, hidden objects, furniture, walls, foods) | 1,576 of 1,638 rewritten: 812 of the 824 of the items, 279 of the 283 of the furniture, 127 of the 132 of the walls, 261 of the 263 of the hidden objects, 97 of the 136 of the foods (the 39 others were read and kept). A description counts as not rewritten when 95 % of its letters are those of the first machine translation | same |
| Chronicle fragments (`HistorySpice.jsonc`) | 5,773 texts, 794 of them unchanged since the first machine translation (read and kept, for most of them) | `tools/typography.py` (`spice_values`) |
| Books (`Books.fr.xml`) | all 53 gone through and rewritten from the English, except seven that were read and kept as they were or retouched by a word (`Sonnet`, `FearinBeyLah`, `LoveinBeyLah`, `BloodandFear`, `TemplarDomesticant`, `FaunsoftheMeadow`, `Klanq`) | comparison with the English, book by book |
| Interface strings (`Strings.fr.xml`) | 6,100 entries, all compared with the English by context family; 1,510 are unchanged since the first machine translation: they were read and kept, most are short labels | comparison with `b4497cc` |
| Sentences built by the game's code | 475 rules, 442 of them not yet captured in game | `tools/dev.sh check` |
| Known defects kept for later | 0 | `tools/check-baseline.jsonl` (empty) |

## What was rewritten from the English

An entry is not a proofread one. Rewritten from the English: the conversations, the creature
descriptions, the item descriptions, the chronicles of the sultans, the stories, welcomes,
books, quests and titles of the villages, the names of mayors and legendary creatures, the
names of dishes, the 28 main quests (`Quests.fr.xml`), the word lists of the chronicles, the
descriptions of furniture, walls, foods, hidden objects and terrain, the books, the names of
the zones (`Worlds.fr.xml`), the *Wilderness Lore* powers, the murals and gospels that tell
the deeds of the player, the tables that a player reads when creating a character
(`Subtypes`, `Skills`, `Statistics`, `Genotypes`, `EmbarkModules`), the 185 abilities
(`ActivatedAbilities.fr.xml`), the gases, the mutations (`Mutations.fr.xml` and the
creature-only ones), the rules texts of the skills, items and implants, the meal messages,
the options, the effect details, the names of the effects, and the interface strings,
tutorial included.

The names of objects were compared with the English one by one: about 450 names of items,
furniture, walls, foods and hidden objects on 2026-12-22, then 186 names of creatures,
natural weapons and items and 77 names of furniture, walls, hidden objects and terrain on
2026-12-23.

The characters whose lines hold both « tu » and « vous » were checked one by one on
2026-12-22: three lines were corrected, and the others are intended (the mopango say « tu »
to one person and « vous » to several) or are quotations that the count cannot tell from
the character's own voice.

## What was read again for the French itself

Rewritten from the English is not yet French that reads well: a first reading in game, on
2026-12-24, found descriptions that were right and built like their English sentence. Since
then a text is read in French alone before it is compared with the English. Done this way,
in the order a player meets them:

- the descriptions of what stands in Joppa and around it, in Grit Gate, Kyakukya, Bey Lah,
  Ezra, the Six Day Stilt, the Hydropon and the Yd Freehold: 317 read, 246 rebuilt, 71
  kept as they were; with the objects that share a sentence, about 330 descriptions
  changed;
- the lines of 40 characters of Joppa, Grit Gate, Kyakukya and Bey Lah, Barathrum
  included: 1,593 of the 4,567 lines read, about 230 corrected.

The other 1,950 descriptions and 3,000 lines have not been read this way. A count of
patterns gives the order of magnitude, not a list of faults: about 750 descriptions held a
construction that often comes from the English before this reading began, most of them a
passive with an indefinite subject (« Des étoffes furent bourrées… »).

## What nobody has read in game

Little of the rewritten text has been read in game, and nothing of the villages, of the
dishes, of the items of tier 3 and above, nor of what was rewritten on 2026-12-23 and
2026-12-24. The same
holds for the code written that day. It compiles against the game and passes the tests, but
was not run in it:

- the description lines of every part, the name of a severed limb, the landmarks of a
  village, the window of a mutation, the title of a container's window and the gender of an
  object brought to life;
- the greetings, the shrine, the cult, the closing sentences, the books, the tattoos and
  the tombs of the final village; the liquids of the cures, the name of a soup sludge and
  the 73 rules of the murals;
- the names of effects read from the tables, in the status bar, on the character sheet and
  in a description;
- the five places where the game compares a French text with an English word: Va’am's
  lens, the di-thermo beam, the character sheet (armour, dodge, mental armour, move speed),
  the schemasofts and the bits;
- the popup of a meal, the names and rules of skillsofts and schemasofts, what a shot did
  instead of damage, and the possessive of a name (« la tête du fouilleur »).

## What remains

1. **Read the mod in game.** It is the first thing to do, and nothing replaces it: 442 of
   the 475 rules have never met a sentence captured in game. `tools/dev.sh todo` lists the
   strings that a player has seen in English, to translate first.
2. **Sentences that the game builds in its code.** Several hundred still reach the screen
   half English (« Le fouilleur is stunned! »): each needs a rule, written when the
   sentence is seen. What no rule can reach is listed under « Limits » in
   [docs/route-rules.md](docs/route-rules.md); the walls and tents of the final village are
   the largest piece.
3. **Names whose number was wrong.** Twenty-nine names that are plural on an object that
   the game counts as one (*bionic hands*, « un mains bioniques »), or the reverse, now
   state their number in the French table, as [docs/object-names.md](docs/object-names.md)
   says. Not read in game: a game in progress keeps the old number for objects that exist.
4. **Terms with two French forms.** Done for the dozen that the maintainer chose
   (*jell*, *settlement*, *Bethsaida*, *Freezing Ray*…). Four plants and a tonic keep
   their English name (*dreadroot*, *urberry*, *noisegrass*, *yuckwheat*, *rubbergum*).
5. **Grammar that the tokens do not handle.** An adjective drawn at random does not agree
   with its noun, and 21 values hold a possessive that follows the English pronoun
   (`translations/todo/possessives.jsonl`). The other gaps are under « Known gaps » in
   [docs/french-tokens.md](docs/french-tokens.md).
6. **Entries that a check held back.** Done: the thirteen strings that kept an English
   word inside a token (« 10 to 20 », « tombe down le puits ») are translated.
7. **Lists not counted again.** The lists of `translations/todo/` were written by the last
   merge with the game (`tools/merge3.py`) and lose no line as the work advances: the 839
   lines of `new-strings.jsonl` and the 284 of `new-fields.jsonl` are done. The 190 lines of
   `review.jsonl` (English changed) and the 130 of `tokens.jsonl` have not been counted
   again since the conversations and the interface were rewritten.

Not measured here: the quality of the French, beyond what « What was read again for the
French itself » says. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to translate a string.
