# Délégation

Exécute filtres, tris, recherches, comptages et agrégats dans la source (toutes ses lignes) au lieu des 500 lignes en cache, comme Power Apps. Partie de `Runtime` (`partial`) : `Execution/Runtime.Delegation.cs`. [Retour](../engine.md)

## Principe

Transformation de l'IR de Power Fx (`IRTransform` « délégation », enregistrée dans `RecalcEngine.IRTransformList`) : un appel délégable devient `__Query(T, valeurs…)` (lignes) ou `__Aggregate(T, valeurs…)` (nombre). Ce qui ne se traduit pas reste évalué par le moteur sur les lignes en cache (`ITableStore.MaxRows` = 500).

- Les appels se composent de l'intérieur vers l'extérieur : `FirstN(Sort(Filter(T, …), …), n)` = une requête.
- Rien ne se compose après un nombre de lignes fixé (`FirstN`, `LookUp`, `First`).
- Les sous-expressions indépendantes de la ligne (valeurs) restent évaluées par le moteur, lues par position à l'exécution.

## Éléments

| Élément | Rôle |
|---|---|
| `Delegation` | `IRTransform` : `Rewriter` sur tout l'IR |
| `Rewriter.Visit(CallNode)` | reconnaît l'appel et l'ajoute au plan |
| `Plan` | table, source, valeurs, convertisseurs, fabrique de `TableQuery`, `Limited` (nombre fixé), `Filtered` |
| `Builder` | compose une étape : `Where`, `Search`, `Sort`, `SortByColumns`, `Top`, `Aggregable` |
| `ScopeUse` | la sous-expression lit-elle la ligne de la portée ? |
| `QueryFunction` | `__Query` / `__Aggregate` : exécute le plan sur le `SourceTable` ([tables](tables.md)) |

`PlanOf` : table avec clé primaire (`runtime.Source(nom)`), ou requête déléguée déjà construite.

## Appels délégués

| Appel | Source |
|---|---|
| `Filter`, `Search`, `Sort`, `SortByColumns`, `FirstN` | Dataverse et connecteur tabulaire |
| `LookUp`, `First` | idem (requête à une ligne) |
| `CountRows`, `CountIf` | Dataverse seulement (jamais sur un connecteur tabulaire : `IsBlank`, `CountRows`, `CountIf` évalués sur le cache) |
| `Sum`, `Average`, `Min`, `Max` d'une colonne nombre | idem, si le nombre de lignes n'est pas fixé et que la source sait agréger |

## Conditions traduisibles (`Where`)

Comparaison d'une colonne (texte, nombre, booléen, date, choix, guid, clé d'un lookup `Projet.'Projet pp'`) à une valeur indépendante de la ligne, `IsBlank` (Dataverse), comparaison à `Blank()` (connecteur tabulaire : `eq null`), `StartsWith`, `in` (texte contenu, liste de valeurs), `And`, `Or`, `Not`. Tri : colonne texte, nombre, booléen, date, guid.

`Allows(fonction, colonne?)` : Dataverse accepte tout ce que les types permettent ; une source tabulaire seulement ce que Studio a enregistré (`Tabular.Functions` pour la source, `Tabular.Filters` par colonne, `Tabular.Sortable`). Plusieurs conditions : `Combinable` (si la source a `and` ; Excel : une seule condition par requête).

## Requête

`TableQuery(Where, OrderBy, Top)` ([stores](stores.md)) : `Where` est un arbre de `Condition` (`Comparison`, `StartsWith`, `Contains`, `All`, `Any`, `Not`). `Top` nul : `MaxRows` pour une lecture, toutes les lignes pour un comptage. `Any` vide : aucune ligne.

## Limites techniques

- Agrégat d'un calcul (`Sum(T, Prix * Quantité)`), d'une date ; `ShowColumns` / `AddColumns` sur une requête déléguée ; tri sur un choix ou un lookup ; `in` sur un choix multiple : évalués sur le cache.
- Comptage et agrégats Dataverse : 50 000 lignes au plus (`MaxAggregateRows`), erreur `Sync` au-delà.

## Étendre

- Fonction déléguée : `case` dans `Rewriter.Visit`, méthode dans `Builder` si elle compose la requête.
- Condition ou opérateur : `Builder` (traduction), `Condition` si nouveau nœud, et les trois traductions dans les [stores](stores.md) (`MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter`).
