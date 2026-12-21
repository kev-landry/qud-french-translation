#!/usr/bin/env bash
# Linux development helper for the French Caves of Qud mod.
#
#   tools/dev.sh status      show paths, install state and available tools
#   tools/dev.sh export [SHA]  cache the pinned English export or a specific revision
#   tools/dev.sh check       check syntax, grammar and route tests, tables and route rules against the baseline
#   tools/dev.sh install     check syntax, then copy the mod into the game's Mods folder
#   tools/dev.sh smoke       compile the mod's C# sources against the game assemblies
#   tools/dev.sh run         start the game through Steam
#   tools/dev.sh log [-f]    show what the game logged about the mod (-f: follow)
#   tools/dev.sh misses      list unique French string table misses by context
#   tools/dev.sh gender-misses  list the nouns whose grammatical gender was guessed in game
#   tools/dev.sh verb-misses    list the verbs that the French verb tokens could not conjugate
#   tools/dev.sh routes [--all]  list the code-built sentences seen in game, as test cases (needs debug on)
#   tools/dev.sh body-parts  list the body part names that have no French
#   tools/dev.sh debug on|off  switch the translation debug options (game must be closed)
#   tools/dev.sh uninstall   remove the development copy from the Mods folder
#
# Environment overrides:
#   QUD_DIR       game install directory
#   QUD_DATA_DIR  game user data directory (contains Mods/, Player.log, build_log.txt)
#   DOTNET        dotnet executable to use for `check` and `smoke`
#
# The development copy registers before the Steam Workshop copy (the game scans
# the local Mods folder first and skips a second mod with the same ID), so there
# is no need to unsubscribe from the Workshop item while developing.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
QUD_DIR="${QUD_DIR:-$HOME/.local/share/Steam/steamapps/common/Caves of Qud}"
QUD_DATA_DIR="${QUD_DATA_DIR:-$HOME/.config/unity3d/Freehold Games/CavesOfQud}"
MANAGED="$QUD_DIR/CoQ_Data/Managed"
MODS_DIR="$QUD_DATA_DIR/Mods"
DEV_NAME="CoQ-fr-dev"
TARGET="$MODS_DIR/$DEV_NAME"
BUILD_DIR="$ROOT/.translation-cache/runtime-build"   # already ignored by git
STEAM_APP_ID=333640
DOTNET="${DOTNET:-dotnet}"

say()  { printf '%s\n' "$*"; }
fail() { printf 'Error: %s\n' "$*" >&2; exit 1; }

mod_id() {
  python3 -I -c 'import json,sys; print(json.load(open(sys.argv[1], encoding="utf-8-sig"))["id"])' "$ROOT/manifest.json"
}

# The Roslyn compiler shipped with the .NET SDK; empty when only the runtime is installed.
find_csc() {
  local sdk_line sdk_version sdk_base
  sdk_line="$("$DOTNET" --list-sdks 2>/dev/null | tail -n 1)" || true
  [ -n "$sdk_line" ] || return 0
  sdk_version="${sdk_line%% *}"
  sdk_base="${sdk_line#*[}"; sdk_base="${sdk_base%]}"
  [ -f "$sdk_base/$sdk_version/Roslyn/bincore/csc.dll" ] && printf '%s\n' "$sdk_base/$sdk_version/Roslyn/bincore/csc.dll"
  return 0
}

cmd_export() {
  local revision cache
  revision="${1:-$(<"$ROOT/tools/export-revision")}"
  [[ "$revision" =~ ^[0-9a-f]{40}$ ]] || fail "expected a full export commit SHA"
  cache="$ROOT/.translation-cache/$revision"
  if [ ! -d "$cache/.git" ]; then
    git init -q "$cache"
  fi
  if ! git -C "$cache" rev-parse --verify -q HEAD >/dev/null; then
    git -C "$cache" fetch --quiet --depth=1 https://github.com/gnarf/caves-of-qud-example-language.git "$revision"
    git -C "$cache" checkout --quiet --detach "$revision"
  fi
  [ "$(git -C "$cache" rev-parse HEAD)" = "$revision" ] || fail "unexpected revision in $cache"
  [ -f "$cache/ExampleLanguage/Items.example.xml" ] &&
    [ -z "$(git -C "$cache" status --porcelain -- ExampleLanguage)" ] || fail "incomplete or modified export in $cache"
  EXPORT_DIR="$cache/ExampleLanguage"
  say "English export: $EXPORT_DIR"
}

