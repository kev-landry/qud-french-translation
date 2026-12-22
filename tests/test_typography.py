import json
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
import typography
from merge3 import TOKEN, roots_in
from typography import Displayed, check_typography, fix, fix_json, fix_xml

MARKUP_NAME = typography.re.compile(r'\{\{[^|{}\n]*\|')
SPACED = typography.re.compile(r' ([?!:;])')
CHOICE = typography.re.compile(r'=(?:[^=\s:#|]*\.)?(?:is|if)[A-Za-z]*:[^=|#]*=', typography.re.I)


def game_tokens(text):
    """The tokens of a text as the game reads them (2.0.212.33, XRL/GameText.cs:599-650),
    written apart from the pattern of the tool: '=' opens a token; a space or a line
    break in its name, or in the name of a post-processor, gives it up; ':' and '#'
    open a parameter, '|' a post-processor; '=' closes it."""
    tokens, start, name = [], -1, True
    for index, char in enumerate(text):
        if start < 0:
            if char == '=':
                start, name = index, True
        elif char in ' \n' and name:
            start = -1
        elif char in ':#':
            name = False
        elif char == '|':
            name = True
        elif char == '=':
            if index > start + 1:
                tokens.append(text[start:index + 1])
            start = -1
    return tokens


def strip_choice_texts(text):
    """Without the tokens whose texts are displayed, and so corrected (=x.ifPlural:a:b=)."""
    return CHOICE.sub('', text)


def only_typography_differs(before, after):
    """Walk both texts: every difference must be one of the three allowed edits."""
    i = j = 0
    while i < len(before) and j < len(after):
        if before[i] == after[j]:
            i, j = i + 1, j + 1
        elif after[j] == '\u2019':
            for straight in ("'", '&apos;', '&#39;', '&#x27;'):
                if before.startswith(straight, i):
                    i += len(straight)
                    break
            else:
                return False
            while before[i] == ' ' and after[j + 1] != ' ':   # d' un -> d’un
                i += 1
            j += 1
        elif after[j] == ' ' and before[i] in '?!:;':
            j += 1
        else:
            return False
    return i == len(before) and j == len(after)


class RuleTests(unittest.TestCase):
    def test_apostrophes(self):
        cases = {
            "l'homme": 'l’homme', "aujourd'hui": 'aujourd’hui', "d'{{K|encre}}": 'd’{{K|encre}}',
            "d'=stairways= ici": 'd’=stairways= ici', "l'": 'l’', "{{r|l'}}": '{{r|l’}}',
            "pour l' éternité": 'pour l’éternité', "J' ai une =spice:x=": 'J’ai une =spice:x=',
            # Quotation marks, English leftovers and prime signs are not French apostrophes.
            "avec 'l' pour voir": "avec 'l' pour voir", "le mot 'ami'.": "le mot 'ami'.",
            "Ol' Uri": "Ol' Uri", "(=count=')": "(=count=')",
        }
        for value, expected in cases.items():
            self.assertEqual(fix(value), expected, value)

    def test_spaces_before_high_punctuation(self):
        cases = {
            'Bonjour! Ça va?': 'Bonjour ! Ça va ?', 'Quoi?!': 'Quoi ?!', 'Durée: 5 tours': 'Durée : 5 tours',
            '{{y|Type:}} =class=': '{{y|Type :}} =class=', '{{W|mot}}:': '{{W|mot}} :',
            'Qui est =subject.name=?': 'Qui est =subject.name= ?', 'un; deux': 'un ; deux',
            # Already spaced, or not punctuation between words.
            'déjà ! ok ?': 'déjà ! ok ?', '12:30': '12:30', 'http://exemple': 'http://exemple',
            'Distance 1: proche': 'Distance 1: proche', '(100? - 97? PP)': '(100? - 97? PP)', '...?': '...?',
        }
        for value, expected in cases.items():
            self.assertEqual(fix(value), expected, value)
        self.assertEqual(fix('Bonjour!', punctuation=False), 'Bonjour!')

    def test_tokens_markup_names_and_references_are_never_changed(self):
        for value in ("=subject.Name's= =object.name=", "=subject.Does:s'en aller=", "=trader.Does:don't|strip=",
                      '=n.isplural:sont:est=', '{{a:b|texte}}', "<spice.l'x.!random>",
                      # A space before this colon would make the game print the token.
                      'les =@tagList.join: |pluralize=', '=messages.join:\n=', '=a.b:x!:y?='):
            self.assertEqual(fix(value), value)
        self.assertEqual(fix("=subject.Name's= l'épée!"), "=subject.Name's= l’épée !")

    def test_the_texts_of_a_choice_token_are_displayed_and_corrected(self):
        self.assertEqual(fix("=ifplayerplural:vous l'avez:tu l'as= dit!"), '=ifplayerplural:vous l’avez:tu l’as= dit !')
        self.assertEqual(fix("=part.ifPlural:ils n'ont pas:il n'a pas="), '=part.ifPlural:ils n’ont pas:il n’a pas=')
        # Nothing else changes in a token: no space is added, no other token is read.
        self.assertEqual(fix("=x.ifPlural:quoi?:l' un="), "=x.ifPlural:quoi?:l' un=")
        self.assertEqual(fix("=x.ifPlural:l'un|title="), "=x.ifPlural:l'un|title=")

    def test_a_second_pass_changes_nothing(self):
        for value in ("C'est l' heure: d'=x=!", "{{r|l'}}", "Quoi?! d' accord; oui"):
            once = fix(value)
            self.assertNotEqual(once, value)
            self.assertEqual(fix(once), once)


