import os
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "tools"))
from token_equivalence import canonical, is_french_only, load_rules  # noqa: E402

RULES = load_rules()


class TokenEquivalenceTest(unittest.TestCase):
    def same(self, english, french):
        self.assertEqual(canonical(english, RULES), canonical(french, RULES))

    def different(self, english, french):
        self.assertNotEqual(canonical(english, RULES), canonical(french, RULES))

    def test_verb_parameters_may_be_translated(self):
        self.same("=subject.Does:miss=", "=subject.Does:vous manquer=")
        self.same("=subject.verb:have:afterpronoun=", "=subject.verb:avoir:afterpronoun=")
        self.same("=subject.Doesly:gently:shake=", "=subject.Doesly:doucement:secouer=")
        self.same("=object.it.does:begin=", "=object.it.does:commencer=")
        self.same("=subject.ternaryVerb#positive:gain:lose:afterpronoun=",
                  "=subject.ternaryVerb#positive:gagner:perdre:afterpronoun=")
        self.same("=subject.Does:click:adverb:merely=", "=subject.Does:cliquer:adverb:simplement=")

    def test_flags_and_parameter_count_must_stay(self):
        self.different("=subject.verb:have:afterpronoun=", "=subject.verb:avoir=")
        self.different("=subject.Does:fall:withTitles=", "=subject.Does:tomber:long=")
        self.different("=subject.Does:miss=", "=object.Does:manquer=")

    def test_plural_parameters_may_be_translated(self):
        self.same("=score.pluralize:point=", "=score.pluralize:point=")
        self.same("=value.pluralize:hitpoint=", "=value.pluralize:point de vie=")
        self.same("=turns.things:turn=", "=turns.things:tour=")

    def test_selector_tokens(self):
        self.same("=faction.ifPlural:are:is=", "=faction.ifPlural:sont:est=")
        self.same("=ifplayerplural:ye:thee=", "=ifplayerplural:vous:tu=")
        self.same("=object.ifPluralOrStack:those:that=", "=object.ifPluralOrStack:ceux-là:celui-là=")
        self.different("=faction.ifPlural:are:is=", "=faction.ifPlural:sont=")

    def test_tokens_the_french_code_does_not_redefine(self):
        self.different("=n.a.or.x.things:item=", "=n.a.or.x.things:objet=")
        self.different("=object.a.name.or.plural:x=", "=object.a.name.or.plural:y=")
        self.same("=n.cardinal.things:serving=", "=n.cardinal.things:portion=")

    def test_malformed_tokens_do_not_fail(self):
        self.assertEqual("=subject.=", canonical("=subject.=", RULES))
        self.assertEqual("=a..b:c=", canonical("=a..b:c=", RULES))

    def test_possessive_form(self):
        self.same("=subject.its=", "=subject.its:f=")
        self.same("=pronouns.possessive=", "=pronouns.possessive:pl=")
        self.different("=subject.its=", "=subject.its:feminine=")
        # The possessed object stays an argument.
        self.different("=subject.its.item#weapon=", "=subject.its.item#arme=")

    def test_other_tokens_are_unchanged(self):
        self.assertEqual("=subject.the.name=", canonical("=subject.the.name=", RULES))
        self.different("=subject.the.name:withTitles=", "=subject.the.name=")

    def test_french_only_tokens(self):
        self.assertTrue(is_french_only("=subject.agree:étourdi=", RULES))
        self.assertFalse(is_french_only("=subject.Does:miss=", RULES))


if __name__ == "__main__":
    unittest.main()