check_syntax() {
  python3 -I - "$ROOT" <<'PY'
import json, re, sys, pathlib
import xml.etree.ElementTree as ET

root = pathlib.Path(sys.argv[1])
errors = []
xml_files = sorted((root / "languages").rglob("*.xml"))
for path in xml_files:
    try:
        ET.parse(path)
    except ET.ParseError as error:
        errors.append(f"{path.relative_to(root)} : invalid XML ({error})")
json_files = [root / "manifest.json"]
json_files += sorted((root / "languages").rglob("*.jsonc"))
for path in json_files:
    if not path.exists():
        errors.append(f"{path.relative_to(root)} : missing file")
        continue
    text = path.read_text(encoding="utf-8-sig")
    if path.suffix == ".jsonc":
        # Drop whole-line comments only; the game accepts them in .jsonc files.
        text = re.sub(r"^\s*//.*$", "", text, flags=re.M)
    try:
        json.loads(text)
    except json.JSONDecodeError as error:
        errors.append(f"{path.relative_to(root)} : invalid JSON ({error})")
# Data files read by the mod's code: the C# tests check their content.
data = root / "languages/lang-fr"
data_files = sorted((data / "GRAMMAR").glob("*.tsv")) + sorted((data / "ROUTES").glob("*.tsv"))
for name in ("GRAMMAR/genders.tsv", "GRAMMAR/body-parts.tsv", "ROUTES/rules.tsv", "ROUTES/maps.tsv"):
    if not (data / name).exists():
        errors.append(f"languages/lang-fr/{name} : missing file")
for path in data_files:
    try:
        path.read_text(encoding="utf-8")
    except UnicodeDecodeError as error:
        errors.append(f"{path.relative_to(root)} : not UTF-8 ({error})")
# The game compiles the sources it finds in the mod folder: no binary is shipped.
for path in sorted((root / "languages").rglob("*.dll")):
    errors.append(f"{path.relative_to(root)} : binary in the mod folder")
for line in errors:
    print("  " + line)
print(f"Check: {len(xml_files)} XML, {len(json_files)} JSON, {len(data_files)} TSV, {len(errors)} error(s).")
sys.exit(1 if errors else 0)
PY
}

# French grammar tests and route test cases (tests/routes.tsv), run without the game.
# They need the .NET SDK.
check_grammar() {
  [ -n "$(find_csc)" ] || fail ".NET SDK not found: the grammar and route tests need it. Install the SDK or set DOTNET."
  # The output is captured so that the result line is the same in a terminal, in a
  # pipe and in CI; dotnet's own terminal output can leave nothing on success.
  local output
  if output="$("$DOTNET" test "$ROOT/tests/FrenchGrammar.Tests" --nologo --verbosity quiet 2>&1)"; then
    printf '%s\n' "$output" | grep -E '^Passed!' | sed 's/^/Grammar and route tests: /' || say "Grammar and route tests: passed."
  else
    printf '%s\n' "$output"
    fail "grammar or route tests failed."
  fi
  python3 -I "$ROOT/tools/check_routes.py" "$ROOT/languages/lang-fr/ROUTES/rules.tsv" "$ROOT/tests/routes.tsv"
}

cmd_check() {
  check_syntax
  python3 -I -m unittest discover -s "$ROOT/tests" -p 'test_*.py'
  check_grammar
  cmd_export
  python3 -I "$ROOT/tools/check_tables.py" "$EXPORT_DIR" "$ROOT/languages/lang-fr" \
    --baseline "$ROOT/tools/check-baseline.jsonl"
}

cmd_install() {
  command -v rsync >/dev/null || fail "rsync is required to install the mod."
  [ -d "$QUD_DATA_DIR" ] || fail "game data directory not found: $QUD_DATA_DIR (start the game once, or set QUD_DATA_DIR)."
  check_syntax || fail "check failed, nothing was copied."
  mkdir -p "$TARGET"
  # Only the mod payload is copied: the game compiles every .cs file it finds in a
  # mod folder, so the repository root must never be used as the mod folder.
  rsync -a --delete "$ROOT/manifest.json" "$TARGET/"
  rsync -a --delete "$ROOT/languages/" "$TARGET/languages/"
  say "Mod copied to: $TARGET"
  say "Tables only changed: use the 'reload' wish in game. C# or data files changed: restart the game."
}

