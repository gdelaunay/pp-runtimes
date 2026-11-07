# Stockage

Base SQLite et conversions de valeurs. [Retour](database.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Storage/Database.cs` | connexion, métadonnées, tables, transactions, accès exclusif |
| `Storage/Values.cs` | JSON ↔ stockage, littéral de `$filter` → stockage, vérifications |

## Base

- Fichier SQLite (`--db`, créé s'il n'existe pas) ou `:memory:`.
- `_dataworld_tables (logical_name, metadata)` : `EntityMetadata` de chaque table, JSON tel que reçu (fusionné entre apps). Le schéma est relu au démarrage.
- Une table SQLite par table Dataverse : nom logique, une colonne par colonne stockée, clé primaire en `PRIMARY KEY`.
- Une table d'intersection par relation N-N entre deux tables connues : nom et colonnes de Dataverse (`IntersectEntityName`, GUID de chaque côté), clé primaire sur le couple.
- Une requête HTTP à la fois (`Locked`) ; transactions par `BEGIN` / `COMMIT` (suppression en cascade, données initiales, import).

## Valeurs

| `Kind` | SQLite | JSON |
|---|---|---|
| `Text` | `TEXT` | texte |
| `Integer` | `INTEGER` | entier |
| `Decimal` | `REAL` | nombre, arrondi à `Precision` à l'écriture |
| `Boolean` | `INTEGER` 0 / 1 | `true` / `false` |
| `Date` | `TEXT` `yyyy-MM-dd` | `"2026-11-01"` |
| `DateTime` | `TEXT` UTC `yyyy-MM-ddTHH:mm:ssZ` | idem ; écrit avec ou sans fuseau (sans : UTC) |
| `Guid`, `Lookup` | `BLOB` (16 octets) | GUID en texte |
| `Choice` | `INTEGER` | valeur de l'option |
| `Choices` | `TEXT` valeurs triées, séparées par des virgules | `"144950000,144950001"` |

Vérifié à l'écriture, avec le message de Dataverse : type (`Cannot convert the literal…`), longueur maximale (`…exceeded the maximum allowed length…`), bornes et options (`…is outside the valid range…`).

## Comparaisons

Comme Dataverse (relevé en direct par les tests du runtime) :

- **textes sans casse ni accents** : collation `DATAVERSE` et fonctions `dv_startswith`, `dv_endswith`, `dv_contains` (`CompareInfo` invariant, `IgnoreCase | IgnoreNonSpace`), enregistrées à l'ouverture et appliquées dans les requêtes, pas dans la DDL : le fichier reste lisible par tout outil SQLite ;
- **colonne vide** : différente de toute valeur, ni inférieure ni supérieure (voir [odata](odata.md#filtre)) ; triée avant les valeurs, après en ordre décroissant (ordre natif de SQLite).
