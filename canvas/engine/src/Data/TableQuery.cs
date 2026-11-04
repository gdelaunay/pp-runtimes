// Requête déléguée à une source (Execution/Runtime.Delegation) : condition sur les colonnes (null : toutes les lignes), valeurs
// au format de ITableStore (choix en libellé, lookup en Guid de la ligne visée, null : vide), tri (premier critère d'abord),
// nombre de lignes (null : ITableStore.MaxRows pour une lecture, toutes pour un comptage).
namespace PpCanvas.Data;

sealed record TableQuery(Condition? Where, IReadOnlyList<Order> OrderBy, int? Top);

sealed record Order(string Column, bool Descending);

enum Aggregate { Count, Sum, Average, Min, Max }

abstract record Condition;

enum Op { Eq, Ne, Lt, Le, Gt, Ge }

// Comparaison d'une colonne à une valeur ; Eq / Ne null : colonne vide ou non
sealed record Comparison(string Column, Op Op, object? Value) : Condition;

sealed record StartsWith(string Column, string Prefix) : Condition;

sealed record Contains(string Column, string Text) : Condition;

sealed record All(IReadOnlyList<Condition> Conditions) : Condition;

// Aucune condition : aucune ligne
sealed record Any(IReadOnlyList<Condition> Conditions) : Condition;

sealed record Not(Condition Condition) : Condition;
