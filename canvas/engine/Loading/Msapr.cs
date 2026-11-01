// Contenu de l'archive .msapr d'une app (zip écrit par Studio) : sources de données, thèmes, indicateurs du langage
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PpFx;

sealed class Msapr(string file)
{
    // Archive du dossier de l'app (premier *.msapr), null s'il n'y en a pas
    public static Msapr? Find(string appDir) =>
        Directory.EnumerateFiles(appDir, "*.msapr").Order(StringComparer.Ordinal).FirstOrDefault() is { } file ? new Msapr(file) : null;

    // JSON de la première entrée dont le chemin (séparateurs / ou \) se termine par suffix ; null si absente ou illisible
    JsonNode? Read(string suffix)
    {
        using var zip = ZipFile.OpenRead(file);
        var entry = zip.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (entry == null) return null;
        using var stream = entry.Open();
        try { return JsonNode.Parse(stream); } catch (JsonException) { return null; }
    }

    // Power Fx 1.0 si l'indicateur powerfxv1 est activé, sinon mode compatibilité (défaut de Studio)
    public bool PowerFxV1 => Read("msapp/Properties.json")?["AppPreviewFlagsMap"]?["powerfxv1"]?.GetValueKind() == JsonValueKind.True;

    // Sources de données (References/DataSources.json, au format écrit par Studio) et thèmes modernes
    public (List<DataSource> Sources, Dictionary<string, List<string>> OptionSets, List<string> BooleanOptionSets) DataSources()
    {
        var sources = new List<DataSource>();
        var optionSets = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var booleanSets = new List<string>();

        // Thèmes modernes (App.Theme = PowerAppsTheme) : noms connus, non typés
        foreach (var theme in Array(Read("References/ModernThemes.json")?["Themes"]))
            if (Str(theme?["EntityName"]) is { } name) sources.Add(new DataSource(name, "opaque", null, null));

        var all = Array(Read("References/DataSources.json")?["DataSources"]).OfType<JsonObject>().ToList();
        var choices = OptionSetColumns(all, optionSets, booleanSets);

        foreach (var s in all)
        {
            var name = Str(s["Name"]);
            var type = Str(s["Type"]);
            if (name == null || type is "OptionSetInfo" or "ViewInfo") continue;
            var definition = type == "NativeCDSDataSourceInfo" ? Embedded(s["TableDefinition"]) : null;
            var meta = Embedded(definition?["EntityMetadata"]);
            if (meta?["Attributes"] is not JsonArray attributes)
            {
                // Connecteur, Excel, table sans métadonnées : nom connu, non typé
                if (!sources.Any(x => x.Name == name)) sources.Add(new DataSource(name, "opaque", null, null));
                continue;
            }
            // Noms d'affichage de Studio (doublons déjà levés : « Notes (pptst_notes) ») ; à défaut, ceux des métadonnées
            var names = s["NativeCDSDataSourceInfoNameMapping"] as JsonObject;
            string? Display(string logical, string? fallback) => Str(names?[logical]) ?? fallback;

            var columns = new List<Column>();
            foreach (var a in attributes.OfType<JsonObject>())
            {
                var logical = Str(a["LogicalName"])!;
                var columnType = ColumnType(a);
                // Colonnes techniques (xxxname, identifiant d'une image…) : absentes des formules, sauf l'image elle-même
                if (a["IsValidForRead"]?.GetValueKind() == JsonValueKind.False || (Str(a["AttributeOf"]) != null && columnType != "Image")) continue;
                var column = new Column(logical, Display(logical, Label(a["DisplayName"])), columnType, null, null);
                if (columnType == "Lookup")
                {
                    // Dans les formules, un lookup porte le nom de sa propriété de navigation (pptst_Projet)
                    var nav = Str(Array(meta["ManyToOneRelationships"]).FirstOrDefault(r => Str(r?["ReferencingAttribute"]) == logical)?["ReferencingEntityNavigationPropertyName"]);
                    var columnName = nav != null && Str(names?[nav]) != null ? nav : logical;
                    column = column with { Name = columnName, Display = Display(columnName, column.Display), Targets = Array(a["Targets"]).Select(Str).OfType<string>().ToList() };
                }
                if (columnType is "Choice" or "Choices" or "Boolean")
                {
                    if (choices.TryGetValue($"{name}|{logical}", out var set))
                        column = column with { Type = columnType == "Choices" ? "Choices" : "Choice", OptionSet = set };
                    else if (columnType != "Boolean")
                        column = column with { Type = "Untyped" };
                }
                columns.Add(column);
            }
            // Relations 1-N : table des lignes liées (Projet.'Tâches pp')
            foreach (var r in Array(meta["OneToManyRelationships"]))
            {
                var nav = Str(r?["ReferencedEntityNavigationPropertyName"]);
                if (nav != null && Str(names?[nav]) is { } display)
                    columns.Add(new Column(nav, display, "Relation", [Str(r?["ReferencingEntity"])!], null));
            }
            sources.Add(new DataSource(name, "cds", Str(s["LogicalName"]) ?? Str(meta["LogicalName"]), columns));
        }
        return (sources, optionSets, booleanSets);
    }

