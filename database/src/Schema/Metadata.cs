// EntityMetadata (format de la Web API, choix fusionnés dans leurs colonnes : OptionSet) → schéma d'une table ; fusion des
// métadonnées d'une même table venues de plusieurs apps
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dataworld.Schema;

static class Metadata
{
    public static Table Parse(JsonObject meta)
    {
        var logical = Str(meta["LogicalName"]) ?? throw new InvalidDataException(T($"EntityMetadata sans LogicalName"));
        var attributes = new List<Attribute>();
        var all = Array(meta["Attributes"]).OfType<JsonObject>().ToList();
        foreach (var a in all)
            if (Read(a) is { } attribute) attributes.Add(attribute);
        // Images non stockées : de chaque colonne image, seule sa version (<image>_timestamp) est gardée, lue vide (aucune image)
        var images = all.Where(a => Str(a["AttributeTypeName"]?["Value"]) == "ImageType").Select(a => Str(a["AttributeOf"])).OfType<string>().ToHashSet();
        foreach (var a in all.Where(a => Str(a["AttributeType"]) == "BigInt" && Str(a["AttributeOf"]) is { } of && images.Contains(of)))
        {
            var name = Str(a["LogicalName"])!;
            attributes.Add(new Attribute(name, Str(a["SchemaName"]) ?? name, null, Kind.Integer, false, false, Computed: true));
        }
        var lookups = Array(meta["ManyToOneRelationships"]).OfType<JsonObject>()
            .Where(r => Str(r["ReferencingEntity"]) == logical && attributes.Any(a => a.LogicalName == Str(r["ReferencingAttribute"]) && a.Kind == Kind.Lookup))
            .Select(r => new Relationship(Str(r["SchemaName"])!, Str(r["ReferencingAttribute"])!, Str(r["ReferencedEntity"])!,
                Str(r["ReferencingEntityNavigationPropertyName"])!, Str(r["CascadeConfiguration"]?["Delete"]) ?? "NoCascade",
                Str(r["ReferencedEntityNavigationPropertyName"])))
            .ToList();
        var manyToMany = Array(meta["ManyToManyRelationships"]).OfType<JsonObject>()
            .Where(r => Str(r["IntersectEntityName"]) != null && Str(r["Entity1IntersectAttribute"]) != null && Str(r["Entity2IntersectAttribute"]) != null)
            .Select(r => new ManyToMany(Str(r["SchemaName"])!, Str(r["IntersectEntityName"])!,
                Str(r["Entity1LogicalName"])!, Str(r["Entity1IntersectAttribute"])!, Str(r["Entity1NavigationPropertyName"]),
                Str(r["Entity2LogicalName"])!, Str(r["Entity2IntersectAttribute"])!, Str(r["Entity2NavigationPropertyName"])))
            .ToList();
        return new Table(logical, Str(meta["SchemaName"]) ?? logical, Str(meta["EntitySetName"]) ?? throw new InvalidDataException(T($"{logical} : EntitySetName absent")),
            Str(meta["PrimaryIdAttribute"]) ?? throw new InvalidDataException(T($"{logical} : PrimaryIdAttribute absent")),
            Str(meta["PrimaryNameAttribute"]), Label(meta["DisplayName"]), attributes, lookups, manyToMany);
    }

    // Colonne stockée ; null : colonne technique (xxxname, xxx_base…), image, fichier ou type sans stockage
    static Attribute? Read(JsonObject a)
    {
        if (a["IsValidForRead"]?.GetValueKind() == JsonValueKind.False || Str(a["AttributeOf"]) != null) return null;
        Kind? kind = Str(a["AttributeType"]) switch
        {
            "String" or "Memo" or "EntityName" => Kind.Text,
            "Integer" or "BigInt" => Kind.Integer,
            "Decimal" or "Double" or "Money" => Kind.Decimal,
            "Boolean" => Kind.Boolean,
            "DateTime" => Str(a["DateTimeBehavior"]?["Value"]) == "DateOnly" ? Kind.Date : Kind.DateTime,
            "Uniqueidentifier" => Kind.Guid,
            "Lookup" or "Customer" or "Owner" => Kind.Lookup,
            "Picklist" or "State" or "Status" => Kind.Choice,
            "Virtual" when Str(a["AttributeTypeName"]?["Value"]) == "MultiSelectPicklistType" => Kind.Choices,
            _ => null,
        };
        if (kind == null) return null;
        var logical = Str(a["LogicalName"])!;
        return new Attribute(logical, Str(a["SchemaName"]) ?? logical, Label(a["DisplayName"]), kind.Value,
            a["IsValidForCreate"]?.GetValueKind() != JsonValueKind.False, a["IsValidForUpdate"]?.GetValueKind() != JsonValueKind.False,
            Computed: Number(a["SourceType"]) is 1 or 2 or 3,
            MaxLength: kind == Kind.Text ? (int?)Number(a["MaxLength"]) : null,
            MinValue: kind is Kind.Integer or Kind.Decimal ? Number(a["MinValue"]) : null,
            MaxValue: kind is Kind.Integer or Kind.Decimal ? Number(a["MaxValue"]) : null,
            Precision: kind == Kind.Decimal ? (int?)Number(a["Precision"]) : null,
            Options: Options(a["OptionSet"]),
            Default: kind == Kind.Boolean && a["DefaultValue"]?.GetValueKind() is JsonValueKind.True or JsonValueKind.False
                ? a["DefaultValue"]!.GetValue<bool>() : null);
    }

