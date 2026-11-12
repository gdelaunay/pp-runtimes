// Source des lignes d'une table (Dataverse, connecteur tabulaire), sous la sémantique du runtime (Execution/Runtime.Data : cache,
// clé, contraintes, lookups et relations). Lignes au format des données de test (Testing/TestData) : colonne (Column.Name) →
// string, double, bool, DateTime, Guid, liste de libellés pour un choix multiple, dictionnaire des champs d'une colonne record, liste de dictionnaires d'une colonne table ;
// choix en libellé, lookup en Guid de la ligne visée ; colonne absente : vide. Clé : Guid (Dataverse), double (liste SharePoint), texte (tableau Excel). Changements : null vide la colonne. Écriture refusée par la source (contrainte, droits…) :
// RejectedException, que le runtime rend en erreur de la formule (Errors) ; les autres exceptions sont des pannes.
namespace PpCanvas.Data;

sealed class RejectedException(string message) : Exception(message);

// Valeur d'une colonne image gardée par la source (Dataverse) : la ligne a une image, dont les octets se téléchargent à part
// (ITableStore.ImageAsync). Version : change à chaque modification de l'image.
sealed record SourceImage(string Version);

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

    // Octets de l'image d'une ligne (colonne lue en SourceImage) : miniature, ou format réel (full) ; null : pas d'image
    Task<byte[]?> ImageAsync(object key, string column, bool full);

    // ---- Relations N-N ----
    // navigation : propriété de navigation de CETTE table (Column.Name d'une colonne « ManyToMany »). Clés : Guid (Dataverse).

    // Clés des lignes de l'autre table associées à cette ligne (lecture par navigation, ou suivi des associations en mémoire).
    // Le runtime n'en retient que celles présentes dans le cache de la table liée, comme pour une relation 1-N.
    IReadOnlyCollection<object> RelatedKeys(string navigation, object key);

    // Associer deux lignes. Déjà associée : RejectedException (comme Dataverse : 412 « Cannot insert duplicate key. »).
    Task RelateAsync(string navigation, object key, object relatedKey);

    // Dissocier deux lignes. Non associée : sans effet (comme Dataverse).
    Task UnrelateAsync(string navigation, object key, object relatedKey);
}
