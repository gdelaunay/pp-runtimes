# OData : lectures et agrégats

Options de requête traduites en SQL. [Retour](database.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `OData/Filter.cs` | `$filter` → arbre (`Comparison`, `Call`, `And`, `Or`, `Not`, `Literal`) |
| `OData/Query.cs` | lecture d'une table, d'une ligne ou des lignes liées à une ligne, `$expand`, valeurs mises en forme, agrégats |

## Filtre

| Élément | Forme |
|---|---|
| comparaison | `<propriété> eq\|ne\|lt\|le\|gt\|ge <littéral>` |
| fonctions | `startswith`, `endswith`, `contains` (`<propriété>`, `'texte'`), sur une colonne texte |
| logique | `and`, `or`, `not`, parenthèses |
| littéraux | `'texte'` (apostrophe doublée), nombre, `true` / `false`, `null`, GUID, date `2026-11-01`, date et heure ISO (sans fuseau : UTC) |

Non analysés : les opérateurs lambda `any` / `all` (filtre sur une navigation N-N, que Dataverse accepte) : 400. Le client filtre depuis l'autre côté de la relation ([api](api.md#relations-n-n)).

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
- Pages : 5000 lignes au plus (`Prefer: odata.maxpagesize=<n>` pour moins) ; `@odata.nextLink` (`$skiptoken` : position) tant qu'il en reste, relatif à la racine du service.
- `$expand` : lookups (N-1) seulement, `<navigation>[($select=…)]` : ligne visée (ou `null`), table visée connue ; autre navigation (collection 1-N ou N-N) : 400 — les lignes liées se lisent par navigation.
- `Prefer: odata.include-annotations="OData.Community.Display.V1.FormattedValue"` (ou `*`) : `<propriété>@OData.Community.Display.V1.FormattedValue` pour un choix (libellé), un choix multiple (libellés séparés par `; `), un booléen (libellé), un lookup (nom principal de la ligne visée). Dates et nombres : non mis en forme.
- Lignes liées (`<set>(<id>)/<navigation>`) : 1-N, lignes dont le lookup vise la ligne ; N-N, lignes associées par la table d'intersection. Mêmes options.
- Ligne : `@odata.etag` (`W/"<versionnumber>"`), puis les colonnes ; vide : `null`.

## Agrégats

`$apply=[filter(<filtre>)/]aggregate(<élément>, …)`, élément :

- `$count as <alias>` : nombre de lignes ;
- `<propriété> with sum|average|min|max|countdistinct as <alias>` ; colonnes vides ignorées ; aucune valeur : `null`.

Plus de 50 000 lignes filtrées : refusé (`AggregateQueryRecordLimit exceeded`), comme Dataverse. Réponse : `{ "value": [ { <alias>: valeur, … } ] }`. `groupby` et les autres transformations : 400.
