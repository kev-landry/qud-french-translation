# Changelog

## Unreleased

- Add a key that reports a translation from inside the game: `F8` writes every text
  on screen to `Player.log`, with its place in the scene, the zone and a picture, and
  asks what is wrong; `Shift+F8` asks nothing. See `docs/translation-report.md`.
- Add a key that shows the English of the texts on screen: `F7` lists them, the front
  window first, each with the English of its table. The mod pairs its French tables
  with the English tables that the game ships; nothing English is added to the mod.
- Add `tools/dev.sh reports`, which reads the translation reports of `Player.log` and
  gives each text its table, its key and its English.
- Leave out of a translation report the sample texts of a window that the game has
  emptied (« Cold resist is a measurement… » under the attributes).
- Translate the windows that raise an attribute on the character sheet (« Votre Force
  est de 15. », « Votre Agilité passe à 21 ! »), first reported with that key.
- Write the day of a date as French does: « le 19 de Shwut Ux », « le 1er de Shwut Ux »,
  no longer « le 19e ».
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
  meals, and 482 kinds of sentences written in the game's code, among them trade,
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
- Fix five places where the game compares a French text with an English word, so that the
  rule behind it works in French: Va’am's lens shortens the cooldown of its two abilities,
  the di-thermo beam changes its name when it is flipped, the character sheet shows the
  armour, dodge, mental armour and move speed that count in combat, a schemasoft teaches
  the modifications of its class, and the bits keep their letters for colour-blind players.
- Show the names of effects from the tables wherever the game displays them, those that
  the code still writes itself included (« confused », « prone », « terrified »), the names
  that it assembles (« sitting on » and a chair) and the states that effects describe.
- Write in French the popup of a meal, the part that a chimera grows, the shock of a
  defibrillator, the ribbon of electricity of a charge-sapping weapon, what a shot did
  instead of damage, what gigantism and a disarmed mine add to a description, the names and
  rules of skillsofts, schemasofts and stasis implants, the books, tattoos and tombs of the
  last village, where a liquid is collected from, the range of Sunder Mind, the tether of an
  onboard recoiler and the mark of an unabridged book.
- Rewrite from the English the texts of the mutations, of the creature-only mutations and of
  the skills, the options screen, the effect details, the meal messages, the rules of
  implants and items, the unidentified artifacts and what the creatures say or do. Repair
  36 of the 41 known defects, and add *Spindle* to the glossary.
- Compare the names of objects with the English one by one: correct 186 names of creatures,
  natural weapons and items (« sabot » for *hoof*, « coup de bec » for *peck*, one form for
  golems) and 77 names of furniture, walls, hidden objects and terrain. Stairs are plural,
  as the game counts them. Translate the last English labels of the interface.
- Read again, in French alone and then against the English, what a player meets first:
  the descriptions of what stands in Joppa, Grit Gate, Kyakukya, Bey Lah, Ezra, the Six
  Day Stilt, the Hydropon and the Yd Freehold, and the lines of 40 characters of Joppa,
  Grit Gate, Kyakukya and Bey Lah, Barathrum included. Rebuild as French sentences about
  330 descriptions that kept the English syntax (« Une vessie de chèvre, nouée à la base,
  pend à une lanière d’intestin. » for « est nouée à la base et suspendue »), and correct
  about 230 lines: agreements with a woman player, idioms kept word for word, voices that
  had been smoothed. *The high salt sun* is « le soleil de sel au zénith » everywhere, as
  the calendar says, and *You’re welcome* « Il n’y a pas de quoi. ».
- Settle the terms that had two French forms: a *settlement* is a « communauté » (the
  mopango of the Tomb keep their « colonie »), a *jell* a « gelée », *EMP* « IEM »,
  *shardmail* « cotte d’éclats », a *journeyfriend* a « compagnon », *Juicer* « Dopage »,
  *Freezing Ray* « Rayon de givre », Resheph « le Très-Haut »; Bethsaïda takes its
  diaeresis and the Death Gate and the Life Gate their capitals. Name what the game
  invents: the *Darkunder* is « le Sombre-Dessous », the *Swilling Vast* « la Vaste
  Lampée », *crysfoil* « cristafeuille », and the *perplexcis* keeps its name.
- Give its number to a name that is plural on one object (« des mains bioniques », « des
  écailles »), so that article and verb agree, and write « un implant de mains
  bioniques » where the English order left « implant » last.
- Translate the thirteen strings that kept an English word inside a token (« 10 à 20 »,
  « tombe dans le puits »).
- Check the tokens of every table against the English, descriptions and names included:
  a pronoun written in full where the game expects a token no longer passes unseen. Nine
  descriptions had lost theirs. The checks also compare the balance of colour marks with
  the English, which empties the list of known defects, and accept a translated range
  word, `ifAny` word, tag default and `|wrap:` words.
- Label compute power « CALC » on the character sheet, where the game wrote « CP ».
- Give the enemy faction of the Seekers of the Sightless Way its article in Catu's
  journal, contracted where French contracts it (« Je dois la vie aux… »).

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
