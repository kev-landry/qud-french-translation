"""Regression cases for the language table merger. No game or export needed."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET


MERGE = Path(__file__).resolve().parents[1] / "tools/merge3.py"


class MergeTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.out = self.root / "out"
        for folder in ("old", "new", "fr"):
            (self.root / folder).mkdir()
        self.table("Strings", *("<strings/>" for _ in range(3)))

    def table(self, name, old, new, fr):
        for folder, text in (("old", old), ("new", new), ("fr", fr)):
            suffix = "fr" if folder == "fr" else "example"
            (self.root / folder / f"{name}.{suffix}.xml").write_text(text, encoding="utf-8")

    def merge(self, rules=None, blocked=False):
        args = [sys.executable, str(MERGE), "--old", "old", "--new", "new",
                "--fr", "fr", "--out", "out", "--write"]
        if rules:
            (self.root / "rules.json").write_text(json.dumps(rules))
            args += ["--rules", "rules.json"]
        result = subprocess.run(args, cwd=self.root, capture_output=True, text=True)
        self.assertEqual(result.returncode, 2 if blocked else 0, result.stderr)
        return json.loads((self.out / "merge-report.json").read_text())["details"]

    def queue(self, name):
        return [json.loads(row) for row in (self.out / "todo" / f"{name}.jsonl").read_text().splitlines()]

    def test_shifted_paragraph_keeps_inline_stat(self):
        wrapper = '<activatedabilities><ability Command="A"><description>▶{}</description></ability></activatedabilities>'
        paragraph = '<p>Range: <stat Name="R"/> squares</p>'
        fr = wrapper.format('<p>Intro</p><p>Portée : <stat Name="R"/> cases</p>').replace("▶", "")
        self.table("Abilities", wrapper.format("<p>Intro</p>" + paragraph), wrapper.format(paragraph), fr)
        self.merge()
        self.assertEqual((self.out / "Abilities.fr.xml").read_text(), fr)
        self.assertTrue(any("stat[Name=R]" in row["key"] for row in self.queue("ambiguous-fields")))

    def test_duplicate_and_empty_keys_are_not_deletable(self):
        zone = '<zone Level="1" x="0" y="1"/>'
        wrapper = '<worlds><world Name="W"><cell Name="C">{}</cell></world></worlds>'
        old = wrapper.format(zone * 2 + '<zone Level="2" x="0" y=""/>')
        self.table("Worlds", old, wrapper.format(zone), old)
        self.merge()
        self.assertEqual((self.out / "Worlds.fr.xml").read_text(), old)
        self.assertEqual(len(self.queue("ambiguous-fields")), 2)

    def test_context_move_and_archive(self):
        old = '<strings><string ID="Search"/><string ID="Gone"/><string ID="Shared"/></strings>'
        new = ('<strings><string Context="menu" ID="Search"/><string Context="a" ID="Shared"/>'
               '<string Context="b" ID="Shared"/></strings>')
        fr = ('<strings><string ID="Search" Value="Chercher"/><string ID="Gone">Perdu</string>'
              '<string ID="Shared">Partagé</string></strings>')
        self.table("Strings", old, new, fr)
        self.merge()
        entry, = ET.parse(self.out / "Strings.fr.xml").getroot()
        self.assertEqual((entry.get("Context"), entry.get("Value")), ("menu", "Chercher"))
        self.assertEqual({row["value"] for row in self.queue("deleted")}, {"Perdu", "Partagé"})
        self.assertEqual(len(self.queue("new-strings")), 2)

    def test_paragraph_tails_and_moved_body_are_reported(self):
        wrapper = '<mutations><category Name="C"><mutation Name="M">{}</mutation></category></mutations>'
        old = '<description>▶<p>Wait <stat Name="Delay"/> turns</p></description><leveltext>▶<p>See</p></leveltext>'
        new = '<description>▶<p>Wait <stat Name="Delay"/> rounds</p><p>See</p></description><leveltext/>'
        self.table("Mutations", wrapper.format(old), wrapper.format(new), wrapper.format(old.replace("▶", "")))
        self.merge()
        self.assertIn("rounds", self.queue("review")[0]["new"])
        self.assertEqual([row["new"] for row in self.queue("new-fields")], ["See"])
        self.assertIn("leveltext", self.queue("ambiguous-fields")[0]["key"])

    def test_all_string_and_structural_copies_are_edited(self):
        old = '<strings><string ID="Find this"/><string ID="Drop"/></strings>'
        new = '<strings><string ID="Find this!"/></strings>'
        for name in ("First", "Second"):
            self.table(name, old, new, old.replace('ID="Drop"', f'ID="Drop" Value="{name}"'))
            old_xml = '<objects><object Name="X"><part Name="P" Text="▶=a="/></object></objects>'
            self.table(name + "Objects", old_xml, old_xml.replace("=a=", "=b="), old_xml.replace("▶", ""))
        self.merge()
        self.assertEqual({row["value"] for row in self.queue("deleted")}, {"First", "Second"})
        for name in ("First", "Second"):
            self.assertEqual((self.out / f"{name}.fr.xml").read_text(), new)
            self.assertIn('Text="=b="', (self.out / f"{name}Objects.fr.xml").read_text())

    def test_slash_in_child_key_does_not_trigger_overlapping_edits(self):
        old = '<skills><skill Name="Tinkering"><power Name="Lay Mine / Set Bomb"/></skill></skills>'
        self.table("Skills", old, "<skills/>", old)
        self.merge()
        self.assertEqual((self.out / "Skills.fr.xml").read_text(), "<skills></skills>")

    def test_mixed_token_change_blocks_with_report(self):
        old = '<templates><template ID="T"><p>▶You hit =a= for <stat Name="R"/> dmg</p></template></templates>'
        self.table("Templates", old, old.replace("=a=", "=b="), old.replace("▶", ""))
        report = self.merge(blocked=True)
        self.assertIn("mixed", report["blocked"][0]["reason"])
        self.assertFalse(list(self.out.glob("*.xml")))

    def test_context_rule_does_not_block_independent_token_rename(self):
        old = ('<strings><string Context="c" ID="The journey begins on 30 Kisu Ux at the edge of the salt desert"/>'
               '<string Context="c" ID="You see =subject.T= in the distance"/></strings>')
        new = old.replace("30 Kisu Ux", "=day= =month=").replace("subject.T", "subject.The.name")
        fr = old.replace("/>", ' Value="30 Kisu Ux"/>', 1).replace('distance"/>', 'distance" Value="=subject.T="/>')
        self.table("Strings", old, new, fr)
        self.merge({"c": {"30 Kisu Ux": "=day= =month="}})
        self.assertEqual([e.get("Value") for e in ET.parse(self.out / "Strings.fr.xml").getroot()],
                         ["=day= =month=", "=subject.The.name="])
