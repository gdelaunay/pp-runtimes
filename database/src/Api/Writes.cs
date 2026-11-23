// Écritures, comme Dataverse : création (clé fournie ou générée), modification (If-Match : * ou etag de la ligne ; sans
// If-Match, création si la ligne n'existe pas), suppression avec le comportement de chaque relation (Cascade, RemoveLink,
// Restrict), lookups posés par @odata.bind, vidés ou posés par $ref, ou vidés par _<lookup>_value: null avec AutoDisassociate. Colonnes système renseignées par le service : createdon,
// modifiedon, createdby, modifiedby, ownerid, owninguser (utilisateur du service), versionnumber, statecode et statuscode ;
// colonnes non modifiables ignorées ; booléen absent à la création : sa valeur par défaut.
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dataworld.Schema;
using Dataworld.Storage;
using static Dataworld.Storage.Database;

namespace Dataworld.Api;

sealed partial class Writes(Database db, Guid user)
{
    [GeneratedRegex(@"(?<set>[A-Za-z_]\w*)\((?<id>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\)$")]
    private static partial Regex Reference();

    [GeneratedRegex("^_(.+)_value$")]
    private static partial Regex LookupValue();

    public Guid Create(Table table, JsonObject body)
    {
        var changes = Changes(table, body, create: true);
        return Insert(table, changes);
    }

    // Ligne créée d'après des valeurs au format du stockage (données initiales : Seed)
    public Guid Insert(Table table, Dictionary<string, object?> changes)
    {
        var id = changes.GetValueOrDefault(table.PrimaryId) is byte[] key ? new Guid(key) : Guid.NewGuid();
        if (Exists(table, id)) throw new ODataException(412, "0x80040237", "A record with matching key values already exists.");
        changes[table.PrimaryId] = Values.Guid(id);
        var now = Values.DateTime(DateTime.UtcNow);
        foreach (var (column, value) in new (string, object?)[]
        {
            ("createdon", now), ("modifiedon", now), ("createdby", Values.Guid(user)), ("modifiedby", Values.Guid(user)),
            ("ownerid", Values.Guid(user)), ("owninguser", Values.Guid(user)), ("statecode", 0L),
        })
            if (table.Attribute(column) != null) changes.TryAdd(column, value);
        foreach (var a in table.Attributes.Where(a => a is { Kind: Kind.Boolean, Default: not null }))
            changes.TryAdd(a.LogicalName, a.Default!.Value ? 1L : 0L);
        Status(table, changes, create: true);
        Version(table, changes);
        var columns = changes.Keys.ToList();
        db.Execute($"INSERT INTO {Quote(table.LogicalName)} ({string.Join(", ", columns.Select(Quote))}) VALUES ({string.Join(", ", columns.Select((_, i) => $"$v{i}"))})",
            [.. columns.Select((c, i) => ($"$v{i}", changes[c]))]);
        return id;
    }

    // Modification ; sans If-Match, ligne absente créée (upsert) ; If-None-Match: * : création seulement. Renvoie vrai si la
    // ligne a été créée
    public bool Update(Table table, Guid id, JsonObject body, string? ifMatch, string? ifNoneMatch = null, bool autoDisassociate = false)
    {
        if (ifNoneMatch == "*" && Exists(table, id)) throw new ODataException(412, "0x80040237", "A record with matching key values already exists.");
        if (!Exists(table, id))
        {
            if (ifMatch != null) throw ODataException.NotFound(table.LogicalName, id);
            var created = Changes(table, body, create: true, autoDisassociate);
            created[table.PrimaryId] = Values.Guid(id);
            Insert(table, created);
            return true;
        }
        if (ifMatch is not (null or "*") && table.Attribute("versionnumber") != null)
        {
            using var command = db.Command($"SELECT versionnumber FROM {Quote(table.LogicalName)} WHERE {Quote(table.PrimaryId)} = $id", ("$id", Values.Guid(id)));
            if (ifMatch != $"W/\"{command.ExecuteScalar()}\"")
                throw new ODataException(412, "0x80060882", "The version of the existing record doesn't match the RowVersion property provided.");
        }
        Set(table, id, Changes(table, body, create: false, autoDisassociate));
        return false;
    }

    void Set(Table table, Guid id, Dictionary<string, object?> changes)
    {
        if (table.Attribute("modifiedon") != null) changes["modifiedon"] = Values.DateTime(DateTime.UtcNow);
        if (table.Attribute("modifiedby") != null) changes["modifiedby"] = Values.Guid(user);
        Status(table, changes, create: false);
        Version(table, changes);
        var columns = changes.Keys.ToList();
        db.Execute($"UPDATE {Quote(table.LogicalName)} SET {string.Join(", ", columns.Select((c, i) => $"{Quote(c)} = $v{i}"))} WHERE {Quote(table.PrimaryId)} = $id",
            [("$id", Values.Guid(id)), .. columns.Select((c, i) => ($"$v{i}", changes[c]))]);
    }

