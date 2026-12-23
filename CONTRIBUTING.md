# Contribuer à Qud en français

Merci de vouloir améliorer la traduction ! Ce guide suffit pour corriger une phrase
et la voir en jeu. Les documents techniques cités en fin de page ne servent que
pour aller plus loin.

## Le parcours en six étapes

1. **Repérez** une phrase en jeu : une faute, une tournure maladroite, un texte
   resté en anglais. Notez quelques mots qui se suivent.
2. **Trouvez** où elle est écrite : `tools/dev.sh find` suivi de ces mots (par
   exemple `tools/dev.sh find mark target`), ou la recherche de GitHub.
3. **Corrigez** le texte français, et lui seul.
4. **Vérifiez** : `tools/dev.sh typography --fix`, puis `tools/dev.sh check`. Sur
   GitHub, la vérification se lance toute seule quand vous proposez la modification.
5. **Regardez en jeu** : jeu fermé, `tools/dev.sh install`, puis `tools/dev.sh run`.
6. **Recommencez** si le résultat ne convient pas, puis proposez la modification.

Vous pouvez contribuer de deux façons : directement sur GitHub, sans rien
installer, ou sous Linux, avec la vérification en jeu.

### Sur GitHub, sans rien installer

1. Cherchez quelques mots du texte avec la recherche du dépôt (*Search this
   repository*), ou ouvrez le fichier dans `languages/lang-fr/` (voir
   [Où trouver quoi](#où-trouver-quoi)).
2. Cliquez sur ✏️ (*Edit this file*). Dans un gros fichier, la touche `.` ouvre
   l’éditeur complet (github.dev), où Ctrl+F fonctionne.
3. Modifiez **uniquement le texte français**.
4. *Commit changes…*, décrivez la correction, puis *Propose changes* et
   *Create pull request*.

GitHub crée votre copie du projet et une *Pull Request* (PR). La vérification
automatique se lance ; en cas d’échec, *Details* montre les lignes `NEW`, que la
section [Les contrôles automatiques](#les-contrôles-automatiques) explique. Un
mainteneur relit ensuite et fusionne.

L’apostrophe du projet est `’` et non `'` : copiez-la depuis cette page si votre
clavier ne l’a pas. Si la vérification ne signale que des `P1` ou des `P2`, ce
n’est pas grave : le mainteneur les corrige d’une commande avant de fusionner.

### Sous Linux, avec la vérification en jeu

Il vous faut Bash, Git, Python 3.11 ou plus récent, le SDK .NET 10, `rsync`, et le
jeu sur la branche Steam `lang-experimental` (voir le [README](README.md)).
Toutes les commandes se lancent depuis la racine du dépôt.

```bash
tools/dev.sh status                # le jeu est-il trouvé ? « n file(s) differ » : il n’a pas encore vos modifications
tools/dev.sh find mark target      # où est ce texte ? (vos mots à la place de « mark target »)
# … modifiez le fichier indiqué …
tools/dev.sh typography --fix      # ' devient ’, espace avant ? ! : ;
tools/dev.sh check                 # tout est-il correct ?
tools/dev.sh install               # jeu fermé : copie le mod dans le jeu
tools/dev.sh run                   # lance le jeu
```

Si `status` ne trouve pas le jeu, indiquez `QUD_DIR` (installation) et
`QUD_DATA_DIR` (données utilisateur). Ne copiez jamais le dépôt entier dans le
dossier `Mods` : `tools/dev.sh install` y place seulement les fichiers du mod.

`tools/dev.sh find` cherche vos mots dans le français, dans l’anglais et dans le
`Context`, sans tenir compte des majuscules, des accents, des apostrophes ni des
couleurs. Dans une phrase, le nom d’une créature ou d’un objet et le verbe qui le
suit viennent d’un token : la commande sait en écarter jusqu’à trois mots au début
ou à la fin (« the snapjaw rolls on the ground » trouve `… on the ground!`), mais
elle trouve mieux avec les mots fixes de la phrase. Les résultats exacts viennent en
premier. Chacun donne le fichier, la ligne, le texte anglais et le texte français :

```text
languages/lang-fr/Strings.fr.xml:14  [translated]
  where    Context="Tutorial BattleRemains inventory nudge"
  English  You should view the tooltip before equipping the axe.
  French   Consultez l’infobulle avant d’équiper la hache.
```

Pour un texte que personne n’a encore traduit, elle donne la ligne à ajouter :

```text
languages/lang-fr/Strings.fr.xml  [missing: no French entry]
  where    Context="DrawABead Ability Name"
  English  Mark Target
  add      <string Context="DrawABead Ability Name" ID="Mark Target">Mark Target</string>
```

Collez cette ligne dans le fichier indiqué, avant `</strings>`, et remplacez le
texte anglais placé entre les deux balises par votre traduction, en gardant ses
tokens. Un même texte anglais sert souvent à plusieurs endroits du jeu : si la
commande donne plusieurs lignes à ajouter, ajoutez-les toutes, chacune avec son
`Context`. Si elle ne trouve rien, la phrase est peut-être assemblée par le code du
jeu : voir les [règles de route](docs/route-rules.md).

Dans les autres tables, un champ peut manquer en français (la description d’une
capacité ajoutée par une mise à jour du jeu, par exemple). La commande le signale
par `[missing: no French value in this table]`, avec le fichier et le chemin du
champ. Recopiez alors l’élément depuis la table anglaise du même nom
(`tools/dev.sh export` affiche son dossier), au même endroit de la table française
et sans les marques `▶`, puis traduisez-le.

### Quoi traduire en premier ?

`tools/dev.sh todo` liste d’abord les textes qu’un joueur a réellement vus en
anglais. Pour y ajouter ceux de votre partie : jeu fermé, `tools/dev.sh debug on` ;
jouez ; puis `tools/dev.sh todo --record début de partie et combat`. La liste est
dans `translations/todo/seen-in-game.jsonl` ; un texte en sort dès qu’il est traduit.

## Où trouver quoi

Tout est dans `languages/lang-fr/`.

| Contenu en jeu | Fichier |
|---|---|
| Interface, messages de combat et du journal | `Strings.fr.xml`, `Strings.Extend.fr.xml` |
| Textes que le jeu n’exporte pas encore : noms d’une centaine d’effets (« confus », « à terre »), atouts des génotypes et des castes | `Strings.appendix.fr.xml` |
| Dialogues des personnages | `Strings.Conversations.fr.xml` |
| Livres | `Books.fr.xml` |
| Créatures | `Creatures.fr.xml` |
| Objets | `Items.fr.xml`, `Foods.fr.xml`, `Furniture.fr.xml` |
| Mutations, compétences, pouvoirs | `Mutations.fr.xml`, `Skills.fr.xml`, `ActivatedAbilities.fr.xml` |
| Quêtes | `Quests.fr.xml` |
| Manuel du jeu | `Manual.fr.xml` |
| Dégâts et causes de mort | `DamageTypes.fr.xml` |
| Propriétés données par les objets et les repas | `PropertyDescriptions.fr.xml` |
| Chroniques des sultans | `HistorySpice.jsonc` |
| Factions | `Factions.fr.xml` |
| Phrases que le code du jeu assemble (« Le fouilleur is stunned! ») | `ROUTES/rules.tsv`, `ROUTES/maps.tsv` : voir [les règles de route](docs/route-rules.md) |
| Genre des noms, élisions (« le hibou », « l’homme ») | `GRAMMAR/genders.tsv`, `GRAMMAR/elision.tsv` |
| Conjugaison, pluriels, féminins irréguliers | `GRAMMAR/verbs.tsv`, `GRAMMAR/english-verbs.tsv`, `GRAMMAR/plurals.tsv`, `GRAMMAR/adjectives.tsv` |
| Adjectifs placés avant le nom ; mots que le jeu ajoute aux noms en anglais | `GRAMMAR/adjectives-before-noun.tsv`, `GRAMMAR/english-name-parts.tsv` |

## Ce qui se traduit, ce qui ne se touche pas

```xml
<string Context="Door Open" ID="You open =subject.the.name=.">Vous ouvrez =subject.the.name=.</string>
```

- **Se traduit** : le texte entre les balises, ou l’attribut `Value`. Dans les
  autres fichiers, les attributs de texte : `DisplayName`, `Short`, `Description`…
- **Ne se touche pas** : `ID="…"`, qui est le texte anglais et sert de clé, ainsi que
  `Context`, `Name` et les autres identifiants.
- **Les tokens**, entre deux signes égal, se recopient tels quels. Vous pouvez les
  déplacer dans la phrase, pas les traduire ni les supprimer. Seules exceptions :
  le verbe, le mot à accorder et les ajouts `|de`, `|au`, `|le` du
  [tableau des tokens](#les-tokens).
- **Les couleurs** se gardent : dans `{{W|texte}}`, on traduit le texte, pas la
  lettre. Les codes `&amp;C` et `^k` restent tels quels.
- Dans `Naming.fr.xml`, les fragments `prefix`, `infix` et `postfix` sont des
  syllabes qui composent des noms, pas des mots.
- `CODE/`, `ROUTES/` et `tools/` ne se modifient pas sans en parler d’abord.

## Les tokens

Le jeu remplace un token par un nom, un verbe ou un nombre au moment d’afficher la
phrase. En français, c’est lui qui choisit l’article, la contraction, la
conjugaison et l’accord : écrivez le token, pas le résultat.

Dans ce tableau, « fouilleur » est un nom masculin, « hache » un nom féminin à
« h » aspiré, « automate » un nom qui s’élide, « fouilleurs » un pluriel, « Mehmet »
et « Iseppa » des noms propres, « joueur » la personne qui joue. Chaque résultat est
calculé par les tests du projet avec les fonctions de grammaire du mod ; le token
lui-même ne s’exécute qu’en jeu.

<!-- token-examples:start -->
| Besoin | Token | Résultat |
|---|---|---|
| Nom avec « le, la, l’, les » | `=subject.the.name=` | fouilleur → le fouilleur ; hache → la hache à main ; automate → l’automate ; fouilleurs → les fouilleurs ; Mehmet → Mehmet |
|  | `=subject.The.name=` | hache → La hache à main |
|  | `=subject.t=` | automate → l’automate |
|  | `=subject.T=` | fouilleur → Le fouilleur |
| Nom avec « un, une, des » | `=subject.a.name=` | fouilleur → un fouilleur ; hache → une hache à main ; automate → un automate ; fouilleurs → des fouilleurs |
| Nom après « de » : du, de la, de l’, des, d’ | `=subject.the.name\|de=` | fouilleur → du fouilleur ; hache → de la hache à main ; automate → de l’automate ; fouilleurs → des fouilleurs ; Mehmet → de Mehmet ; Iseppa → d’Iseppa |
| Nom après « à » : au, à la, à l’, aux | `=subject.the.name\|au=` | fouilleur → au fouilleur ; hache → à la hache à main ; automate → à l’automate ; fouilleurs → aux fouilleurs ; Mehmet → à Mehmet |
| Article d’un mot que le jeu donne seul (une direction) | `=dir.direction.expanded\|le=` | « nord » → le nord ; « ouest » → l’ouest |
|  | `=dir.direction.expanded\|le\|au=` | « nord » → au nord ; « ouest » → à l’ouest |
|  | `=dir.direction.expanded\|le\|de=` | « nord » → du nord ; « ouest » → de l’ouest |
| Sujet et verbe conjugué | `=subject.Does:glisser=` | fouilleur → Le fouilleur glisse ; fouilleurs → Les fouilleurs glissent ; joueur → Vous glissez |
| Verbe pronominal | `=subject.Does:se glisser=` | hache → La hache à main se glisse ; joueur → Vous vous glissez |
| Verbe avec un pronom complément | `=subject.Does:vous manquer=` | fouilleur → Le fouilleur vous manque ; fouilleurs → Les fouilleurs vous manquent |
| Verbe à la forme négative | `=subject.Does:ne pas pouvoir=` | automate → L’automate ne peut pas ; joueur → Vous ne pouvez pas |
| Verbe suivi d’un adverbe | `=subject.Does:cliquer:adverb:simplement=` | Mehmet → Mehmet clique simplement |
|  | `=subject.Doesly:simplement:cliquer=` | Mehmet → Mehmet clique simplement |
| Verbe seul, sans le sujet | `=subject.verb:frapper=` | fouilleur → frappe ; fouilleurs → frappent ; joueur → frappez |
| Pronom sujet et verbe | `=subject.it.does:frémir=` | Mehmet → il frémit ; Iseppa → elle frémit ; joueur → vous frémissez |
| « Être » et « avoir » | `=subject.is=` | fouilleur → est ; fouilleurs → sont ; joueur → êtes |
|  | `=subject.Itis=` | Iseppa → Elle est |
|  | `=subject.Ithas=` | Mehmet → Il a ; joueur → Vous avez |
| Adjectif ou participe accordé avec le sujet | `=subject.agree:étourdi=` | fouilleur → étourdi ; hache → étourdie ; fouilleurs → étourdis |
|  | `=subject.agree:couvert de sang=` | Iseppa → couverte de sang |
|  | `=subject.Agree:étourdi=` | hache → Étourdie |
| Mot au pluriel selon un nombre | `=n.pluralize:point=` | 0 → point ; 1 → point ; 3 → points |
|  | `=n.pluralize:œil:yeux=` | 2 → yeux |
| Nombre suivi du mot accordé | `=n.things:tour=` | 0 → 0 tour ; 1 → 1 tour ; 3 → 3 tours |
| Nombre en lettres suivi du mot accordé | `=n.cardinal.things:portion=` | 1 → une portion ; 3 → trois portions |
| Texte choisi selon un nombre (pluriel d’abord) | `=n.isplural:sont:est=` | 1 → est ; 3 → sont |
| Texte choisi selon le sujet (pluriel d’abord) | `=subject.ifPlural:ils n’ont rien:il n’a rien=` | fouilleur → il n’a rien ; fouilleurs → ils n’ont rien |
| Nom ou groupe de mots mis au pluriel | `=value\|pluralize=` | « hache à main en acier » → haches à main en acier ; « cristal hexagonal » → cristaux hexagonaux ; « lance-flammes » → lance-flammes |
| Chose qui appartient à un être nommé ou au joueur (« the snapjaw's head ») | `=subject.the.name's:tête=` | fouilleur → la tête du fouilleur ; joueur → votre tête |
|  | `=subject.The.name's:esprit=` | Mehmet → L’esprit de Mehmet |
|  | `=subject.the.name's:esprit=` | automate → l’esprit de l’automate |
|  | `=subject.the.name's:blessures=` | fouilleurs → les blessures des fouilleurs |
|  | `=subject.The.name's:blessures=` | joueur → Vos blessures |
|  | `=subject.the.name's:withTitles:défense mentale=` | Iseppa → la défense mentale d’Iseppa |
|  | `=subject.the.name's:cendre étouffante:W=` | hache → la {{W|cendre étouffante}} de la hache à main |
| Chose écrite par un autre token, qui appartient à un être nommé ou au joueur | `=part.ordinalName\|of#possessor=` | « bras gauche » + fouilleur → le bras gauche du fouilleur ; « bras gauche » + joueur → votre bras gauche |
|  | `=part.ordinalName\|Of#possessor=` | « mains » + Iseppa → Les mains d’Iseppa ; « mains » + joueur → Vos mains |
|  | `=weapon.the.name\|of#possessor=` | « la hache à main » + fouilleurs → la hache à main des fouilleurs ; « la hache à main » + joueur → votre hache à main ; « l’épée » + joueur → votre épée ; « les gants » + Mehmet → les gants de Mehmet |
| Possesseur après un nom, dans un texte toujours à la troisième personne | `=subject.t's\|de=` | Mehmet → de Mehmet ; fouilleur → du fouilleur |
| Possessif accordé avec un objet du token | `=subject.its.item#item=` | fouilleur + dague → sa dague ; fouilleur + épée → son épée ; fouilleur + gants → ses gants ; fouilleurs + dague → leur dague ; joueur + gants → vos gants |
| Possessif devant un nom masculin, ou féminin commençant par une voyelle | `=subject.its:m=` | fouilleur → son ; fouilleurs → leur ; joueur → votre |
|  | `=subject.Its:m=` | fouilleur → Son |
| Possessif devant un nom féminin | `=subject.its:f=` | fouilleur → sa ; fouilleurs → leur |
| Possessif devant un nom pluriel | `=subject.its:pl=` | fouilleur → ses ; fouilleurs → leurs ; joueur → vos |
| « Ce, cet, cette, ces » accordé avec le nom qui suit | `=object.this:arme=` | hache → cette ; gants → ces |
|  | `=object.this:artefact=` | hache → cet |
|  | `=object.This:bouclier=` | hache → Ce |
| « Un, une » devant un mot sans article | `=value\|article=` | « fouilleur » → un fouilleur ; « petite caisse » → une petite caisse |
|  | `=value\|article\|de=` | « hache à main » → d’une hache à main |
<!-- token-examples:end -->

À savoir :

- Le mot avant le point (`subject`, `object`, `n`…) désigne ce dont on parle ; il
  vient du texte anglais et ne change pas.
- Une majuscule au nom du token en met une au résultat, pour un nom, un sujet
  suivi de son verbe, un possessif ou un mot accordé : `=subject.The.name=`,
  `=subject.Does:glisser=`, `=subject.Its:m=`, `=subject.Agree:étourdi=`. L’accord
  avec une faction n’a pas cette forme : tournez alors la phrase pour que le mot
  ne soit pas en tête.
- Le verbe d’un token s’écrit à l’infinitif, en français. Les verbes réguliers
  (en -er, en -ir comme « finir », en -dre comme « attendre ») sont conjugués sans
  rien ajouter ; un verbe irrégulier s’ajoute dans
  `languages/lang-fr/GRAMMAR/verbs.tsv` s’il n’y est pas, ni lui ni sa terminaison
  (« venir » couvre « devenir »). `tools/dev.sh check` échoue pour un verbe qu’il ne
  sait pas conjuguer du tout ; il ne voit pas un verbe irrégulier en -ir conjugué à
  tort comme « finir ».
- Le résultat d’un token ne se voit qu’en jeu. Hors du jeu, `check` vérifie que les
  tokens sont ceux de l’anglais ; le tableau ci-dessus montre ce que chaque forme
  donne.
- Un seul ajout `|de` ou `|au` par token. N’ajoutez pas `|le` au nom d’un objet, qui
  a déjà son article.
- Un possessif seul ne connaît pas le nom qui le suit : dites-le-lui avec `:m`,
  `:f` ou `:pl`, comme dans `=subject.its:f=` suivi de « main ».
- « The snapjaw's head » se dit « la tête du claquemâchoire », et « votre tête »
  pour le joueur : donnez la chose possédée au token du possesseur
  (`=subject.the.name's:tête=`). Quand un autre token écrit la chose (une partie du
  corps, une arme), c’est lui qui prend le possesseur, et le token possessif de
  l’anglais disparaît : `=part.ordinalName|of#possessor=`, où « possessor » est le nom
  du possesseur dans la phrase (subject, object…). N’écrivez jamais un token en `'s`
  suivi d’un nom.

La [référence des tokens français](docs/french-tokens.md) décrit les cas plus rares.

## Le style

**Le registre**

- L’interface et la narration **vouvoient** la personne qui joue : « Vous ouvrez
  la porte », « Voulez-vous vraiment quitter ? ».
- Un personnage a **une voix**, et la garde d’une réplique à l’autre : il vouvoie
  par défaut ; s’il tutoie, c’est parce que l’anglais est familier, et il tutoie
  alors partout. Gardez ce qui fait sa couleur : archaïsmes, tics de langage,
  phrases hachées, parler d’un automate ou d’un prêcheur.
- Dans un dialogue, **la personne qui joue vouvoie** tout le monde, sauf Neek. Avant
  de choisir « tu » pour un personnage, lisez toutes ses répliques.
- *Live and drink*, le salut de Qud, se dit « Que l’eau vous garde. », ou « Que l’eau
  te garde. » si le personnage tutoie.
- *Friend*, quand on s’adresse à la personne qui joue, vient d’un token qui s’accorde
  avec elle : « l’ami » ou « l’amie » dans un salut ou un adieu, « ami » ou « amie » au
  milieu d’une phrase. Il est décrit dans la
  [référence des tokens](docs/french-tokens.md#words-that-name-or-address-a-person).
- Une personne dite *they* ou *ey* est « iel », puis « ellui » et « ellui-même ».
- Un nom de capacité, un bouton ou un titre prend une majuscule au premier mot
  seulement : « Marquer la cible », pas « Marquer La Cible ».
- Dans l’interface, une action s’écrit à l’infinitif (« Réessayer », « Jeter »),
  un état par un nom (« Chargement… ») et une liste vide par « Aucun » ou
  « Aucune » suivi du nom.
- La négation est complète (« ne … pas ») dans l’interface et la narration. Un
  personnage ne laisse tomber le « ne » que si c’est sa façon de parler.
- Les jours, les mois, les langues et les adjectifs de peuple s’écrivent en
  minuscules. Pour un peuple du jeu, suivez la note du glossaire : « un
  barbicorne » pour un individu, « les Barbicornes » pour la faction.
- Pas de traduction automatique proposée sans relecture.

**Le sens avant les mots**

- N’ajoutez rien et ne retranchez rien : pas d’explication, pas de formule de
  politesse que l’anglais n’a pas, pas de réplique crue adoucie.
- Un mot courant a souvent un sens de jeu. *Roll* est un jet de dés, pas un
  rouleau ; *save*, un jet de sauvegarde. Avant de choisir, cherchez comment le
  mot est déjà rendu ailleurs : `tools/dev.sh find roll`.
- Une expression se traduit d’un bloc : *draw a bead on* veut dire « viser », et
  ne se traduit pas verbe par verbe.
- Méfiez-vous des faux amis et des calques :

| Anglais | Pas | Mais |
|---|---|---|
| *actually* | actuellement | en réalité |
| *eventually* | éventuellement | finalement |
| *definitely* | définitivement | assurément |
| *consistent* | consistant | cohérent |
| *to support* | supporter | soutenir, prendre en charge |
| *character* (d’un récit) | caractère | personnage |
| *library* | librairie | bibliothèque |
| *location* | location | lieu, emplacement |
| *it makes sense* | ça fait sens | cela a du sens |
| *in charge of* | en charge de | chargé de |

**La typographie**

- L’apostrophe est l’apostrophe typographique `’`, dans tout texte affiché :
  « l’eau », « d’Ezra », « aujourd’hui ». L’apostrophe droite `'` ne reste que là où
  on ne traduit pas : les `ID`, les tokens, les identifiants.
- Une espace simple avant `?`, `!`, `:` et `;` ; aucune avant la virgule et le point.
- `tools/dev.sh typography --fix` applique ces deux règles à votre place, sans
  toucher aux `ID`, aux tokens ni aux couleurs. Seule exception : dans un token qui
  choisit entre deux textes (`=subject.ifPlural:ils n’ont rien:il n’a rien=`), ces
  textes sont affichés tels quels, et leur apostrophe est corrigée aussi.
- Un mot que le joueur doit taper pour confirmer (quitter, abandonner, ouvrir
  l’arche) s’écrit en majuscules, sans accent ni apostrophe : le jeu compare ce
  qui est tapé à ce mot.

**Les noms d’objets et de créatures**

- Le nom commence par le nom commun, sans article et en minuscules : « hache à
  main », pas « La Hache à main ». Le jeu ajoute l’article.
- Le genre se déclare dans la table, avec `<xtagGrammar gender="f"/>` (`m` ou `f`).
  Les objets dérivés en héritent.
- `GRAMMAR/elision.tsv` liste les mots qui ne s’élident pas : « le hibou », « la
  hache ».
- La [convention de nommage](docs/object-names.md) donne les cas particuliers.

**Le glossaire**

- `translations/glossary.json` fixe la traduction des termes du jeu (`terminology` :
  factions, lieux, mutations, attributs) et la liste des noms propres qui restent
  tels quels (`protected_terms` : Qud, Joppa, Resheph…).
- Pour changer un terme, proposez-le d’abord : il se change partout à la fois.

**La taille d’une proposition**

Une PR, un sujet : un dialogue, un livre, un lot de fautes dans un même fichier.
Les petites PR sont relues plus vite et évitent les conflits.

## Les contrôles automatiques

`tools/dev.sh check` vérifie le mod sans lancer le jeu ; chaque PR le lance aussi.
Au premier lancement, il télécharge les textes anglais de référence dans
`.translation-cache/`. Il affiche les défauts ligne par ligne :

- `NEW` : un défaut que votre modification ajoute. **Corrigez-le.**
- `REMOVE FROM BASELINE` : un défaut connu que vous venez de corriger. Retirez la
  ligne indiquée de `tools/check-baseline.jsonl`.

`tools/check-baseline.jsonl` est la liste des défauts déjà connus, à corriger un
jour. On n’y ajoute jamais une ligne pour faire passer une vérification.

Tout va bien quand la dernière ligne annonce `0 new`, par exemple
`Findings: 81 total, 0 new, 0 resolved.` : les 81 sont les défauts déjà connus, que
la liste par code détaille juste au-dessus.

| Code | Ce que le contrôle a trouvé | Que faire |
|---|---|---|
| `T1` | Les tokens du français ne sont pas ceux de l’anglais | Recopiez les tokens de l’`ID` ; les seules différences admises sont dans [What the checks accept](docs/french-tokens.md#what-the-checks-accept) |
| `T2` | Le texte entre deux tokens collés a changé | Laissez les deux tokens collés, comme dans l’`ID` |
| `B1` | `true` ou `false` a été traduit | Remettez la valeur anglaise |
| `K1`, `E1` | Un identifiant ou une valeur technique a été modifié | Remettez la valeur anglaise |
| `M1` | Une couleur `{{…}}` n’est pas refermée | Comptez les `{{` et les `}}` |
| `N1` | Les sauts de ligne de l’anglais ont disparu | Remettez-les aux mêmes endroits |
| `A1` à `A4` | Un nom contient un article, une majuscule ou une couleur à vérifier | Suivez la [convention de nommage](docs/object-names.md) |
| `A5` | Une décision de `tools/reviewed-names.tsv` ne correspond plus au nom | Mettez la ligne à jour ou retirez-la |
| `G1`, `G2` | Le genre d’un nom manque ou est mal écrit | `<xtagGrammar gender="m"/>` ou `"f"` |
| `G3` | Un jeu de pronoms (`PronounSet`) que le jeu ne sait pas lire | Écrivez les formes séparées par `/` : `elle/elle/sa/la sienne/elle-même/femme/fille/amie/fille/sœur/mère` |
| `P1` | Une apostrophe droite `'` dans un texte affiché | `tools/dev.sh typography --fix` |
| `P2` | Pas d’espace avant `?`, `!`, `:` ou `;` | `tools/dev.sh typography --fix` |
| `L1` | Un terme du glossaire n’est pas traduit comme le glossaire le dit | Employez le terme du glossaire |
| `L2` | Un nom propre protégé a été traduit ou mal recopié | Recopiez-le tel quel |
| `R1`, `S1` | Une règle de route est invalide | Voir les [règles de route](docs/route-rules.md) |

Un contrôle peut se tromper : un nom propre qui garde sa majuscule, un terme anglais
employé dans un autre sens. L’exception s’écrit alors avec sa raison, dans
`tools/reviewed-names.tsv` pour un nom et dans `terminology_ignores` du glossaire
pour un terme, jamais dans `tools/check-baseline.jsonl`.

`check` lance aussi les tests du projet. Ceux de la typographie rejouent la
correction sur les tables et vérifient qu’elle ne modifie ni un `ID`, ni un token
tel que le jeu le lit, ni une couleur ; ceux des tokens calculent chaque résultat
du tableau ci-dessus.

## Signaler un problème

Les signalements (*Issues*) sont désactivés pour le moment. D’ici là, proposez la
correction par une PR, même incomplète, en décrivant ce que vous avez vu : le texte
anglais d’origine si vous le connaissez, le texte français actuel, votre proposition
et une capture d’écran.

## Pour aller plus loin

- `tools/dev.sh help` liste toutes les commandes.
- `tools/dev.sh misses` liste les textes que le jeu n’a pas trouvés, après
  `tools/dev.sh debug on` ; `tools/dev.sh gender-misses`, les noms dont le genre n’est
  déclaré nulle part ; `tools/dev.sh routes`, les phrases assemblées par le code du
  jeu ; `tools/dev.sh log`, ce que le jeu a écrit à propos du mod.
- [Tokens français](docs/french-tokens.md), [noms d’objets](docs/object-names.md),
  [règles de route](docs/route-rules.md), [empaquetage](docs/releasing.md),
  [mise à jour du jeu](docs/updating-to-a-new-game-version.md).
- Après une modification de `CODE/`, `tools/dev.sh smoke` compile le code avec les
  bibliothèques du jeu ; en jeu, le souhait `frgrammar` vérifie les articles et les
  contractions sur de vrais objets.