class RewriteTests(unittest.TestCase):
    EXPORT = '''<objects><object Name="Cup"><part Name="Render" DisplayName="▶cup" Tile="a'b.png"/>
        <part Name="Description" Short="▶It's a cup."/><tag Name="Key" Value="it's"/></object></objects>'''
    TABLE = '''<?xml version='1.0' encoding='UTF-8'?>
<objects Lang="fr" Encoding="utf-8">
  <!-- l'homme: commentaire -->
  <object Name="Cup" Load="Merge">
    <part Name="Render" DisplayName="coupe d&apos;argent" Tile="a'b.png"/>
    <part Name='Description' Short="C'est une coupe: l'=x= !&#10;Vide?"/>
    <tag Name="Key" Value="it's"/>
    <xtagGrammar gender="f"/>
  </object>
</objects>
'''

    def rewrite(self, table, export):
        root = ET.fromstring(table.encode())
        displayed, _ = Displayed({'objects': [('export', ET.fromstring(export))]}).table(root)
        return fix_xml(table, root, displayed)

    def test_only_displayed_values_change_and_other_bytes_stay(self):
        fixed = self.rewrite(self.TABLE, self.EXPORT)
        self.assertEqual(fixed, self.TABLE
                         .replace('coupe d&apos;argent', 'coupe d’argent')
                         .replace("C'est une coupe: l'=x= !&#10;Vide?", 'C’est une coupe : l’=x= !&#10;Vide ?'))
        self.assertTrue(only_typography_differs(self.TABLE, fixed))
        self.assertEqual(self.rewrite(fixed, self.EXPORT), fixed)

    @staticmethod
    def french_only(root):
        english = typography._untranslated(Displayed({}), root)
        return lambda elem, field: (elem, field) not in english

    def test_strings_keep_their_id_and_context(self):
        table = '''<strings Lang="fr"><string Context="Bob's shop" ID="It's =a='s!">C'est =a='s!</string>
            <string ID="Don't stop!">Don't stop!</string><string ID="Why?" Value="Pourquoi?"/></strings>'''
        root = ET.fromstring(table)
        displayed, _ = Displayed({}).table(root)
        fixed = fix_xml(table, root, displayed, self.french_only(root))
        self.assertEqual(fixed, table.replace(">C'est =a='s!<", ">C’est =a='s !<").replace('"Pourquoi?"', '"Pourquoi ?"')
                         .replace(">Don't stop!<", '>Don’t stop!<'))
        # Still the English source after its apostrophe changed: no French spacing.
        root = ET.fromstring(fixed)
        self.assertEqual(fix_xml(fixed, root, Displayed({}).table(root)[0], self.french_only(root)), fixed)

    def test_naming_fragments_and_typed_keywords_are_left_alone(self):
        naming = '''<naming><namestyle Name="x"><prefix Name="k'a"/><value Name="l'ermite"/></namestyle></naming>'''
        export = '''<naming><namestyle Name="x"><prefix Name="▶k'a"/><value Name="▶the hermit"/></namestyle></naming>'''
        root = ET.fromstring(naming)
        displayed, _ = Displayed({'naming': [('export', ET.fromstring(export))]}).table(root)
        self.assertFalse(displayed(root[0][0], 'Name'))
        # The key of <value> holds its French name: the shape of the slot decides.
        self.assertTrue(displayed(root[0][1], 'Name'))
        options = '<options><option ID="a" DisplayText="l\'image" SearchKeywords="débit d\'image"/></options>'
        export = '<options><option ID="a" DisplayText="▶image" SearchKeywords="▶frame rate"/></options>'
        root = ET.fromstring(options)
        displayed, _ = Displayed({'options': [('export', ET.fromstring(export))]}).table(root)
        self.assertEqual(fix_xml(options, root, displayed), options.replace("l'image", 'l’image'))

    def test_json_values_change_and_keys_do_not(self):
        text = '{\n  "lang": "fr",\n  "spice": {"l\'clé": ["l\'épée", "d\\u0027eau!", "=x|\'s= d\'or"]}\n}\n'
        fixed = fix_json(text)
        self.assertEqual(fixed, text.replace('"l\'épée"', '"l’épée"').replace('d\\u0027eau!', 'd’eau !')
                         .replace("= d'or", '= d’or'))
        self.assertEqual(list(json.loads(fixed)['spice']), ["l'clé"])
        self.assertEqual(fix_json(fixed), fixed)

    def test_json_paths_are_not_text(self):
        # "_failureredirect" names another entry (HistoryKit/HistoricStringExpander.cs:306).
        text = """{"spice": {"a": {"_failureredirect": "spice.l'a.x!", "b": ["l'eau!"]}}}"""
        self.assertEqual(fix_json(text), text.replace("l'eau!", 'l’eau !'))
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder, 'HistorySpice.jsonc')
            path.write_text(text, encoding='utf-8')
            self.assertEqual([value for _, value in typography.spice_values(path)], ["l'eau!"])

    def test_words_that_the_player_types_are_left_alone(self):
        table = """<strings><string Context="ArkCore Prompt" ID="OPEN ARK">OUVRIR L'ARCHE</string></strings>"""
        root = ET.fromstring(table)
        displayed, _ = Displayed({}).table(root)
        self.assertEqual(fix_xml(table, root, displayed), table)

    def test_typed_confirmations_can_be_typed(self):
        # The game compares the upper-cased input with these words: ArkCore.cs:102,
        # XRLCore.cs:1096,1791. A lower-case letter could never match.
        for _, root in roots_in(typography.LANG, '.fr.xml')['strings']:
            for elem in root.iter('string'):
                if elem.get('Context') in ('ArkCore Prompt', 'Core Quit Prompt', 'Core Abandon Prompt'):
                    value = elem.get('Value') or elem.text
                    self.assertRegex(value, r'^[A-Z][A-Z ]*$', elem.get('Context'))