    public void Delete(Table table, Guid id)
    {
        if (!Exists(table, id)) throw ODataException.NotFound(table.LogicalName, id);
        db.Transaction(() => Remove(table, id, []));
    }

    // Lignes qui visent la ligne supprimée : supprimées (Cascade), détachées (RemoveLink), ou suppression refusée (Restrict)
    void Remove(Table table, Guid id, HashSet<Guid> removed)
    {
        if (!removed.Add(id)) return;
        foreach (var child in db.Tables)
            foreach (var lookup in child.Lookups.Where(l => l.Target == table.LogicalName))
            {
                var referencing = Ids(child, lookup.Attribute, id);
                if (referencing.Count == 0) continue;
                switch (lookup.Delete)
                {
                    case "Cascade":
                        foreach (var r in referencing) Remove(child, r, removed);
                        break;
                    case "RemoveLink":
                        db.Execute($"UPDATE {Quote(child.LogicalName)} SET {Quote(lookup.Attribute)} = NULL WHERE {Quote(lookup.Attribute)} = $id", ("$id", Values.Guid(id)));
                        break;
                    case "Restrict":
                        throw new ODataException(400, "0x80040227",
                            $"The object you tried to delete is associated with another object ({child.LogicalName}) and cannot be deleted.");
                }
            }
        foreach (var r in db.ManyToMany)
            foreach (var (entity, attribute) in new[] { (r.Entity1, r.Attribute1), (r.Entity2, r.Attribute2) })
                if (entity == table.LogicalName)
                    db.Execute($"DELETE FROM {Quote(r.Intersect)} WHERE {Quote(attribute)} = $id", ("$id", Values.Guid(id)));
        db.Execute($"DELETE FROM {Quote(table.LogicalName)} WHERE {Quote(table.PrimaryId)} = $id", ("$id", Values.Guid(id)));
    }

    List<Guid> Ids(Table table, string column, Guid value)
    {
        using var command = db.Command($"SELECT {Quote(table.PrimaryId)} FROM {Quote(table.LogicalName)} WHERE {Quote(column)} = $id", ("$id", Values.Guid(value)));
        using var reader = command.ExecuteReader();
        var ids = new List<Guid>();
        while (reader.Read()) ids.Add(new Guid((byte[])reader.GetValue(0)));
        return ids;
    }

    // Lookup vidé (DELETE …/<navigation>/$ref) ou posé (PUT …/<navigation>/$ref, { "@odata.id": … })
    public void Link(Table table, Guid id, string navigation, string? reference)
    {
        var lookup = Lookup(table, navigation);
        if (!Exists(table, id)) throw ODataException.NotFound(table.LogicalName, id);
        Set(table, id, new() { [lookup.Attribute] = reference == null ? null : Values.Guid(Target(lookup, reference)) });
    }

    // Association N-N (POST …/<navigation>/$ref, { "@odata.id": … }) ; déjà présente : refusée, comme par Dataverse
    public void Associate(Table table, Guid id, ManyToManySide side, string reference)
    {
        if (!Exists(table, id)) throw ODataException.NotFound(table.LogicalName, id);
        var other = Referenced(db.Table(side.Other)!, reference, side.Relationship.SchemaName);
        var (intersect, a, b) = (Quote(side.Relationship.Intersect), Quote(side.Attribute), Quote(side.OtherAttribute));
        using (var command = db.Command($"SELECT EXISTS (SELECT 1 FROM {intersect} WHERE {a} = $a AND {b} = $b)", ("$a", Values.Guid(id)), ("$b", Values.Guid(other))))
            if ((long)command.ExecuteScalar()! == 1) throw new ODataException(412, "0x80040237", "Cannot insert duplicate key.");
        db.Execute($"INSERT INTO {intersect} ({a}, {b}) VALUES ($a, $b)", ("$a", Values.Guid(id)), ("$b", Values.Guid(other)));
    }

    // Association N-N retirée (DELETE …/<navigation>(<id>)/$ref) ; absente : rien à faire
    public void Dissociate(Table table, Guid id, ManyToManySide side, Guid other)
    {
        if (!Exists(table, id)) throw ODataException.NotFound(table.LogicalName, id);
        db.Execute($"DELETE FROM {Quote(side.Relationship.Intersect)} WHERE {Quote(side.Attribute)} = $a AND {Quote(side.OtherAttribute)} = $b",
            ("$a", Values.Guid(id)), ("$b", Values.Guid(other)));
    }

