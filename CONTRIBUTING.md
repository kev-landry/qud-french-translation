# Contribuer à la traduction française

Merci de vouloir améliorer la traduction ! Il y a deux façons de participer,
choisissez celle qui vous convient.

## 1. Signaler un problème (aucune connaissance technique requise)

Ouvrez une **Issue** en choisissant le formulaire :

- [**Erreur de traduction**](https://github.com/YiffyC/CoQ-fr/issues/new?template=erreur-traduction.yml) :
  faute, contresens, tournure maladroite, texte resté en anglais ;
- [**Bug du mod**](https://github.com/YiffyC/CoQ-fr/issues/new?template=bug.yml) :
  texte cassé, variable affichée telle quelle (`=subject.the=`), plantage, affichage incorrect.

Pensez à vérifier la [liste des signalements](https://github.com/YiffyC/CoQ-fr/issues)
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

Astuce : cherchez un morceau du texte que vous voyez en jeu avec la recherche
GitHub (en haut à gauche, *Search this repository*).

## Règles à respecter

**Ne pas casser le jeu**

- Ne modifiez **jamais** l’attribut `ID="..."` : c’est le texte anglais servant
  de clé. Seul le texte entre les balises (ou l’attribut `Value`) se traduit.
- Gardez **à l’identique** toutes les variables entre signes égal :
  `=subject.the=`, `=level=`, `=object.name=`… Vous pouvez les déplacer dans
  la phrase, pas les traduire ni les supprimer.
- Gardez les codes couleur : `{{W|texte}}`, `&amp;C`, `&amp;y`, `^k`…
  On traduit le texte à l’intérieur de `{{W|...}}`, pas la lettre.
- Dans `Naming.fr.xml`, ne touchez pas aux fragments `prefix`, `infix` et
  `postfix` : ce sont des syllabes pour générer des noms, pas des mots.
- Ne modifiez pas `COQFR/`, `CODE/` ni `tools/` sans en parler d’abord dans une Issue.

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

Chaque PR lance `tools/Validate-Mod.ps1` et `tools/dev.sh check`, qui contrôlent
notamment les fichiers XML et les variables `=...=`. Si la coche est rouge,
cliquez sur *Details* pour voir l’erreur, corrigez-la dans la même PR et la
vérification se relance seule.

Pour lancer le contrôle en local (Windows) :

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\Validate-Mod.ps1
```

### Vérifier une traduction sous Linux

Depuis la racine du dépôt, avec Bash, Git et CPython 3.11 ou plus récent :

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
par contexte et identifiant. `tools/dev.sh help` liste les autres commandes.

Pour les mises à jour du jeu, consultez la [procédure de recalage des tables](docs/updating-to-a-new-game-version.md).
