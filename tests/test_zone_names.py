"""The places that the game looks for by name keep a line that matches their French."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

LANGUAGE = Path(__file__).resolve().parents[1] / 'languages/lang-fr'

# The English names that the game looks for in the displayed name of a zone
# (2.0.212.33: ZoneManager.SetActiveZone, SpreadPax.paxPlaces and paxPlacesAlias).
SEARCHED = (
    'Asphalt Mines', 'Bethesda Susa', 'City of Bones', 'Golgotha', 'Great Sea', 'Grit Gate',
    'Joppa', 'Kyakukya', 'Omonporch', 'Red Rock', 'rusted archway', 'Rustwell', 'Six Day Stilt',
    'Stiltgrounds', 'Swilling Vast', 'Tomb of the Eaters', 'Tunnels of Ur',
)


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

    def test_every_searched_place_is_mapped_or_kept_in_english(self):
        lines = (LANGUAGE / 'ROUTES/maps.tsv').read_text(encoding='utf-8').splitlines()
        mapped = {line.split('\t')[1].casefold() for line in lines if line.startswith('zone-name\t')}
        names = [name.casefold() for name in zone_names()]
        for english in SEARCHED:
            with self.subTest(place=english):
                self.assertTrue(english.casefold() in mapped or any(english.casefold() in name for name in names),
                                f'the game looks for "{english}": give it a zone-name line in ROUTES/maps.tsv')


if __name__ == '__main__':
    unittest.main()
