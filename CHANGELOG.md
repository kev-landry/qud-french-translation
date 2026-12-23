# Changelog

## Unreleased

- Rename the project to Qud en français. Use `QudFR` for manual installs,
  `QudFR-dev` for development and `QudFR-<version>` for local packages.
- Resync French tables with `lang-experimental` 2.0.212.33. Every table
  has a French file, and every exported string but one has an entry.
- Add a French language provider, grammar data and tested rules for messages
  and equipment slots. The game compiles the sources; no DLL is included.
- Load scripts, tables and chronicle fragments only in French. Keep French
  selectable from the English menu. Restart and start a new game after switching.
- Add local packaging and run the same checks on Linux and in CI.
- Use the typographic apostrophe and a space before `? ! : ;` in all displayed
  text. Fix the spelling of Issachari and Naphtaali, and a few glossary terms.
- Rewrite the contributor guide, with token examples that the tests compute.
  Add `tools/dev.sh find`, `typography` and `todo`, and typography and glossary
  checks to `tools/dev.sh check`.
- Write displayed names in French order, with agreement (« poisson-lueur mouillé »),
  and compute articles, demonstratives, counted nouns, titles, places, factions,
  liquids and body parts in French.
- Write the possessive of a name in French order: « la tête du fouilleur », « votre
  tête » for the player. The thing possessed is given to the token
  (`=subject.the.name's:tête=`), or takes its possessor (`=part.ordinalName|of#object=`).
- Translate damage messages, causes of death, the properties given by items and
  meals, and 415 kinds of sentences written in the game's code, among them trade,
  the water ritual, interrupted actions, abilities, the player's chronicle, what killed
  the player and the blows that armor stops.
- Translate the sentences that the game writes with its own possessive (« Le nez du
  fouilleur commence à saigner », « à cause des flammes du fouilleur »), the damage
  that the code describes itself, the window of a mutation, the lines that armors,
  weapons, books and machines add to their description, and the name of a severed limb
  (« bras gauche de fouilleur »). Say where a villager stands (« dans l’atelier
  d’Argyve ») and give the villagers of the final village their greetings, the shrine
  and the cult of the player their names.
- Translate the 73 murals and gospels that tell the deeds of the player (« Au mois de
  Tuum Ut de l’an 1001 AR, =name= marcha jusqu’à la tombe des Dévoreurs… »), the lines
  of power grids, data disks and navigators, and the name of a soup sludge (« triboue »).
  Name in French the liquids of the cures that the physician's treatise gives.
- Rewrite the 208 conversations, one voice per character, and the frames and word lists
  of the chronicles. *Live and drink* becomes « Que l’eau te garde » or « Que l’eau vous
  garde ».
- Rewrite the creature descriptions, correct many creature names, and compose the names,
  powers and descriptions of the cherubim in French.
- Rewrite the founding stories, welcomes, books and proverbs of the generated villages.
- Name the tabs of the journal and the species of a creature in French.
- Rewrite the names, titles, nicknames and quests of the generated villages, and the
  names and powers of legendary creatures.
- Rewrite the item descriptions and correct about 200 item names (« bidon »,
  « gantelets en acier », « marteau de guerre en cristacier »).
- Rebuild the names of cooked dishes in French order (« ragoût miel-boue », « goémon au
  séchoir »), and give a recipe the picture of its dish.
- Name in French: Sunder Mind, the journal tab cited by a message, the features of a
  golem, the governor of a village in anarchy, the road or river of a location, the
  Barathrumites in the epilogue. Draw the word of a generated name among the French
  words that carry meaning. Keep a noun used as a colour unchanged (« robes ardoise »).
- Rewrite the 28 main quests, the word lists of the chronicles (gossip, tombs, cults,
  creatures of a region, farm and ruin names in French order), the fable of Mimic and
  Madpole, and the descriptions of furniture, walls, foods, hidden objects and terrain.
  Correct about 250 of their names (« chaise à roulettes », « mur en marbre »,
  « narguilé ») and the names of 19 mutations (« Bicéphale », « Filières », « Esprit
  collectif »). *Brinestalk* is « tige de saumure » everywhere.
- Rewrite the books: the sermons of the Stilt, the chronicles of the Baccata Yewtarch,
  the memories of the baetyls' makers, Q Girl's essays, the physician's treatise with
  its doses, the quotes of the world generation screen. A book and its object carry the
  same title.
- Rename a third of the zones after the English (« Baie de l’Amarre », « tombeau
  d’Untel »), fix the name of a lair (« le la grotte de » became « le repaire de »),
  rewrite the *Wilderness Lore* powers and bring the manual to the width of the screen.
- Compare every interface string with the English, by context family, and rewrite about
  1,000 of them: the tutorial, the campfire, trade, liquids, action costs and cooldowns,
  the messages of mutations and cybernetics. Rewrite the skills, the 185 abilities, the
  castes and callings (« vocation »), the genotypes, the preset characters, the gases
  and the creature-only mutations. No sentence agrees with the player by a midpoint any
  more. The fifteenth day of a month is « le jour des Ides ».
- Tell in French how the game ended, in the history of the last village, with what its
  shrine shows, why its warden is a friend and the dish its mayor teaches. Say how an
  object regains its charge. Title the window of a container « Ouverture » again, and
  give an object brought to life the pronouns of a creature.

## 0.8.0

- Revised dialogue, tutorial text, quests and world descriptions to replace
  literal translations with more natural French phrasing.
- Corrected the grammatical gender of Yrame’s title (« le gardien Yrame » →
  « la gardienne Yrame »).
- **Important fix:** Restored `true` wherever it had been translated as `vrai`
  in the `massNoun` and `Proper` attributes. The translated values could disrupt
  grammatical agreement for many object names.

## 0.7.0

- Added a preview image for the mod.
- Renamed game modes in French (« Jeu de rôle », « Run quotidienne »).
- Fixed several creature names and short lines of dialogue that earlier machine
  translations had replaced with unrelated text.
- Added rules for water ritual and cooking recipe messages that the game
  generates in code rather than reading from language files.

## 0.6.0 and earlier

- Translated all 40 official XML tables (about 25,500 values) and all 5,770
  fragments used to generate chronicles.
- Fixed procedural name generation by restoring phonetic fragments that had
  been translated into nonsensical phrases.
- Added a glossary of terms specific to Qud.
- Added a module to translate messages generated in code, including combat
  and reputation updates.
