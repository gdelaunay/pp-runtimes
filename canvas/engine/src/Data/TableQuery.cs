// Requête déléguée à une source (Execution/Delegation) : condition sur les colonnes, valeurs au format de ITableStore (choix en
// libellé, lookup en Guid de la ligne visée, null : vide), au plus Top lignes.
namespace PpCanvas.Data;

sealed record TableQuery(Condition Where, int Top);

abstract record Condition;

enum Op { Eq, Ne, Lt, Le, Gt, Ge }

// Comparaison d'une colonne à une valeur ; Eq / Ne null : colonne vide ou non
sealed record Comparison(string Column, Op Op, object? Value) : Condition;

sealed record StartsWith(string Column, string Prefix) : Condition;

sealed record All(IReadOnlyList<Condition> Conditions) : Condition;

sealed record Any(IReadOnlyList<Condition> Conditions) : Condition;

sealed record Not(Condition Condition) : Condition;
