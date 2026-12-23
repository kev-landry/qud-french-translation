# Object and creature names

In `objects` tables, the English identifier `object/@Name` is a key. The name to fix is the `DisplayName` of the part, usually `Render`.

```xml
<object Name="Hand Axe" Load="Merge">
  <part Name="Render" DisplayName="hache à main"/>
  <xtagGrammar gender="f"/>
</object>
```

## Write a name the game can assemble

- Start with the head noun, without an article: `gants en cuir`, `schiste`, `phalène-lueur`. The game adds the article. Do not write `de schiste` or `{{Y|acier}} hache à main` either.
- Put material, colour and other details after the noun: `hache à main en {{Y|acier}}`. Keep the colour markup on the word it qualifies, along with tokens and shader names. A fully coloured name such as `{{R|salamandre}}` is fine too.
- Use a lower-case initial, except for a proper name (`Mehmet`, `Joppa`). Leave the sentence-initial capital to the engine. Do not declare `Proper="true"` to get around a check: this attribute normally stops the engine from adding the article and the possessor.
- Declare the gender of the **French noun** on every named blueprint: `gender="m"` or `gender="f"`, plural names included. Extend the existing `xtagGrammar` rather than adding a second one. A child without a declaration takes its parent's: check every descendant whose name changes, even when its first word is in `GRAMMAR/genders.tsv`.
- Keep the grammatical number that the game gives the object. The engine takes the number from the object (its `Gender` tag, `plural` or not, often inherited), not from the French word: a singular English `claw` named `griffes` would read « une griffes », and stairs, which the game counts as several, are « escaliers montants », not « escalier montant » (« des escalier montant »). One exception, limited to the number: some thirty names are plural in English too on an object that the game counts as one (*bionic hands*, *star bronze scales*), and read « un mains bioniques ». Where the French name is plural and cannot be made singular without changing what it names, the French object says the number again with `<tag Name="Gender" Value="plural"/>` (or `neuter` for a singular name on an object that the game counts as several). The game then agrees everything, article, verb and pronoun. It is a value of the game that the translation changes: do it for the number only, never to change who a creature is, and never on a creature that has a pronoun set of its own. The number is stored in an object when it is created, so a game in progress keeps the old one for the objects that already exist.
- Do not derive the gender from the character's, and do not change its pronoun set (the number above is the one exception). `adjunctNoun="paire"` gives the adjunct noun in « une paire de gants »: no article and no « de » in this attribute. The gender of « paire » comes from the lexicon, the gender of « gants » from the blueprint.
- Keep `massNoun="true"` for uncountable materials or quantities. For a single piece of equipment, prefer « une armure » to « de l’armure ». Check inherited values and imposed articles (`iArticle`, `dArticle`, `IndefiniteArticle` and `DefiniteArticle` tags), which take precedence over the usual computation.
- For a zone in `Worlds.fr.xml`, keep `Name` apart from the article given in `IndefiniteArticle` or `DefiniteArticle`. Do not add an `xtagGrammar` to a zone.

## What the game adds to a name

The game adds adjectives, titles and tags to the name of an object: *wet*, *of the
Stilt*, *[swimming]*. `CODE/NameBuilder.fr.cs` puts these parts in French order, and
`CODE/FrenchNames.cs` holds the rules:

| Parts | Displayed name |
|---|---|
| `mouillé` + `poisson-lueur` + `[swimming]` | poisson-lueur mouillé [à la nage] |
| `taché de vase` + `serpe en acier` | serpe en acier tachée de vase |
| `aiguisé` + `gravé` + `dague` | dague gravée aiguisée |
| `petit` + `caisse` | petite caisse |
| `vieux` + `automate` | vieil automate |
| `salé` + `eau` (a mixed liquid, `Liquids.fr.xml`) | eau salée |
| `Gardien` + `Yrame` (`Honorifics`) | Gardien Yrame |
| `l’Ancien` + `Irudad` (`Honorifics`) | Irudad l’Ancien |

- Write an adjective in the masculine singular (`profond`, not `profonde`). The mod makes
  it agree, up to the first preposition: `couvert de sang` gives *couverte de sang*. A
  word that is not an adjective needs a preposition: `à filtres`, not `filtres`.
- An adjective goes after the noun unless `GRAMMAR/adjectives-before-noun.tsv` lists it.
- The `NamePreposition` of a liquid is `de`: the mod contracts it with the name of the
  liquid (*mare d’eau salée*).
- An honorific goes before the name, or after it when it starts with an article.
- The adjectives and titles that the game writes in its code, out of reach of the tables,
  are in `GRAMMAR/english-name-parts.tsv`; its tags are rules of the `NameTag` route
  ([route rules](route-rules.md)).
- A plural object takes plural adjectives (*gants en cuir tachés de vase*). A plural
  *token* applied to the displayed name of a single object stops at the first
  preposition: *épées en acier ensanglantée*.

## Review a batch

1. Generate a worksheet from the repository root: `python3 tools/review_names.py /tmp/names.tsv`. The file lists the names, the declared gender and an independent suggestion for each blueprint. It opens in a spreadsheet with tab as the separator. The script does not modify the XML.
2. Filter by file and by `status=review`. The default threshold is 90 (`--threshold 90`). A lexicon entry is the strongest hint; an ending, an assumed plural or an ambiguous ending such as that of « bois » lower the score. It is a review hint, not a probability. `sg` and `pl` are suggestions; `?` marks a word that could not be used. A conflict with the declared gender always needs a review. Check the meaning in the game, especially for homonyms and invented names, then fix the XML directly.
3. Run `tools/dev.sh check`. A1 reports a leading article; A2 a leading coloured segment followed by more text; A3 a capital to check; G1 an invalid gender; G2 a missing declaration. Never add a finding to `tools/check-baseline.jsonl`. Also check the expectations in `CODE/GrammarSelfTest.fr.cs` when the name appears there.
4. Test on freshly created objects. Use the `frgrammar` wish, then `tools/dev.sh gender-misses` after the session. Look at the name actually displayed before adding a word to the lexicon: a first word such as « de » means the name needs fixing.

`tools/reviewed-names.tsv` records the cases reviewed one by one: the first coloured segment is already the head noun, the capital belongs to a proper name or a title, or the article is part of a name the engine never prefixes (a proper name such as « La Jeunesse », a title written as a sentence, a world). A decision covers the check code, the blueprint and the exact value; for A1, the second column holds the table key printed by the check instead of a blueprint. Any change to the value calls for a new review. A4 reports an article inside a zone name, A5 a decision that is no longer used.
