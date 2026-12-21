#!/usr/bin/env bash
# Linux development helper for the French Caves of Qud mod.
#
#   tools/dev.sh status      show paths, install state and available tools
#   tools/dev.sh export [SHA]  cache the pinned English export or a specific revision
#   tools/dev.sh check       check syntax, tables and runtime patterns against the baseline
#   tools/dev.sh install     check syntax, then copy the mod into the game's Mods folder
#   tools/dev.sh build       rebuild COQFR.dll with the .NET SDK (not installed in the repo)
#   tools/dev.sh run         start the game through Steam
#   tools/dev.sh log [-f]    show what the game logged about the mod (-f: follow)
#   tools/dev.sh misses      list unique French string table misses by context
#   tools/dev.sh debug on|off  switch the translation debug options (game must be closed)
#   tools/dev.sh uninstall   remove the development copy from the Mods folder
#
# Environment overrides:
#   QUD_DIR       game install directory
#   QUD_DATA_DIR  game user data directory (contains Mods/, Player.log, build_log.txt)
#   DOTNET        dotnet executable to use for `build`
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
BUILT_DLL="$BUILD_DIR/COQFR.dll"
TRACKED_DLL="$ROOT/languages/lang-fr/COQFR/COQFR.dll"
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
json_files = [root / "manifest.json", root / "languages/lang-fr/COQFR/Patterns.json"]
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
for line in errors:
    print("  " + line)
print(f"Check: {len(xml_files)} XML, {len(json_files)} JSON, {len(errors)} error(s).")
sys.exit(1 if errors else 0)
PY
}

cmd_check() {
  check_syntax
  python3 -I -m unittest discover -s "$ROOT/tests" -p 'test_merge3.py'
  cmd_export
  python3 -I "$ROOT/tools/check_tables.py" "$EXPORT_DIR" "$ROOT/languages/lang-fr" \
    --baseline "$ROOT/tools/check-baseline.jsonl"
}

cmd_install() {
  local use_built=0
  [ "${1:-}" = "--built" ] && use_built=1
  command -v rsync >/dev/null || fail "rsync is required to install the mod."
  [ -d "$QUD_DATA_DIR" ] || fail "game data directory not found: $QUD_DATA_DIR (start the game once, or set QUD_DATA_DIR)."
  check_syntax || fail "check failed, nothing was copied."
  mkdir -p "$TARGET"
  # Only the mod payload is copied: the game compiles every .cs file it finds in a
  # mod folder, so the repository root must never be used as the mod folder.
  rsync -a --delete "$ROOT/manifest.json" "$TARGET/"
  rsync -a --delete "$ROOT/languages/" "$TARGET/languages/"
  if [ "$use_built" = 1 ]; then
    [ -f "$BUILT_DLL" ] || fail "no rebuilt DLL: run 'tools/dev.sh build' first."
    cp -f "$BUILT_DLL" "$TARGET/languages/lang-fr/COQFR/COQFR.dll"
    say "Using rebuilt DLL: $BUILT_DLL"
  fi
  say "Mod copied to: $TARGET"
  say "Tables only changed: use the 'reload' wish in game. C# or DLL changed: restart the game."
}

cmd_build() {
  local csc source ref
  [ -d "$MANAGED" ] || fail "game not found: $MANAGED (set QUD_DIR)."
  csc="$(find_csc)"
  [ -n "$csc" ] || fail ".NET SDK not found. Install the SDK or set DOTNET to the dotnet executable."
  source="$ROOT/languages/lang-fr/CODE/FrenchRuntimePostprocessor.cs"
  mkdir -p "$BUILD_DIR"
  # A response file keeps paths with spaces intact. Same switches as tools/Build-Runtime.ps1,
  # compiled against the game's own mscorlib so that the assembly loads under Unity's Mono.
  {
    printf '%s\n' -nologo -target:library -optimize+ -deterministic -nostdlib -langversion:5 -define:COQFR_PREBUILT
    printf -- '-out:"%s"\n' "$BUILT_DLL"
    for ref in mscorlib netstandard System System.Core Assembly-CSharp 0Harmony Newtonsoft.Json UnityEngine.CoreModule; do
      [ -f "$MANAGED/$ref.dll" ] || fail "missing reference: $MANAGED/$ref.dll"
      printf -- '-r:"%s"\n' "$MANAGED/$ref.dll"
    done
    printf '"%s"\n' "$source"
  } > "$BUILD_DIR/build.rsp"
  "$DOTNET" "$csc" -noconfig "@$BUILD_DIR/build.rsp"
  say "Rebuilt DLL: $BUILT_DLL"
  say "To try it in game: tools/dev.sh install --built"
  say "To ship it: cp \"$BUILT_DLL\" \"$TRACKED_DLL\" (file tracked by git)."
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
  local filter='\[QudFR\]|MODWARN|MODERROR|String table miss|coq-french|CoQ-fr-dev|error CS|Exception'
  if [ "${1:-}" = "-f" ]; then
    [ -f "$player" ] || fail "no $player yet: start the game once."
    tail -n 0 -F "$player" | grep --line-buffered -E "$filter"
    return
  fi
  if [ -f "$build" ]; then
    say "== Mod compilation ($build) =="
    # Section of the build log about this mod, up to the next mod or the load order.
    awk 'BEGIN{IGNORECASE=1} /^.*=== .*(TRADUCTION FRAN|COQ-FR|FRENCH).* ===/{on=1} on&&/==== FINAL LOAD ORDER ====/{on=0} on' "$build" | tail -n 40
  else
    say "No $build yet."
  fi
  if [ -f "$player" ]; then
    say "== Mod lines in Player.log =="
    grep -E "$filter" "$player" | tail -n 60 || say "(no matching line)"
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
  say "Translation debug options: $value. String table misses go to Player.log (tools/dev.sh log)."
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
  say ".NET SDK      : $([ -n "$csc" ] && echo "$csc" || echo "not found; only needed for build")"
  say "Rebuilt DLL   : $([ -f "$BUILT_DLL" ] && echo "$BUILT_DLL" || echo 'none')"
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
  install)   shift; cmd_install "$@" ;;
  build)     cmd_build ;;
  run)       cmd_run ;;
  log)       shift; cmd_log "$@" ;;
  misses)    cmd_misses ;;
  debug)     shift; cmd_debug "$@" ;;
  uninstall) cmd_uninstall ;;
  -h|--help|help) sed -n '2,/^$/p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//' ;;
  *) fail "unknown command: $1 (see tools/dev.sh help)" ;;
esac
