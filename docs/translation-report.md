# Translation report and comparison with the English

A player who sees a French text that reads wrong can report it without leaving the
game and without a screenshot: the mod writes what is on screen to `Player.log`, and
the text is found in the tables afterwards. A second key shows the English of the texts
on screen, in the game.

**Seen in game on 2026-12-23**: the report, on the main menu, on the map, on the
character sheet with a popup open and with a tooltip, with a note and a picture each
time. Not yet seen: the report in a conversation, on the trade screen and during
character creation; **the comparison window on any screen** (written on 2026-12-23,
compiled and tested out of the game only).

## For the player

| Key | Command | What happens |
|---|---|---|
| `F8` | « Signaler une traduction » | the report is written, then a prompt asks what is wrong; Enter skips it |
| `Shift+F8` | « Signaler une traduction, sans remarque » | the report is written, nothing is asked |
| `F7` | « Comparer avec l’anglais » | a list opens: each text that was on screen, with its English under it |

The commands are listed in the key bindings screen of the game, under « Qud en
français », where the keys can be changed. They answer on every screen: the map, a
popup, a conversation, the character sheet, the trade screen. A line of the message log
confirms a report with its number.

The list of `F7` starts with the texts of the front window, and holds at most sixty
texts. Enter shows one in full: the French of the screen, the English, the table it
comes from, and how it was found (the whole text, a part of it, a text with tokens, a
label). Escape closes the list; the screen under it is as it was. The first use of a
session reads the tables, which takes a second or two.

What has an English and what has not:

| Text | English shown |
|---|---|
| a line of dialogue, the name or the description of a creature or an object, a text of the interface | yes, whole |
| a message with tokens (« Vous passez devant =passed.andList=. ») | the English with its tokens, not the finished sentence; the names it holds follow |
| a sentence that a route rule rewrote, among the last thirty | what the game wrote before the rule |
| a description followed by lines that the code adds | the description, found as a part of the text |
| a line that the code assembles from labels and numbers | the English of each label found |
| the life of a sultan, a village, a name drawn at random | none: that text never existed in English |
| a text that is still English on screen | none, or itself |

Nothing is written to the game or to the save. The reports of a session are in
`Player.log`, which the game overwrites at its next start (the previous one is kept as
`Player-prev.log`): read them before playing again. The pictures are in the folder
`QudFR-reports`, next to `Player.log`.

## What a report holds

A block of lines that start with `[QudFR] Report N `, then a kind:

| Kind | Content |
|---|---|
| `begin` | time and command |
| `zone` | zone id, tabulation, displayed name |
| `text` | path of the text in the scene, tabulation, the text with the markup of the game |
| `tmp` | the same for a text that no `UITextSkin` holds, with the markup of TextMeshPro |
| `log` | one of the last fifteen lines of the message log, oldest first |
| `route` | `[route] rule`, what the game wrote, what the rule made of it: the last thirty sentences that a rule rewrote |
| `shot` | the picture of the screen, when Unity could be asked for one |
| `end` | number of texts |
| `note` | what the player wrote; a line of its own, written when the prompt closes |

Line breaks, tabulations and backslashes of a text are escaped (`\n`, `\t`, `\\`). The
window is the name after `UI Manager`, the object that every window of the game hangs under. Texts are sorted by window, then top to bottom and
left to right.

## Reading the reports

```bash
tools/dev.sh reports --brief        # one line per report of Player.log: time, zone, note, picture
tools/dev.sh reports -n 3           # report 3: each text with its table, its key and its English
tools/dev.sh reports --unknown      # only the texts that no table explains
tools/dev.sh reports <a saved log>  # the same for a copy of Player.log
```

The search is the one of the comparison window (below), run on the tables of the working
tree; it adds the key of each text in its table. A text without source was assembled by
the code or generated: `tools/dev.sh find` and `tools/dev.sh routes` take over.

## How it works

