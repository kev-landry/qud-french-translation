# French tokens

The game writes its messages with tokens between equal signs: `=subject.the.name=`,
`=subject.Does:miss=`. With French as the active language, the mod redefines the
tokens that carry grammar, so that they follow French rules. This page lists what a
translator writes in the tables and what the game shows.

The code is in `languages/lang-fr/CODE/`: one `…Replacers.fr.cs` file per family of
tokens (`Verb`, `Plural`, `Possessive`, `Article`, `Demonstrative`, `BodyPart`,
`PersonTerm`, `Faction`, `Place`, `Liquid`, `Date`), and `VariableReplacers.fr.cs` for `|de`,
`|au` and `|le`. The word lists are in `languages/lang-fr/GRAMMAR/`. Names and articles are
described in [object-names.md](object-names.md).

In the examples, "the snapjaw" is *le claquemâchoire* (masculine), Iseppa is a
woman, the fossilized remains are *les restes fossiles* (plural), and the player is
addressed as *vous*.

The contributor guide has a shorter table, by need. Its lines are in
`tests/token-examples.tsv`, and `tests/FrenchGrammar.Tests/TokenExampleTests.cs`
computes each of them with the mod's grammar code: add a line there to document a
token, then run `python3 tools/token_examples.py --write`. The examples written next to the
tokens in the code (`[VariableExample]`) need game objects; the game runs them with
the `testlangreplacers` wish.

## Verbs

A verb token takes a **French verb phrase in the infinitive**, and conjugates it in
the present tense for its subject: *il* for one thing, *ils* for several, *vous*
for the player.

| Table | Snapjaw | Remains | Player |
|---|---|---|---|
| `=subject.Does:glisser=` | Le claquemâchoire glisse | Les restes fossiles glissent | Vous glissez |
| `=subject.Does:se glisser=` | Le claquemâchoire se glisse | Les restes fossiles se glissent | Vous vous glissez |
| `=subject.Does:vous manquer=` | Le claquemâchoire vous manque | Les restes fossiles vous manquent | Vous vous manquez |
| `=subject.Does:ne pas pouvoir=` | Le claquemâchoire ne peut pas | Les restes fossiles ne peuvent pas | Vous ne pouvez pas |
| `=subject.Does:s’en aller=` | Le claquemâchoire s’en va | Les restes fossiles s’en vont | Vous vous en allez |
| `=subject.verb:frapper=` | frappe | frappent | frappez |
| `=subject.it.does:frémir=` | il frémit | ils frémissent | vous frémissez |

How the phrase is read:

- The **infinitive** is the only word conjugated. Words after it stay as written:
  `=subject.Does:faire semblant=` gives *fait semblant*.
- **Pronouns** go before the infinitive, as in French: `se`, `me`, `te`, `nous`,
  `vous`, `le`, `la`, `les`, `lui`, `leur`, `y`, `en`. *Se* becomes *vous* for the
  player. Elision is automatic: `se écrouler` and `s’écrouler` both give
  *s’écroule*.
- A **negation** goes first: `ne pas`, `ne plus`, `ne jamais`, `ne rien`,
  `ne guère`, `ne point`, `ne personne`, or two of them (`ne plus jamais`). It
  wraps the verb: *ne s’en va pas*, *ne frappe plus jamais*. A negation written
  around the infinitive also works: `n’avoir rien` gives *n’a rien*.
- An **aspirated h** does not elide: `se hâter` gives *se hâte*. Verbs with an
  aspirated h are listed by their infinitive in `GRAMMAR/elision.tsv`.
- An **adverb** given with `=subject.Doesly:simplement:cliquer=` or
  `=subject.Does:cliquer:adverb:simplement=` goes after the verb: *clique
  simplement*, *ne frappe plus jamais*.
- `=subject.ternaryVerb#test:gagner:perdre=` gives the first verb when the test
  is true, the second otherwise.

Write the sentence around the token in French word order: the pronoun of the
object belongs to the phrase (`=subject.Does:vous manquer= avec`, not
`=subject.Does:manquer= vous avec`).

