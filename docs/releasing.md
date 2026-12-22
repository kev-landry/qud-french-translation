# Preparing a local release candidate

`tools/dev.sh package` only builds a directory. **Redistribution is pending
permission.** A passing build is not permission to upload an archive or a
Workshop item.

## Rights and identity

- [LICENSE](../LICENSE) covers only original fork contributions after
  `e7d92ff86a92e7e63830083242f17f477947e0d2`. The [upstream tree](https://github.com/YiffyC/CoQ-fr/tree/e7d92ff86a92e7e63830083242f17f477947e0d2)
  has no root license. Obtain permission for the inherited material, including
  modifications and the intended distribution channels.
- Confirm Freehold Games' terms for redistributing the translated text and
  embedded English strings. The [reference export](https://github.com/gnarf/caves-of-qud-example-language/tree/bbb23314c47df9223320c25bd245082ace21ae22)
  alone is not a license. Never distribute game assemblies or decompiled files.
- Review [CREDITS.md](../CREDITS.md) and retain required notices. The German
  project's [MIT notice](https://github.com/Noires/qud-german-translation/blob/93b2194c/LICENSE)
  is from a later revision than its [0.8.1 patterns](https://github.com/Noires/qud-german-translation/tree/4cb10d8f18).
  Confirm provenance and permission for any earlier material still present.
- Record the grants and scope before distribution. The maintainer must approve
  the target channel, mod ID, author, title, version, notices and any artwork.
  The current ID and version (0.8.1) are inherited. For independent distribution,
  switch to `qud-french-translation` and verify the new ID in logs, tools and
  installation instructions. Do not reuse the original
  Workshop listing or ship its metadata.

## Version and contents

Keep changes under `Unreleased` in [CHANGELOG.md](../CHANGELOG.md). For an
approved release, set `version` in `manifest.json` to the chosen `MAJOR.MINOR.PATCH`,
move the notes under the same number and date, and record the game build,
Steam branch, update instructions and known gaps. Check that the README and
release notes match. The changelog stays in the repository.

From a clean checkout on Linux, use Bash, Git, CPython 3.11+, .NET SDK 10,
and `rsync` for installation. The first run downloads the pinned export and
test dependencies. Run:

```bash
git status --short
tools/dev.sh package
tools/dev.sh smoke
```

`package` runs `tools/dev.sh check`, then lists and copies the approved files
from the working tree into `.translation-cache/QudFR-<version>/`, replacing
any previous output for that version. Only use the output after a successful
run. `smoke` separately compiles the sources against the installed game.
Review new and resolved findings, route coverage and CI before release.

The exact file list is in [mod_payload.py](../tools/mod_payload.py). Update it
when adding or removing files. The current directory contains 87 files:

| Path | Purpose |
|---|---|
| `manifest.json` | Identity, version and directory selection |
| `LICENSE`, `CREDITS.md` | Scope, attribution and notices |
| `languages/registry/languages.xml` | Offer French in the language picker, even in English |
| `languages/lang-fr/*.fr.xml` | 44 translation tables |
| `languages/lang-fr/HistorySpice.jsonc` | French chronicle fragments; root `lang` must also be `fr` |
| `languages/lang-fr/CODE/*.cs` | 25 sources compiled by the game |
| `languages/lang-fr/GRAMMAR/*.tsv` | 11 lexicons for grammar, names and equipment slots |
| `languages/lang-fr/ROUTES/*.tsv` | 2 files for messages assembled in code |

Exclude the repository root, tooling, tests, exports, work lists, logs, workshop
metadata and all binaries. For manual installation copy the contents of the
versioned folder into `Mods/QudFR/`, with `manifest.json` immediately inside.
Use only one copy. On Windows the parent is
`%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Mods`.

## Verify the game before handoff

1. With the game closed, run `tools/dev.sh install` for the development copy
   in `Mods/QudFR-dev` (the installer migrates `Mods/CoQ-fr-dev`),
   then `tools/dev.sh run`. Keep the mod and script mods enabled. Use the same
   checkout as the package. `install` copies the manifest and language files.
2. Select English and restart. Create a disposable game. Use `Ctrl+W` →
   `sultanhistory` to reveal the sultan notes. Check a chronicle in the
   journal, messages and equipment slots. All should be English.
3. Before switching again, inspect `tools/dev.sh log`, `build_log.txt` and
   `Player.log`. Check the final load order for `coqfrenchtranslation` and
   the mod section for **only** `Loading path: languages/registry`, no
   compilation or patches, no `[QudFR]` lines or mod errors.
4. Choose Français, restart and repeat in a **new** game. Look for French
   chronicles and slots such as « Main gauche ». Check `languages/lang-fr`,
   compilation and Harmony success, `TranslatorFrench`, one route summary per
   patch class (30; `grep -c "\[HarmonyPatch\]" languages/lang-fr/CODE/*.cs` counts
   them) with zero failures and no data errors. Investigate any log errors and
   document remaining string misses. Do not reuse a save across languages.
5. Compare the package manifest and `languages/` byte for byte with the tested
   copy. Keep the candidate local until the maintainer clears all blockers.

## Planning for another build

On 2.0.212.33, `GameManager.cs:856,896,905` and `XRL.Language/LanguageLoader.cs:40–49`
show how startup reads the saved language. `XRL/ModInfo.cs:348–497` selects
directories recursively before script compilation. Never list `languages/`
as unconditional: it would include all its descendants. The additional
`lang` check is in `HistoryKit/HistoricSpice.cs:57–74`.

When a new branch has a verified export, reserve a **sibling** path such as
`languages/next-fr` and give its `Directories` entry both `Languages: ["fr"]`
and a `Build` range. `Build` tests the core version, `Version` the marketing
version (`XRL/ModDirectory.cs:13–22`, `XRL/Version.cs:248–345`). For example,
if the verified boundary were 2.0.213.0, use `"Build": "<2.0.213.0"` and
`"Build": ">=2.0.213.0"` on the respective trees. Keep the registry shared.
Use complete alternatives or isolate shared code and data first; verify the
code's data paths, inventory, checks and smoke inputs for each build. Test
both languages on both builds. There is no second tree today.
