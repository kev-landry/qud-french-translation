"""The mod looks up a game method by its parameter types only through FrenchRoutes.

Reflection returns HandleEvent(MinEvent) when asked for HandleEvent(GetShortDescriptionEvent)
on a class that lacks the latter: the argument converts. A patch written for one event then
runs for every event of the game. FrenchRoutes.Method and FrenchRoutes.DeclaredMethod refuse
a method whose parameters are not exactly those asked for.
"""
from pathlib import Path
import re
import unittest

CODE = Path(__file__).resolve().parents[1] / 'languages' / 'lang-fr' / 'CODE'
# A lookup with a list of types: a third argument that is not a string.
TYPED = re.compile(r'AccessTools\.(?:Declared)?Method\((?:[^()]|\([^()]*\))*?,\s*"\w+",\s*[^")\s]')
HELPERS = re.compile(r'return Exact\(type == null \? null : AccessTools\.(?:Declared)?Method\(type, name, parameters\), parameters\);')


class PatchLookupTests(unittest.TestCase):
    def test_typed_lookups_are_exact(self):
        found = []
        for path in sorted(CODE.glob('*.cs')):
            text = HELPERS.sub('', path.read_text(encoding='utf-8'))
            for match in TYPED.finditer(text):
                line = text.count('\n', 0, match.start()) + 1
                found.append(f'{path.name}:{line}')
        self.assertEqual(found, [], 'use FrenchRoutes.Method or FrenchRoutes.DeclaredMethod')

    def test_the_helpers_are_there(self):
        text = (CODE / 'RoutePatches.fr.cs').read_text(encoding='utf-8')
        self.assertEqual(len(HELPERS.findall(text)), 2)


if __name__ == '__main__':
    unittest.main()