    // Choix de l'app : entrées OptionSetInfo (nom dans les formules, valeurs, choix Oui/Non), indexées par « Table|colonne »
    static Dictionary<string, string> OptionSetColumns(List<JsonObject> all, Dictionary<string, List<string>> optionSets, List<string> booleanSets)
    {
        var byColumn = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var s in all)
        {
            if (Str(s["Type"]) != "OptionSetInfo" || Str(s["DisplayName"]) is not { } name) continue;
            optionSets[name] = (s["OptionSetInfoNameMapping"] as JsonObject)?.Select(p => Str(p.Value)).OfType<string>().ToList() ?? [];
            booleanSets.Remove(name);
            if (s["OptionSetIsBooleanValued"]?.GetValueKind() == JsonValueKind.True) booleanSets.Add(name);
            var refs = (s["OptionSetReference"] as JsonObject)?.Select(p => p.Value).ToList() ?? [];
            if (refs.Count == 0)
                byColumn[$"{Str(s["RelatedEntityName"])}|{Str(s["RelatedColumnInvariantName"])}"] = name;
            foreach (var r in refs)
                byColumn[$"{Str(r?["OptionSetReferenceEntityName"])}|{Str(r?["OptionSetReferenceColumnName"])}"] = name;
        }
        return byColumn;
    }

    static string ColumnType(JsonObject a)
    {
        var typeName = Str(a["AttributeTypeName"]?["Value"]);
        return Str(a["AttributeType"]) switch
        {
            "String" or "Memo" or "EntityName" => "Text",
            "Integer" or "BigInt" or "Decimal" or "Double" or "Money" => "Number",
            "Boolean" => "Boolean",
            "DateTime" => Str(a["Format"]) == "DateOnly" ? "Date" : "DateTime",
            "Uniqueidentifier" => "Guid",
            "Lookup" or "Customer" or "Owner" => "Lookup",
            "Picklist" or "State" or "Status" => "Choice",
            _ => typeName switch
            {
                "MultiSelectPicklistType" => "Choices",
                "ImageType" => "Image",
                "FileType" => "File",
                _ => "Untyped",
            },
        };
    }

    static string? Label(JsonNode? label) =>
        Str(label?["UserLocalizedLabel"]?["Label"]) ?? Str(Array(label?["LocalizedLabels"]).FirstOrDefault()?["Label"]);

    // Valeur JSON encodée dans une chaîne (TableDefinition, EntityMetadata), ou déjà objet
    static JsonNode? Embedded(JsonNode? node)
    {
        if (node?.GetValueKind() != JsonValueKind.String) return node;
        try { return JsonNode.Parse(node.GetValue<string>()); } catch (JsonException) { return null; }
    }

    static string? Str(JsonNode? node) => node?.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;

    static IEnumerable<JsonNode?> Array(JsonNode? node) => node as JsonArray ?? [];
}