    public bool Exists(Table table, Guid id)
    {
        using var command = db.Command($"SELECT EXISTS (SELECT 1 FROM {Quote(table.LogicalName)} WHERE {Quote(table.PrimaryId)} = $id)", ("$id", Values.Guid(id)));
        return (long)command.ExecuteScalar()! == 1;
    }

    // Corps d'une écriture → valeurs au format du stockage. Avec l'en-tête AutoDisassociate (le player l'envoie), un lookup se
    // vide aussi par sa propriété de valeur : "_<lookup>_value": null
    Dictionary<string, object?> Changes(Table table, JsonObject body, bool create, bool autoDisassociate = false)
    {
        var changes = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (name, value) in body)
        {
            if (name.EndsWith("@odata.bind", StringComparison.Ordinal))
            {
                var lookup = Lookup(table, name[..^"@odata.bind".Length]);
                if (value?.GetValueKind() != System.Text.Json.JsonValueKind.String)
                    throw ODataException.BadRequest($"{name}: reference expected (/<entity set>(<id>)).");
                changes[lookup.Attribute] = Values.Guid(Target(lookup, value.GetValue<string>()));
                if (table.LogicalName == Annotation.LogicalName) changes["objecttypecode"] = lookup.Target;
                continue;
            }
            if (name.Contains('@')) continue;
            if (autoDisassociate && value == null && LookupValue().Match(name) is { Success: true } m
                && table.Lookups.FirstOrDefault(l => l.Attribute == m.Groups[1].Value) is { } cleared)
            {
                changes[cleared.Attribute] = null;
                continue;
            }
            var attribute = table.Attribute(name);
            if (attribute == null || attribute.Kind == Kind.Lookup)
                throw ODataException.BadRequest($"Invalid property '{name}' was found in entity '{table.ODataType}'.");
            if (attribute.Computed || !(create ? attribute.ValidForCreate || attribute.LogicalName == table.PrimaryId : attribute.ValidForUpdate)) continue;
            changes[attribute.LogicalName] = Values.FromJson(table, attribute, value);
        }
        // annotation : isdocument maintenu par le service — la note porte un document ou non
        if (table.LogicalName == Annotation.LogicalName && changes.ContainsKey("documentbody"))
            changes["isdocument"] = changes["documentbody"] != null ? 1L : 0L;
        return changes;
    }

    Relationship Lookup(Table table, string navigation) => table.Lookups.FirstOrDefault(l => l.Navigation == navigation)
        ?? throw ODataException.BadRequest($"An undeclared property '{navigation}' which only has property annotations in the payload but no property value was found in the payload.");

    // Ligne visée par une référence (/<jeu d'entités>(<id>), ou URL complète) ; vérifiée si sa table est connue
    Guid Target(Relationship lookup, string reference) =>
        db.Table(lookup.Target) is { } target ? Referenced(target, reference, lookup.Navigation) : Id(reference, lookup.Navigation).Id;

    Guid Referenced(Table target, string reference, string relation)
    {
        var (set, id) = Id(reference, relation);
        if (target.EntitySet != set) throw ODataException.BadRequest($"'{set}' is not a valid entity set for '{relation}' ({target.EntitySet} expected).");
        if (!Exists(target, id)) throw ODataException.NotFound(target.LogicalName, id);
        return id;
    }

    static (string Set, Guid Id) Id(string reference, string relation)
    {
        var match = Reference().Match(reference);
        if (!match.Success) throw ODataException.BadRequest($"Invalid reference '{reference}' for '{relation}'.");
        return (match.Groups["set"].Value, Guid.Parse(match.Groups["id"].Value));
    }

    // statuscode posé : statecode de son état ; statecode seul (ou création sans statut) : statut par défaut de l'état
    static void Status(Table table, Dictionary<string, object?> changes, bool create)
    {
        if (table.Attribute("statuscode") is not { } status) return;
        var state = table.Attribute("statecode");
        if (changes.GetValueOrDefault("statuscode") is long code)
        {
            if (state != null && status.Options?.FirstOrDefault(o => o.Value == code)?.State is { } s) changes["statecode"] = (long)s;
        }
        else if (state != null && (create || changes.ContainsKey("statecode")) && changes.GetValueOrDefault("statecode") is long value)
        {
            var fallback = state.Options?.FirstOrDefault(o => o.Value == value)?.DefaultStatus ?? status.Options?.FirstOrDefault(o => o.State == value)?.Value;
            if (fallback != null) changes["statuscode"] = (long)fallback;
        }
    }

    void Version(Table table, Dictionary<string, object?> changes)
    {
        if (table.Attribute("versionnumber") != null) changes["versionnumber"] = db.NextVersion(table);
    }
}
