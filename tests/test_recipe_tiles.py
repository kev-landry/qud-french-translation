"""The dishes that give a recipe its picture are the dishes that the recipe names use."""
import json
import re
import unittest
from pathlib import Path

LANGUAGE = Path(__file__).resolve().parents[1] / 'languages/lang-fr'


def spice():
    text = (LANGUAGE / 'HistorySpice.jsonc').read_text(encoding='utf-8')
    text = re.sub(r'^\s*//.*$', '', text, flags=re.MULTILINE)
    return json.loads(text)


def child(node, name):
    """A key of the French file ends with "=" when it replaces the English list."""
    return node.get(name + '=', node.get(name))


def strings(node):
    if isinstance(node, str):
        yield node
    elif isinstance(node, list):
        for item in node:
            yield from strings(item)
    elif isinstance(node, dict):
        for item in node.values():
            yield from strings(item)


class RecipeTileTests(unittest.TestCase):
    def setUp(self):
        lines = (LANGUAGE / 'ROUTES/maps.tsv').read_text(encoding='utf-8').splitlines()
        self.dishes = [line.split('\t')[1:] for line in lines if line.startswith('recipe-tile\t')]
        names = child(child(child(spice(), 'spice'), 'cooking'), 'recipeNames')
        self.foods = {food.casefold() for food in strings(child(names, 'foods'))}

    def test_every_pictured_dish_is_a_dish_of_the_recipe_names(self):
        self.assertTrue(self.dishes)
        for english, french in self.dishes:
            with self.subTest(dish=english):
                self.assertIn(french, self.foods, f'"{french}" is not in cooking.recipeNames.foods')

    def test_every_dish_of_the_recipe_names_has_a_picture(self):
        pictured = {french for _, french in self.dishes}
        for food in sorted(self.foods):
            if food.startswith('='):
                continue
            with self.subTest(dish=food):
                self.assertIn(food, pictured, f'"{food}" has no line in the map recipe-tile')


if __name__ == '__main__':
    unittest.main()
