# Route rules

Most of what the game displays comes from a translation table. Some sentences are
still assembled in the game's code, word by word, and never reach a table:
`"You hit " + target + " (x" + n + ") with " + projectile + " for " + damage + " damage!"`.
With French as the active language, the object names in such a sentence are already
French, and the rest is English.

The mod rewrites these sentences on their way to the screen. This page describes
how, and how to add a rule.

The code is in `languages/lang-fr/CODE/` (`RoutePatches.fr.cs`, `FrenchRoutes.cs`,
`FrenchBodyParts.cs`, and `InventoryCategories.fr.cs` for `ScreenTitle`), the rules in `languages/lang-fr/ROUTES/` and the body part
words in `languages/lang-fr/GRAMMAR/`.

## Routes

A route is a place where the game hands over a text. Each one but `NameTag` is a Harmony patch
in `RoutePatches.fr.cs`, which the game compiles and applies with the rest of the
mod: the mod ships no binary.

| Route | Text | Patched method |
|---|---|---|
| `MessageLog` | a line of the message log | `MessageQueue.AddPlayerMessage(string, string, bool)` |
| `Popup` | message, title or introduction of a popup | the public methods of `XRL.UI.Popup` that have a `Message`, `Title` or `Intro` parameter, except the `Render…` methods, which draw a popup that is already on screen |
| `PopupOption` | a choice of a popup menu | the `Options` parameter of the same methods (`PickOption`, `ShowOptionList`, `PickSeveral`…). Conversation choices (`ShowConversation`) come from the conversation tables and are left alone |
| `Landmark` | directions to a place, in the journal | `LoreGenerator.GenerateLandmarkDirectionsTo(string, bool)` |
| `Description` | a line that the game adds to the description of a sign, of an improved relic or of a creature (« Base demeanor: docile ») | `HandleEvent(GetShortDescriptionEvent)` of `Chat`, of `Brain` and of six `Note…` parts |
| `Interruption` | what stops an automatic action, « Vous cessez d’explorer : … » | `AutoAct.Interrupt(string, …)` |
| `ChoiceTag` | the tag after a choice of a conversation, `[Accept Quest]` | `GetChoiceTagEvent.For` |
| `Dialogue` | the reputation that the water ritual adds under a line of dialogue | `WaterRitual.HandleEvent(DisplayTextEvent)` |
| `Statue` | the name of the statue of a creature and the first line of its description, and the name of a mural of the player; they are saved with the object | `RandomStatue.SetCreature`, `PlayerMuralController.updatePlayerMural` |
| `ParticleText` | a text that floats above a creature | the `ParticleText` methods of `GameObject` |
| `ScreenTitle` | a title fixed in the scene of the game | `TradeScreen.UpdateTitleBars` (`InventoryCategories.fr.cs`) |
| `Ability` | the name of an activated ability written in the code, « Prowl », and its description | `ActivatedAbilities.AddAbility`, `GameObject.SetActivatedAbilityDisplayName`, `ActivatedAbilityEntry.Read` (saved games) |
| `Journal` | an entry of the chronicle of the player, « You journeyed to Red Rock. », what a mural and a gospel say of the same deed (« =name= hiked the salted marshes… »), and what killed the player, which ends it; all are saved with the game | `JournalAPI.AddAccomplishment`, `KilledPlayerEvent.Send` |
| `Quest` | the quest of Pax Klanq: its name, the texts of its end, and each step as two lines (its name, its text) | `XRLGame.StartQuest`, `SpreadPax.Init` |
| `NameTag` | a tag after a name, `[swimming]` or `(capacitor: Full)`; the result agrees with the name | none: `FrenchDescriptionBuilder` (`NameBuilder.fr.cs`) hands it over |
| (body parts) | name of a body part or equipment slot | `BodyPart.GetCardinalName`, `GetOrdinalName`, `GetCardinalDescription`, `GetOrdinalDescription` |

The manifest includes `languages/lang-fr` only for French. In English the game
loads only `languages/registry` from this mod: no scripts or patches. The
runtime guard also skips rewriting whenever French is inactive.

When the game loads the mod in French, each patch class writes one line to `Player.log`
(`tools/dev.sh log`):

