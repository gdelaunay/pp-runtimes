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

// Page de lignes d'une requête ; Next : jeton de la page suivante, null après la dernière
sealed record Page(IReadOnlyList<IReadOnlyDictionary<string, object>> Rows, string? Next);

interface ITableStore
{
    // Lecture non déléguée : les `limit` premières lignes (limite de lignes de données de l'app, AppData.RowLimit)
    IReadOnlyList<IReadOnlyDictionary<string, object>> Read(int limit);

    // Lignes de la requête, comme les sélectionnerait et les trierait la source, par pages de `size` lignes au plus : la
    // première (next null), puis la suivante d'après le jeton de la précédente. Nombre de lignes fixé (Top) : toutes d'une page
    Task<Page> QueryAsync(TableQuery query, int size, string? next = null);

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
    // Lecture non déléguée : `limit` clés au plus.
    IReadOnlyCollection<object> RelatedKeys(string navigation, object key, int limit);

    // Associer deux lignes. Déjà associée : sans effet (comme au player).
    Task RelateAsync(string navigation, object key, object relatedKey);

    // Dissocier deux lignes. Non associée : sans effet.
    Task UnrelateAsync(string navigation, object key, object relatedKey);

    // ---- Pièces jointes (colonne {Attachments}) ----

    // Pièces jointes d'une ligne, dans l'ordre de la source
    IReadOnlyList<SourceAttachment> Attachments(object key);

    // Joindre un fichier à une ligne
    Task AttachAsync(object key, string name, string contentType, byte[] content);

    // Retirer une pièce jointe d'une ligne (Id de SourceAttachment)
    Task DetachAsync(object key, string id);
}

// Pièce jointe d'une ligne : identifiant dans la source, nom du fichier, adresse de son contenu dans la source ; Reference :
// adresse de son contenu par le connecteur (liste SharePoint : …/attachments/<Id>/$value)
sealed record SourceAttachment(string Id, string Name, string AbsoluteUri, string? Reference = null);