    // Options d'un choix, ou Oui / Non d'un booléen (TrueOption, FalseOption)
    static List<Option>? Options(JsonNode? set)
    {
        if (set is not JsonObject o) return null;
        if (o["TrueOption"] is JsonObject t && o["FalseOption"] is JsonObject f)
            return [new Option(1, Label(t["Label"]) ?? "Yes"), new Option(0, Label(f["Label"]) ?? "No")];
        return [.. Array(o["Options"]).OfType<JsonObject>().Where(x => Number(x["Value"]) != null).Select(x =>
            new Option((int)Number(x["Value"])!, Label(x["Label"]) ?? Number(x["Value"])!.ToString()!, (int?)Number(x["State"]), (int?)Number(x["DefaultStatus"])))];
    }

    // Métadonnées d'une table déjà connue, complétées par celles d'une autre app : propriétés absentes, colonnes, options et
    // relations ajoutées. Colonne d'un autre type : remplacée si `replace` (métadonnées connues périmées), sinon refusée
    public static JsonObject Merge(JsonObject known, JsonObject incoming, bool replace = false)
    {
        var merged = (JsonObject)known.DeepClone();
        var table = Str(known["LogicalName"]);
        foreach (var (name, value) in incoming)
            if (!merged.ContainsKey(name)) merged[name] = value?.DeepClone();
        var attributes = (JsonArray)(merged["Attributes"] ??= new JsonArray());
        foreach (var a in Array(incoming["Attributes"]).OfType<JsonObject>())
        {
            var existing = attributes.OfType<JsonObject>().FirstOrDefault(x => Str(x["LogicalName"]) == Str(a["LogicalName"]));
            if (existing == null)
            {
                attributes.Add(a.DeepClone());
                continue;
            }
            if (Type(existing) != Type(a))
            {
                if (!replace) throw new InvalidDataException(T($"{table}.{Str(a["LogicalName"])} : type {Type(a)}, déjà connue en {Type(existing)}"));
                attributes[attributes.IndexOf(existing)] = a.DeepClone();
                continue;
            }
            if (a["OptionSet"] is JsonObject set && Array(set["Options"]) is JsonArray options)
            {
                if (existing["OptionSet"] is not JsonObject knownSet) existing["OptionSet"] = set.DeepClone();
                else
                {
                    var list = (JsonArray)(knownSet["Options"] ??= new JsonArray());
                    foreach (var option in options.OfType<JsonObject>())
                        if (!list.OfType<JsonObject>().Any(x => Number(x["Value"]) == Number(option["Value"]))) list.Add(option.DeepClone());
                }
            }
        }
        foreach (var name in new[] { "ManyToOneRelationships", "OneToManyRelationships", "ManyToManyRelationships" })
        {
            var list = (JsonArray)(merged[name] ??= new JsonArray());
            foreach (var r in Array(incoming[name]).OfType<JsonObject>())
                if (!list.OfType<JsonObject>().Any(x => Str(x["SchemaName"]) == Str(r["SchemaName"]))) list.Add(r.DeepClone());
        }
        return merged;
    }

    // Type d'une colonne tel qu'il décide de son stockage (Read) : date seule ou date-heure comprise
    static string? Type(JsonObject a) =>
        Str(a["DateTimeBehavior"]?["Value"]) == "DateOnly" ? $"{Str(a["AttributeType"])} (DateOnly)" : Str(a["AttributeType"]);

    public static string? Label(JsonNode? label) =>
        Str(label?["UserLocalizedLabel"]?["Label"]) ?? Str(Array(label?["LocalizedLabels"]).FirstOrDefault()?["Label"]);

    public static double? Number(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number ? node.GetValue<double>() : null;

    public static string? Str(JsonNode? node) => node?.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;

    public static IEnumerable<JsonNode?> Array(JsonNode? node) => node as JsonArray ?? [];
}
