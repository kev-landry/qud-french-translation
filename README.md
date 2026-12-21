<div align="center">

# Caves of Qud — Traduction française

**Mod communautaire qui traduit intégralement Caves of Qud en français**
pour la branche expérimentale `lang-experimental` du jeu.

[![Version](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FYiffyC%2FCoQ-fr%2Fmain%2Fmanifest.json&query=%24.version&label=version&color=2ea043)](CHANGELOG.md)
[![Validation](https://github.com/YiffyC/CoQ-fr/actions/workflows/validation.yml/badge.svg)](https://github.com/YiffyC/CoQ-fr/actions/workflows/validation.yml)
[![Signalements ouverts](https://img.shields.io/github/issues/YiffyC/CoQ-fr?label=signalements%20ouverts&color=1D76DB)](https://github.com/YiffyC/CoQ-fr/issues)
[![Branche du jeu](https://img.shields.io/badge/branche-lang--experimental-orange)](#-installation)

[![S'abonner sur le Steam Workshop](https://img.shields.io/badge/S%27abonner_sur_le_Steam_Workshop-171A21?style=for-the-badge&logo=steam&logoColor=white)](https://steamcommunity.com/sharedfiles/filedetails/?id=3773288151)

</div>

---

## 🙋 Vous avez repéré une erreur ?

La traduction est complète, mais le jeu est immense : des tournures maladroites
subsistent forcément, surtout dans les livres, les dialogues et les textes
procéduraux. **Chaque signalement compte !**

<div align="center">

[![Signaler une erreur de traduction](https://img.shields.io/badge/Signaler_une_erreur_de_traduction-1D76DB?style=for-the-badge&logo=googletranslate&logoColor=white)](https://github.com/YiffyC/CoQ-fr/issues/new?template=erreur-traduction.yml)
[![Signaler un bug du mod](https://img.shields.io/badge/Signaler_un_bug_du_mod-D73A4A?style=for-the-badge&logo=github&logoColor=white)](https://github.com/YiffyC/CoQ-fr/issues/new?template=bug.yml)
[![Corriger moi-même](https://img.shields.io/badge/Corriger_moi--m%C3%AAme-2EA043?style=for-the-badge&logo=git&logoColor=white)](CONTRIBUTING.md)

</div>

| Je veux… | Comment faire |
|---|---|
| **Signaler une faute ou un contresens** | Bouton bleu ci-dessus : un petit formulaire à remplir (texte actuel, proposition, capture d'écran en glisser-déposer). |
| **Signaler un bug** (texte cassé, `=subject.the=` affiché, plantage…) | Bouton rouge ci-dessus. |
| **Corriger directement** | Ouvrez le fichier dans [`languages/lang-fr/`](languages/lang-fr), cliquez sur ✏️, modifiez, puis *Propose changes*. Pas besoin d'installer git, juste un compte GitHub gratuit. Le guide complet est dans [CONTRIBUTING.md](CONTRIBUTING.md). |
| **Voir ce qui est déjà signalé** | [Liste des signalements](https://github.com/YiffyC/CoQ-fr/issues), pour éviter les doublons. |

> [!TIP]
> Avant de signaler, un coup d'œil à la [liste des signalements ouverts](https://github.com/YiffyC/CoQ-fr/issues)
> évite les doublons. Vous pouvez aussi simplement ajouter un 👍 sur un signalement existant.

---

## ✨ Ce qui est traduit

| | |
|---|---|
| 📚 **Tables de langue officielles** | Les 40 tables XML du jeu, soit ~25 500 textes : objets, créatures, compétences, mutations, quêtes, interface, options… |
| 💬 **Dialogues** | Plus de 4 500 répliques, retravaillées pour sonner naturel en français |
| 📜 **Chroniques procédurales** | Les 5 770 fragments de l'histoire des sultans (`HistorySpice`) |
| ⚔️ **Messages générés par le code** | Combat, réputation, rituel de l'eau… interceptés et traduits par ~180 règles dynamiques |
| 🔤 **Grammaire** | Genres, articles et accords dynamiques gérés autant que possible |
| 📖 **Terminologie** | Un [glossaire](translations/glossary.json) commun pour les termes propres à Qud |

---

## 📦 Installation

> [!WARNING]
> La branche `lang-experimental` est expérimentale : **sauvegardez vos parties avant
> d'y basculer**. Une partie commencée dans une autre langue peut rester partiellement traduite.

1. Dans Steam, clic droit sur Caves of Qud → **Propriétés** → **Bêtas** → choisir **`lang-experimental`**.
2. **[Abonnez-vous au mod sur le Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3773288151)** :
   Steam le télécharge et le met à jour automatiquement.
3. Dans le jeu, activez les mods et **autorisez les mods de script** dans les options de modding,
   puis activez **Caves of Qud – Traduction française** dans le menu des mods.
4. En bas à gauche du menu principal, dans **Languages**, choisissez **Français**.
5. Redémarrez le jeu quand il le demande.

**Ou, sans Steam Workshop : installer la toute dernière version depuis GitHub**
(elle inclut les corrections pas encore publiées sur le Workshop) :

1. Cliquez sur le bouton vert **Code** → **Download ZIP** en haut de cette page.
2. Copiez `manifest.json` et le dossier `languages` dans :
   ```text
   %USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Mods\CoQ-fr
   ```

---

## 🤝 Comment les contributions sont intégrées

```
Votre proposition ──► vérification automatique ✅ ──► relecture ──► intégrée au dépôt ──► prochaine mise à jour du mod
```

Chaque proposition est contrôlée automatiquement (fichiers valides, aucune variable
du jeu supprimée), puis relue avant d'être intégrée. Rien n'est accepté sans relecture.

<details>
<summary><b>Règles de traduction essentielles</b></summary>

- ne pas modifier les clés techniques comme `ID`, `Name`, `Context` ou `Load="Merge"` ;
- traduire uniquement les contenus et attributs visibles ;
- conserver exactement les jetons tels que `=currentLanguage=`,
  `=commandKey:CmdUse=`, `{{W|...}}`, `[[...]]` et les entités XML ;
- conserver `Lang="fr"` et `Encoding="utf-8"` à la racine des tables ;
- ne pas traduire les syllabes `prefix`, `infix` et `postfix` de `Naming`, qui servent
  à fabriquer les noms propres procéduraux ;
- le joueur est vouvoyé ;
- respecter la terminologie de [`translations/glossary.json`](translations/glossary.json).

Détails et exemples dans [CONTRIBUTING.md](CONTRIBUTING.md).

</details>

---

## 🛠️ Informations techniques

<details>
<summary><b>Méthode de traduction et rapports</b></summary>

La traduction combine une première passe automatique locale, une relecture locale
contextuelle, un glossaire terminologique et des corrections françaises écrites à
la main pour les règles les plus sensibles : manuel, caractéristiques, compétences,
mutations, pouvoirs et quêtes principales.

- [`TRANSLATION_STATUS.md`](TRANSLATION_STATUS.md) : état de la couverture
- [`TRANSLATION_AUDIT.md`](TRANSLATION_AUDIT.md) : audit linguistique
- [`TERMINOLOGY_AUDIT.md`](TERMINOLOGY_AUDIT.md) : contrôle d'uniformité du glossaire
- [`translations/termes-a-valider.md`](translations/termes-a-valider.md) : termes encore en discussion

Le mod allemand a uniquement servi de référence technique pour identifier les
messages produits à l'exécution. Le texte anglais officiel reste la source de la
traduction française.

</details>

<details>
<summary><b>Sources anglaises officielles</b></summary>

Les modèles installés avec le jeu sont ici :

```text
<bibliothèque Steam>\steamapps\common\Caves of Qud\CoQ_Data\StreamingAssets\Base\ExampleLanguage
```

Chaque fichier `.example.xml` possède une table française correspondante :

```text
Options.example.xml  -> languages/lang-fr/Options.fr.xml
Strings.example.xml  -> languages/lang-fr/Strings.fr.xml
Items.example.xml    -> languages/lang-fr/Items.fr.xml
```

</details>

<details>
<summary><b>Installer et valider depuis une copie locale (PowerShell)</b></summary>

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\Validate-Mod.ps1
powershell -ExecutionPolicy Bypass -File .\tools\Install-Mod.ps1
```

Le second script installe une copie dans
`%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Mods\CoQ-fr`.

Journaux utiles en cas d'erreur :

```text
%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Player.log
%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\build_log.txt
```

</details>

<details>
<summary><b>Structure du projet</b></summary>

```text
manifest.json
languages/
  languages.xml
  lang-fr/
    CODE/            code compilé par le jeu : grammaire française, règles de route
    GRAMMAR/         données de grammaire (genres, pluriels, verbes, parties du corps)
    ROUTES/          règles des phrases assemblées par le code du jeu
    HistorySpice.jsonc
    Strings.fr.xml
    Strings.Conversations.fr.xml
    …
tools/
  Install-Mod.ps1
  Validate-Mod.ps1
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
