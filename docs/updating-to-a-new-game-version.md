# Recaler les tables françaises sur un nouvel export

La fusion compare deux exports anglais et les XML français. Elle déplace les
traductions existantes et prépare des listes de travail. Les exports anglais viennent du
dépôt [gnarf/caves-of-qud-example-language](https://github.com/gnarf/caves-of-qud-example-language),
tenu par Corey Frang, qui développe l’interface du jeu : une étiquette par version.

Utilisez Bash, Git,
CPython 3.11+ et `rsync`, depuis la racine d’une copie de travail propre.

## 1. Choisir les révisions

`old` est le SHA de l’export anglais qui correspond aux tables françaises de
départ. Vérifiez la valeur de `tools/export-revision`. Pour `new`, copiez les
40 caractères du SHA de la version cible dans [l’historique des exports](https://github.com/gnarf/caves-of-qud-example-language/tags).
Exécutez les blocs dans le même terminal. Les exports restent dans le cache.

```bash
old=$(<tools/export-revision)
read -rp 'SHA du nouvel export : ' new
rules=()
tools/dev.sh export "$old"
tools/dev.sh export "$new"
out=$(mktemp -d .translation-cache/merge.XXXXXX)
merge() {
  python3 tools/merge3.py --old ".translation-cache/$old/ExampleLanguage" \
    --new ".translation-cache/$new/ExampleLanguage" "${rules[@]}" "$@"
}
```

## 2. Examiner le rapport avant d’écrire

```bash
merge --fr languages/lang-fr --out "$out/dry"
less "$out/dry/merge-report.json"
```

- `rekeyed` : seuls les espaces ou guillemets diffèrent. L’ID doit correspondre
  exactement à l’anglais, espaces compris.
- `review` et `token-change` : relire les changements de sens. Les ID sont
  appariés **dans le même contexte**, par similarité réciproque (minimum 0,80,
  marge 0,05). `ambiguous` conserve la clé française en attendant une décision.
- `moved` : le même ID anglais passe d’un contexte à un autre. Le transfert
  exige une seule origine et une seule destination disponible.
- `deleted` : vérifier les suppressions. `tools/table_xml.py` décrit les clés
  des tables. Une suppression structurelle exige une clé non vide et unique
  pour l’élément et chacun de ses ancêtres sous la racine du document.
- `blocked` : consulter `details.blocked`. Une modification de tokens dans un
  paragraphe mêlant texte et balises nécessite une intervention manuelle sur
  une copie des tables. Relancer ensuite la fusion avec cette copie dans `--fr`.
  Le programme écrit le rapport et suspend la génération des XML en cas de blocage.

### Définir les reports de tokens

Pour remplacer un fragment français par des tokens, créez un fichier JSON.
Chaque clé désigne un contexte. `old` cible l’ID anglais exact et `replace`
associe chaque fragment français à sa nouvelle forme :

```json
{
  "Calendar": [
    {"old": "The first day of the month", "replace": {"premier": "=day="}}
  ]
}
```

Pour une règle commune au contexte, utilisez directement un objet de
remplacements, par exemple `{"Calendar": {"premier": "=day="}}`. La règle
s’applique si tous les fragments figurent dans la valeur. Les autres chaînes
utilisent l’appariement automatique. Définissez `rules=(--rules chemin/vers/regles.json)`
et relancez la commande de l’étape 2. Vérifiez que les tokens obtenus
correspondent à ceux du nouvel ID.

## 3. Vérifier la stabilité et appliquer

```bash
merge --fr languages/lang-fr --out "$out/stage" --write
cmp "$out/dry/merge-report.json" "$out/stage/merge-report.json"
merge --fr "$out/stage" --out "$out/repeat" --write
rsync -rcni "$out/stage/"*.fr.xml "$out/repeat/"
rsync -rcni "$out/stage/"*.fr.xml languages/lang-fr/
```

`cmp` et le premier `rsync` doivent être silencieux, et le second passage doit
indiquer `XML edits: 0`. Les relectures de champs structurels restent signalées
tant que l’on compare les mêmes deux exports. Le dernier `rsync` prévisualise
les fichiers à modifier. Si les tables sont déjà à jour, arrêtez-vous ici :
les listes de la première fusion contiennent l’historique des anciens ID.

```bash
rsync -rc "$out/stage/"*.fr.xml languages/lang-fr/
git diff --stat
git diff --check
```

Inscrivez le nouveau SHA dans `tools/export-revision`. Lancez `tools/dev.sh check`.
Exigez `T1 = 0`, examinez les autres écarts et retirez les constats réellement
résolus de `tools/check-baseline.jsonl`.

## 4. Conserver les listes de travail

Intégrez les lignes de `$out/stage/todo/` dans `translations/todo/` après
comparaison avec le travail en cours. Chaque ligne est un objet JSON. Gardez
les relectures non traitées des versions précédentes et dédoublonnez par
`context` + `new` ou par `key` pour les champs structurels.

| Fichier | Utilisation |
|---|---|
| `review.jsonl` | Ancien et nouvel anglais à comparer avec la traduction, balises comprises. |
| `moved.jsonl` | Changements de contexte avec la valeur française transférée. |
| `deleted.jsonl` | Archive des chaînes retirées : fichier, contexte, ID et valeur française. |
| `tokens.jsonl` | Journal des reports appliqués, avec tokens avant et après. |
| `new-strings.jsonl` | Paires contexte + ID sans correspondance exacte. `previous` propose d’anciennes traductions du même ID dans d’autres contextes. |
| `new-fields.jsonl` | Nouveaux champs des autres tables. `▶` est le repère de l’export, à retirer lors de la traduction. |
| `ambiguous.jsonl` | Clés conservées avec leurs candidats, à départager manuellement. |
| `ambiguous-fields.jsonl` | Champs structurels à vérifier dans les deux exports et la table française. |
| `fr-only.jsonl` | Entrées françaises absentes des deux exports, conservées séparément. |
| `missing-table.jsonl` | Tables complètes à créer. |

## 5. Contrôle en jeu

Choisissez une chaîne de `moved.jsonl` ou `review.jsonl` et repérez l’écran
ou le dialogue correspondant. Jeu fermé, lancez `tools/dev.sh debug on`,
`tools/dev.sh install`, puis `tools/dev.sh run`. Vérifiez le texte affiché,
les avertissements de chargement avec `tools/dev.sh log` et les chaînes
manquantes avec `tools/dev.sh misses`.

In French, `tools/dev.sh log` must show one `[QudFR] Route patch summary` line
per patch class (`grep -c "\[HarmonyPatch\]" languages/lang-fr/CODE/*.cs`), with no
failures. Check `Route patch failed` for renamed or removed game methods.
Play a fight, then run `tools/dev.sh routes`. Remove rules and test cases for
sentences now coming from tables (see [route rules](route-rules.md)). Check
English too, using the [release checklist](releasing.md). Update the inventory
in `tools/mod_payload.py` whenever you add or retire tables.
