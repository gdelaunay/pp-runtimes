// Source des lignes d'une table Dataverse, sous la sémantique du runtime (Execution/Runtime.Data : cache, clé, contraintes,
// lookups et relations). Lignes au format des données de test (Testing/TestData) : colonne (Column.Name) → string, double,
// bool, DateTime, Guid, liste de libellés pour un choix multiple ; choix en libellé, lookup en Guid de la ligne visée ;
// colonne absente : vide. Changements : null vide la colonne. Écriture refusée par la source (contrainte, droits…) :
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

    // Nombre de lignes de la requête (tri ignoré)
    Task<int> CountAsync(TableQuery query);

    // Ligne ajoutée, telle que la source l'a enregistrée : clé primaire générée si elle est absente
    Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values);

    Task UpdateAsync(Guid key, IReadOnlyDictionary<string, object?> changes);

    Task DeleteAsync(Guid key);
}
