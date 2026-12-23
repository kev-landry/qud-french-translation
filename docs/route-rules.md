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
| `Popup` | message, title or introduction of a popup. A text of several lines that no rule takes whole is tried line by line: the window of a mutation gives a description from the tables, one reason per line, then a question, and each line has its rule | the public methods of `XRL.UI.Popup` that have a `Message`, `Title` or `Intro` parameter, except the `Render…` methods, which draw a popup that is already on screen |
| `PopupOption` | a choice of a popup menu | the `Options` parameter of the same methods (`PickOption`, `ShowOptionList`, `PickSeveral`…). Conversation choices (`ShowConversation`) come from the conversation tables and are left alone |
| `Landmark` | directions to a place, in the journal | `LoreGenerator.GenerateLandmarkDirectionsTo(string, bool)` |
| `Description` | a line that a part or an effect adds to the description of its object: the text of a sign, what is unusual in an improved relic, how a creature behaves (« Base demeanor: docile »), what hides the satellites | `HandleEvent(GetShortDescriptionEvent)` of every class of the game that declares it: a new line needs a rule and no code. Each line goes through the route alone; a line cut out of a colour that covers several lines (`{{rules|first line`, `last line}}`) keeps that end of the colour |
| `Interruption` | what stops an automatic action, « Vous cessez d’explorer : … » | `AutoAct.Interrupt(string, …)` |
| `ChoiceTag` | the tag after a choice of a conversation, `[Accept Quest]` | `GetChoiceTagEvent.For` |
| `Dialogue` | the reputation that the water ritual adds under a line of dialogue, and a choice that the code adds to a conversation (« I have more to ask. ») | `WaterRitual.HandleEvent(DisplayTextEvent)`, `ConversationsAPI.AddChoice` |
| `Statue` | a name or a text that the code writes once, when it makes the object, and that is saved with it: the name of the statue of a creature and the first line of its description, the name of a mural of the player, of the shrine and of the cult that the last village gives the player, of a soup sludge that takes a liquid (« triboue »), of a skillsoft or a schemasoft, the title and the first line of the history books of the last village, the tattoo of its villagers | `RandomStatue.SetCreature`, `PlayerMuralController.updatePlayerMural`, `VillageCoda.SetStatueVisuals`, `VillageCoda.GenerateSultanEntity`, `SoupSludge.CatalyzeName`, `InitChip` of the three chips, `VillageCodaBase.generateHistoryBooks` and `generatePreacherBook`, `Tattoos.ApplyTattoo` |
| `ParticleText` | a text that floats above a creature | the `ParticleText` methods of `GameObject` |
| `ScreenTitle` | a title fixed in the scene of the game | `TradeScreen.UpdateTitleBars` (`InventoryCategories.fr.cs`) |
| `Ability` | the name of an activated ability written in the code, « Prowl », and its description | `ActivatedAbilities.AddAbility`, `GameObject.SetActivatedAbilityDisplayName`, `ActivatedAbilityEntry.Read` (saved games) |
| `Journal` | an entry of the chronicle of the player, « You journeyed to Red Rock. », what a mural and a gospel say of the same deed (« =name= hiked the salted marshes… »), and what killed the player, which ends it; all are saved with the game | `JournalAPI.AddAccomplishment`, `KilledPlayerEvent.Send` |
| `Quest` | the quest of Pax Klanq: its name, the texts of its end, and each step as two lines (its name, its text) | `XRLGame.StartQuest`, `SpreadPax.Init` |
| `NameTag` | a tag after a name, `[swimming]` or `(capacitor: Full)`; the result agrees with the name. Also the name of an effect that the code builds, « sitting on » and a chair: see « Names of effects » below | `FrenchDescriptionBuilder` (`NameBuilder.fr.cs`) hands the tags over; for the effects, `GetDescription()` and `GetStateDescription()` of every effect class that declares them, the token `=effect.name=`, the line of the character sheet and `Effect.DisplayNameStripped` |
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
`AdjunctNoun` drops the « set » that the game gives a plural object without an adjunct noun
(« des escaliers descendants », not « un ensemble d’escaliers descendants »), `CharacterSheet`
gives the texts of the character sheet that no table holds their French from
`Strings.appendix.fr.xml` (context « CharacterStatusScreen static text »: the two titles, and « CALC » for the key `CP` of compute power, which the game writes itself), `Hotkey` lets an
accented first letter carry the key of an action (« Equiper » for the key E, not « équipEr »),
`StartingLocation` gives the breadcrumb of character creation the whole name of the starting
location on one line (« village des marais salés »: the game shows the first line only, and
French puts « village » first),
`EndgameTombstone` gives the credits the sentence that the summary screen reads in
`Strings.fr.xml`, `Cherub` and `CherubDescription` rebuild the name, the powers and the description of a
cherub (maps `cherub-…`), `JournalTab` names the tabs of the journal (map `journal-tab`; a table string that receives the English name of a tab writes `=locationPath|category=`), `Inquiry` and `InquiryOutcome` give the English words of the inquiry of
Bey Lah in French (*trade*, *Hindriarch Esk*; map `inquiry`), `TheList` and `GolemDescription` write the description of a golem (its features without « the », the creature and the object drawn at random with a French article; map `golem-feature`), `NewGovernment` gives the village that turns to anarchy the governor of the string table (« le peuple »), `AToAn` leaves « a » alone in French where the game would write « an » before a vowel, `CreatureType` and `MechanicalGolem` put after the name the adjective that the code writes before it (« porte animée » for « animated porte »), `PathType` names the road or the river of a village quest (map `path-type`), `EpilogueFaction` names what the Barathrumites become at the end of the game (map `epilogue-faction`), `FugueContext` names what made a copy of the player (map `fugue-context`), `RecipeTile` gives a recipe the picture of its dish (map `recipe-tile`), `MeaningfulWord` draws the word of a made-up name among the French words that carry meaning (see `docs/french-tokens.md`), `TranslationReport` reads the two commands that report a translation and `TranslationReportNote` moves its prompt to the top of the screen (see `docs/translation-report.md`), `ZoneSearch` and `ZoneName` are described below.

