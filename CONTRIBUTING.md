# Contribuer à Qud en français

Merci de vouloir améliorer la traduction ! Il y a deux façons de participer,
choisissez celle qui vous convient.

## 1. Signaler un problème (aucune connaissance technique requise)

Les signalements sont désactivés pour le moment. Une fois les **Issues** activées,
vous pourrez choisir le formulaire :

- [**Erreur de traduction**](https://github.com/kev-landry/qud-french-translation/issues/new?template=erreur-traduction.yml) :
  faute, contresens, tournure maladroite, texte resté en anglais ;
- [**Bug du mod**](https://github.com/kev-landry/qud-french-translation/issues/new?template=bug.yml) :
  texte cassé, variable affichée telle quelle (`=subject.the=`), plantage, affichage incorrect.

Pensez à vérifier la [liste des signalements](https://github.com/kev-landry/qud-french-translation/issues)
pour éviter les doublons.

Le plus utile : le **texte anglais d’origine** si vous le connaissez, le texte
français actuel, votre proposition et une capture d’écran.

## 2. Corriger directement sur GitHub (sans installer git)

1. Ouvrez le fichier concerné dans `languages/lang-fr/` (voir le tableau ci-dessous).
2. Cliquez sur l’icône ✏️ (*Edit this file*). Pour chercher dans les gros fichiers,
   utilisez Ctrl+F, ou appuyez sur la touche `.` pour ouvrir l’éditeur complet
   (github.dev).
3. Modifiez **uniquement le texte français**.
4. Cliquez sur *Commit changes…*, décrivez brièvement la correction, puis
   *Propose changes* → *Create pull request*.

GitHub crée automatiquement votre copie du projet et une *Pull Request* (PR).
Une vérification automatique se lance, puis un mainteneur relit et fusionne.

### Où trouver quoi ?

| Contenu en jeu | Fichier |
|---|---|
| Interface, messages de combat et du journal | `Strings.fr.xml`, `Strings.Extend.fr.xml` |
| Dialogues des personnages | `Strings.Conversations.fr.xml` |
| Livres | `Books.fr.xml` |
| Créatures | `Creatures.fr.xml` |
| Objets | `Items.fr.xml`, `Foods.fr.xml`, `Furniture.fr.xml` |
| Mutations / compétences / pouvoirs | `Mutations.fr.xml`, `Skills.fr.xml`, `ActivatedAbilities.fr.xml` |
| Quêtes | `Quests.fr.xml` |
| Manuel du jeu | `Manual.fr.xml` |
| Chroniques procédurales (histoire des sultans) | `HistorySpice.jsonc` |
| Factions | `Factions.fr.xml` |
| Genre des noms, élisions (« le hibou », « l’homme ») | `GRAMMAR/genders.tsv`, `GRAMMAR/elision.tsv` |
| Conjugaison, pluriels, féminins irréguliers | `GRAMMAR/verbs.tsv`, `GRAMMAR/english-verbs.tsv`, `GRAMMAR/plurals.tsv`, `GRAMMAR/adjectives.tsv` |

Astuce : cherchez un morceau du texte que vous voyez en jeu avec la recherche
GitHub (en haut à gauche, *Search this repository*).

## Règles à respecter

**Ne pas casser le jeu**

- Ne modifiez **jamais** l’attribut `ID="..."` : c’est le texte anglais servant
  de clé. Seul le texte entre les balises (ou l’attribut `Value`) se traduit.
- Gardez **à l’identique** toutes les variables entre signes égal :
  `=subject.the=`, `=level=`, `=object.name=`… Vous pouvez les déplacer dans
  la phrase, pas les traduire ni les supprimer. Exception : le verbe des jetons
  de verbe et le mot des jetons de pluriel s’écrivent en français
  (`=subject.Does:vous manquer=`, `=n.pluralize:point=`), voir
  [les jetons français](docs/french-tokens.md).
- Gardez les codes couleur : `{{W|texte}}`, `&amp;C`, `&amp;y`, `^k`…
  On traduit le texte à l’intérieur de `{{W|...}}`, pas la lettre.
- Dans `Naming.fr.xml`, ne touchez pas aux fragments `prefix`, `infix` et
  `postfix` : ce sont des syllabes pour générer des noms, pas des mots.
- Ne modifiez pas `CODE/`, `ROUTES/` ni `tools/` sans en parler d’abord dans une Issue.
  Les phrases que le jeu assemble dans son code (« You hit … for 3 damage! ») ne sont
  dans aucune table : elles passent par les [règles de route](docs/route-rules.md).

**Articles et genre des noms**

Voir la [convention de nommage et la procédure de relecture par lot](docs/object-names.md).

Le jeu ajoute lui-même l’article devant le nom d’un objet ou d’une créature :
« la hache à main », « l’automate », « un fouilleur », « des fouilleurs ».

- N’écrivez pas d’article dans un nom (`DisplayName`), et gardez tels quels les
  jetons `=object.the.name=`, `=object.a.name=`, `=object.t=`…
- Le genre d’un nom se déclare dans la table de l’objet, avec
  `<xtagGrammar gender="f"/>` (`m` ou `f`). Les objets dérivés en héritent.
  À défaut, le jeu cherche le premier mot du nom dans `GRAMMAR/genders.tsv`,
  puis retient le masculin.
- `GRAMMAR/elision.tsv` liste les exceptions à l’élision, surtout les mots à
  « h » aspiré : « le hibou », « la hache », mais « l’homme ».
- Après « de » ou « à », ajoutez `|de` ou `|au` au jeton, qui se charge de la
  contraction : `=object.the.name|de=` donne « du fouilleur », « de la hache »,
  « de l’automate », « des fouilleurs », « d’Agolgot » ; `=object.the.name|au=`
  donne « au fouilleur », « à la hache », « aux fouilleurs ». Un seul des deux
  par jeton. Après un article partitif, `|de` le remplace : « du sable » devient
  « de sable ».
- Un jeton qui donne un nom sans article (une direction : « nord », « ouest »)
  le reçoit avec `|le`, élision comprise : `=dir.direction.expanded|le=` donne
  « le nord », « l’ouest ». Suivi de `|au` ou `|de` : « au nord », « à l’ouest »,
  « du nord », « de l’ouest ». Ne l’ajoutez pas au nom d’un objet, qui a déjà
  son article.

**Verbes, pluriels et possessifs**

Voir [les jetons français](docs/french-tokens.md) : le jeton de verbe prend un
infinitif français qu’il conjugue (`=subject.Does:se glisser=` donne « Le
fouilleur se glisse », « Vous vous glissez »), `=subject.agree:étourdi=` accorde
un adjectif, et un possessif seul précise la forme du nom qui suit
(`=subject.its:f= main` donne « sa main »).

**Cohérence**

- Le joueur est **vouvoyé**.
- Respectez la terminologie de `translations/glossary.json` (noms de factions,
  de lieux, de mutations…). Pour changer un terme utilisé partout, ouvrez d’abord
  une Issue pour en discuter : on le changera partout d’un coup.
- Typographie du projet : apostrophe droite `'`, espace simple avant `? ! : ;`.

**Qualité**

- Pas de traduction automatique soumise sans relecture.
- Une PR = un sujet (un dialogue, un livre, un lot de fautes dans un même fichier).
  Les petites PR sont relues et fusionnées bien plus vite, et évitent les conflits.
- Si vous pouvez, testez en jeu (branche Steam `lang-experimental`, voir le README).

## Vérification automatique

Chaque PR lance automatiquement `tools/dev.sh package` sous Linux. Cette commande
exécute d’abord `tools/dev.sh check` pour vérifier notamment les fichiers XML et
les jetons de traduction. En cas d’échec, cliquez sur *Details* pour voir l’erreur.

Consultez le [guide d’empaquetage](docs/releasing.md) pour connaître la liste
des fichiers du mod et savoir comment l’installer en local.

### Vérifier une traduction sous Linux

Depuis la racine du dépôt, avec Bash, Git, CPython 3.11 ou plus récent et le
SDK .NET 10 (pour les tests de grammaire) :

```bash
tools/dev.sh check
```

Le premier lancement télécharge l’export anglais de référence dans
`.translation-cache/`. Le jeu n’est pas nécessaire. Corrigez les erreurs `NEW`.
Si votre correction fait disparaître une erreur connue, retirez uniquement la
ligne signalée `REMOVE FROM BASELINE` dans `tools/check-baseline.jsonl`.

Pour tester en jeu, lancez `tools/dev.sh status` pour vérifier les chemins.
Si nécessaire, définissez `QUD_DIR` (installation) et `QUD_DATA_DIR` (données
utilisateur). Jeu fermé, lancez `tools/dev.sh install` (nécessite `rsync`),
puis `tools/dev.sh run`. Ne copiez pas le dépôt entier dans `Mods`.

Pour repérer les chaînes manquantes, activez `tools/dev.sh debug on` jeu fermé,
jouez, puis lancez `tools/dev.sh misses`. La commande regroupe les occurrences
par contexte et identifiant.

Pour repérer les noms dont le genre n’est déclaré nulle part, jouez, puis lancez
`tools/dev.sh gender-misses` : la commande liste les noms que le jeu a traités
au masculin faute de donnée, classés par nombre d’objets distincts concernés.
Regardez d’abord le nom affiché : s’il commence par un adjectif, une matière ou
une préposition, c’est le nom qu’il faut corriger dans la table, pas le lexique.

Pour repérer les phrases que le jeu assemble dans son code et qui restent en
anglais, jouez avec `tools/dev.sh debug on`, puis lancez `tools/dev.sh routes` :
la commande liste les phrases réécrites par une règle et celles qui semblent
encore anglaises, au format de `tests/routes.tsv`. `tools/dev.sh body-parts`
liste les noms de parties du corps sans français. La marche à suivre est dans
les [règles de route](docs/route-rules.md).

Après une modification du code C# de `CODE/`, `tools/dev.sh smoke` le compile
avec les bibliothèques du jeu installé, sans lancer le jeu. En jeu, le souhait
`frgrammar` fait passer de vrais objets par les articles, les contractions et la
forme possédée ; le détail est dans `tools/dev.sh log`.
`tools/dev.sh help` liste les autres commandes.

Pour les mises à jour du jeu, consultez la [procédure de recalage des tables](docs/updating-to-a-new-game-version.md).
