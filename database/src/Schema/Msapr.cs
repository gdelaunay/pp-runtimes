// Tables Dataverse d'une app (.msapr écrit par Studio) : pour chaque source NativeCDSDataSourceInfo de References/DataSources.json,
// l'EntityMetadata de la Web API (toutes les colonnes et relations de la table), avec les options de ses choix (TableDefinition :
// PicklistOptionSetAttribute… ) rangées dans OptionSet de chaque colonne
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using static DataWorld.Schema.Metadata;

namespace DataWorld.Schema;

static class Msapr
{
    static readonly string[] OptionSets =
    [
        "PicklistOptionSetAttribute", "MultiSelectPicklistOptionSetAttribute", "BooleanOptionSetAttribute",
        "StateOptionSetAttribute", "StatusOptionSetAttribute",
    ];

    // Fichiers .msapr d'un chemin : le fichier lui-même, ou ceux d'un dossier
    public static IEnumerable<string> Files(string path) =>
        Directory.Exists(path) ? Directory.EnumerateFiles(path, "*.msapr").Order(StringComparer.Ordinal)
        : File.Exists(path) ? [path] : throw new FileNotFoundException($"{path} : .msapr ou dossier introuvable");

    public static List<JsonObject> Tables(string file)
    {
        using var zip = ZipFile.OpenRead(file);
        var entry = zip.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').EndsWith("References/DataSources.json", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"{file} : References/DataSources.json absent");
        JsonNode? root;
        using (var stream = entry.Open()) root = JsonNode.Parse(stream);
        var tables = new List<JsonObject>();
        foreach (var source in Array(root?["DataSources"]).OfType<JsonObject>())
        {
            if (Str(source["Type"]) != "NativeCDSDataSourceInfo" || Embedded(source["TableDefinition"]) is not JsonObject definition) continue;
            if (Embedded(definition["EntityMetadata"]) is not JsonObject meta) continue;
            meta.Remove("@odata.context");
            var attributes = Array(meta["Attributes"]).OfType<JsonObject>().ToDictionary(a => Str(a["LogicalName"]) ?? "");
            foreach (var name in OptionSets)
                foreach (var a in Array(Embedded(definition[name])?["value"]).OfType<JsonObject>())
                    if (attributes.TryGetValue(Str(a["LogicalName"]) ?? "", out var attribute) && a["OptionSet"] is { } set)
                        attribute["OptionSet"] = set.DeepClone();
            meta["EntitySetName"] ??= Str(source["EntitySetName"]);
            tables.Add(meta);
        }
        return tables;
    }

    // Valeur JSON encodée dans une chaîne (TableDefinition, EntityMetadata), ou déjà objet
    static JsonNode? Embedded(JsonNode? node)
    {
        if (node?.GetValueKind() != JsonValueKind.String) return node;
        try { return JsonNode.Parse(node.GetValue<string>()); } catch (JsonException) { return null; }
    }
}