The code is `languages/lang-fr/CODE/TranslationReport.fr.cs` (the keys, the texts of the
screen, the report), `TranslationCompare.fr.cs` (the window) and `FrenchSources.cs` (the
search, which does not depend on the game); the commands are declared in
`languages/lang-fr/Commands.fr.xml`.

- **The commands.** The game reads every XML file whose root is `commands`, in a mod as
  in its own data, and lets the player rebind them. Their layer is `UI`, which is part of
  every navigation category of the game. They have no `Auto` attribute: the game does
  nothing with them, and the mod reads them itself, right after the game reads its own
  polled commands (`GameManager.UpdateInput`, patch `TranslationReport` in `Player.log`).
- **The prompt.** The game centres its popups, and the text in question is most often in
  the middle of the screen. The prompt of a report is therefore moved to the top, right
  after the game has laid it out (`PopupMessage.ShowPopup`, patch `TranslationReportNote`),
  the way the game itself places a popup that has a location. Other popups are not touched.
- **The texts.** The scene is read when a key is pressed, never otherwise: every active
  TextMeshPro text, with the text of its `UITextSkin` when it has one. The game hides a
  window by disabling its canvas and leaves its objects active, so a text is kept only
  when no canvas above it is disabled. The game empties a text by giving its
  `UITextSkin` an empty text; TextMeshPro then still answers with the text it held
  before, the sample text of the window (« Cold resist is a measurement… » under the
  attributes of the character sheet). Such a text is kept only when TextMeshPro has
  drawn at least one character.
- **The English.** The game cannot change language while it runs, so the English is not
  asked from it. The game ships its English texts as tables that have the shape of the
  French ones (`Base/ExampleLanguage/*.example.xml`), where a mark starts every text to
  translate. On the first `F7` of a session the mod reads them with its own French
  tables and pairs them: a French element is the English one that has the same name and
  the same values in the attributes that the English does not mark. No list of tables or
  of identifiers is kept in the code, and nothing of the English is shipped with the
  mod. On the tables of 2026-12-23 this pairs 18 182 texts, all but 58 of those that the
  tools pair with their own schema.
- **The search.** A text of the screen is compared without markup, case, typographic
  apostrophes or kind of space, from the surest to the loosest: the whole text; a text
  with tokens that can produce the whole text, and the table texts that it contains; a
  text with tokens that can produce a part of it; the labels of an assembled line. The
  sentences that the rules rewrote are searched first.
- **The window.** It is a list of choices of the game (`Popup.PickOptionAsync`), which
  scrolls. Its texts quote the game: while it opens, the route rules of the mod are
  switched off for the thread of the interface (`FrenchRoutes.Verbatim`), so that no
  rule rewrites a quotation.
- **No new reference.** TextMeshPro, the canvas and the screen capture are reached by
  reflection, so the sources still compile against the assemblies that `tools/dev.sh
  smoke` lists. Without them a report says so once and holds what it can.
- **Failure.** The first error stops the reports for the session, is written to
  `Player.log`, and leaves the rest of the mod alone.

## Limits

- A report holds the whole screen, not the one text the player meant: the note says which.
- A report and the list of `F7` also hold the texts of the windows that are behind the
  front one (the map under the character sheet): the list starts with the front window.
- The comparison shows the English of the table, not the sentence that the English game
  would have displayed: a message keeps its tokens.
- Two French texts that are the same have one answer each; the list shows the first three.
- A layout defect (a text cut off, or one that overflows) only shows in the picture.
- A text that left the screen before the key was pressed is not in the report; the last
  lines of the message log are.
- The screens that the game still draws through its text console, when the modern
  interface is switched off, are not read.
- `Ctrl+F8` belongs to the game (it hides the tutorial).

## Adding a text of the mod

The texts that the player reads (the confirmation, the prompt, the labels of the
comparison window) are in `Strings.appendix.fr.xml`, context `QudFR Translation Report`,
with the English of the code as `ID`. A new source file of the mod is added to the list
of `tools/mod_payload.py`, and to the test project when it does not depend on the game.