The keep-as-is parameters of the source stay: `afterpronoun`, `withTitles`,
`long`, `single`, `asIfKnown`, `notAsPossessed`, `includeAdjunctNoun`,
`withIndefiniteArticle`, `adverb`, `avoidPronoun`. `afterpronoun` has no effect
in French.

### What is conjugated

Regular verbs are computed: verbs in *-er* with their spelling changes (*lève*,
*préfère*, *nettoie*), verbs in *-ir* like *finir*, verbs in *-dre* like
*attendre*. Other verbs are listed in `GRAMMAR/verbs.tsv`; an entry also covers
the verbs that end with it (*venir* gives *devenir*, *revenir*).

The game passes **English verbs** from its own code, and some tables still contain
them. `GRAMMAR/english-verbs.tsv` gives the French phrase for each of them
(`miss` → `manquer`), and `GRAMMAR/english-adverbs.tsv` the adverbs.

A verb that cannot be conjugated is shown in English (an English verb) or in the
infinitive (a French phrase), and written to `Player.log`. An English word that is
missing from the table but ends like a French verb (*butcher*, *splinter*) is
conjugated as a regular French verb, without a log line: keep the table complete. `tools/dev.sh
verb-misses` lists them after a game session. The out-of-game tests check that
every verb parameter of the tables conjugates.

### Limits

- Present tense only. The keys `did` and `didly` behave like `does`: write a past
  tense in full in the table.
- `=subject.it.does:...=`, `=subject.itis=` and `=subject.ithas=` use the subject
  pronoun of the creature (*il*, *elle*, *ils*), which follows its sex, not the
  gender of its name.
- English negative and contracted forms (`don't`, `cannot`, `aren't`, `'re`)
  are translated as French phrases (*ne pas faire*), which rarely fit the sentence
  around them: rewrite those sentences with a French phrase.

## Être, avoir and agreement

| Table | Snapjaw | Iseppa | Remains | Player |
|---|---|---|---|---|
| `=subject.is=` | est | est | sont | êtes |
| `=subject.Itis=` | Il est | Elle est | Ils sont | Vous êtes |
| `=subject.Ithas=` | Il a | Elle a | Ils ont | Vous avez |
| `=subject.agree:étourdi=` | étourdi | étourdie | étourdis | étourdi or étourdie |

`=subject.agree:...=` is a French token: it takes an adjective or participle in
the masculine singular and makes it agree with the subject. Words after a
preposition stay: `=subject.agree:couvert de sang=` gives *couverte de sang*.
It agrees with the gender of the name (*la créature*, *le fouilleur*); for the
player and for a proper name, with the pronouns. Feminines that the rules miss
are listed in `GRAMMAR/adjectives.tsv`. A noun used as a colour is listed there as
`invariable` and never changes after the noun it colours: « des robes ardoise », « une
robe marron ».

## Plurals

The plural tokens apply French rules to the head noun and its adjectives, up to
the first preposition. In French, **0 and 1 take the singular**.

| Table | 0 | 1 | 3 |
|---|---|---|---|
| `=n.pluralize:point=` | point | point | points |
| `=n.things:tour=` | 0 tour | 1 tour | 3 tours |
| `=n.cardinal.things:portion=` | zéro portion | une portion | trois portions |
| `=n.isplural:sont:est=` | est | est | sont |

| Value | `\|pluralize` |
|---|---|
| hache à main en acier | haches à main en acier |
| cristal hexagonal | cristaux hexagonaux |
| poisson-lueur | poissons-lueurs |
| lance-flammes | lance-flammes |
| œil | yeux |

The parameter of a plural token is a French word: translate it
(`=value.pluralize:point de vie=` for `=value.pluralize:hitpoint=`). A second
parameter gives an irregular plural: `=n.pluralize:œil:yeux=`. It also agrees a
word that the rules cannot reach: `=n.things:tour restant:tours restants=`. Words that depart
from the rules are listed in `GRAMMAR/plurals.tsv`, including the first parts of
compound words that never change (*lance-*, *demi-*).

