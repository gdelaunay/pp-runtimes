// Source des lignes d'une table (Dataverse, connecteur tabulaire), sous la sémantique du runtime (Execution/Runtime.Data : cache,
// clé, contraintes, lookups et relations). Lignes au format des données de test (Testing/TestData) : colonne (Column.Name) →
// string, double, bool, DateTime, Guid, liste de libellés pour un choix multiple, dictionnaire des champs d'une colonne record, liste de dictionnaires d'une colonne table ;
// choix en libellé, lookup en Guid de la ligne visée ; colonne absente : vide. Clé : Guid (Dataverse) ou double (SharePoint). Changements : null vide la colonne. Écriture refusée par la source (contrainte, droits…) :
// RejectedException, que le runtime rend en erreur de la formule (Errors) ; les autres exceptions sont des pannes.
namespace PpCanvas.Data;

sealed class RejectedException(string message) : Exception(message);

interface ITableStore
{
    // Plafond de lignes d'une lecture non déléguée : celui de Power Apps par défaut (paramètre de l'app, 2000 au maximum)
    const int MaxRows = 500;

    // Lecture non déléguée : les MaxRows premières lignes
    IReadOnlyList<IReadOnlyDictionary<string, object>> Read();

    // Lignes de la requête, comme les sélectionnerait et les trierait Dataverse
    Task<IReadOnlyList<IReadOnlyDictionary<string, object>>> QueryAsync(TableQuery query);

    // Plafond de lignes d'un agrégat : au-delà, Dataverse refuse la requête
    const int MaxAggregateRows = 50000;

    // Agrégat des lignes de la requête (tri ignoré) : nombre de lignes, ou somme, moyenne, minimum, maximum des valeurs d'une
    // colonne nombre (colonne vide ignorée) ; comme Dataverse et Studio (vérifié dans Power Apps) : aucune valeur, 0 ; moyenne
    // d'une colonne entière tronquée
    Task<double> AggregateAsync(TableQuery query, Aggregate aggregate, string? column);

    // Ligne ajoutée, telle que la source l'a enregistrée : clé primaire générée si elle est absente
    Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values);

    // Ligne modifiée, créée avec sa clé si elle est absente (upsert, comme Dataverse)
    Task UpdateAsync(object key, IReadOnlyDictionary<string, object?> changes);

    // false : la ligne est absente de la source (le runtime en fait son message d'erreur)
    Task<bool> DeleteAsync(object key);
}
