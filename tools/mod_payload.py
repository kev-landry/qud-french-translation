"""Validate the installable files and stage a local, versioned release folder."""
import json
from pathlib import Path
import re
import shutil
import sys
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
REGISTRY = Path('languages/registry/languages.xml')
FRENCH = Path('languages/lang-fr')
HISTORY = FRENCH / 'HistorySpice.jsonc'
NOTICES = (Path('LICENSE'), Path('CREDITS.md'))

# Keep this list explicit: a stray .cs would be compiled by the game and a
# missing lexicon can silently change the text. Review additions here too.
TABLES = '''ActivatedAbilities Biomes Books ChiliadFactions Commands Creatures DamageTypes Data EffectsDetails
EmbarkModules Factions Foods Furniture Genders Genotypes HiddenMutations HiddenObjects
InventoryActions Items Liquids Manual Mods Mutations Naming Options PhysicalPhenomena
PronounSets PropertyDescriptions Quests Relics Skills SparkingBaetyls Statistics
Strings.Conversations Strings.Extend Strings.appendix Strings Subtypes Templates
TutorialStaging Walls Widgets WorldTerrain Worlds ZoneTerrain'''.split()
SOURCES = '''ArticleReplacers.fr BodyPartReplacers.fr DateReplacers.fr DemonstrativeReplacers.fr
FactionReplacers.fr FrenchBodyParts FrenchGrammar FrenchInflection FrenchLexicon FrenchNames FrenchNumbers
FrenchRoutes FrenchSources FrenchTitles FrenchVerbs GrammarSelfTest.fr InventoryCategories.fr LiquidReplacers.fr NameBuilder.fr
PersonTermReplacers.fr PlaceReplacers.fr PluralReplacers.fr PossessiveReplacers.fr
RoutePatches.fr TranslationCompare.fr TranslationReport.fr Translator.fr VariableReplacers.fr VerbReplacers.fr'''.split()
LEXICONS = '''adjectives adjectives-before-noun body-part-modifiers body-parts elision
english-adverbs english-name-parts english-verbs genders plurals verbs'''.split()
FILES = {
    REGISTRY, HISTORY,
    *(FRENCH / f'{name}.fr.xml' for name in TABLES),
    *(FRENCH / 'CODE' / f'{name}.cs' for name in SOURCES),
    *(FRENCH / 'GRAMMAR' / f'{name}.tsv' for name in LEXICONS),
    FRENCH / 'ROUTES/rules.tsv', FRENCH / 'ROUTES/maps.tsv',
}


def read_json(path):
    text = path.read_text(encoding='utf-8-sig')
    if path.suffix == '.jsonc':
        text = re.sub(r'^\s*//.*$', '', text, flags=re.M)
    data = json.loads(text)
    if not isinstance(data, dict):
        raise ValueError(f'{path}: expected a JSON object')
    return data


def validate(root):
    for path in (root / 'languages', *(root / 'languages').rglob('*')):
        if path.is_symlink() or (not path.is_dir() and path.relative_to(root) not in FILES):
            raise ValueError(f'{path}: unexpected mod file or symbolic link')
    for name in sorted(FILES | {Path('manifest.json'), *NOTICES}):
        path = root / name
        if path.is_symlink() or not path.is_file() or not path.stat().st_size:
            raise ValueError(f'{name}: expected a non-empty regular file')
        if name.suffix not in ('.xml', '.tsv', '.cs'):
            continue
        text = path.read_text(encoding='utf-8-sig')
        if name.suffix != '.xml':
            continue
        try:
            table = ET.fromstring(text)
        except ET.ParseError as error:
            raise ValueError(f'{name}: invalid XML: {error}') from error
        if name == REGISTRY:
            if (table.tag != 'languages' or len(table) != 1 or table[0].tag != 'lang'
                    or table[0].get('Code') != 'fr' or not table[0].get('DisplayName') or len(table[0])):
                raise ValueError(f'{name}: expected only the French language declaration')
        elif table.get('Lang') != 'fr' or '▶' in text or '▶' in ET.tostring(table, encoding='unicode'):
            raise ValueError(f'{name}: expected Lang="fr" and no untranslated ▶ markers')

    manifest = read_json(root / 'manifest.json')
    for key in ('id', 'title', 'author', 'version'):
        if not isinstance(manifest.get(key), str) or not manifest[key].strip():
            raise ValueError(f'manifest.json: missing {key}')
    if not re.fullmatch(r'[0-9]+\.[0-9]+\.[0-9]+', manifest['version']):
        raise ValueError('manifest.json: expected a major.minor.patch version')
    if manifest.get('Directories') != [
        {'Paths': [REGISTRY.parent.as_posix()]},
        {'Paths': [FRENCH.as_posix()], 'Languages': ['fr']},
    ]:
        raise ValueError('manifest.json: expected a public registry and a French-only directory')
    history = read_json(root / HISTORY)
    if history.get('lang') != 'fr' or not isinstance(history.get('spice'), dict) or not history['spice']:
        raise ValueError(f'{HISTORY}: expected lang="fr" and a non-empty spice object')
    return manifest['version']


def package(root, version):
    cache = root / '.translation-cache'
    if cache.is_symlink():
        raise ValueError(f'{cache}: refusing a symbolic link')
    cache.mkdir(exist_ok=True)
    target = cache / f'QudFR-{version}'
    # Keep the backup outside the temporary directory, even if rollback fails.
    previous = cache / f'{target.name}.previous'
    if previous.exists() or previous.is_symlink():
        raise ValueError(f'Check the previous package before retrying: {previous}')
    with tempfile.TemporaryDirectory(dir=cache) as work:
        stage = Path(work) / 'mod'
        for name in sorted(FILES | {Path('manifest.json'), *NOTICES}):
            (stage / name).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(root / name, stage / name)
            print(name)
        if target.exists() or target.is_symlink():
            if target.is_symlink() or not target.is_dir():
                raise ValueError(f'{target}: refusing to replace a link or file')
            target.rename(previous)
        try:
            stage.rename(target)
        except OSError:
            if previous.exists():
                previous.rename(target)
            raise
        if previous.exists():
            shutil.rmtree(previous)
    print(f'Local package: {target} ({len(FILES) + 1 + len(NOTICES)} files)')


if __name__ == '__main__':
    try:
        version = validate(ROOT)
        if sys.argv[1:] == ['package']:
            package(ROOT, version)
        else:
            print(f'Checked mod {version}: {len(FILES)} language files, manifest and notices.')
    except (ValueError, OSError) as error:
        sys.exit(f'Error: {error}')
