"""The places that the game looks for by name keep a line that matches their French."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

LANGUAGE = Path(__file__).resolve().parents[1] / 'languages/lang-fr'


def zone_names():
    names = set()
    for zone in ET.parse(LANGUAGE / 'Worlds.fr.xml').iter('zone'):
        names.update(filter(None, (zone.get('Name'), zone.get('NameContext'))))
    return names


class ZoneNameTests(unittest.TestCase):
    def test_every_mapped_place_exists_in_the_world_table(self):
        lines = (LANGUAGE / 'ROUTES/maps.tsv').read_text(encoding='utf-8').splitlines()
        places = [line.split('\t') for line in lines if line.startswith('zone-name\t')]
        self.assertTrue(places)
        names = [name.casefold() for name in zone_names()]
        for _, english, french in places:
            with self.subTest(place=english):
                self.assertTrue(any(french.casefold() in name for name in names),
                                f'"{french}" is not in a zone name of Worlds.fr.xml')


if __name__ == '__main__':
    unittest.main()
