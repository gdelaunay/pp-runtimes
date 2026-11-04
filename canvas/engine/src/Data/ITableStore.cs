// Source des lignes d'une table Dataverse, sous la sémantique du runtime (Execution/Runtime.Data : cache, clé, contraintes,
// lookups et relations). Lignes au format des données de test (Testing/TestData) : colonne (Column.Name) → string, double,
// bool, DateTime, Guid, liste de libellés pour un choix multiple ; choix en libellé, lookup en Guid de la ligne visée ;
// colonne absente : vide. Changements : null vide la colonne. Écriture refusée par la source (contrainte, droits…) :
// RejectedException, que le runtime rend en erreur de la formule (Errors) ; les autres exceptions sont des pannes.
namespace PpCanvas.Data;

sealed class RejectedException(string message) : Exception(message);

interface ITableStore
{
    // Toutes les lignes (sans délégation)
    IReadOnlyList<IReadOnlyDictionary<string, object>> Read();

    // Ligne ajoutée, telle que la source l'a enregistrée : clé primaire générée si elle est absente
    Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values);

    Task UpdateAsync(Guid key, IReadOnlyDictionary<string, object?> changes);

    Task DeleteAsync(Guid key);
}