# Compiles the sources the game compiles when it loads the mod, to catch compilation
# errors without starting the game. Nothing is installed and the output is discarded.
# The game uses its own bundled Roslyn, which stops at C# 9.
cmd_smoke() {
  local csc source sources ref count=0
  [ -d "$MANAGED" ] || fail "game not found: $MANAGED (set QUD_DIR)."
  csc="$(find_csc)"
  [ -n "$csc" ] || fail ".NET SDK not found. Install the SDK or set DOTNET to the dotnet executable."
  # The game compiles every file whose extension is .cs, whatever its case.
  sources="$(find "$ROOT/languages" -type f -iname '*.cs')" || fail "could not list the sources under $ROOT/languages."
  [ -n "$sources" ] || fail "no C# source found under $ROOT/languages."
  mkdir -p "$BUILD_DIR"
  {
    printf '%s\n' -nologo -target:library -deterministic -nostdlib -langversion:9 -warnaserror-
    printf -- '-out:"%s"\n' "$BUILD_DIR/smoke.dll"
    for ref in mscorlib netstandard System System.Core System.Xml System.Runtime System.Memory \
               Assembly-CSharp 0Harmony UnityEngine.CoreModule; do
      [ -f "$MANAGED/$ref.dll" ] || fail "missing reference: $MANAGED/$ref.dll"
      printf -- '-r:"%s"\n' "$MANAGED/$ref.dll"
    done
    while IFS= read -r source; do
      printf '"%s"\n' "$source"
      count=$((count + 1))
    done < <(printf '%s\n' "$sources" | sort)
    say "Smoke: compiling $count source file(s) as C# 9 against $MANAGED" >&2
  } > "$BUILD_DIR/smoke.rsp"
  "$DOTNET" "$csc" -noconfig "@$BUILD_DIR/smoke.rsp"
  rm -f "$BUILD_DIR/smoke.dll"
  say "Smoke: compilation succeeded. This does not replace an in-game check (tools/dev.sh log)."
}

cmd_run() {
  if command -v steam >/dev/null; then
    steam -applaunch "$STEAM_APP_ID" >/dev/null 2>&1 &
  else
    xdg-open "steam://rungameid/$STEAM_APP_ID" >/dev/null 2>&1 &
  fi
  say "Launch requested through Steam. Logs: tools/dev.sh log"
}

cmd_log() {
  local player="$QUD_DATA_DIR/Player.log" build="$QUD_DATA_DIR/build_log.txt"
  local filter='\[QudFR\]|MODWARN|MODERROR|String table miss|coq-french|CoQ-fr-dev|error CS|Exception|failed test'
  # One line per sentence in debug mode: they have their own command (routes).
  local noise='\[QudFR\] Route (applied|unmatched) '
  if [ "${1:-}" = "-f" ]; then
    [ -f "$player" ] || fail "no $player yet: start the game once."
    tail -n 0 -F "$player" | grep --line-buffered -E "$filter" | grep --line-buffered -vE "$noise"
    return
  fi
  if [ -f "$build" ]; then
    say "== Mod compilation ($build) =="
    # Section of the build log about this mod, up to the next mod or the load order.
    awk 'BEGIN{IGNORECASE=1} /^.*=== .*(TRADUCTION FRAN|COQ-FR|FRENCH).* ===/{on=1} on&&/==== FINAL LOAD ORDER ====/{on=0} on' "$build" | tail -n 40
    # The game applies the Harmony patches of the mods after compiling them all.
    grep -A1 -E 'Harmony patches' "$build" | tail -n 6 || true
  else
    say "No $build yet."
  fi
  if [ -f "$player" ]; then
    say "== Route patches (Player.log) =="
    grep -E '\[QudFR\] Route (patch|data) ' "$player" || say "(none: the patches were not applied, or no game was loaded yet)"
    say "== Mod lines in Player.log =="
    grep -E "$filter" "$player" | grep -vE "$noise|\[QudFR\] Route (patch|data) " | tail -n 60 || say "(no matching line)"
  else
    say "No $player yet: start the game once."
  fi
}

cmd_misses() {
  local player="$QUD_DATA_DIR/Player.log"
  [ -f "$player" ] || fail "no $player yet: start the game once."
  python3 -I - "$player" <<'PY'
from collections import Counter
import re
import sys

# Keep the log's XML escaping and whitespace so IDs can be searched verbatim.
pattern = re.compile(r'String table miss - Lang fr - (?:Context="([^"]*)" )?ID="([^"]*)"')
misses = Counter()
with open(sys.argv[1], encoding="utf-8-sig", errors="replace") as log:
    for line in log:
        match = pattern.search(line)
        if match:
            misses[match.groups(default="")] += 1
for (context, ident), count in sorted(misses.items()):
    print(f'{count:4}  Context="{context}" ID="{ident}"')
print(f"French string table misses: {len(misses)} unique, {misses.total()} total.")
if not misses:
    print("To enable logging, close the game and run tools/dev.sh debug on.")
PY
}