Tokens that only choose between their parameters (`ifPlural`, `isPlural`,
`ifPluralOrStack`, `ifplayerplural`, `if`) take French text, plural first:
`=faction.ifPlural:vous méprisent:vous méprise=`. `=n.sign:a diminué:a augmenté=`
chooses by the sign of a number: zero or less first.

The day of a date (`=day=`, `=time.day=`) is a plain number, and an ordinal only for
the first: `Le =day= =month|de=` gives *Le 19 de Shwut Ux*, *Le 1er de Shwut Ux*. The
fifteenth is *jour des Ides* (`Strings.fr.xml`, context `Calendar Day 15`).
`=n.ordinal.digits=` stays an ordinal: *3e tirage*.

`=n.a.or.cardinal.things:mur:murs=` gives *un mur*, *trois murs*, and
`=n.a.or.x.things:mur=` *un mur*, *3 murs*. With an object as argument,
`=n.a.or.cardinal.names#object=`, `=n.a.or.x.things#object=`, `=n.cardinal.names#object=`,
`=object.countable.name#n=` and `=object.pluralName=` give its French name and plural:
*une hache à main*, *trois haches à main*, *aucune hache à main*, *deux paires de gants
en cuir*.

`=object.pluralize=` gives the object's name without article, in the plural.
`=object.pluralize.word:compagnon=` and `=object.pluralize#word=` give the word in
the plural when the object is plural.

## Articles for bare nouns

Object names come with their article (see [object-names.md](object-names.md)). A
token that produces a bare noun, such as a direction, takes it from `|le`, with
elision. `|au` and `|de` then contract it.

| Table | north | west |
|---|---|---|
| `=dir.direction.expanded=` | nord | ouest |
| `=dir.direction.expanded\|le=` | le nord | l’ouest |
| `=dir.direction.expanded\|le\|au=` | au nord | à l’ouest |
| `=dir.direction.expanded\|le\|de=` | du nord | de l’ouest |

The gender is read from `GRAMMAR/genders.tsv`; a noun that is not listed is
masculine. `|le` is for singular nouns.

`|article` gives *un* or *une* in the same way, and may be followed by `|de` or
`|au`:

| Table | attaque psychique | saignement du nez | 8 |
|---|---|---|---|
| `=source\|article=` | une attaque psychique | un saignement du nez | 8 |
| `=source\|article\|de=` | d’une attaque psychique | d’un saignement du nez | de 8 |

A number takes no article, whether it comes from `|article` or from
`=chance.a.number=`: write `=chance.a.number=% de chances`.

The name of a liquid (`=item.liquid.name=`) has no article either: *eau salée*. After a
quantity, write `un dram =item.liquid.name|de=`, which gives *un dram d’eau salée*.
The liquids of the cures that a book gives (`=IS1=`, `=MC1=`, `=GR1=` to `=GR3=`) are
written the same way: `un dram =IS1|de=` gives *un dram de miel*. The game keeps the
identifier of the liquid; the mod writes its name.

## This and that

`=object.this=`, `=object.that=` and their longer names (`indicativeProximal`,
`indicativeDistal`) stand alone or before a noun in English. In French the word
agrees with the noun that follows, which is not the name of the object. Give that
noun, in the singular, as the parameter; the number comes from the object:

| Table | one object | several |
|---|---|---|
| `=object.this:arme= =object.pluralize.word:arme=` | cette arme | ces armes |
| `=object.this:artefact= …` | cet artefact | ces artefacts |
| `=object.this=` (no noun follows) | cet objet | ces objets |

Two words stand for a noun that the game chooses:

- `=object.this:category= =object.descriptiveCategory:matchPlurality=`: *cette arme*,
  *cet implant*, *ces objets*;
- `=pronouns.this:personTerm= =pronouns.personTerm=`: *cet homme*, *cette femme*.

`=object.this.them:appareil= =object.nounIfBareIndicative:appareil=` gives *cet
appareil* for a thing and the pronoun for a person: write the same noun in both.
`=object.the.name:withIndicativeProximal=` agrees by itself (*cette hache à main*).
French has one word for *this* and *that*.

