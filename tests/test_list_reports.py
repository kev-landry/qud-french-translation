"""The reader of the translation reports: what a report holds, and how a text finds its English.

The search is the one of the comparison window of the game (FrenchSources.cs, tested in
tests/FrenchGrammar.Tests/SourceTests.cs): the cases below are the same.
"""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
from list_reports import LABEL, PART, TEMPLATE, WHOLE, Sources, plain, read_reports  # noqa: E402


def sources(*pairs):
    return Sources((table, '', english, french) for table, french, english in pairs)


def english(found):
    return [item[3] for item in found]


class PlainTests(unittest.TestCase):
    def test_the_text_as_the_player_reads_it(self):
        for text, expected in (
            ('{{W|Force}} : {{C|15}}', 'Force : 15'),
            ('{{r|{{W|deux}} niveaux}}', 'deux niveaux'),
            ('&yVous &Wgagnez', 'Vous gagnez'),
            ('R&&D et 2 ^^ 3', 'R&D et 2 ^ 3'),
            ('<color=#009403FF>Keypad 7</color>', 'Keypad 7'),
            ('l’ami\u00a0:\u202foui\n  non', "l'ami : oui non"),
            ('a < b et b > c', 'a < b et b > c'),
        ):
            with self.subTest(text=text):
                self.assertEqual(plain(text), expected)


class SourceTests(unittest.TestCase):
    def test_a_text_is_found_whatever_its_case_and_its_markup(self):
        found = sources(('Strings', 'Compétences', 'Skills'), ('Strings', '{{W|Points d’attribut}}', 'Attribute Points'))
        self.assertEqual([(item[0], item[3]) for item in found.find('COMPÉTENCES')], [(WHOLE, 'Skills')])
        self.assertEqual(english(found.find("Points d'attribut")), ['Attribute Points'])

    def test_a_text_still_in_english_is_only_found_whole(self):
        found = sources(('Worlds', 'the salt marshes of Qud', 'the salt marshes of Qud'))
        self.assertEqual(english(found.find('The salt marshes of Qud')), ['the salt marshes of Qud'])
        self.assertEqual(found.find('You enter the salt marshes of Qud.'), [])

    def test_a_table_text_inside_a_longer_text_is_found_longest_first(self):
        found = sources(
            ('Creatures', 'Une masse de poils emmêlés qui gronde.', 'A snarling mess of matted hair.'),
            ('Strings', 'Poids : 12 livres, selon toute apparence.', 'Weight: 12 lbs., by all appearances.'),
            ('Strings', 'poils', 'hair'),
        ).find('Une masse de poils emmêlés qui gronde.\n\nPoids : 12 livres, selon toute apparence.')
        self.assertEqual([item[0] for item in found], [PART, PART])
        self.assertEqual(english(found), ['Weight: 12 lbs., by all appearances.', 'A snarling mess of matted hair.'])

    def test_a_text_with_tokens_is_found_by_the_sentence_it_produces(self):
        found = sources(
            ('Strings', 'Vous rechargez =object.the.name= : =ammo.a.or.stack.name=.', 'You reload =object.the.name= with =ammo.a.or.stack.name=.'),
            ('Strings', 'Vous rechargez =object.the.name=.', 'You reload =object.the.name=.'),
            ('Strings', '=subject.T= =verb:être= ici.', '=subject.T= =verb:are= here.'),
            ('Items', 'revolver en chrome nickelé', 'nickel-plated chrome revolver'),
            ('Items', 'balle de plomb de gros calibre', 'large lead slug'),
        )
        # The sentence comes before the names it holds, and only the fullest template is kept.
        sentence = found.find(':: Vous rechargez votre revolver en chrome nickelé : balle de plomb de gros calibre X6.')
        self.assertEqual([item[0] for item in sentence], [TEMPLATE, PART, PART])
        self.assertEqual(english(sentence), ['You reload =object.the.name= with =ammo.a.or.stack.name=.',
                                             'large lead slug', 'nickel-plated chrome revolver'])
        # A template with too little text of its own would match anything.
        self.assertEqual(found.find('Le fouilleur est ici.'), [])

    def test_the_labels_of_an_assembled_line_are_found_one_by_one(self):
        found = sources(('Strings', 'Niveau', 'Level'), ('Strings', 'PV', 'HP'), ('Strings', 'Poids', 'Weight'))
        line = found.find('Niveau : 4 » PV : 26/28 » XP : 1280/1975 » Poids : 423#')
        self.assertEqual([(item[0], item[3]) for item in line], [(LABEL, 'Level'), (LABEL, 'HP'), (LABEL, 'Weight')])
        self.assertEqual(english(found.find('PV : 28 / 28')), ['HP'])

    def test_a_text_that_no_table_holds_has_no_source(self):
        found = sources(('Strings', 'Compétences', 'Skills'))
        for text in ('Siscka', '42', '', None):
            with self.subTest(text=text):
                self.assertEqual(found.find(text), [])


class ReportTests(unittest.TestCase):
    LOG = '\n'.join((
        'Some other line of the game',
        '[QudFR] Report 1 begin time=2026-12-23T16:05:33 command=CmdQudFRReport',
        '[QudFR] Report 1 zone JoppaWorld.11.20.1.1.12\tRed Rock, 2 strates sous terre',
        '[QudFR] Report 1 text UI Manager/PopupMessage/Message\tPremière ligne\\nseconde\\tcolonne \\\\ fin',
        '[QudFR] Report 1 tmp UI Manager/Stage/MessageLogElement(Clone)\t:: Vous gagnez 50 points !',
        '[QudFR] Report 1 log Vous gagnez 50 points !',
        '[QudFR] Report 1 route [MessageLog] xp\tYou gain 50 XP!\tVous gagnez 50 points !',
        '[QudFR] Report 1 shot /tmp/1.png',
        '[QudFR] Report 1 end texts=2',
        '[QudFR] Report 1 note le mot « points »',
        '[QudFR] Report 2 begin time=2026-12-23T16:06:00 command=CmdQudFRReportQuick',
        '[QudFR] Report 2 end texts=0',
    ))

    def read(self):
        with tempfile.TemporaryDirectory() as folder:
            log = Path(folder) / 'Player.log'
            log.write_text(self.LOG, encoding='utf-8')
            return read_reports([log])

    def test_a_report_holds_its_texts_its_note_and_its_picture(self):
        first, second = self.read()
        self.assertEqual(first['number'], 1)
        self.assertEqual(first['zone'], 'JoppaWorld.11.20.1.1.12 | Red Rock, 2 strates sous terre')
        self.assertEqual(first['texts'][0], ('text', 'UI Manager/PopupMessage/Message', 'Première ligne\nseconde\tcolonne \\ fin'))
        self.assertEqual(first['texts'][1][0], 'tmp')
        self.assertEqual(first['note'], 'le mot « points »')
        self.assertEqual(first['shot'], '/tmp/1.png')
        self.assertEqual(first['lines'], ['Vous gagnez 50 points !'])
        self.assertEqual(second['texts'], [])

    def test_a_sentence_that_a_rule_rewrote_finds_what_the_game_wrote(self):
        first = self.read()[0]
        rewritten = Sources((f'route {fields[0]}', '', fields[1], fields[2]) for fields in first['routes'])
        found = rewritten.find(first['texts'][1][2])
        self.assertEqual([(item[1], item[3]) for item in found], [('route [MessageLog] xp', 'You gain 50 XP!')])


if __name__ == '__main__':
    unittest.main()