### Names of effects

The game shows the name of an effect in the status bar, on the character sheet and in the
description of a creature. It has moved the names of some sixty effects to its tables
(context `Asleep Effect DisplayName`); about a hundred others are still text literals of
their class (`"{{R|confused}}"` in `Confused.cs`), which no table reaches.

- **A fixed name** gets an entry in `Strings.appendix.fr.xml`, the string table of the mod,
  under the context that the game would give it: the name of the class, then
  ` Effect DisplayName`, with the English literal as `ID`, colours included.
  `FrenchRoutes.EffectName` looks there first, for the class of the effect and then for the
  classes it derives from. The day the game exports the string, the entry is already in
  place: move it to `Strings.fr.xml`.
- **A name that the code builds** (`"{{C|sitting on " + chair + "}}"`) goes through the route
  `NameTag` (rules `effect-…`), which already writes the same states between brackets after
  a name.
- **The state that an effect describes itself in** (`"{{W|in cardiac arrest}}"`, from
  `GetStateDescription()`) has entries of the same form, ` Effect StateDescription`.

Only what is displayed changes. The name kept by the effect stays as the code wrote it: the
game saves it and compares it, and a saved game stays readable in English. A new effect of
the game or of a mod needs an entry and no code. To list the literals of a version of the
game, search the decompiled `XRL.World.Effects` for `DisplayName = "` and for the `return "`
of each `GetDescription()`.

The token `=effect.being.effected=` of the two-headed mutation writes « being » before that
name; the mod redefines it (`VariableReplacers.BeingEffected`): « l’effet confus ».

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
| `{limb:le}`, `{limb:le:a}`, `{limb:le:de}` | the captured noun with its definite article, which the lexicon chooses: « le bras gauche », « aux pieds », « de la main droite ». For a bare noun that the game wrote after a possessive (*on your left arm*) in a sentence that French tells in the third person |
| `{how:death:player}` | the translation given by a map, agreed with the player: « tué », « tuée » |
| `{n:dégât\|dégâts}` | the captured number, then the singular or the plural: « 1 dégât », « 3 dégâts » |
| `{who's:lueur}` | the thing that the captured possessor owns: « votre lueur », « la lueur du fouilleur » |
| `{part:of:who}` | the same, for a thing that another group captured: « votre bras gauche », « le bras gauche du fouilleur » |
| `{? et infligez {n:dégât\|dégâts}}` | a part that is written only when the groups it uses matched |

`\n` is a line break, in a pattern and in a replacement.

### The possessive that the game writes

The game writes the possessor first: `"Your " + text` for the player, and for anyone else
the name with the English mark, `Grammar.MakePossessive(name) + " " + text`. The name is
already French: « Le fouilleur's glow dims until it's extinguished. » French puts the
thing first when the possessor is named (« la lueur du fouilleur ») and a determiner
before it for the player (« votre lueur »), so one token writes both. Capture the whole
English possessor, `Your` or the name with its mark:

```text
glow-end	MessageLog,Popup	^(?<who>Your|.+?'s?) glow dims until it's extinguished\.$	{who's:lueur} faiblit, puis s’éteint.
```

- `{who's:lueur}`: the thing is a French noun written in the rule. Its gender and number
  come from `GRAMMAR/genders.tsv`; a rule whose noun is not listed there is refused.
- `{part:of:who}`: the thing is what the group `part` captured, a body part or the name of
  an object, with or without its article. `{what:map:of:who}` translates it first with a
  map.
- Both take `:de` or `:a` at the end, contracted with the article of the thing:
  `{who's:attaque:de}` gives « de l’attaque du fouilleur » and « de votre attaque ».
- `'s?` in the pattern covers the mark of a plural name (« les fouilleurs' »). The mark is
  dropped whatever its colour, and the name keeps its own.
- The token takes a capital where it opens a sentence, and the name that opened the
  English sentence loses its own (« La lueur du fouilleur »).
- Write `your` or `Your` in the pattern as the game does. A sentence that the game only
  writes for the player needs no such token: write « votre » in the replacement.
- The capture may also hold what the game writes there in two other cases: the determiner
  of a pronoun set, already French (`son`, `leur`), for a creature that the sentence has
  just named, and `the` when nobody owns the thing. `{who's:flammes:de}` then gives « de
  ses flammes » and « des flammes ».

The damage that the code describes itself is the largest family (`"from %t flames!"`,
thirty templates in the game's code): `Physics` puts « You take 3 damage » or « Le fouilleur
takes 3 damage » before it. The rules `damage-from-player` and `damage-from` read the cause
in the map `damage-cause`, which holds one French noun per template. A cause that the map
does not list leaves the sentence as the game wrote it: add its line to the map.

This is the route form of the table tokens `=subject.the.name's:lueur=` and
`=part.ordinalName|of#object=` (see `docs/french-tokens.md`, « The possessive of a name »).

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

A label in its own colour is therefore captured whole and given to a map
(`{{rules|Requires:}} Tinker I`: `^(?<label>Requires:) (?<skill>.+)$`, `{label:line-label}
{skill}`), and a full stop that the game puts inside the colour of a name is captured with
the name (`nephal-chord`).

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

A severed limb is an object that the game names with the English possessive of its
creature: `fouilleur's {{c|left arm}}` (`Body.Dismember`). `FrenchSeveredLimbPatch` renames
it as soon as it is made, « {{c|bras gauche}} de fouilleur », « {{c|tête}} d’Iseppa »
(`FrenchGenitive.SeveredLimb`). The limb then takes the article of its first noun, like
any object: « un bras gauche de fouilleur », « la tête d’Iseppa ». The name is saved with
the object: a limb cut before the patch keeps its English name.

## Landmarks of a village

A villager who sends the player to someone says where that person stands: « parlez à
Argyve, dans son atelier ». The game writes a preposition, then `his`, an English
possessive (`Argyve's`) or `the`, then the name of the place (`IZoneLandmark.Append`).
`FrenchZoneLandmarkPatch` writes the whole in French (`FrenchGenitive.Landmark`): « dans
l’atelier d’Argyve », « dans sa tente », « près du moulin de village ».

- The preposition and the name of the place come from the objects tables (`Preposition`
  and `DisplayName` of the `ZoneLandmark…` part). A preposition that ends with « de » or
  « à » contracts with the article: write « près de », never « près du ».
- The gender is the one that the blueprint declares (`xtagGrammar`), else that of the
  first noun in the lexicon.

## Limits

- The game assembles several hundred other sentences in code (`DidX`, `XDidY` and
  related methods). They reach the message log as « Le fouilleur is stunned! »:
  the name is French, the verb English. Only those whose French needs no gender
  agreement have a rule.
- A sentence that the game takes from a table (`DamageTypes`: damage and cause of
  death) is not a matter for a rule.
- The village of the end of the game (`VillageCoda`, `VillageCodaBase`) writes in its code
  the sentences that an ordinary village reads in the string tables. The greetings of its
  villagers take the French of their twin in the tables (`FrenchRoutes.Twin`,
  `FrenchSimpleConversationPatch`: add the context to `TwinContexts` when the game gains
  one); « Tell me about… » and « You discover the village of… » have a rule (`coda-tell-me`,
  `coda-reveal`), and so have the name of the shrine and of the cult of the player and
  « I have more to ask. » (`shrine-name`, `cult-name`, `coda-more-to-ask`). The five
  sentences that tell how the game ended are templates that the code expands itself:
  `FrenchLiteralPatch` sends the text literals of `VillageCoda.GenerateEndEvent` through the
  route `Journal` (`coda-end-…`), and does the same for what the shrine of the player
  shows, the reason of the reputation that the warden gives and what the mayor is asked to
  teach (`coda-shrine-depicts`, `coda-warden-reason`, `coda-teach-dish`); another method is
  one line in its list (the purpose « alter the phase of » that a phase-adaptive scope
  gives to a normality field is covered that way, rule `scope-alter-phase`). `FrenchComparedLiteralPatch` is its counterpart for an English word
  that the code compares with a text of the tables (a container is « opened » when its
  preposition equals "in", which the tables give as « dans »): the literal is replaced by
  the same table string, one line per comparison; a line may also name a statistic, whose
  short name replaces the literal (the character sheet shows the armour, the dodge and the
  mental armour that count in combat, and the speed of movement as the game reckons it, only
  when the short name of the statistic equals "AV", "DV", "MA" or "MS": « VA », « VE »,
  « AM » and « VD » in French). `FrenchNamedAbilityPatch` does it for the
  English names of abilities that an object lists in its data (`IncludeAbilities="Shield
  Slam,Shield Wall"`) and that the code compares with the name an ability is shown under,
  or writes in a description: the list becomes the names that the tables and the map
  `ability` give, one line per method that reads such a list (it writes `NamedAbility` in
  `Player.log`). Without it the lens of Va’am never shortened a cooldown in French. Two
  values of an object that the code compares with its name must be the same text in the
  table (`DiThermoBeam`: `HeatName` is the `DisplayName`, letter for letter). A literal that ends with a space keeps it through a group
  (`(?<gap> )?`, `{?{gap}}`). The history books and the book of the preacher, the tattoo of
  the villagers and the tombs of the plagueyard are French too (`FrenchCodaBookPatch`,
  `FrenchTattooPatch`, rules `coda-book…`, `coda-tattoo`, `coda-tomb`). Still in English:
  the walls and tents of the village, next point.
- The village of the end of the game (`VillageCodaBase`) still writes in English the name and
  the description of its tents and of its walls: `string.Format` sentences with four to six
  French words in them, which no pattern can cut apart safely. They need the arguments of the
  table strings of an ordinary village (contexts « VillageBase getAVillageCanvas… » and
  « getAVillageWall… »), that is a patch of `getAVillageCanvas` and `getAVillageWall`.
- A part adds its lines to a description through the route `Description`, whatever the
  part (`FrenchDescriptionPatch` finds them all), and so does what a part writes in the
  description itself, after the text of the tables (`Gigantism`, a disarmed mine: the
  pattern takes the space that the game puts first, `(?<gap> )?`). Lines without a rule:
  a `GenericPowerTransmission` whose kind comes from the object data, and three that no
  object of the game can show: `Pounder` and `SmartItem`, which no object has, and the
  « adjusted by » forms of `NavigationBonus`, which need a bonus that goes from a loss to a
  gain.
- The murals and the gospels of the player (`muralText`, `gospelText`) go through the
  route `Journal`: the 73 that the game's code writes have a rule (`journal-mural-…`,
  `journal-gospel-…`). The game expands their tokens after the rule (`=name=`,
  `<spice…>`): a rule copies them as they are, or writes the French form of the same
  token (`=name|de=`, `=spice:elements.{domain}.practices.!random|de=`). Three murals come
  already expanded, with the name of the player in place of `=name=`. The pronoun of the
  player comes as « vous » or « votre »: a rule never copies it. The deed is told in the
  *passé simple*, in a wording that needs no agreement with the player. A place comes
  from `Grammar.GetProsaicZoneName`, which the mod writes in French (« les environs de
  Joppa », « un lieu sans nom »).
- A patch finds a game method by its parameter types through `FrenchRoutes.Method` or
  `FrenchRoutes.DeclaredMethod`, never through `AccessTools` directly: reflection returns
  `HandleEvent(MinEvent)` when asked for `HandleEvent(GetShortDescriptionEvent)` on a class
  that lacks the latter, and the patch would then run for every event of the game (it
  froze the start of a new game on 2026-12-23). `tests/test_patch_lookups.py` checks it.
- Texts that never pass through a route cannot be reached: each needs its own patch, as
  the tabs of the journal have. A text that the game's code compares must stay in
  English where it is compared, and be translated only where it is displayed.