## Possessives

A French possessive agrees with the thing possessed (*son épée*, *sa dague*, *ses
gants*), and its person comes from the possessor (*leur*, *votre*).

**When the possessed object is a token argument**, use
`=subject.its.item#item=`: it agrees by itself.

| Table | Snapjaw | Remains | Player |
|---|---|---|---|
| `=subject.its.item#weapon=` (a dagger) | sa dague | leur dague | votre dague |
| `=subject.its.item#weapon=` (a sword) | son épée | leur épée | votre épée |
| `=subject.its.item#weapon=` (gloves) | ses gants | leurs gants | vos gants |

**A bare possessive** (`=subject.its=`, `=subject.their=`,
`=pronouns.possessive=`) does not know the noun that follows. Give its form as
the parameter:

| Table | Snapjaw | Remains | Player |
|---|---|---|---|
| `=subject.its:m= bras` | son bras | leur bras | votre bras |
| `=subject.its:f= main` | sa main | leur main | votre main |
| `=subject.its:m= épée` | son épée | leur épée | votre épée |
| `=subject.its:pl= mains` | ses mains | leurs mains | vos mains |

Use `:m` before a feminine noun that starts with a vowel (*son épée*). Without a
parameter the token gives the word of the possessor's pronoun set, as the game
does: *son*, or *sa* for a female possessor, whatever the noun. The bare possessives of the
tables that have no form yet are listed in `translations/todo/possessives.jsonl`
(`tools/list_possessives.py` rebuilds the list).

## The possessive of a name

English writes the possessor first, as a name or as *your*: *the snapjaw's head*, *your
head*. French writes the thing first when the possessor is named (*la tête du
claquemâchoire*) and a determiner before it for the player (*votre tête*). No text put
in the place of `=subject.the.name's=` fits both, so one token writes the possessor
and the thing together. There are three ways, by where the thing comes from.

**The translation writes the thing**: give it to the possessive token, as its
parameter. The lexicon gives the gender and the number of the noun: add it to
`GRAMMAR/genders.tsv` when it is missing (a test names the token).

| Table | Snapjaw | Mehmet | Remains | Player |
|---|---|---|---|---|
| `=subject.The.name's:tête= explose` | La tête du fouilleur explose | La tête de Mehmet explose | La tête des restes explose | Votre tête explose |
| `=subject.the.name's:esprit=` | l’esprit du fouilleur | l’esprit de Mehmet | l’esprit des restes | votre esprit |
| `=subject.the.name's:blessures=` | les blessures du fouilleur | les blessures de Mehmet | les blessures des restes | vos blessures |
| `=subject.the.name's:withTitles:panneau d’activation=` | le panneau d’activation du fouilleur | le panneau d’activation de Mehmet | … | votre panneau d’activation |

The parameters of the game's token stay (`withTitles`, `long`, `single`,
`asIfKnown`…); the first parameter that is not one of them is the thing. A second one
is its colour, since colour markup cannot be written inside a token:
`=origin.the.name's:cendre étouffante:W=` gives *la {{W|cendre étouffante}} du
fouilleur*. The same holds for `=object.t's=`, `=object.name's=`,
`=object.basename's=` and `=noun.a.name's=`.

The group is a noun group like any other: `|de` and `|au` contract its article.
`à cause =origin.the.name's:poison:g|de=` gives *à cause du {{g|poison}} du fouilleur*
and *à cause de votre {{g|poison}}*; `résister =subject.the.name's:coup de bouclier|au=`
gives *au coup de bouclier du fouilleur* and *à votre coup de bouclier*.

**Another token writes the thing** (a part of the body, a weapon, a word that the
code gives): that token takes its possessor with `|of#`, and the possessive token of
the English is left out. The possessor is named as the sentence names it (`subject`,
`object`, or any other argument), and takes the parameters of the possessive that it
replaces. `|Of` capitalises the group.

