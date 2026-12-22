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
surtout dans les livres, les dialogues et les textes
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

| | |
|---|---|
| 📚 **Tables de langue** | 44 fichiers XML : objets, créatures, compétences, mutations, quêtes, interface, options, dégâts et causes de mort… |
| 💬 **Dialogues** | Plus de 4 500 répliques. 108 conversations sur 207 sont réécrites, avec une voix par personnage ; les autres sont encore une traduction automatique |
| 📜 **Chroniques procédurales** | Les 5 765 fragments de l'histoire des sultans (`HistorySpice`) |
| ⚔️ **Messages générés par le code** | 141 règles pour le combat, les menus, le commerce, les capacités, les repères… |
| 🔤 **Grammaire** | Articles, genres, pluriels, conjugaison et ordre des adjectifs calculés en français pour les noms que le jeu insère |
| 📖 **Terminologie** | Un [glossaire](translations/glossary.json) commun pour les termes propres à Qud |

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
- traduire uniquement les contenus et attributs visibles ;
- conserver exactement les jetons tels que `=currentLanguage=`,
  `=commandKey:CmdUse=`, `{{W|...}}`, `[[...]]` et les entités XML ;
- conserver `Lang="fr"` et `Encoding="utf-8"` à la racine des tables ;
- ne pas traduire les syllabes `prefix`, `infix` et `postfix` de `Naming`, qui servent
  à fabriquer les noms propres procéduraux ;
- l’interface et la narration vouvoient le joueur ; un personnage garde le même registre dans toutes ses répliques ;
- écrire l'apostrophe typographique `’` dans le texte affiché, et une espace avant
  `? ! : ;` (`tools/dev.sh typography --fix` le fait pour vous) ;
- respecter la terminologie de [`translations/glossary.json`](translations/glossary.json).

Détails, tableau des jetons et exemples dans [CONTRIBUTING.md](CONTRIBUTING.md).

</details>

---

## 🛠️ Informations techniques

<details>
<summary><b>Méthode de traduction et rapports</b></summary>

La traduction combine une première passe automatique locale, une relecture locale
contextuelle, un glossaire terminologique et des corrections françaises écrites à
la main pour les règles les plus sensibles : manuel, caractéristiques, compétences,
mutations, pouvoirs et quêtes principales.

- [`TRANSLATION_STATUS.md`](TRANSLATION_STATUS.md) : état de la couverture, avec ce qui manque
- `tools/dev.sh check` : contrôle de la typographie et des termes du glossaire, à chaque proposition
- `tools/dev.sh todo` : ce qu'il reste à traduire, les textes vus en jeu d'abord
- [`translations/termes-a-valider.md`](translations/termes-a-valider.md) : termes encore en discussion

Le texte anglais officiel reste la source de la traduction française. Voir les [crédits](CREDITS.md) pour les apports du mod allemand.

</details>

<details>
<summary><b>Sources anglaises officielles</b></summary>

Les modèles installés avec le jeu sont ici :

```text
<bibliothèque Steam>\steamapps\common\Caves of Qud\CoQ_Data\StreamingAssets\Base\ExampleLanguage
```

Exemples de correspondances :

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
tools/dev.sh check              # contrôles et tests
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
tools/
  dev.sh
  mod_payload.py
translations/
  glossary.json
  curated-overrides.json
  termes-a-valider.md
```

</details>

<details>
<summary><b>Correctif important (0.5.0) : noms procéduraux</b></summary>

Une passe précédente avait traduit mot à mot les fragments phonétiques de
`Naming.fr.xml` (`prefix`/`infix`/`postfix`), utilisés pour fabriquer les noms
propres procéduraux des créatures et des lieux : par exemple le fragment `wom`
était devenu la phrase « le nom de l'entreprise ». Ces fragments sont désormais
laissés intacts (comme le fait le mod allemand pour tout ce fichier), tandis que
les épithètes réelles (`value`) et les gabarits de lieux (`template`) ont été
retraduits proprement, sans article superflu et sans jeton de variable dupliqué
ou manquant. Les 16 résidus signalés par l'audit linguistique ont également été
corrigés, ainsi que les règles dynamiques des messages assemblés par le jeu
(certaines manquaient et quelques-unes contenaient encore des mots allemands
non traduits, ex. « Euch », « Ihr », hérités du modèle de référence).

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
