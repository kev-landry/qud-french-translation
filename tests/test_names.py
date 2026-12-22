import csv
import io
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
from check_tables import check_names, check_structural
from review_names import review


def findings(xml, decisions=()):
    root = ET.fromstring(xml)
    data = {root.tag: [('sample.fr.xml', root)]}
    issues = defaultdict(list)
    check_structural({}, data, issues)
    check_names(data, issues, set(decisions))
    return set(issues)


class NameTests(unittest.TestCase):
    def test_inherited_gender_does_not_replace_an_explicit_declaration(self):
        xml = '''<objects><object Name="Parent"><xtagGrammar gender="m"/></object>
            <object Name="Child"><part Name="Render" DisplayName="{{r|La brute}}"/>
            <xtagGrammar Gender="f"/></object></objects>'''
        self.assertEqual(findings(xml), {'A1', 'A3', 'G1', 'G2'})

    def test_decision_is_value_specific_and_expires(self):
        xml = '''<objects><object Name="Cell"><part Name="Render" DisplayName="{{c|cellule}} solaire"/>
            <xtagGrammar gender="f"/></object></objects>'''
        approved = [('A2', 'Cell', '{{c|cellule}} solaire')]
        self.assertEqual(findings(xml, approved), set())
        self.assertEqual(findings(xml.replace('{{c|cellule}} solaire', '{{c|solaire}} cellule'), approved),
                         {'A2', 'A5'})
        self.assertEqual(findings(xml.replace('{{c|cellule}} solaire', '{{K|cellule en {{Y|acier}} poli}}')),
                         set())

    def test_article_decision_uses_the_table_key(self):
        xml = '<factions><faction Name="Baboons" DisplayName="les babouins"/></factions>'
        approved = [('A1', 'factions/faction[Name=Baboons]#1/@DisplayName', 'les babouins')]
        self.assertEqual(findings(xml), {'A1'})
        self.assertEqual(findings(xml, approved), set())
        self.assertEqual(findings(xml.replace('les babouins', 'babouins'), approved), {'A5'})

    def test_pronoun_set_must_be_a_list_the_game_can_read(self):
        xml = '<objects><object Name="Q Girl"><tag Name="PronounSet" Value="%s"/></object></objects>'
        female = 'elle/elle/sa/la sienne/elle-même/femme/fille/amie/fille/sœur/mère'
        for value in (female, 'plural/' + female, 'xe/xem/xyr'):
            self.assertEqual(findings(xml % value), set(), value)
        for value in ('Elle', '', 'elle//sa', female + '/tante'):
            self.assertEqual(findings(xml % value), {'G3'}, value)

    def test_zone_and_other_display_names(self):
        self.assertEqual(findings('<worlds><world><zone Name="le ciel" IndefiniteArticle="le"/></world></worlds>'), {'A4'})
        self.assertEqual(findings('<skills><skill DisplayName="Télépathie"/></skills>'), set())

    def test_report_flags_conflicts_and_never_uses_declaration_as_evidence(self):
        with tempfile.TemporaryDirectory() as tmp:
            directory = Path(tmp)
            (directory / 'GRAMMAR').mkdir()
            (directory / 'GRAMMAR/genders.tsv').write_text('hache\tf\n', encoding='utf-8')
            path = directory / 'Items.fr.xml'
            content = '''<objects><object Name="A"><part Name="Render" DisplayName="{{r|h}}ache"/>
                <xtagGrammar gender="m"/></object><object Name="B"><part Name="Render" DisplayName="lanterne"/>
                </object></objects>'''
            path.write_text(content, encoding='utf-8')
            output = io.StringIO()
            review(directory, output, 90)
            output.seek(0)
            a, b = csv.DictReader(output, delimiter='\t')
            self.assertEqual((a['suggested'], a['declared'], a['status']), ('f', 'm', 'review'))
            self.assertEqual(b['status'], 'review')
            self.assertEqual(path.read_text(encoding='utf-8'), content)
