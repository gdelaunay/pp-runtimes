# OData : lectures et agrégats

Options de requête traduites en SQL. [Retour](database.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `OData/Filter.cs` | `$filter` → arbre (`Comparison`, `Call`, `And`, `Or`, `Not`, `Literal`) |
| `OData/Query.cs` | lecture d'une table ou d'une ligne, agrégats |

## Filtre

| Élément | Forme |
|---|---|
| comparaison | `<propriété> eq\|ne\|lt\|le\|gt\|ge <littéral>` |
| fonctions | `startswith`, `endswith`, `contains` (`<propriété>`, `'texte'`), sur une colonne texte |
| logique | `and`, `or`, `not`, parenthèses |
| littéraux | `'texte'` (apostrophe doublée), nombre, `true` / `false`, `null`, GUID, date `2026-11-01`, date et heure ISO (sans fuseau : UTC) |

Propriété : nom de la Web API (`_x_value` pour un lookup) ; inconnue : 400. Littéral converti d'après le type de la colonne (date comparée à une date et heure : minuit UTC) ; type incompatible : 400.

Colonne vide :

| Filtre | Ligne à colonne vide |
|---|---|
| `eq <valeur>`, `lt`, `le`, `gt`, `ge` | écartée |
| `ne <valeur>` | gardée |
| `eq null` / `ne null` | gardée / écartée |
| `not (…)` | inverse exact (logique à deux valeurs) |

SQL : `coalesce(col <op> $p, 0)` (`1` pour `ne`), collation `DATAVERSE` sur un texte.

## Lecture

- `$select` : colonnes demandées, clé primaire toujours renvoyée ; sans `$select` : toutes.
- `$orderby` : `col [asc|desc]`, plusieurs séparées par des virgules ; textes par la collation `DATAVERSE` ; puis clé primaire (ordre stable entre les pages).
- `$top` : nombre de lignes, sans page suivante.
- Pages : 5000 lignes au plus (`Prefer: odata.maxpagesize=<n>` pour moins) ; `@odata.nextLink` (`$skiptoken` : position) tant qu'il en reste.
- Ligne : `@odata.etag` (`W/"<versionnumber>"`), puis les colonnes ; vide : `null`.

## Agrégats

`$apply=[filter(<filtre>)/]aggregate(<élément>, …)`, élément :

- `$count as <alias>` : nombre de lignes ;
- `<propriété> with sum|average|min|max|countdistinct as <alias>` ; colonnes vides ignorées ; aucune valeur : `null`.

Plus de 50 000 lignes filtrées : refusé (`AggregateQueryRecordLimit exceeded`), comme Dataverse. Réponse : `{ "value": [ { <alias>: valeur, … } ] }`. `groupby` et les autres transformations : 400.
