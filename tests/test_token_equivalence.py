import os
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "tools"))
from token_equivalence import (canonical, is_contraction, is_french_only, load_rules,  # noqa: E402
                               token_difference, without_possessors)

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
        self.same("=amount.sign:decreased:increased=", "=amount.sign:a diminué:a augmenté=")
        self.different("=amount.sign:decreased:increased=", "=amount.sign:a diminué=")

    def test_irregular_plural_may_be_added_or_left_out(self):
        self.same("=n.things:turn=", "=n.things:tour restant:tours restants=")
        self.same("=n.pluralize:ally=", "=n.pluralize:notre ami:nos amis=")
        self.same("=n.pluralize:foot:feet=", "=n.pluralize:pied=")
        self.different("=n.things:turn=", "=n.things:tour:tours:tour=")
        self.same("=n.cardinal.things:turn=", "=n.cardinal.things:tour restant:tours restants=")
        # An object has one name: =object.pluralize.word:compagnon= takes one word.
        self.different("=object.pluralize.word:ally=", "=object.pluralize.word:allié:alliés=")

    def test_possessive_of_a_name_may_take_the_thing_possessed(self):
        self.same("=subject.The.name's=", "=subject.The.name's:tête=")
        self.same("=object.the.name's:withTitles=", "=object.the.name's:withTitles:défense mentale=")
        self.same("=origin.the.name's=", "=origin.the.name's:cendre étouffante:W=")
        self.same("=player.t's=", "=player.t's:honneur=")
        self.same("=object.name's=", "=object.name's:maladie=")
        self.same("=subject.basename's|strip=", "=subject.basename's:plan|strip=")
        # Its own parameters stay, and the possessor does not change.
        self.different("=object.the.name's:withTitles=", "=object.the.name's:tête=")
        self.different("=subject.the.name's=", "=object.the.name's:tête=")
        self.different("=subject.the.name's=", "=subject.the.name's:tête:W:trop=")
        # Another token does not take a noun this way.
        self.different("=subject.the.name=", "=subject.the.name:tête=")

    def test_a_token_may_take_its_possessor_in_place_of_the_possessive(self):
        def difference(english, french):
            possessors, target = [], []
            for token in french:
                token, named = without_possessors(token, RULES)
                possessors += named
                target.append(canonical(token, RULES))
            return token_difference([canonical(token, RULES) for token in english], target, RULES, (), possessors)

        self.assertEqual(difference(["=object.the.name's=", "=part.ordinalName="], ["=part.ordinalName|of#object="]), ([], []))
        self.assertEqual(difference(["=object.The.name's:withTitles=", "=limb.ordinalName="],
                                    ["=limb.ordinalName|Of#object:withTitles="]), ([], []))
        self.assertEqual(difference(["=subject.the.name's=", "=bodypart:Face="], ["=bodypart:Face|bodypart|of#subject="]),
                         (["=bodypart:Face="], ["=bodypart:Face|bodypart="]))
        self.assertEqual(difference(["=subject.the.name's:withTitles=", "=weapon.the.name="],
                                    ["=weapon.the.name|of:withTitles#subject|strip="]), (["=weapon.the.name="], ["=weapon.the.name|strip="]))
        # The possessor must be the one of the source, and its possessive is left out once.
        self.assertEqual(difference(["=object.the.name's=", "=part.ordinalName="], ["=part.ordinalName|of#subject="]),
                         (["=object.the.name's="], []))
        self.assertEqual(difference(["=object.the.name's=", "=object.the.name's=", "=part.ordinalName="],
                                    ["=part.ordinalName|of#object="]), (["=object.the.name's="], []))
        # The token that takes the possessor is still compared with the source.
        self.assertEqual(difference(["=object.the.name's=", "=part.ordinalName="], ["=part.name|of#object="]),
                         (["=part.ordinalName="], ["=part.name="]))
        # A text followed by |'s is a possessive too.
        self.assertEqual(difference(["=name|'s=", "=part.ordinalName="], ["=part.ordinalName|of#name="]), ([], []))
        # What followed the possessive may follow the token that takes its place.
        self.assertEqual(difference(["=subject.The.name's:withTitles|colorSafe=", "=limb.ordinalName="],
                                    ["=limb.ordinalName|colorSafe|Of#subject:withTitles="]), ([], []))
        self.assertEqual(difference(["=subject.The.name's:withTitles=", "=limb.ordinalName="],
                                    ["=limb.ordinalName|colorSafe|Of#subject:withTitles="]),
                         (["=limb.ordinalName="], ["=limb.ordinalName|colorSafe="]))
        # |of does not stand for a token that is not a possessive.
        self.assertEqual(difference(["=object.the.name=", "=part.ordinalName="], ["=part.ordinalName|of#object="]),
                         (["=object.the.name="], []))

    def test_the_verb_to_be_of_a_question_may_be_left_out(self):
        def difference(english, french, questions=()):
            return token_difference([canonical(token, RULES) for token in english],
                                    [canonical(token, RULES) for token in french], RULES, (), (),
                                    [canonical(token, RULES) for token in questions])

        asked = ["=pet.is=", "=pet.a.name="]
        self.assertEqual(difference(asked, ["=pet.a.name="], asked), ([], []))
        # Not in a statement, and no other token.
        self.assertEqual(difference(asked, ["=pet.a.name="]), (["=pet.is="], []))
        self.assertEqual(difference(asked, ["=pet.is="], asked), (["=pet.a.name="], []))

    def test_postprocessor_word_may_be_translated(self):
        self.same("=object.name|when.confused:coral polyp|article=",
                  "=object.name|when.confused:polype de corail|article=")
        self.different("=object.name|when.confused:coral polyp|article=", "=object.name|when.confused:polype=")
        self.different("=a.name|wrap:(:)=", "=a.name|wrap:[:]=")

    def test_words_that_are_counted_may_be_translated(self):
        self.same("=n.a.or.x.things:item=", "=n.a.or.x.things:objet=")
        self.same("=n.a.or.cardinal.things:wall:walls=", "=n.a.or.cardinal.things:mur:murs=")
        self.same("=n.cardinal.things:serving=", "=n.cardinal.things:portion=")

    def test_malformed_tokens_do_not_fail(self):
        self.assertEqual("=subject.=", canonical("=subject.=", RULES))
        self.assertEqual("=a..b:c=", canonical("=a..b:c=", RULES))

    def test_possessive_form(self):
        self.same("=subject.its=", "=subject.its:f=")
        self.same("=pronouns.possessive=", "=pronouns.possessive:pl=")
        self.different("=subject.its=", "=subject.its:feminine=")
        self.same("=subject.its=", "=subject.its#part=")
        # The possessed object stays an argument.
        self.different("=subject.its.item#weapon=", "=subject.its.item#arme=")

    def test_demonstrative_takes_the_noun_that_follows(self):
        self.same("=object.This=", "=object.This:artefact=")
        self.same("=object.This:single=", "=object.This:artefact:single=")
        self.same("=object.this.them=", "=object.this.them:appareil=")
        self.different("=object.This:single=", "=object.This:artefact=")
        self.different("=object.this=", "=object.this:arme:épée=")
        self.same("=object.nounIfBareIndicative:device=", "=object.nounIfBareIndicative:appareil=")

    def test_threshold_words_may_be_translated_but_not_its_number(self):
        self.same("=number.threshold:2:these:this=", "=number.threshold:2:ces:cet=")
        self.different("=number.threshold:2:these:this=", "=number.threshold:3:ces:cet=")

    def test_other_tokens_are_unchanged(self):
        self.assertEqual("=subject.the.name=", canonical("=subject.the.name=", RULES))
        self.different("=subject.the.name:withTitles=", "=subject.the.name=")

    def test_french_only_tokens(self):
        self.assertTrue(is_french_only("=subject.agree:étourdi=", RULES))
        self.assertFalse(is_french_only("=subject.Does:miss=", RULES))

    def difference(self, english, french):
        return token_difference([canonical(token, RULES) for token in english],
                                [canonical(token, RULES) for token in french], RULES)

    def test_verb_token_may_replace_a_subject_followed_by_a_verb(self):
        accepted = ([], [])
        self.assertEqual(accepted, self.difference(["=subject.The.name=", "=cell.the.name="],
                                                   ["=subject.Does:ne pas pouvoir=", "=cell.the.name="]))
        self.assertEqual(accepted, self.difference(["=target.They="], ["=target.Does:être="]))
        self.assertEqual(accepted, self.difference(["=subject.They="], ["=subject.It.does:avoir="]))
        self.assertEqual(accepted, self.difference(["=target.It.does:were="], ["=target.Does:avoir="]))
        self.assertEqual(accepted, self.difference(["=amount="], ["=amount.things:dégât cosmique="]))
        self.assertEqual(accepted, self.difference(["=radius.a.number="], ["=radius.things:case="]))
        self.assertEqual(accepted, self.difference(["=subject.they="], ["=subject.it.does:sortir="]))

    def test_a_substitution_keeps_the_subject_and_counts_once(self):
        self.assertEqual((["=subject.The.name="], ["=object.Does:*="]),
                         self.difference(["=subject.The.name="], ["=object.Does:pouvoir="]))
        self.assertEqual(([], ["=subject.Does:*="]),
                         self.difference(["=subject.The.name="], ["=subject.Does:pouvoir=", "=subject.Does:aller="]))
        self.assertEqual((["=subject.The.name="], []), self.difference(["=subject.The.name="], []))
        # The other way round loses a verb that the game conjugates.
        self.assertEqual((["=subject.Does:*="], ["=subject.The.name="]),
                         self.difference(["=subject.Does:miss="], ["=subject.The.name="]))

    def test_a_reflexive_may_be_left_out_but_not_added(self):
        self.assertEqual(([], []), self.difference(["=player.reflexive="], []))
        self.assertEqual(([], ["=player.reflexive="]), self.difference([], ["=player.reflexive="]))

    def test_a_possessive_may_be_left_out_of_a_gesture_only(self):
        token = "=pronouns.possessive="
        self.assertEqual(([], []), token_difference([token], [], RULES, [token]))
        self.assertEqual(([token], []), token_difference([token], [], RULES))
        # One gesture excuses one omission.
        self.assertEqual(([token], []), token_difference([token, token], [], RULES, [token]))
        self.assertEqual((["=subject.name="], []), token_difference(["=subject.name="], [], RULES, ["=subject.name="]))

    def test_the_thing_of_a_possessor_may_be_translated(self):
        self.same("=subject.Poss:grotesque protuberance=", "=subject.Poss:protubérance grotesque=")
        self.different("=subject.Poss:grotesque protuberance=", "=subject.Poss=")
        self.different("=subject.Poss:grotesque protuberance=", "=object.Poss:protubérance grotesque=")
        # The thing that the game gives by name stays as it is.
        self.same("=subject.poss#back=", "=subject.poss#back=")
        self.different("=subject.poss#back=", "=subject.poss#head=")

    def test_an_article_may_move_to_the_word_that_comes_first(self):
        adjective, weapon = "=itemAdjective=", "=spice:items.weapons.!random="
        with_article = lambda token: token[:-1] + "|article="
        self.assertEqual(([], []), self.difference([with_article(adjective), weapon], [with_article(weapon), adjective]))
        # Followed by another post-processor, it moves alone.
        self.assertEqual(([], []), self.difference(["=a|article|de=", "=b="], ["=a|de=", "=b|article="]))
        # It may not be dropped, added, or given to a token that the source does not have.
        self.assertEqual(([with_article(adjective)], [adjective]),
                         self.difference([with_article(adjective), weapon], [adjective, weapon]))
        self.assertEqual(([weapon], [with_article(weapon)]),
                         self.difference([adjective, weapon], [adjective, with_article(weapon)]))
        self.assertEqual(([with_article(adjective), weapon], [adjective, "=other|article="]),
                         self.difference([with_article(adjective), weapon], [adjective, "=other|article="]))
        # One move counts once.
        self.assertEqual(([with_article(adjective)], [adjective]),
                         self.difference([with_article(adjective), with_article(adjective), weapon],
                                         [with_article(weapon), adjective, adjective]))

    def test_a_list_of_words_may_give_way_to_the_one_that_agrees(self):
        masculine = "=spice.commonPhrases.adventurer.!random="
        agreed = "=spice.commonPhrases.greetingFriend.!random="
        self.assertEqual(([], []), self.difference([masculine], [agreed]))
        self.assertEqual(([agreed], [masculine]), self.difference([agreed], [masculine]))
        self.assertEqual(([], [agreed]), self.difference([masculine], [agreed, agreed]))
        self.assertEqual((["=spice.commonPhrases.listen.!random="], [agreed]),
                         self.difference(["=spice.commonPhrases.listen.!random="], [agreed]))

    def test_the_word_between_the_numbers_of_a_range_may_be_translated(self):
        self.same("=min.range: to #max=", "=min.range: à #max=")
        # It may not be added, dropped, nor given another second number.
        self.different("=min.range#max=", "=min.range: à #max=")
        self.different("=min.range: to #max=", "=min.range#max=")
        self.different("=min.range: to #max=", "=min.range: à #min=")

    def test_the_words_that_a_list_selects_may_be_translated(self):
        self.same("=containers.ifAny:in =", "=containers.ifAny:dans =")
        self.same("=containers.ifAny:in :nowhere=", "=containers.ifAny:dans :nulle part=")
        self.different("=containers.ifAny:in =", "=containers.ifAny=")
        self.different("=containers.ifAny:in =", "=liquids.ifAny:dans =")
        # ifAny as the flag of another token is not a word.
        self.different("=subject.formatDirection:ifAny#direction=", "=subject.formatDirection:le cas échéant#direction=")

    def test_the_default_of_a_tag_may_be_translated_and_its_name_may_not(self):
        self.same("=object.tag:FallPreposition:down=", "=object.tag:FallPreposition:dans=")
        self.same("=blueprint.Tag:AbilityName:Quill Fling=", "=blueprint.Tag:AbilityName:Jet de piquants=")
        self.same("=subject.property:Title:stranger=", "=subject.property:Title:étranger=")
        self.different("=object.tag:FallPreposition:down=", "=object.tag:PrépositionDeChute:dans=")
        self.different("=object.tag:FallPreposition:down=", "=object.tag:FallPreposition=")
        self.different("=object.tag:FallPreposition=", "=object.tag:FallPreposition:dans=")
        self.different("=object.tag:FallPreposition=", "=object.tag:Preposition=")

    def test_the_words_around_a_wrapped_value_may_be_translated(self):
        self.same("=attacker|wrap:from =", "=attacker|wrap:de =")
        self.same("=attackerstat|wrap:(using :)=", "=attackerstat|wrap:(avec :)=")
        self.same("=limb.equipped.name|wrap: (:)=", "=limb.equipped.name|wrap: (:)=")
        self.same("=roll|wrap:modified to |color:C=", "=roll|wrap:modifié à |color:C=")
        # Their number stays, the token and what follows the wrapping too.
        self.different("=attackerstat|wrap:(using :)=", "=attackerstat|wrap:(avec =")
        self.different("=attacker|wrap:from =", "=attacker=")
        self.different("=attacker|wrap:from =", "=defender|wrap:de =")
        self.different("=roll|wrap:modified to |color:C=", "=roll|wrap:modifié à |color:R=")
        self.different("=bonus.absOrEmpty|wrap::%=", "=bonus.absOrEmpty|wrap:%=")
        # Punctuation is not a word: it stays, and a word does not become punctuation.
        self.different("=limb.equipped.name|wrap: (:)=", "=limb.equipped.name|wrap: [:]=")
        self.different("=attackerstat|wrap:(using :)=", "=attackerstat|wrap:(:)=")

    def test_the_first_parameter_of_a_verb_is_a_verb_even_when_it_spells_a_flag(self):
        # "long" is a flag of a name; here it is the verb "to long".
        self.same("=verb:long:afterpronoun=", "=verb:rêver:afterpronoun=")
        self.same("=subject.Does:long=", "=subject.Does:rêver=")
        # A flag after the verb stays a flag, and so does a flag of a token that has no verb.
        self.different("=verb:long:afterpronoun=", "=verb:rêver=")
        self.different("=subject.the.name:long=", "=subject.the.name:single=")

    def test_a_pronoun_of_a_description_may_take_or_lose_its_capital(self):
        self.same("=pronouns.possessive=", "=pronouns.Possessive:f=")
        self.same("=pronouns.Subjective=", "=pronouns.subjective=")
        self.same("=pronouns.personTerm=", "=pronouns.PersonTerm=")
        # Only pronouns: the capital of a name says where the sentence starts.
        self.different("=subject.the.name=", "=subject.The.name=")
        self.different("=pronouns.possessive=", "=pronouns.objective=")

    def test_a_verb_and_its_pronoun_may_be_added_where_english_writes_a_bare_verb(self):
        # "phrases =pronouns.subjective= heard uttered": « qu’=pronouns.subjective= =verb:avoir:afterpronoun= entendu ».
        self.assertEqual(([], []), self.difference(["=pronouns.subjective="],
                                                   ["=pronouns.subjective=", "=verb:avoir:afterpronoun="]))
        self.assertEqual(([], []), self.difference(["=pronouns.personTerm=", "=verb:wear:afterpronoun="],
                                                   ["=pronouns.PersonTerm=", "=pronouns.subjective=", "=verb:porter:afterpronoun="]))
        # A verb token without afterpronoun, another pronoun or a lost token are still reported.
        self.assertEqual(([], ["=verb:*="]), self.difference([], ["=verb:avoir="]))
        self.assertEqual(([], ["=pronouns.possessive="]), self.difference([], ["=pronouns.possessive:m="]))
        self.assertEqual((["=pronouns.subjective="], []), self.difference(["=pronouns.subjective="], []))

    def test_a_verb_glued_to_its_pronoun_is_a_contraction(self):
        self.assertTrue(is_contraction("=verb:'re:afterpronoun=", RULES))
        self.assertFalse(is_contraction("=verb:are:afterpronoun=", RULES))

    def test_the_word_for_friend_may_be_added(self):
        self.assertEqual(([], []), self.difference([], ["=player.formalAddressTerm="]))

    def test_number_choice_may_be_added(self):
        self.assertEqual(([], []), self.difference(["=player.They="], ["=player.They=", "=player.ifPlural:devinrent:devint="]))
        self.assertEqual(([], []), self.difference([], ["=ifplayerplural:vous:te="]))
        self.assertEqual((["=faction.ifPlural:*:*="], []), self.difference(["=faction.ifPlural:are:is="], []))


if __name__ == "__main__":
    unittest.main()