```text
[QudFR] Route patch summary: MessageLog, 1 method(s) patched, 0 failure(s).
```

A failure is logged as `[QudFR] Route patch failed` and leaves the other patches in
place. A route with several patches writes a line for each: `AbilityName` and `SavedAbility`
for `Ability`, `PlayerMural` for `Statue`, `JournalMural` and `DeathReason` for `Journal`. Other patches write
the same line without being routes: `Faction`, `Title`,
`LiquidName` and `FilterBar` (the filters of the trade screen) give a French name,
`EndgameTombstone` gives the credits the sentence that the summary screen reads in
`Strings.fr.xml`, `Cherub` and `CherubDescription` rebuild the name, the powers and the description of a
cherub (maps `cherub-…`), `JournalTab` names the tabs of the journal (map `journal-tab`; a table string that receives the English name of a tab writes `=locationPath|category=`), `Inquiry` and `InquiryOutcome` give the English words of the inquiry of
Bey Lah in French (*trade*, *Hindriarch Esk*; map `inquiry`), `TheList` and `GolemDescription` write the description of a golem (its features without « the », the creature and the object drawn at random with a French article; map `golem-feature`), `NewGovernment` gives the village that turns to anarchy the governor of the string table (« le peuple »), `AToAn` leaves « a » alone in French where the game would write « an » before a vowel, `CreatureType` and `MechanicalGolem` put after the name the adjective that the code writes before it (« porte animée » for « animated porte »), `PathType` names the road or the river of a village quest (map `path-type`), `EpilogueFaction` names what the Barathrumites become at the end of the game (map `epilogue-faction`), `FugueContext` names what made a copy of the player (map `fugue-context`), `RecipeTile` gives a recipe the picture of its dish (map `recipe-tile`), `MeaningfulWord` draws the word of a made-up name among the French words that carry meaning (see `docs/french-tokens.md`), `ZoneSearch` and `ZoneName` are described below.

### Names that the game searches

Two methods look for an English place in the *displayed* name of the zone:
`ZoneManager.SetActiveZone` writes a journal entry the first time that the player enters
the Asphalt Mines or the Tomb of the Eaters, and `SpreadPax.Check` completes a step of the
quest of Pax Klanq. With a French name neither would ever happen. While they run, the
patches `ZoneSearch` and `ZoneName` add the English of the place after its name, from the
map `zone-name` of `ROUTES/maps.tsv`; what is displayed does not change.

**When you rename one of these places in `Worlds.fr.xml`, change its line in the map**:
`tests/test_zone_names.py` fails otherwise.

## Rules

`ROUTES/rules.tsv` holds one rule per line, with four fields separated by a
tabulation:

```text
id    routes    pattern    replacement
```

```text
missile-player	MessageLog	^You (?<hit>hit|critically hit) (?<target>.+) (?<mult>\(x\d+\)) with (?<projectile>.+) for (?<n>\d+) damage!$	Vous {hit:you-hit} {target} {mult} avec {projectile} et infligez {n:dégât|dégâts} !
```

- **routes**: one route, or several separated by commas.
- **pattern**: a .NET regular expression, anchored with `^` and `$`, that covers
  the whole text. It is matched against the text as displayed, without its colour
  markup: `{{C|paralyzed}}` matches `paralyzed`. Every named group must be used by
  the replacement, and must not be repeated by a quantifier.
- **replacement**: French text, with tokens for the named groups of the pattern:

| Token | Result |
|---|---|
| `{target}` | the captured text, with the colours it had |
| `{hit:you-hit}` | the captured text translated by the map `you-hit` of `ROUTES/maps.tsv` |
| `{place:de}`, `{place:a}` | the captured text after « de » or « à », contracted: « du fouilleur », « aux ruines » |
| `{place:landmark:de}` | the same, applied to the translation given by a map |
| `{how:death:player}` | the translation given by a map, agreed with the player: « tué », « tuée » |
| `{n:dégât\|dégâts}` | the captured number, then the singular or the plural: « 1 dégât », « 3 dégâts » |
| `{? et infligez {n:dégât\|dégâts}}` | a part that is written only when the groups it uses matched |

`\n` is a line break, in a pattern and in a replacement.

