"""The translator's tools: text search, priorities, and the guide's token table."""
import re
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
import find_text
import todo
import token_examples

EXPORT = '''<strings Lang="example">
  <string Context="Door Open" ID="You open =object.the.name=.">\u25b6You open =object.the.name=.</string>
  <string Context="Ability Name" ID="Mark Target">\u25b6Mark Target</string>
  <string ID="Don't">\u25b6Don't</string>
</strings>'''
FRENCH = '''<strings Lang="fr">
  <string Context="Door Open" ID="You open =object.the.name=.">Vous ouvrez {{W|l\u2019\u00e9trange}} =object.the.name=.</string>
  <string ID="Don't">Don't</string>
</strings>'''
OBJECTS = '<objects><object Name="Dagger"><part Name="Render" DisplayName="{0}"/></object></objects>'


class Tables(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.export, self.lang = Path(self.folder.name, 'export'), Path(self.folder.name, 'lang')
        self.export.mkdir()
        self.lang.mkdir()
        (self.export / 'Strings.example.xml').write_text(EXPORT, encoding='utf-8')
        (self.export / 'Items.example.xml').write_text(OBJECTS.format('\u25b6dagger'), encoding='utf-8')
        (self.lang / 'Strings.fr.xml').write_text(FRENCH, encoding='utf-8')
        (self.lang / 'Items.fr.xml').write_text(OBJECTS.format('dague'), encoding='utf-8')

    def find(self, words):
        return list(find_text.results(self.export, self.lang, words))


class FindTests(Tables):
    def test_words_are_found_whatever_their_case_accents_apostrophes_and_markup(self):
        for words in ("l'etrange", 'VOUS OUVREZ L’ÉTRANGE', 'you open'):
            found = self.find(words)
            self.assertEqual([(item['file'], item['line'], item['state']) for item in found],
                             [('Strings.fr.xml', 2, 'translated')], words)

    def test_a_table_value_gives_its_line_and_its_english(self):
        found, = self.find('dague')
        self.assertEqual((found['file'], found['line'], found['english']), ('Items.fr.xml', 1, 'dagger'))

    def test_a_string_without_french_gives_the_line_to_add_with_its_english_text(self):
        for words in ('mark target', 'ability name'):
            found, = self.find(words)
            self.assertEqual(found['state'], 'missing: no French entry')
            self.assertEqual(found['add'], '<string Context="Ability Name" ID="Mark Target">Mark Target</string>')

    def test_words_that_a_token_gives_are_left_out_and_such_results_come_last(self):
        text = (self.export / 'Strings.example.xml').read_text(encoding='utf-8')
        (self.export / 'Strings.example.xml').write_text(text.replace('</strings>', '''
  <string Context="Fire A" ID="=subject.Does:roll= on the ground!">\u25b6=subject.Does:roll= on the ground!</string>
  <string Context="Fire B" ID="You cannot roll on the ground.">\u25b6You cannot roll on the ground.</string>
</strings>'''), encoding='utf-8')
        self.assertEqual([(item['label'], item['skipped']) for item in self.find('roll on the ground')],
                         [('Context="Fire B"', 0), ('Context="Fire A"', 1)])
        self.assertEqual([(item['label'], item['skipped']) for item in self.find('the snapjaw rolls on the ground')],
                         [('Context="Fire A"', 3)])
        self.assertEqual([item['label'] for item in self.find('vous ouvrez l’étrange coffre')], ['Context="Door Open"'])
        # Too little is left to tell one sentence from another.
        self.assertEqual(self.find('snapjaw rolls the ground'), [])
        self.assertEqual(self.find('rolls ground'), [])

    def test_each_value_gets_its_own_line_even_when_another_starts_like_it(self):
        (self.lang / 'Items.fr.xml').write_text('''<objects>
  <object Name="Dagger">
    <part Name="Render" DisplayName="dague"/>
    <part Name="Description" Short="Une lame courte."/>
  </object>
  <object Name="Dagger2">
    <part Name="Render" DisplayName="dague"/>
    <part Name="Description"
          Short="Une lame courte. Et vieille."/>
    <note>
      Une lame courte.
    </note>
  </object>
</objects>''', encoding='utf-8')
        parts = '<part Name="Render" DisplayName="\u25b6dagger"/><part Name="Description" Short="\u25b6A short blade."/>'
        (self.export / 'Items.example.xml').write_text(
            f'<objects><object Name="Dagger">{parts}</object><object Name="Dagger2">{parts}</object></objects>', encoding='utf-8')
        self.assertEqual([item['line'] for item in self.find('dague')], [3, 7])
        self.assertEqual([item['line'] for item in self.find('une lame courte')], [4, 8, 11])

    def test_a_table_field_without_french_is_named(self):
        (self.export / 'Items.example.xml').write_text(
            '<objects><object Name="Dagger"><part Name="Render" DisplayName="\u25b6dagger"/>'
            '<part Name="Description" Short="\u25b6A short blade."/></object></objects>', encoding='utf-8')
        found, = self.find('a short blade')
        self.assertEqual((found['file'], found['state'], found['label']),
                         ('Items.fr.xml', 'missing: no French value in this table',
                          'objects/object[Name=Dagger]#1/part[Name=Description]#1/@Short'))

    def test_a_value_left_in_english_is_said_so(self):
        found, = self.find("don't")
        self.assertEqual(found['state'], 'not translated: still the English text')

    def test_long_texts_are_cut_around_the_words(self):
        text = 'début ' + 'mot ' * 80 + 'la cible ici ' + 'fin ' * 80
        cut = find_text.excerpt(text, 'la cible')
        self.assertLessEqual(len(cut), 164)
        self.assertIn('la cible', cut)


class TodoTests(Tables):
    LOG = '''Version: 2.0.212.33
ERROR - System.Exception: String table miss - Lang fr - Context="Door Open" ID="You open =object.the.name=."
MODERROR [mod] - System.Exception: String table miss - Lang fr - Context="Ability Name" ID="Mark Target"
MODERROR [mod] - System.Exception: String table miss - Lang fr - Context="Shop &amp; Trade" ID="&lt;none&gt;"
MODERROR [mod] - System.Exception: String table miss - Lang fr - Context="Ability Name" ID="Mark Target"
MODERROR [mod] - System.Exception: String table miss - Lang fr - Context="Empty" ID=""
'''

    def record(self, rows, date='2026-12-21', session='combat'):
        log = Path(self.folder.name, 'Player.log')
        log.write_text(self.LOG, encoding='utf-8')
        return todo.record(rows, todo.log_misses(log), todo.translated(self.lang), {('Ability Name', 'Mark Target')},
                           date, todo.game_version(log), session)

    def test_a_session_adds_what_the_game_did_not_find_and_keeps_where_it_was_seen(self):
        rows = self.record([])
        # The first line was logged before the mod was loaded: its French exists.
        self.assertEqual([(row['context'], row['id'], row['list']) for row in rows],
                         [('Ability Name', 'Mark Target', 'new-strings'), ('Shop & Trade', '<none>', None)])
        self.assertEqual({(row['first_seen'], row['game'], row['session']) for row in rows},
                         {('2026-12-21', '2.0.212.33', 'combat')})
        again = self.record([dict(row) for row in rows], date='2027-01-05', session='inventory')
        self.assertEqual(again, rows)

    def test_a_translated_string_leaves_the_list(self):
        rows = self.record([])
        text = (self.lang / 'Strings.fr.xml').read_text(encoding='utf-8')
        # The line that "find" gives, pasted and left in English: still to translate.
        pasted = text.replace('</strings>', '<string Context="Ability Name" ID="Mark Target">Mark Target</string></strings>')
        (self.lang / 'Strings.fr.xml').write_text(pasted, encoding='utf-8')
        self.assertEqual([row['id'] for row in self.record(rows)], ['Mark Target', '<none>'])
        (self.lang / 'Strings.fr.xml').write_text(pasted.replace('>Mark Target<', '>Marquer la cible<'), encoding='utf-8')
        self.assertEqual([row['id'] for row in self.record(rows)], ['<none>'])

    def test_a_text_made_of_tokens_only_is_translated_as_it_is(self):
        text = (self.lang / 'Strings.fr.xml').read_text(encoding='utf-8')
        (self.lang / 'Strings.fr.xml').write_text(
            text.replace('</strings>', '<string ID="=term|title=">=term|title=</string></strings>'), encoding='utf-8')
        known = todo.translated(self.lang)
        self.assertTrue(known('Any', '=term|title='))
        self.assertFalse(known('', "Don't"))

    def test_the_tracked_list_is_well_formed(self):
        for row in todo.read(todo.SEEN):
            self.assertEqual(tuple(row), todo.FIELDS)
            self.assertRegex(row['first_seen'], r'^\d{4}-\d\d-\d\d$')
            self.assertTrue(row['id'])


class GuideTests(unittest.TestCase):
    GUIDE = (ROOT / 'CONTRIBUTING.md').read_text(encoding='utf-8')
    ROWS = token_examples.examples()

    def test_the_token_table_of_the_guide_is_the_tested_one(self):
        self.assertEqual(token_examples.updated(self.GUIDE, self.ROWS), self.GUIDE,
                         'run: python3 tools/token_examples.py --write')

    def test_every_token_of_the_guide_has_a_tested_example(self):
        tested = {row[1] for row in self.ROWS}
        written = {token.replace('\\|', '|') for token in re.findall(r'`(=[^`\n]*=)`', self.GUIDE)}
        self.assertEqual(sorted(written - tested), [], 'add these tokens to tests/token-examples.tsv')

    def test_every_tested_token_exists_in_the_mod_or_in_the_game(self):
        code = '\n'.join(path.read_text(encoding='utf-8') for path in (ROOT / 'languages/lang-fr/CODE').glob('*Replacers.fr.cs'))
        declared = set()
        for attribute in re.finditer(r'\[Variable(?:Replacer|PostProcessor)\((?:new string\[\] \{([^}]*)\})?', code):
            # Without a list of names, the token has the name of its method.
            method = re.compile(r'public static \w+ (\w+)\(').search(code, attribute.end()).group(1)
            names = re.findall(r'"([^"]+)"', attribute.group(1) or '')
            declared.update(name.lower() for name in names or [method])
        # Tokens of the game itself, whose French article comes from CODE/Translator.fr.cs:
        # XRL.World.Text.Delegates/GenderedNounReplacers.cs:191,239 (2.0.212.33), and the
        # ordinal name of a body part, BodyPartReplacers.cs:10.
        game = {'the.name', 't', 'a.name', 'its.item', 'direction.expanded', 'ordinalname'}
        for token in sorted({row[1] for row in self.ROWS}):
            head, *processors = token.strip('=').split('|')
            key = head.split('#')[0].split(':')[0].partition('.')[2].lower()
            if key:
                self.assertIn(key, declared | game, token)
            for processor in processors:
                # |Of#possessor is the post-processor "of", capitalised, with its argument.
                self.assertIn(re.split('[:#]', processor)[0].lower(), declared, token)

    def test_examples_name_a_need_and_a_result(self):
        for need, token, subject, argument, expected in self.ROWS:
            self.assertTrue(need and expected and (subject or argument), token)
            self.assertNotIn("'", expected, token)


if __name__ == '__main__':
    unittest.main()
