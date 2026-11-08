// Archive .msapr d'une app (zip écrit par Studio) : sources de données (colonnes, contraintes, défauts ; listes : Loading/Cdp),
// connecteurs (Loading/Wadl), choix Dataverse, thèmes modernes, layout de l'app (AppLayout), médias (Resources/Images)
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Loading;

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

    // Layout de l'app (msapp/Properties.json) : DocumentLayoutScaleToFit à true = Fixe ; dimensions de conception ; ratio,
    // barre de statut et type d'app (DocumentAppType), qui pose les minima d'écran et les seuils de taille. Une clé absente
    // vaut son défaut d'app neuve.
    public AppLayout Layout()
    {
        var p = Read("Properties.json");
        bool Flag(string name, bool fallback) => p?[name]?.GetValueKind() switch
        {
            JsonValueKind.True => true, JsonValueKind.False => false, _ => fallback,
        };
        double Size(string name, double fallback) => Number(p?[name]) ?? fallback;
        var (minWidth, minHeight, breakpoints) = AppLayout.ByAppType(Str(p?["DocumentAppType"]));
        return new AppLayout(
            Responsive: Flag("DocumentLayoutScaleToFit", true) == false,
            Width: Size("DocumentLayoutWidth", AppLayout.Default.Width),
            Height: Size("DocumentLayoutHeight", AppLayout.Default.Height),
            MaintainAspectRatio: Flag("DocumentLayoutMaintainAspectRatio", true),
            ShowStatusBar: Flag("ShowStatusBar", false),
            MinScreenWidth: minWidth, MinScreenHeight: minHeight, SizeBreakpoints: breakpoints);
    }

    const string ImagesFolder = "Resources/Images/";

    // Médias de l'app : les entrées Resources/Images/* de l'archive. Nom = le nom du fichier sans extension (doc Microsoft,
    // control-image.md : « set its Image property to the name of the file that you added »), type de contenu d'après l'extension.
    // Un nom déjà pris (deux fichiers du même nom) : le premier reste, le suivant n'est pas lu.
    public IReadOnlyList<Media> Media()
    {
        using var zip = ZipFile.OpenRead(file);
        var media = new List<Media>();
        foreach (var entry in zip.Entries)
        {
            var path = entry.FullName.Replace('\\', '/');
            var cut = path.LastIndexOf(ImagesFolder, StringComparison.OrdinalIgnoreCase);
            if (cut < 0) continue;
            var leaf = path[(cut + ImagesFolder.Length)..];
            var dot = leaf.LastIndexOf('.');
            // Sans extension, ou fichier masqué : pas un média
            if (dot <= 0 || !ContentTypes.TryGetValue(leaf[(dot + 1)..], out var contentType)) continue;
            var stem = leaf[..dot];
            if (media.Any(m => string.Equals(m.Name, stem, StringComparison.OrdinalIgnoreCase))) continue;
            using var stream = entry.Open();
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            media.Add(new Media(stem, contentType, bytes.ToArray()));
        }
        return media;
    }

    static readonly IReadOnlyDictionary<string, string> ContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["png"] = "image/png", ["jpg"] = "image/jpeg", ["jpeg"] = "image/jpeg", ["gif"] = "image/gif", ["bmp"] = "image/bmp",
        ["webp"] = "image/webp", ["svg"] = "image/svg+xml", ["ico"] = "image/x-icon",
    };

    // Sources de données (References/DataSources.json, au format écrit par Studio) et thèmes modernes
    public AppData Data()
    {
        var sources = new List<DataSource>();
        var connectors = new List<Connector>();
        var optionSets = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var optionValues = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        var booleanSets = new HashSet<string>(StringComparer.Ordinal);

        // Thèmes modernes (App.Theme = PowerAppsTheme) : leurs noms
        var themes = Array(Read("References/ModernThemes.json")?["Themes"]).Select(t => Str(t?["EntityName"])).OfType<string>().ToList();

        var all = Array(Read("References/DataSources.json")?["DataSources"]).OfType<JsonObject>().ToList();
        // Connexion de l'app pour chaque source d'un connecteur tabulaire (Properties.json : LocalConnectionReferences)
        var connections = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (_, reference) in Embedded(Read("Properties.json")?["LocalConnectionReferences"]) as JsonObject ?? [])
            if (Str(reference?["connectionInstanceId"])?.Split('/')[^1] is { } id)
                foreach (var source in Array(reference?["dataSources"]).Select(Str).OfType<string>())
                    connections[source] = id;
        var choices = OptionSetColumns(all, optionSets, optionValues, booleanSets);

        foreach (var s in all)
        {
            var name = Str(s["Name"]);
            var type = Str(s["Type"]);
            if (name == null || type is "OptionSetInfo" or "ViewInfo") continue;
            if (type == "ServiceInfo" && Str(s["WadlMetadata"]?["WadlXml"]) is { } wadl)
            {
                connectors.Add(Wadl.Read(name, Str(s["ApiId"])?.Split('/')[^1] ?? name, wadl));
                continue;
            }
            if (type == "ConnectedDataSourceInfo" && Cdp.Read(s, connections.GetValueOrDefault(name)) is { } list)
            {
                sources.Add(list);
                continue;
            }
            var definition = type == "NativeCDSDataSourceInfo" ? Embedded(s["TableDefinition"]) : null;
            var meta = Embedded(definition?["EntityMetadata"]);
            if (meta?["Attributes"] is not JsonArray attributes)
            {
                // Excel, table sans métadonnées : nom connu, non typé
                if (!sources.Any(x => x.Name == name)) sources.Add(new DataSource(name, null, null));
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
                var column = new Column(logical, Display(logical, Label(a["DisplayName"])), columnType,
                    Required: Str(a["RequiredLevel"]?["Value"]) is "ApplicationRequired" or "SystemRequired" && a["IsValidForCreate"]?.GetValueKind() != JsonValueKind.False,
                    MaxLength: Number(a["MaxLength"]), MinValue: Number(a["MinValue"]), MaxValue: Number(a["MaxValue"]),
                    Integer: Str(a["AttributeType"]) is "Integer" or "BigInt");
                if (columnType == "Lookup")
                {
                    // Dans les formules, un lookup porte le nom de sa propriété de navigation (pptst_Projet) ; nom d'affichage
                    // d'après celle-ci, ou d'après le nom de la Web API (_ownerid_value : Owner)
                    var nav = Str(Array(meta["ManyToOneRelationships"]).FirstOrDefault(r => Str(r?["ReferencingAttribute"]) == logical)?["ReferencingEntityNavigationPropertyName"]);
                    var columnName = nav != null && Str(names?[nav]) != null ? nav : logical;
                    column = column with
                    {
                        Name = columnName, Logical = columnName == logical ? null : logical, Display = Display(columnName, Display($"_{logical}_value", column.Display)),
                        Targets = Array(a["Targets"]).Select(Str).OfType<string>().ToList(), Navigation = nav,
                    };
                }
                if (columnType is "Choice" or "Choices" or "Boolean")
                {
                    if (choices.TryGetValue($"{name}|{logical}", out var set))
                        column = column with { Type = columnType == "Choices" ? "Choices" : "Choice", OptionSet = set };
                    else if (columnType != "Boolean")
                        column = column with { Type = "Untyped" };
                }
                columns.Add(column with { Default = DefaultValue(a, column, optionValues) });
            }
            // Relations 1-N : table des lignes liées (Projet.'Tâches pp') ; Referencing : lookup visé (pptst_projet)
            foreach (var r in Array(meta["OneToManyRelationships"]))
            {
                var nav = Str(r?["ReferencedEntityNavigationPropertyName"]);
                if (nav != null && Str(names?[nav]) is { } display)
                    columns.Add(new Column(nav, display, "Relation", [Str(r?["ReferencingEntity"])!], Referencing: Str(r?["ReferencingAttribute"])));
            }
            sources.Add(new DataSource(name, Str(s["LogicalName"]) ?? Str(meta["LogicalName"]), columns,
                Str(meta["PrimaryIdAttribute"]), Str(meta["PrimaryNameAttribute"]), Str(s["EntitySetName"])));
        }
        return new AppData(sources, connectors, optionSets, optionValues, booleanSets, themes);
    }

    // Valeur par défaut (Defaults) : booléen, choix en libellé (DefaultFormValue -1 : aucune)
    static object? DefaultValue(JsonObject a, Column column, Dictionary<string, IReadOnlyDictionary<string, string>> optionValues)
    {
        var value = a["DefaultValue"] ?? (a["DefaultFormValue"] is { } f && Number(f) != -1 ? f : null);
        if (value == null) return null;
        var kind = value.GetValueKind();
        if (column.Type == "Boolean") return kind is JsonValueKind.True or JsonValueKind.False ? kind == JsonValueKind.True : null;
        if (column.Type != "Choice" || column.OptionSet == null || !optionValues.TryGetValue(column.OptionSet, out var labels)) return null;
        var key = kind switch { JsonValueKind.True => "1", JsonValueKind.False => "0", JsonValueKind.Number => value.ToString(), _ => null };
        return key != null ? labels.GetValueOrDefault(key) : null;
    }

    // Choix de l'app : entrées OptionSetInfo (nom dans les formules, valeurs, choix Oui/Non), indexées par « Table|colonne »
    static Dictionary<string, string> OptionSetColumns(List<JsonObject> all, Dictionary<string, IReadOnlyList<string>> optionSets,
        Dictionary<string, IReadOnlyDictionary<string, string>> optionValues, HashSet<string> booleanSets)
    {
        var byColumn = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var s in all)
        {
            if (Str(s["Type"]) != "OptionSetInfo" || Str(s["DisplayName"]) is not { } name) continue;
            var mapping = (s["OptionSetInfoNameMapping"] as JsonObject)?.Where(p => Str(p.Value) != null).ToDictionary(p => p.Key, p => Str(p.Value)!) ?? [];
            optionSets[name] = mapping.Values.ToList();
            optionValues[name] = mapping;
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
    internal static JsonNode? Embedded(JsonNode? node)
    {
        if (node?.GetValueKind() != JsonValueKind.String) return node;
        try { return JsonNode.Parse(node.GetValue<string>()); } catch (JsonException) { return null; }
    }

    internal static double? Number(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number ? node.GetValue<double>() : null;

    internal static string? Str(JsonNode? node) => node?.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;

    internal static IEnumerable<JsonNode?> Array(JsonNode? node) => node as JsonArray ?? [];
}