class RealTableTests(unittest.TestCase):
    """The fixer replayed on the real tables: a proof that it only touches displayed text."""

    @classmethod
    def setUpClass(cls):
        revision = (ROOT / 'tools/export-revision').read_text(encoding='utf-8').strip()
        cls.export_dir = ROOT / '.translation-cache' / revision / 'ExampleLanguage'

    def setUp(self):
        if not self.export_dir.is_dir():
            self.skipTest('English export not cached: run tools/dev.sh export')

    def test_the_check_and_the_fixer_agree_on_every_file(self):
        # Not "the tables are clean": that is what P1 and P2 report, as NEW lines.
        export = roots_in(self.export_dir, '.example.xml')
        findings = defaultdict(list)
        check_typography(export, roots_in(typography.LANG, '.fr.xml'), typography.LANG, findings)
        reported = {item['file'] for code in ('P1', 'P2') for item in findings[code]}
        rewritten = {path.name for path, text, fixed in typography.fixed_files(export, typography.LANG) if fixed != text}
        self.assertEqual(rewritten, reported)

    def test_a_degraded_copy_is_restored_without_touching_keys_tokens_or_markup(self):
        export = roots_in(self.export_dir, '.example.xml')
        rules = Displayed(export)
        changed = restored = 0
        for _, files in sorted(roots_in(typography.LANG, '.fr.xml').items()):
            for path, root in files:
                text = Path(path).read_text(encoding='utf-8')
                # Every typographic apostrophe back to a straight one and every space
                # before ? ! : ; removed, everywhere in the file: identifiers, keys
                # and tokens included.
                degraded = SPACED.sub(r'\1', text.replace('\u2019', "'"))
                droot = ET.fromstring(degraded.encode())
                displayed, _ = rules.table(droot)
                fixed = fix_xml(degraded, droot, displayed)
                self.assertTrue(only_typography_differs(degraded, fixed), path.name)
                changed += fixed != degraded
                restored += fixed == text
                for before, after in zip(droot.iter(), ET.fromstring(fixed.encode()).iter(), strict=True):
                    self.assertEqual(before.tag, after.tag)
                    self.assertEqual(list(before.attrib), list(after.attrib))
                    for name in ('ID', 'Context', 'Load', 'Lang', 'Encoding'):
                        self.assertEqual(before.get(name), after.get(name))
                    for old, new in [(before.get(a), after.get(a)) for a in before.attrib] + \
                                    [(before.text or '', after.text or ''), (before.tail or '', after.tail or '')]:
                        if old != new:
                            self.assertEqual(game_tokens(strip_choice_texts(old)), game_tokens(strip_choice_texts(new)), path)
                            self.assertEqual(MARKUP_NAME.findall(old), MARKUP_NAME.findall(new))
        self.assertGreater(changed, 20)
        self.assertGreater(restored, 5)

    def test_the_tokens_of_the_tables_are_those_the_game_reads(self):
        # The fixer protects tokens with a pattern; the game reads them with a state
        # machine. On the real tables, both must see the same tokens.
        for _, files in sorted(roots_in(typography.LANG, '.fr.xml').items()):
            for path, root in files:
                for elem in root.iter():
                    for value in [*elem.attrib.values(), elem.text or '']:
                        if '=' in value:
                            protected = [match.group() for match in typography.ENGINE_TOKEN.finditer(value)]
                            self.assertEqual(protected, game_tokens(value), f'{Path(path).name}: {value[:120]}')

    def test_relic_names_still_match_the_chronicle_texts(self):
        # The game looks a relic name of HistorySpice.jsonc up in the names of
        # Relics.fr.xml (XRL.World/RelicGenerator.cs, TypeMap): both are converted together.
        texts = {value.casefold() for _, value in typography.spice_values(typography.LANG / typography.SPICE)}
        names = [elem.get('Name') for elem in ET.parse(typography.LANG / 'Relics.fr.xml').getroot().iter('relictypemapping')]
        matching = [name for name in names if name.casefold() in texts]
        self.assertGreaterEqual(len(matching), 40)
        for name in ('l’épée', 'outil de l’étoile', 'Lire l’horoscope'):
            self.assertIn(name, matching)


class CheckTests(unittest.TestCase):
    def test_english_punctuation_is_not_reported_on_untranslated_text(self):
        table = ET.fromstring('''<strings Lang="fr"><string ID="Hello!">Bonjour!</string>
            <string ID="Don't stop!">Don't stop!</string><string ID="It's">C'est</string></strings>''')
        found = defaultdict(list)
        check_typography({}, {'strings': [('Strings.fr.xml', table)]}, ROOT / 'missing', found)
        self.assertEqual({code: [item['id'] for item in items] for code, items in found.items()},
                         {'P2': ['Hello!'], 'P1': ["Don't stop!", "It's"]})


if __name__ == '__main__':
    unittest.main()
