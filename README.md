<div align="center">

# Caves of Qud — Traduction française communautaire

**Qud en français** est une traduction en cours pour la branche `lang-experimental` du jeu.

[Journal des changements](CHANGELOG.md) · [Contrôles](.github/workflows/guardrails.yml)
[![Signalements désactivés](https://img.shields.io/badge/signalements-désactivés-lightgrey)](#-vous-avez-repéré-une-erreur-)
[![Branche du jeu](https://img.shields.io/badge/branche-lang--experimental-orange)](#-installation)

Ce fork est en développement. La [fiche Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3773288151) concerne le mod d’origine.

</div>

---

## 🙋 Vous avez repéré une erreur ?

Il reste des passages en anglais et des tournures maladroites,
surtout dans les livres, les quêtes, les descriptions d’objets et les textes
procéduraux.

> [!NOTE]
> **Les signalements (GitHub Issues) sont désactivés pour le moment sur ce fork.**
> Les deux formulaires et la liste des signalements sont donc indisponibles.
> Vous pouvez toujours proposer une correction avec le bouton « Corriger moi-même ».

<div align="center">

[![Signaler une erreur de traduction](https://img.shields.io/badge/Signaler_une_erreur_de_traduction-1D76DB?style=for-the-badge&logo=googletranslate&logoColor=white)](https://github.com/kev-landry/qud-french-translation/issues/new?template=erreur-traduction.yml)
[![Signaler un bug du mod](https://img.shields.io/badge/Signaler_un_bug_du_mod-D73A4A?style=for-the-badge&logo=github&logoColor=white)](https://github.com/kev-landry/qud-french-translation/issues/new?template=bug.yml)
[![Corriger moi-même](https://img.shields.io/badge/Corriger_moi--m%C3%AAme-2EA043?style=for-the-badge&logo=git&logoColor=white)](CONTRIBUTING.md)

</div>

| Je veux… | Comment faire |
|---|---|
| **Signaler une faute ou un contresens** | Bouton bleu ci-dessus : un petit formulaire à remplir (texte actuel, proposition, capture d'écran en glisser-déposer). |
| **Signaler un bug** (texte cassé, `=subject.the=` affiché, plantage…) | Bouton rouge ci-dessus. |
| **Corriger directement** | Ouvrez le fichier dans [`languages/lang-fr/`](languages/lang-fr), cliquez sur ✏️, modifiez, puis *Propose changes*. Pas besoin d'installer git, juste un compte GitHub gratuit. Le [guide du traducteur](CONTRIBUTING.md) explique tout, de la phrase vue en jeu jusqu'à sa vérification. |
| **Voir ce qui est déjà signalé** | [Liste des signalements](https://github.com/kev-landry/qud-french-translation/issues), pour éviter les doublons. |

---

## ✨ Ce qui est traduit

Tous les textes que le jeu exporte ont une version française. La plupart sont réécrits
depuis l’anglais ou ont été comparés à lui ; le reste est une première traduction
automatique, relue et gardée. Peu de ces textes ont été relus en jeu : c’est ce qui manque
le plus.

| | Contenu | État |
|---|---|---|
| 💬 **Dialogues** | 208 conversations, plus de 4 500 répliques | ✅ Réécrits, une voix par personnage ; un tiers relu une seconde fois pour le naturel du français |
| 🐾 **Créatures** | Noms et descriptions, chérubins compris | ✅ Descriptions réécrites ; noms des créatures et de leurs armes naturelles comparés à l’anglais un par un |
| 📜 **Chroniques** | 5 773 fragments : sultans, villages, quêtes, cuisine (`HistorySpice`) | ✅ Sultans, villages, quêtes de village, noms de plats et listes de mots réécrits |
| ⚔️ **Phrases écrites dans le code** | 475 règles : combat, morts, commerce, rituel de l’eau, capacités, journal, mutations, descriptions d’objets, fresques des exploits du joueur… | 🟡 Une partie ; d’autres mêlent encore français et anglais, et 442 règles n’ont pas encore été vues en jeu |
| 🩸 **Dégâts et propriétés** | Dégâts et causes de mort, propriétés des objets et des repas | ✅ Traduits, avec les accords |
| 🖥️ **Interface, compétences, mutations, manuel** | Menus, options, messages, effets, descriptions | ✅ Chaînes d’interface, options, compétences, capacités et mutations comparées à l’anglais et réécrites ; noms des effets en français |
| 📖 **Livres et quêtes** | 53 livres du jeu, journal de quêtes | ✅ Livres et quêtes réécrits |
| 🎒 **Objets, meubles, murs, plats, terrains** | Noms et descriptions, avec quelques créatures cachées | ✅ Descriptions réécrites, environ 550 noms corrigés ; un nom au pluriel dit son nombre (« des mains bioniques ») |

Deux choses servent à tous ces textes :

- 🔤 **la grammaire** : articles, genres, pluriels, contractions, possessifs, conjugaison et
  ordre des adjectifs sont calculés en français pour les noms que le jeu insère ;
- 📚 **le [glossaire](translations/glossary.json)** : une seule traduction par terme propre à Qud.

Les chiffres détaillés, la façon de les obtenir et **ce qui reste à faire** sont dans
[l’état de la traduction](TRANSLATION_STATUS.md).

---

## 📦 Installation

> [!WARNING]
> La branche `lang-experimental` est expérimentale : **sauvegardez vos parties avant
> d'y basculer**. Une partie commencée dans une autre langue peut rester partiellement traduite.

1. Dans Steam, clic droit sur Caves of Qud → **Propriétés** → **Bêtas** → choisir **`lang-experimental`**.
2. Jeu fermé, sous Linux, lancez `tools/dev.sh install` depuis ce dépôt pour installer la copie de développement dans `Mods/QudFR-dev`. Pour l’installation manuelle dans `Mods/QudFR`, voir [la procédure d’empaquetage](docs/releasing.md). Gardez une seule copie et n’installez jamais le dépôt entier dans `Mods`.
3. Dans le jeu, activez les mods et **autorisez les mods de script** dans les options de modding,
   puis activez **Caves of Qud — Traduction française (French Translation)** dans le menu des mods.
4. En bas à gauche du menu principal, dans **Languages**, choisissez **Français**.
5. Redémarrez le jeu et créez une nouvelle partie. En anglais, seul le registre des langues est chargé : le français reste disponible dans le menu, sans patch du mod.

---

## 🤝 Comment les contributions sont intégrées

```
Votre proposition ──► vérification automatique ✅ ──► relecture ──► intégrée au dépôt ──► prochaine mise à jour du mod
```

Chaque proposition est contrôlée automatiquement (fichiers valides, aucune variable
du jeu supprimée, typographie, termes du glossaire), puis relue avant d'être intégrée.
Rien n'est accepté sans relecture.

<details>
<summary><b>Règles de traduction essentielles</b></summary>

- ne pas modifier les clés techniques comme `ID`, `Name`, `Context` ou `Load="Merge"` ;
- traduire uniquement les contenus et attributs visibles, depuis l’anglais et selon le sens ;
- conserver les tokens tels que `=currentLanguage=` et `=commandKey:CmdUse=`, les couleurs
  `{{W|...}}`, les `[[...]]` et les entités XML ; seuls le verbe et le mot à accorder d’un
  token se traduisent ;
- conserver `Lang="fr"` et `Encoding="utf-8"` à la racine des tables ;
- ne pas traduire les syllabes `prefix`, `infix` et `postfix` de `Naming`, qui servent
  à fabriquer les noms propres procéduraux ;
- l’interface et la narration vouvoient le joueur ; un personnage garde le même registre dans toutes ses répliques ;
- écrire l'apostrophe typographique `’` dans le texte affiché, et une espace avant
  `? ! : ;` (`tools/dev.sh typography --fix` le fait pour vous) ;
- respecter la terminologie de [`translations/glossary.json`](translations/glossary.json).

Détails, tableau des tokens et exemples dans [CONTRIBUTING.md](CONTRIBUTING.md).

</details>

---

## 👋 Comment c’est fait

J’avais pas mal d’idées sur l’architecture et la façon de traduire, trop pour les envoyer
PR par PR au mod de ycpk, d’où ce fork.

Je me suis concentré sur l’architecture, sur la logique de traduction (le *provider*, qui gère
les articles, les accords et les conjugaisons) et sur la création d’un *skill* afin que l’agent
adapte le texte plutôt que de le traduire mot à mot. Pour le reste, j’utilise des agents IA qui
traduisent par batchs, puis je teste en jeu ou via le tooling Python.

Je suis fullstack JS/TS à la base et je fais rarement du C#, même si ça a été l’occasion de m’y
replonger 😅. Si mon C# vous pique les yeux, ou si une phrase sonne faux, n’hésitez pas à
[proposer une correction](CONTRIBUTING.md) !

---

## 🛠️ Informations techniques

<details>
<summary><b>Méthode de traduction et rapports</b></summary>

Le [mod d’origine](https://github.com/YiffyC/CoQ-fr) reposait sur une première passe
automatique, un glossaire et des corrections ciblées. Dans ce fork, l’IA reprend les textes
depuis l’anglais, un personnage ou un écran à la fois : lire le contexte dans le jeu, fixer
la voix et les termes, écrire, puis lancer les vérifications automatiques. Elles portent
sur les tokens, les couleurs, la typographie et le glossaire, pas sur le sens : la relecture
en jeu reste nécessaire.

- [`TRANSLATION_STATUS.md`](TRANSLATION_STATUS.md) : état de la traduction, avec ce qui manque
- `tools/dev.sh check` : vérifications et tests, lancés aussi à chaque proposition
- `tools/dev.sh todo` : les textes vus en anglais dans le jeu
- [`translations/termes-a-valider.md`](translations/termes-a-valider.md) : termes encore en discussion

Le texte anglais officiel reste la source de la traduction française. Voir les [crédits](CREDITS.md) pour les apports du mod allemand.

</details>

<details>
<summary><b>Textes anglais et montées de version du jeu</b></summary>

À chaque nouvelle version du jeu, les tables françaises sont recalées sur le dépôt
[**gnarf/caves-of-qud-example-language**](https://github.com/gnarf/caves-of-qud-example-language).
Il est tenu par Corey Frang, qui développe l’interface de Caves of Qud, et contient les textes
anglais à traduire (`ExampleLanguage`), avec une étiquette par version. On voit donc ce qui a
changé entre deux versions, par exemple
[de 212.32 à 212.33](https://github.com/gnarf/caves-of-qud-example-language/compare/212.32...212.33).

- Version suivie aujourd’hui : **2.0.212.33**. Son commit est dans [`tools/export-revision`](tools/export-revision).
- `tools/dev.sh export` télécharge ces textes ; les vérifications s’en servent aussi.
- La marche à suivre est dans
  [Recaler les tables françaises sur un nouvel export](docs/updating-to-a-new-game-version.md).

Les mêmes fichiers sont installés avec le jeu, dans
`Caves of Qud/CoQ_Data/StreamingAssets/Base/ExampleLanguage`. À chaque table anglaise
correspond une table française :

```text
Options.example.xml  -> languages/lang-fr/Options.fr.xml
Strings.example.xml  -> languages/lang-fr/Strings.fr.xml
Items.example.xml    -> languages/lang-fr/Items.fr.xml
```

</details>

<details>
<summary><b>Installer et valider depuis une copie locale (Linux)</b></summary>

```bash
tools/dev.sh find mark target   # où est ce texte ? Remplacez « mark target » par quelques mots de la phrase vue en jeu
tools/dev.sh check              # vérifications et tests
tools/dev.sh install            # jeu fermé : copie le mod dans le jeu
tools/dev.sh run                # lance le jeu
tools/dev.sh log                # erreurs du mod relevées par le jeu
```

`tools/dev.sh status` donne les chemins. `tools/dev.sh package` prépare un dossier local dans `.translation-cache/`.

</details>

<details>
<summary><b>Structure du projet</b></summary>

```text
manifest.json
languages/
  registry/languages.xml
  lang-fr/
    CODE/            code compilé par le jeu : grammaire française, règles de route
    GRAMMAR/         données de grammaire (genres, pluriels, verbes, parties du corps)
    ROUTES/          règles des phrases assemblées par le code du jeu
    HistorySpice.jsonc
    Strings.fr.xml
    Strings.Conversations.fr.xml
    …
docs/                guides : tokens, noms, règles de route, publication, mise à jour
tests/               tests de la grammaire, des règles et des outils
tools/
  dev.sh             toutes les commandes : tools/dev.sh help
  export-revision    version des textes anglais suivie
translations/
  glossary.json      termes fixés
  termes-a-valider.md
  todo/              listes de travail : textes vus en anglais, changements de version
```

</details>

---

## Licence

Les contributions originales de ce fork sont disponibles sous [licence MIT](LICENSE).
Le contenu hérité de [YiffyC/CoQ-fr](https://github.com/YiffyC/CoQ-fr), les textes
du jeu et les autres éléments tiers restent soumis aux droits de leurs auteurs.

<div align="center">
<sub>Caves of Qud est un jeu de <a href="https://www.freeholdgames.com/">Freehold Games</a>.
Ce mod est un projet communautaire non officiel.</sub>
</div>