The rules of a route are tried in file order and the first one that applies
rewrites the whole text. Put a specific rule before a general one.

A rule never returns a text poorer than the one it received. It does not apply, and
the text stays as the game wrote it, when:

- a map has no entry for the captured text;
- a group used outside an optional part matched nothing;
- a colour would be lost, because it covers words that the replacement rewrites.
  A colour around the whole text is kept, and so are the colours of the captured
  parts;
- the text has colour codes (`&R`) and the replacement changes the order of the
  captured parts: such a code colours all that follows it.

A sentence that the game builds with `DidX` goes to the message log or to a popup,
depending on the call: give its rule both routes (`MessageLog,Popup`).

`ROUTES/maps.tsv` holds the fixed translations, one per line: map, English text,
French text.

The `PassByVerb` of a projectile stays in English in the object tables: the game adds an
English ending to it (*whizzes*), and the map `pass-by` gives the French of the result.

## Adding a rule

1. **Capture the sentence.** With the game closed, run `tools/dev.sh debug on`, then
   play until the sentence shows up. `tools/dev.sh routes` lists the texts that
   went through a route and still look English, in the format of
   `tests/routes.tsv` (`--all` lists every text).
2. **Check that it is not a table string.** Search the English export for a
   distinctive part of the sentence (`tools/dev.sh export` gives its folder). When
   the game takes the sentence from a table, translate it in that table: a rule
   would never see the English text. `tools/dev.sh misses` lists the table strings
   that have no French.
3. **Add the captured line to `tests/routes.tsv`**, with the French you expect and
   the name of the rule.
4. **Write the rule** in `rules.tsv`, and its fixed words in `maps.tsv`.
5. **Run `tools/dev.sh check`.** It runs every case of `tests/routes.tsv`, requires
   a case for every rule, and refuses a rule hidden by an earlier one (finding
   `S1`).

A rule is only trusted once one of its cases was captured in the game. The cases
marked `code:` were rebuilt from the game code; `tools/dev.sh check` counts the
rules that have no other case.

Only write a rule for a sentence whose French does not depend on the gender of a
captured name: « X est étourdi » cannot be written without knowing whether X is
feminine. Such sentences stay in English until the game moves them to a table.

## Body parts

The game builds the name of a body part from a part type, a position and a rank:
`left hand`, `Upper Right Arm`, `Hindfeet`, `Worn on Hands`, `Left Hand (2)`.
`FrenchBodyParts.cs` takes the name apart and rebuilds it in French word order,
with agreement: « main gauche », « Bras droit supérieur », « Pieds arrière »,
« Porté sur les mains », « Main gauche (2) ».

- `GRAMMAR/body-parts.tsv`: English name, French noun, gender (`m` or `f`), number
  (`s` or `p`).
- `GRAMMAR/body-part-modifiers.tsv`: the positions (`left`, `upper`, `hind`…) and
  the words that introduce a slot (`worn on`…).

A name with a word that is not listed is displayed as the game built it, and is
written once to `Player.log`. `tools/dev.sh body-parts` lists these names, and the
part types of the installed game that the data does not cover.

## Limits

- The game assembles several hundred other sentences in code (`DidX`, `XDidY` and
  related methods). They reach the message log as « Le fouilleur is stunned! »:
  the name is French, the verb English. Only those whose French needs no gender
  agreement have a rule.
- A sentence that the game takes from a table (`DamageTypes`: damage and cause of
  death) is not a matter for a rule.
- The village of the end of the game (`VillageCoda`, `VillageCodaBase`) writes in its code
  the sentences that an ordinary village reads in the string tables: the greetings of its
  villagers, « Tell me about… », the reason of the reputation that its warden gives. They
  stay in English.
- The murals and the gospels of the player (`muralText`, `gospelText`) go through the
  route `Journal`, but only « journal-mural-red-rock » has a rule: about sixty others are
  written in the game's code and stay in English. The game expands their tokens after the
  rule (`=name=`, `<spice…>`): copy them as they are, and write the deed in the *passé
  simple*, which needs no agreement with the player.
- Texts that never pass through a route cannot be reached: each needs its own patch, as
  the tabs of the journal have. A text that the game's code compares must stay in
  English where it is compared, and be translated only where it is displayed.