| English | Table | Snapjaw | Player |
|---|---|---|---|
| `on =object.the.name's= =part.ordinalName=` | `sur =part.ordinalName\|of#object=` | sur le bras gauche du fouilleur | sur votre bras gauche |
| `=subject.The.name's:withTitles= =limb.ordinalName=` | `=limb.ordinalName\|Of#subject:withTitles=` | Les mains du fouilleur | Vos mains |
| `=subject.The.name's= =object.name= fall` | `=object.name\|Of#subject= …` | La hache du fouilleur | Votre hache |
| `from =object.the.name's= =weapon.name=` | `hors de portée =weapon.name\|of#object\|de=` | hors de portée de la hache du fouilleur | hors de portée de votre hache |

The thing may come with its article or without: `|of` adds *le, la, l’, les* from the
lexicon when there is none, and puts the determiner in the place of the article for
the player (*la hache*, *votre hache*). When the thing is a coloured name, the colour
stays on the name.

**The text always names the possessor** (a chronicle, the name of a quest, a text
that the game writes in the third person): write the thing, then the possessive token
alone with `|de`.

| Table | Result |
|---|---|
| `au nom =player.t's\|de=` | au nom de Mehmet |
| `les conseillers =spice.entity:name\|'s\|de=` | les conseillers de Resheph |
| `=displayName= =chefName\|'s\|de=` | Ragoût de Mehmet |

Without a thing, the possessive token gives the name of the possessor with its
article, and `|'s`, `|possessive` and `|makePossessive` add nothing in French. Do not
use this form where the sentence addresses the player: it would name the character
(*les blessures de Mehmet*) where French says *vos blessures*. A test refuses a
possessive token that has neither its thing nor `|de`.

The game's own tokens that take the thing as an argument need nothing:
`=subject.poss#thing=` and `=subject.the.name's.item#thing=` give the same groups
(*le dos du fouilleur*, *votre dos*), whether the thing is an object, a part of the
body or a word.

## Parts of the body

`=part.name=`, `=part.a.name=`, `=part.ordinalName=`, `=limb.type.name=` and the other
tokens of a body part give its French name, from `GRAMMAR/body-parts.tsv`. The words
around it agree with the part:

| Table | main gauche | pieds |
|---|---|---|
| `=subject.its#part= =part.ordinalName=` | sa main gauche | ses pieds |
| `=part.isPlural:vos:votre= =part.ordinalName=` | votre main gauche | vos pieds |
| `=part.ifPlural:ont:a= été =part.agree:tranché=` | a été tranchée | ont été tranchés |
| `=part.name\|le=` | la main gauche | |
| `=part.countable.name#n=` (n = 2) | mains gauches | ensembles de pieds |

`#part` is the name of the token's own body part (`#limb` for `=limb.ordinalName=`).
`|bodypart` translates a part that the game gives as a plain word:
`=slotType|bodypart=`.

`|category` does the same for a category that the game gives by its English key: a
category of objects (`=category|category=` gives « Récipients d’eau » for
`Water Containers`) or a tab of the journal (`=locationPath|category=` gives « Lieux » for
`Locations`). The name is the one that the screen shows.

## Titles and names of places

French capitalises the first noun of a title and the adjective before it, not every
word. An article at the start is not part of the name.

| Table | les puits de rouille | grande saline |
|---|---|---|
| `=x\|title=` | Les Puits de rouille | Grande Saline |
| `=x\|titleCaseWithArticle=` | les Puits de rouille | Grande Saline |
| `=x\|titleCaseWithArticle\|de=` | des Puits de rouille | de Grande Saline |

- `|initLowerIfArticle` and `|lowerArticles` lower the French article of a name:
  « Les Ruines » gives « les Ruines ». Put it before `|de` or `|au`, which contract
  only an article in lower case: `=note.text|initLowerIfArticle|de=`.
- `|title`, `|titleCaseWithArticle` and `|initLowerIfArticle` may be added or left out:
  `Activate =object.basename|title=` is `Activer =object.basename|le=`.