# The French language provider logs each noun whose gender is neither set on the
# blueprint (xtagGrammar gender) nor found in GRAMMAR/genders.tsv, once per blueprint
# and game session. This groups those lines by noun: the count is the number of
# distinct blueprints that display the noun, not how often it was displayed.
# The French verb tokens log each verb phrase they could not conjugate, once per
# phrase and session, as "[QudFR] Verb fallback: verb=...". Such a verb is shown in
# English, or in the infinitive.
cmd_verb_misses() {
  local player="$QUD_DATA_DIR/Player.log"
  [ -f "$player" ] || fail "no $player yet: start the game once."
  python3 -I - "$player" <<'PY'
import re
import sys

pattern = re.compile(r'\[QudFR\] Verb fallback: verb="(.*)"\s*$')
verbs = set()
with open(sys.argv[1], encoding="utf-8-sig", errors="replace") as log:
    for line in log:
        match = pattern.search(line)
        if match:
            verbs.add(match.group(1))
for verb in sorted(verbs, key=str.lower):
    print(verb)
if verbs:
    print(f"{len(verbs)} verb(s): add an English verb to languages/lang-fr/GRAMMAR/english-verbs.tsv,")
    print("an irregular French verb to languages/lang-fr/GRAMMAR/verbs.tsv, or fix the token.")
else:
    print("No verb fallback in Player.log.")
PY
}

cmd_gender_misses() {
  local player="$QUD_DATA_DIR/Player.log"
  [ -f "$player" ] || fail "no $player yet: start the game once."
  python3 -I - "$player" <<'PY'
from collections import defaultdict
import re
import sys

pattern = re.compile(r'\[QudFR\] Gender fallback: blueprint="([^"]*)" noun="([^"]*)" name="(.*)"\s*$')
nouns = defaultdict(dict)
adjuncts = {}
labels = defaultdict(set)
with open(sys.argv[1], encoding="utf-8-sig", errors="replace") as log:
    for line in log:
        match = pattern.search(line)
        if not match:
            continue
        blueprint, noun, name = match.groups()
        if name.startswith("[") and name.endswith("]"):
            # An engine label such as "[Creature]": a base blueprint the game never
            # names, so there is no French noun to give a gender to.
            labels[name].add(blueprint or "(no blueprint)")
        elif blueprint:
            nouns[noun.lower()][blueprint] = name
        else:
            # An adjunct noun ("paire"), or an object that has no blueprint.
            adjuncts[noun.lower()] = name
for noun, blueprints in sorted(nouns.items(), key=lambda item: (-len(item[1]), item[0])):
    examples = ", ".join(f"{blueprint} ({name})" for blueprint, name in sorted(blueprints.items())[:3])
    more = f", +{len(blueprints) - 3} more" if len(blueprints) > 3 else ""
    print(f'{len(blueprints):4}  {noun or "(no word)"}: {examples}{more}')
for noun, name in sorted(adjuncts.items()):
    print(f'   -  {noun or "(no word)"}: adjunct noun or object without blueprint ({name})')
total = sum(len(blueprints) for blueprints in nouns.values())
print(f"Gender fallbacks in this game session: {len(nouns)} noun(s) on {total} blueprint(s), "
      f"{len(adjuncts)} other noun(s). Counts are distinct blueprints, not how often a name was shown.")
if nouns or adjuncts:
    print("Read the displayed name first: when it starts with an adjective, a material or a preposition,")
    print("the name needs fixing in the object tables. Otherwise add the noun to")
    print('languages/lang-fr/GRAMMAR/genders.tsv, or gender="m|f" to the xtagGrammar of the blueprint.')
for name, blueprints in sorted(labels.items()):
    print(f"Not counted: engine label {name} on {', '.join(sorted(blueprints))}. Nothing to declare;")
    print("  report it only if the label shows up in text the player reads.")
PY
}

# The sentences that went through a route in the last game session, as lines for
# tests/routes.tsv. The game writes them when `debug on` is set.
cmd_routes() {
  local player="$QUD_DATA_DIR/Player.log" all=0
  [ "${1:-}" = "--all" ] && all=1
  [ -f "$player" ] || fail "no $player yet: start the game once."
  python3 -I "$ROOT/tools/list_routes.py" "$player" "$all"
}

