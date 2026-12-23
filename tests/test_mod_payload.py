"""Exercise the language boundary and local package on disposable copies."""
from collections import defaultdict
import contextlib
import io
import json
from pathlib import Path
import shutil
import sys
import tempfile
import unittest
from unittest.mock import patch
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import mod_payload as mod
from check_tables import check_strings, check_structural


class PayloadTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        for name in mod.FILES | {Path('manifest.json'), *mod.NOTICES}:
            path = self.root / name
            path.parent.mkdir(parents=True, exist_ok=True)
            if name.name.endswith('.fr.xml'):
                path.write_text('<strings Lang="fr"/>')
            else:
                shutil.copyfile(mod.ROOT / name, path)

    def test_unconditional_parent_would_include_the_scripts(self):
        path = self.root / 'manifest.json'
        manifest = json.loads(path.read_text())
        manifest['Directories'][0]['Paths'] = ['languages']
        path.write_text(json.dumps(manifest))
        with self.assertRaisesRegex(ValueError, 'French-only'):
            mod.validate(self.root)

    def test_history_requires_a_string_language(self):
        for lang in (None, ['fr'], 'en'):
            (self.root / mod.HISTORY).write_text(json.dumps({'lang': lang, 'spice': {'a': []}}))
            with self.assertRaisesRegex(ValueError, 'lang='):
                mod.validate(self.root)

    def test_registry_cannot_rename_english(self):
        (self.root / mod.REGISTRY).write_text(
            '<languages><lang Code="fr" DisplayName="Français"/>'
            '<lang Code="en" DisplayName="Anglais"/></languages>')
        with self.assertRaisesRegex(ValueError, 'only the French'):
            mod.validate(self.root)

    def test_extra_token_delimiter_and_empty_translation(self):
        table = ET.fromstring('''<strings>
            <string ID="Language (=currentLanguage=)">Langue (==currentLanguage=)</string>
            <string ID="=obj.name=" Value=""/>
            <string ID="=a==b=">=a==b=</string>
        </strings>''')
        findings = defaultdict(list)
        check_strings({}, {'strings': [('Strings.fr.xml', table)]}, findings)
        self.assertEqual([row['id'] for row in findings['T1']], ['Language (=currentLanguage=)', '=obj.name='])

    def test_french_chooses_the_capitals_of_a_title(self):
        table = ET.fromstring('''<strings>
            <string ID="Activate =object.basename|strip|title=">Activer =object.basename|strip|le=</string>
            <string ID="next to =note.text=">à côté =note.text|initLowerIfArticle|de=</string>
            <string ID="Find =item.name|strip|title=">Trouver =item.name|title=</string>
        </strings>''')
        findings = defaultdict(list)
        check_strings({}, {'strings': [('Strings.fr.xml', table)]}, findings)
        self.assertEqual([row['id'] for row in findings['T1']], ['Find =item.name|strip|title='])

    def test_tokens_of_a_message_table_are_compared_with_the_export(self):
        def table(text):
            return ET.fromstring(f'<damageTypes><damage Name="Burning"><message>{text}</message></damage></damageTypes>')

        def findings_for(text):
            findings = defaultdict(list)
            english = table('▶=target.Does:take= =amount= damage from the fire!')
            check_structural({'damagetypes': [('DamageTypes.example.xml', english)]},
                             {'damagetypes': [('DamageTypes.fr.xml', table(text))]}, findings)
            return {code: [(row['missing'], row['extra']) for row in rows] for code, rows in findings.items()}

        self.assertEqual({}, findings_for('=target.Does:subir= =amount.things:dégât= à cause du feu !'))
        self.assertEqual({'T1': [(['=target.Does:*='], ['=targt.Does:*='])]},
                         findings_for('=targt.Does:subir= =amount.things:dégât= à cause du feu !'))

    def test_tokens_of_a_description_are_compared_with_the_export(self):
        def table(text):
            return ET.fromstring('<objects><object Name="Honey Skunk"><part Name="Description" '
                                 f'Short="{text}"/></object></objects>')

        def findings_for(text):
            findings = defaultdict(list)
            english = table("▶=pronouns.Subjective==verb:'re:afterpronoun= become sticky with =pronouns.possessive= honey.")
            check_structural({'creatures': [('Creatures.example.xml', english)]},
                             {'creatures': [('Creatures.fr.xml', table(text))]}, findings)
            return {code: [(row.get('missing'), row.get('extra')) for row in rows] for code, rows in findings.items()}

        # The sentence is rebuilt: the possessive opens it, the glued verb is written after a space.
        self.assertEqual({}, findings_for('=pronouns.Possessive:m= miel a rendu poisseux ce que '
                                          '=pronouns.subjective= =verb:devenir:afterpronoun=.'))
        # A pronoun written in full instead of its token is a lost token.
        self.assertEqual({'T1': [(['=pronouns.possessive='], [])]},
                         findings_for('=pronouns.Subjective= =verb:devenir:afterpronoun= poisseux de son miel.'))

    def test_invalid_tables(self):
        path = self.root / mod.FRENCH / 'Items.fr.xml'
        for data in ('<objects/>', '<objects Lang="en"/>', '<objects Lang="fr">&#9654;</objects>'):
            path.write_text(data)
            with self.assertRaisesRegex(ValueError, 'Items.fr.xml'):
                mod.validate(self.root)

    def test_unexpected_and_missing_files(self):
        for name in ('CODE/Extra.cs', 'old.DLL', 'notes.txt'):
            path = self.root / mod.FRENCH / name
            path.touch()
            with self.assertRaisesRegex(ValueError, 'unexpected'):
                mod.validate(self.root)
            path.unlink()
        (self.root / mod.FRENCH / 'GRAMMAR/verbs.tsv').unlink()
        with self.assertRaisesRegex(ValueError, 'verbs.tsv'):
            mod.validate(self.root)

    def test_staged_copy_is_complete_and_replaces_stale_files(self):
        version = mod.validate(self.root)
        target = self.root / '.translation-cache' / f'QudFR-{version}'
        target.mkdir(parents=True)
        (target / 'stale.cs').touch()
        (self.root / 'workshop.json').touch()
        with contextlib.redirect_stdout(io.StringIO()):
            mod.package(self.root, version)
        self.assertEqual(mod.validate(target), version)
        self.assertEqual({p.name for p in target.iterdir()},
                         {'LICENSE', 'CREDITS.md', 'manifest.json', 'languages'})
        for path in target.rglob('*'):
            if path.is_file():
                self.assertEqual(path.read_bytes(), (self.root / path.relative_to(target)).read_bytes())

    def test_failed_copy_preserves_previous_package(self):
        target = self.root / '.translation-cache/QudFR-1.2.3'
        target.mkdir(parents=True)
        (target / 'previous').touch()
        with patch.object(shutil, 'copyfile', side_effect=OSError), self.assertRaises(OSError):
            mod.package(self.root, '1.2.3')
        self.assertTrue((target / 'previous').exists())

    def test_failed_final_rename_restores_previous_package(self):
        target = self.root / '.translation-cache/QudFR-1.2.3'
        target.mkdir(parents=True)
        (target / 'previous').touch()
        rename = Path.rename

        def fail_stage(path, destination):
            if path.name == 'mod':
                raise OSError('rename failed')
            return rename(path, destination)

        with patch.object(Path, 'rename', fail_stage), contextlib.redirect_stdout(io.StringIO()):
            with self.assertRaisesRegex(OSError, 'rename failed'):
                mod.package(self.root, '1.2.3')
        self.assertTrue((target / 'previous').exists())
