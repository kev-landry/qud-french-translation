import sys
import unittest
from collections import defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import glossary


def terms(**sections):
    import json
    import tempfile
    with tempfile.NamedTemporaryFile('w', suffix='.json', encoding='utf-8') as handle:
        json.dump(sections, handle)
        handle.flush()
        return glossary.load(handle.name)


def codes(source, value, loaded):
    found = defaultdict(list)
    glossary.check_glossary([('Strings.fr.xml', {'context': '', 'id': source}, source, value)], found, loaded)
    return {code: [item['term'] for item in items] for code, items in found.items()}


class GlossaryTests(unittest.TestCase):
    TERMS = dict(
        terminology={'watervine': 'vigne d’eau', 'Eater': 'Dévoreur', 'Molds': 'Moisissures', 'carbide': 'carbure'},
        terminology_variants={'watervine': ['vigne d’eau', 'vignes d’eau']},
        terminology_casefold_exact=['Molds'],
        protected_terms=['Joppa'],
        terminology_ignores={'carbide': [{'source_contains': 'Carbide Chef', 'reason': 'Pseudonyme.'}]},
    )

    def test_a_term_of_the_source_needs_one_of_its_french_forms(self):
        loaded = terms(**self.TERMS)
        self.assertEqual(codes('Harvest the {{g|watervine}}.', 'Récoltez la {{g|vigne aquatique}}.', loaded), {'L1': ['watervine']})
        self.assertEqual(codes('Two Watervines? No: watervine.', "Des vignes d'eau.", loaded), {})
        # Colours inside the term, in the source or in the translation.
        self.assertEqual(codes('The {{g|water}}vine.', 'La vigne d’{{B|eau}}.', loaded), {})
        self.assertEqual(codes('The Eater.', 'Le mangeur.', loaded), {'L1': ['Eater']})

    def test_other_words_tokens_and_untranslated_values_are_not_checked(self):
        loaded = terms(**self.TERMS)
        self.assertEqual(codes('Tot-eater', 'Mangeur de tout', loaded), {})
        self.assertEqual(codes('=eater.name= eats', '=eater.name= mange', loaded), {})
        self.assertEqual(codes('The Eater.', 'The Eater.', loaded), {})
        # "Molds" is a faction name only when it is the whole text.
        self.assertEqual(codes('It molds the clay.', 'Cela façonne l’argile.', loaded), {})
        self.assertEqual(codes('molds', 'Champignons', loaded), {'L1': ['Molds']})

    def test_protected_names_stay_and_exceptions_need_a_reason(self):
        loaded = terms(**self.TERMS)
        self.assertEqual(codes('Welcome to Joppa.', 'Bienvenue à Joppe.', loaded), {'L2': ['Joppa']})
        self.assertEqual(codes('Welcome to Joppa.', 'Bienvenue à Joppa.', loaded), {})
        self.assertEqual(codes('Thanks to Carbide Chef.', 'Merci à Carbide Chef.', loaded), {})
        self.assertEqual(codes('A carbide blade.', 'Une lame en acier.', loaded), {'L1': ['carbide']})
        with self.assertRaises(ValueError):
            terms(terminology={'a': 'b'}, terminology_ignores={'a': [{'source_contains': 'a'}]})

    def test_the_project_glossary_loads(self):
        loaded = glossary.load()
        self.assertGreater(len(loaded), 50)
        self.assertTrue(all(term['forms'] for term in loaded))


if __name__ == '__main__':
    unittest.main()