# Body part names: the types of the installed game that the data does not list, and
# the names that the game displayed without a French form.
cmd_body_parts() {
  local bodies="$QUD_DIR/CoQ_Data/StreamingAssets/Base/Bodies.xml"
  [ -f "$bodies" ] || fail "game data not found: $bodies (set QUD_DIR)."
  python3 -I "$ROOT/tools/list_body_parts.py" "$bodies" "$ROOT/languages/lang-fr/GRAMMAR" "$QUD_DATA_DIR/Player.log"
}

# Options written by `debug on`: advanced options, the translation debug group,
# and logging of string table misses to Player.log.
cmd_debug() {
  local value options="$QUD_DATA_DIR/Local/PlayerOptions.json"
  case "${1:-}" in on) value=Yes ;; off) value=No ;; *) fail "usage: tools/dev.sh debug on|off" ;; esac
  [ -f "$options" ] || fail "options file not found: $options (start the game once)."
  # The game rewrites this file when it closes, so an edit made while it runs is lost.
  pgrep -f 'CoQ\.x86_64' >/dev/null && fail "the game is running: close it, then run this command again."
  python3 -I - "$options" "$value" <<'PY'
import json, sys
path, value = sys.argv[1], sys.argv[2]
options = json.load(open(path, encoding="utf-8-sig"))
for key in ("OptionShowAdvancedOptions", "OptionDebugTranslations", "OptionDebugStringTableMisses"):
    options[key] = value
json.dump(options, open(path, "w", encoding="utf-8"), ensure_ascii=False)
PY
  say "Translation debug options: $value. String table misses (tools/dev.sh misses) and the sentences"
  say "that go through the route rules (tools/dev.sh routes) are written to Player.log."
}

cmd_status() {
  local csc pending
  say "Repository    : $ROOT"
  say "Mod ID        : $(mod_id)"
  say "Game          : $QUD_DIR $([ -d "$MANAGED" ] && echo '(found)' || echo '(NOT FOUND)')"
  say "Game data     : $QUD_DATA_DIR $([ -d "$QUD_DATA_DIR" ] && echo '(found)' || echo '(NOT FOUND)')"
  if [ -d "$TARGET" ]; then
    pending="$( { rsync -rcn --delete --itemize-changes "$ROOT/languages/" "$TARGET/languages/"; rsync -rcn --itemize-changes "$ROOT/manifest.json" "$TARGET/"; } | grep -c . || true)"
    say "Dev copy      : $TARGET ($pending file(s) differ from the repository)"
  else
    say "Dev copy      : none (tools/dev.sh install)"
  fi
  if ls "$HOME/.local/share/Steam/steamapps/workshop/content/$STEAM_APP_ID"/*/manifest.json >/dev/null 2>&1 \
     && grep -lqs "\"$(mod_id)\"" "$HOME/.local/share/Steam/steamapps/workshop/content/$STEAM_APP_ID"/*/manifest.json; then
    say "Workshop copy : present; skipped by the game while the dev copy exists"
  fi
  csc="$(find_csc)"
  say ".NET SDK      : $([ -n "$csc" ] && echo "$csc" || echo "not found; needed for check and smoke")"
}

cmd_uninstall() {
  [ -d "$TARGET" ] || { say "Nothing to remove: $TARGET does not exist."; return; }
  # Guard: only ever remove the development copy of this mod.
  case "$TARGET" in */Mods/"$DEV_NAME") ;; *) fail "unexpected target: $TARGET" ;; esac
  grep -qs "\"$(mod_id)\"" "$TARGET/manifest.json" || fail "$TARGET does not contain this mod, nothing was removed."
  rm -r -- "$TARGET"
  say "Dev copy removed: $TARGET"
}

case "${1:-status}" in
  status)    cmd_status ;;
  export)    shift; cmd_export "$@" ;;
  check)     cmd_check ;;
  smoke)     cmd_smoke ;;
  install)   cmd_install ;;
  run)       cmd_run ;;
  log)       shift; cmd_log "$@" ;;
  misses)    cmd_misses ;;
  gender-misses) cmd_gender_misses ;;
  verb-misses) cmd_verb_misses ;;
  routes)    shift; cmd_routes "$@" ;;
  body-parts) cmd_body_parts ;;
  debug)     shift; cmd_debug "$@" ;;
  uninstall) cmd_uninstall ;;
  -h|--help|help) sed -n '2,/^$/p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//' ;;
  *) fail "unknown command: $1 (see tools/dev.sh help)" ;;
esac
