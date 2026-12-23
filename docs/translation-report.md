# Translation report

A player who sees a French text that reads wrong can report it without leaving the
game and without a screenshot. The mod writes what is on screen to `Player.log`, and
the text is found in the tables afterwards.

**Seen in game on 2026-12-23**: on the main menu, and on the character sheet with a popup
open, with a note and a picture each time. Not yet seen: a conversation, the look window,
the trade screen, character creation.

## For the player

| Key | Command | What happens |
|---|---|---|
| `F8` | « Signaler une traduction » | the report is written, then a prompt asks what is wrong; Enter skips it |
| `Shift+F8` | « Signaler une traduction, sans remarque » | the report is written, nothing is asked |

Both commands are listed in the key bindings screen of the game, under « Qud en
français », where the keys can be changed. They answer on every screen: the map, a
popup, a conversation, the character sheet, the trade screen. A line of the message log
confirms the report with its number.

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

## How it works

The code is `languages/lang-fr/CODE/TranslationReport.fr.cs`; the commands are declared
in `languages/lang-fr/Commands.fr.xml`.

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
  when no canvas above it is disabled.
- **No new reference.** TextMeshPro, the canvas and the screen capture are reached by
  reflection, so the sources still compile against the assemblies that `tools/dev.sh
  smoke` lists. Without them a report says so once and holds what it can.
- **Failure.** The first error stops the reports for the session, is written to
  `Player.log`, and leaves the rest of the mod alone.

## Limits

- A report holds the whole screen, not the one text the player meant: the note says which.
- A layout defect (a text cut off, or one that overflows) only shows in the picture.
- A text that left the screen before the key was pressed is not in the report; the last
  lines of the message log are.
- The screens that the game still draws through its text console, when the modern
  interface is switched off, are not read.
- `Ctrl+F8` belongs to the game (it hides the tutorial).

## Adding a text of the mod

The two texts that the player reads (the confirmation and the prompt) are in
`Strings.appendix.fr.xml`, context `QudFR Translation Report`, with the English of the
code as `ID`.
