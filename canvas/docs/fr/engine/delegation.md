# Délégation

Exécute filtres, tris, recherches, comptages et agrégats dans la source (toutes ses lignes) au lieu des lignes en cache, comme Power Apps. Partie de `Runtime` (`partial`) : `Execution/Runtime.Delegation.cs`. [Retour](../engine.md)

## Principe

Transformation de l'IR de Power Fx (`IRTransform` « délégation », enregistrée dans `RecalcEngine.IRTransformList`) : un appel délégable devient `__Query(T, valeurs…)` (lignes) ou `__Aggregate(T, valeurs…)` (nombre). Ce qui ne se traduit pas reste évalué par le moteur sur les lignes en cache (la limite de lignes de données de l'app au plus, `AppData.RowLimit`).

- Les appels se composent de l'intérieur vers l'extérieur : `FirstN(Sort(Filter(T, …), …), n)` = une requête.
- Rien ne se compose après un nombre de lignes fixé (`FirstN`, `LookUp`, `First`).
- Les sous-expressions indépendantes de la ligne (valeurs) restent évaluées par le moteur, lues par position à l'exécution.

## Dans le runtime, pas dans un paquet

Les tables Dataverse et les connecteurs sont lus et appelés par le runtime lui-même, sans les paquets Power Fx prévus pour : `Microsoft.PowerFx.Dataverse` (dernière version 1.3.2, mai 2025) est construit contre Power Fx 1.3.1 et ne se charge pas avec 1.8.1 (`DataverseDelegationParameters` : `TypeLoadException`), dépend des internes du moteur et passe par le SDK, pas par la Web API ; `Microsoft.PowerFx.Connectors` part de la description OpenAPI d'un connecteur, alors que l'app ne porte que sa WADL (celle de Studio). Power Fx 1.8.1 fournit l'abstraction de délégation (`IDelegatableTableValue`, `DelegationParameters`), pas la réécriture des formules en requêtes : elle est écrite dans `Runtime.Delegation`, et sert aussi aux autres sources.

## Éléments

| Élément | Rôle |
|---|---|
| `Delegation` | `IRTransform` : `Rewriter` sur tout l'IR |
| `Rewriter.Visit(CallNode)` | reconnaît l'appel et l'ajoute au plan |
| `Plan` | table, source, valeurs, convertisseurs, fabrique de `TableQuery`, `Limited` (nombre fixé), `Filtered` |
| `Builder` | compose une étape : `Where`, `Search`, `Sort`, `SortByColumns`, `Top`, `Aggregable` |
| `ScopeUse` | la sous-expression lit-elle la ligne de la portée ? |
| `QueryFunction` | `__Query` / `__Aggregate` : exécute le plan sur le `SourceTable` ([tables](tables.md)) |
| `QueryTable` | lignes de `__Query`, lues dans la source par pages de 100 à la demande : `LoadAsync(n)` pour une galerie (sans plafond), `Rows` pour toute autre lecture (jusqu'à la limite de lignes de l'app ; nombre de lignes fixé : toutes) ; première page lue à l'appel, un refus de la source fait l'erreur de la formule |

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

`TableQuery(Where, OrderBy, Top)` ([stores](stores.md)) : `Where` est un arbre de `Condition` (`Comparison`, `StartsWith`, `Contains`, `All`, `Any`, `Not`). `Top` nul : toutes les lignes. `Any` vide : aucune ligne.

## Limites techniques

Ce que `Builder` ne traduit pas reste évalué sur le cache ; la liste des formes non déléguées est dans [support](../support.md#délégation). Deux contraintes viennent des sources :

- Colonne N-N : jamais dans une condition, Studio refuse de la lire dans la portée de ligne d'une fonction de table, le runtime aussi ([support](../support.md#tables)) ; rien à déléguer.
- Comptage et agrégats Dataverse : 50 000 lignes au plus (`MaxAggregateRows`), erreur `Sync` au-delà ; sauf le comptage d'une table entière, lu par `RetrieveTotalRecordCount` (décompte en cache, sans plafond).

## Étendre

- Fonction déléguée : `case` dans `Rewriter.Visit`, méthode dans `Builder` si elle compose la requête.
- Condition ou opérateur : `Builder` (traduction), `Condition` si nouveau nœud, et les trois traductions dans les [stores](stores.md) (`MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter`).