- The article of a zone comes from `Worlds.fr.xml` (`DefiniteArticle`,
  `IndefiniteArticle`). A zone without one takes « le », « la », « l’ » or « les » after
  the gender and number of its name (`GRAMMAR/genders.tsv`).
- `=context.stripArticle=` and the names of regions, relics and recoilers lose the French
  article as they lose *the* in English.
- The adjective of a biome follows the name of the zone and agrees with it: « jungle
  visqueuse ».

`=verb.pastTense=` and `=verb.pastParticiple=` give the past participle of a French verb
phrase that the game holds as a value (the task of a village quest, `QuestVerb`):
« prier devant » gives « prié devant ». Write the auxiliary in the sentence (`Vous avez
=verb.pastTense=`), and in the tables only verbs that take *avoir*: « pénétrer dans », not
« entrer dans ».

### « a » before a vowel

`=x|scanForAn=` and `=x|a.to.an=` turn « a » into « an » before a vowel, and the game
applies the same rule to the chronicles and to the quests of a village. In French they
change nothing: « Iseppa a appris » stays as it is.

### A word drawn from a name

`=x|randomMeaningfulWord=` draws one word of a phrase to make up a name (« Goulash façon
=…= »), and `=x|wordRoot=` the root of such a word. In French the word is drawn among
those that carry meaning: articles, prepositions, conjunctions, possessives and pronouns
are left out, and an elided one is taken off its word.

| Phrase | Words that can be drawn |
|---|---|
| la sieste | sieste |
| l’acte de bonté | acte, bonté |
| les Fellahs de Joppa | Fellahs, Joppa |
| Oth II | Oth |

The word comes without its article and its gender is not known in advance: follow it
with `|le` (`=x|randomMeaningfulWord|le|de=`), which reads the gender in
`GRAMMAR/genders.tsv`, or write a frame that needs none (« façon =…= »).

## Factions

`Factions.fr.xml` gives the name of a faction without an article and, for a common noun,
in lower case: « antilopes », « tribu des Naphtaali ». `FormatWithArticle="true"` goes on
every faction except a proper name (Chavvah), and `Plural="false"` on a name in the
singular. A sentence then adds the article, which English leaves out before most groups:

| Table | antilopes | tribu des Naphtaali | Chavvah |
|---|---|---|---|
| `=faction.formattedName=`, `=faction.the.name=`, `=factionId.factionName=`, `=faction:Antelopes=`, `=SEEKERENEMY=` | les antilopes | la tribu des Naphtaali | Chavvah, l’Arbre de la Vie |
| `=faction.the.name\|de=` | des antilopes | de la tribu des Naphtaali | de Chavvah, l’Arbre de la Vie |
| `=faction.name=` | antilopes | tribu des Naphtaali | Chavvah, l’Arbre de la Vie |
| `=faction.ifPlural:sont:est= =faction.agree:hostile=` | sont hostiles | est hostile | est hostile |

