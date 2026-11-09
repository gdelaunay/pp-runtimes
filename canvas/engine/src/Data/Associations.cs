// Suivi des associations N-N d'une exécution en mémoire : une paire (clé table 1, clé table 2) par rapport d'intersection.
// Partagée par toutes les tables MemoryStore d'une app (les deux côtés du même rapport voient le même état), peuplée des
// données de test (Testing/TestData) puis des Relate / Unrelate. Sémantique alignée sur Dataverse (Relate d'une association
// déjà présente : RejectedException ; Unrelate d'une association absente : sans effet).
using PpCanvas.Model;

namespace PpCanvas.Data;

// Association N-N issue des données de test (Testing/TestData) : table d'intersection et paire canonique (clé Entity1, clé Entity2).
// Reprise dans l'exécution pour peupler le suivi des associations en mémoire (Runtime).
sealed record SeedAssociation(string Intersect, Guid One, Guid Two);

sealed class Associations
{
    // Paires par table d'intersection (clé canonique d'un rapport N-N, identique des deux côtés)
    readonly Dictionary<string, HashSet<(Guid One, Guid Two)>> _byIntersect = new(StringComparer.Ordinal);

    public void Seed(string intersect, Guid one, Guid two) => Set(intersect).Add((one, two));

    // false : l'association est déjà présente (Relate refuse le doublon, comme Dataverse)
    public bool Relate(ManyToMany relation, Guid key, Guid other) =>
        Set(relation.Intersect).Add(One(relation, key, other));

    public void Unrelate(ManyToMany relation, Guid key, Guid other) =>
        Set(relation.Intersect).Remove(One(relation, key, other));

    // Clés de l'autre table associées à cette ligne, vues du côté de la relation (relation.ThisIsEntity1)
    public IEnumerable<Guid> Linked(ManyToMany relation, Guid key) =>
        _byIntersect.TryGetValue(relation.Intersect, out var pairs)
            ? relation.ThisIsEntity1 ? pairs.Where(p => p.One == key).Select(p => p.Two) : pairs.Where(p => p.Two == key).Select(p => p.One)
            : [];

    // Suppression d'une ligne : ses associations disparaissent, comme côté serveur
    public void RemoveRow(ManyToMany relation, Guid key)
    {
        if (_byIntersect.TryGetValue(relation.Intersect, out var pairs))
            pairs.RemoveWhere(p => (relation.ThisIsEntity1 ? p.One : p.Two) == key);
    }

    // Paire canonique (Entity1, Entity2) d'un rapport, selon le côté d'où l'on écrit
    static (Guid, Guid) One(ManyToMany relation, Guid key, Guid other) =>
        relation.ThisIsEntity1 ? (key, other) : (other, key);

    HashSet<(Guid, Guid)> Set(string intersect) =>
        _byIntersect.TryGetValue(intersect, out var s) ? s : _byIntersect[intersect] = [];
}