Never write an article or a bare « de » before a token of the first row. `=SEEKERENEMY=`
(the faction the Seekers hate, in Catu's journal) is only a name: it has no `ifPlural` and
no `agree`, so write its sentence without a verb or an adjective that agrees with it
(« Je dois la vie =SEEKERENEMY|au=. »). The gender comes
from the first word of the name (`GRAMMAR/genders.tsv`). A village that took the name of
its cult (« Culte du Sel ») is in the singular, with an article.

## Words that name or address a person

`=player.formalAddressTerm=`, `personTerm`, `immaturePersonTerm`, `offspringTerm`,
`siblingTerm` and `parentTerm` follow the pronouns of the person, the player's own
included:

| Table | Iseppa | Mehmet | iel | several |
|---|---|---|---|---|
| `=player.formalAddressTerm=` | amie | ami | ami | amis |
| `=player.formalAddressTerm\|le=` | l’amie | l’ami | l’ami | les amis |
| `=player.offspringTerm=` | fille | fils | enfant | enfants |

The words are in `Genders.fr.xml` and `PronounSets.fr.xml`.

`=x.species=` and `=x.apparentSpecies=` read the map `species` of `ROUTES/maps.tsv`: the
game gives an English word (*human*), which its code also compares. A species that is not
in the map stays in English.

## What the checks accept

`tools/dev.sh check` (T1) compares the tokens of a
translation with those of the English source, in every table: strings, descriptions,
names. Besides `|le`, `|de` and `|au`, they
accept the differences listed in `tools/token-equivalences.json`:

- the parameters of verb and plural tokens, and of tokens that only choose one of
  their parameters (`ifPlural`, `isPlural`, `ifPluralOrStack`, `ifplayerplural`,
  `if`, `sign`), may be translated, but their number and the keep-as-is parameters
  may not change;
- `pluralize` and `things` may take an irregular plural the source does not have;
- the words of `threshold` may be translated, not its number;
- `this` and `that` may take the noun that follows (see *This and that*);
- the word of `|when.confused:...` may be translated, and the words that `|wrap:`
  writes around a value (`=attackerstat|wrap:(avec :)=` for `|wrap:(using :)`), but
  not its punctuation (`|wrap: (:)` stays);
- the word between the two numbers of a range may be translated
  (`=min.range: à #max=`, *10 à 20*), and the words that `ifAny` chooses
  (`=containers.ifAny:dans =`);
- the text that `tag`, `prop` and `property` write when the thing has no such tag may be
  translated, not the name of the tag (`=object.tag:FallPreposition:dans=`);
- a bare possessive may take `:m`, `:f` or `:pl`, or the body part that follows it
  (`=subject.its#part=`), and `|bodypart` and `|category` may be added like `|le`;
- the possessive of a name may take the thing possessed, and its colour
  (`=subject.the.name's:tête=`, `=origin.the.name's:poison:g=`); a token may take its
  possessor with `|of#` (`=part.ordinalName|of#object=`), and the possessive of that
  possessor is then left out, its own post-processors going to the token that takes
  its place (see *The possessive of a name*);
- the thing of `=subject.Poss:...=` may be translated (`=subject.Poss:protubérance
  grotesque=`): add its noun to `GRAMMAR/genders.tsv`, which gives the article;
- `|article` may move to the word that French writes first:
  `=spice:items.weapons.!random|article= =itemAdjective=` (*une épée polaire*) for
  `=itemAdjective|article= =spice:items.weapons.!random=`. It may not be dropped;
- `=spice.commonPhrases.adventurer.!random=` may become
  `=spice.commonPhrases.greetingFriend.!random=`, whose words agree with the player;
- in a description, which is rebuilt in French, a pronoun token may take or lose its
  capital (`=pronouns.Possessive:f= lignée` for *by =pronouns.possessive= lineage*); a verb
  that English writes without a token takes one, with its pronoun if the sentence needs it
  (`qu’=pronouns.subjective= =verb:avoir:afterpronoun= entendu` for *=pronouns.subjective=
  heard*); and a verb that English glues to its pronoun
  (`=pronouns.Subjective==verb:'re:afterpronoun=`, *They're*) is written after a space;
- `=faction.name=` may become `=faction.the.name=`, which has the French article;
- `=object.them=` may become `=object.the.name=`: a thing is named again after *dans* or
  *sur*, which take no pronoun (*entrer dans la mare*, not *dans elle*). Only a thing needs
  it: after a preposition a creature without a declared gender gives *ellui*, a thing
  gives *le* (*à travers le*). No creature of the game has the gender of a thing, and an
  object brought to life leaves it (`FrenchAnimatedGenderPatch`: the game tests the
  English pronoun "it", which the French table writes *il*);
- `=...agree:...=` may be added, and `=...ifPlural:...=` where English has a verb
  that does not vary: `=player.They= =player.ifPlural:devinrent:devint=`;
- `=...reflexive=` may be left out: English needs it after a verb (*make yourself useful*),
  the French verb has its own pronoun (*rendez-vous utile*). Keep it only where the
  sentence insists (*Allez y jeter un œil vous-même*);
- `=pronouns.possessive=` may be left out of a gesture, which English writes between
  asterisks: `*secoue la tête*` for `*shakes =pronouns.possessive= head*`;
- `=...is=` may be left out of a question, where French asks with another verb:
  `Que fait =pet.a.name= ici ?` for `Why =pet.is= there =pet.a.name= here?`;
- `=player.formalAddressTerm=` may be added, with `|le` or not, where English writes
  *friend*: `Que l’eau te garde, =player.formalAddressTerm|le=`;
- `=ifplayerplural:vous:te=` may be added for a speaker who says *tu* to a player alone
  and *vous* to several (the mopango), where English does not say *you*:
  `Que l’eau =ifplayerplural:vous:te= garde` for *Live and drink*;
- a name or a pronoun followed by a hard-coded verb may become a verb token, which
  also conjugates for the player: `=subject.Does:ne pas pouvoir= atteindre` for
  `=subject.The.name= cannot reach`, `=subject.It.does:avoir= violé` for
  `=subject.They= violated`;
- a bare number may take its noun: `=amount.things:dégât=` for `=amount= damage`,
  `=radius.things:case=` for `=radius.a.number=-square`.

`tools/convert_verbs.py` converted the English verb parameters of the translated
values to French; it lists the negative, contracted and past forms it left for a
translator.

## Known gaps

What the French tokens do not handle yet, so that a translator knows when to
write around them:

- Present tense only (see *Limits* under *Verbs*).
- 21 values of the tables hold a bare possessive without a form, which gives the
  possessor's own word (*sa* for a female possessor, whatever the noun);
  `translations/todo/possessives.jsonl` lists them.
- A creature's name does not agree with its sex: a female hunter is still
  *chasseur*.
- An English verb missing from `GRAMMAR/english-verbs.tsv` that ends like a French
  verb (*butcher*) is conjugated as French without a log line.
- A plural token applied to a whole displayed name stops at the first preposition: the
  adjectives that the game adds after it stay in the singular (*épées en acier
  ensanglantée*). See *What the game adds to a name* in [object names](object-names.md).
- When the game gives a word without its gender (`=coinflip.if:the =`,
  `=useArticle.if:the=`), no French article fits every case.
- The possessive of a name has only been computed outside the game, with the tests
  of `GenitiveTests.cs` and of the token examples: no group has been read in game yet.
- A thing that the code gives as a word (`=quillsName=`, `=cleaveTarget=`,
  `=stat.narration=`, `=effect.description=`) takes the article and the determiner of
  its noun in the lexicon, masculine singular when the noun is missing, and stays in
  English when the code writes it in English.
- With `|of#`, a colour written around the token covers the possessor too
  (`{{W|=quillsName|of#origin=}}`).
- Sentences that the game's code builds with its own possessive (*the snapjaw's nose
  begins bleeding*) are not tokens: they need a route rule
  (see [route rules](route-rules.md), « The possessive that the game writes »).
- The name of a severed limb is rebuilt where the game makes it: see « Body parts » in
  [route rules](route-rules.md).
- A value that the game's code hands over already in the English possessive is read back
  by `|de` and `|au`: the ingredients of a campfire meal get `=creaturePossessive=`
  (« fouilleur's »), and `=creatureBodyPart= =creaturePossessive|de=` gives « main gauche de
  fouilleur ».
- An adjective drawn at random from a list of `HistorySpice.jsonc` does not agree with
  its noun: those lists only hold adjectives with one form for both genders.
- `=n.cardinal.no=` before a hard-coded noun is masculine (*aucun pénalité*): write
  `=n.cardinal.no.things:pénalité=`, which agrees.
- A few names and reasons are written in the game's code without a table or a route:
  *defending their village* (`VillageCoda`), *space inverter* (`SwapOnHit`), the faction
  names of the epilogue (`EndGame`), the articles in the description of a golem
  (`GolemQuestSelection`), and the mural and gospel texts of the entries that the code adds
  to the player's chronicle. The entries themselves have rules (`Journal` route).
- A pronoun set made by the player whose possessive is not a French determiner is
  shown as it is.
