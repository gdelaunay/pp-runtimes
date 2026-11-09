// Archive .msapr d'une app (zip écrit par Studio) : sources de données (colonnes, contraintes, défauts ; listes : Loading/Cdp),
// connecteurs (Loading/Wadl), choix Dataverse, thèmes modernes, layout de l'app (AppLayout), médias (References/Resources.json).
// Ouverte une fois pour toutes les lectures du chargement.
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Loading;

sealed class Msapr(ZipArchive zip) : IDisposable
{
    // Archive du dossier de l'app (premier *.msapr), null s'il n'y en a pas
    public static Msapr? Find(string appDir) =>
        Directory.EnumerateFiles(appDir, "*.msapr").Order(StringComparer.Ordinal).FirstOrDefault() is { } file ? new Msapr(ZipFile.OpenRead(file)) : null;

    public void Dispose() => zip.Dispose();

    // Première entrée dont le chemin (séparateurs / ou \) se termine par suffix
    ZipArchiveEntry? Entry(string suffix) =>
        zip.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

    // JSON de l'entrée qui se termine par suffix ; null si absente ou illisible
    JsonNode? Read(string suffix)
    {
        if (Entry(suffix) is not { } entry) return null;
        using var stream = entry.Open();
        try { return JsonNode.Parse(stream); } catch (JsonException) { return null; }
    }

    // Layout de l'app (msapp/Properties.json) : DocumentLayoutScaleToFit à true = Fixe ; dimensions de conception ; ratio,
    // barre de statut, nom d'affichage (« Name ») et type d'app (DocumentAppType), qui pose les règles des écrans (ScreenRules).
    // Une clé absente vaut son défaut d'app neuve.
    public AppLayout Layout()
    {
        var p = Read("Properties.json");
        bool Flag(string name, bool fallback) => p?[name]?.GetValueKind() switch
        {
            JsonValueKind.True => true, JsonValueKind.False => false, _ => fallback,
        };
        double Size(string name, double fallback) => Number(p?[name]) ?? fallback;
        return new AppLayout(
            Responsive: Flag("DocumentLayoutScaleToFit", true) == false,
            Width: Size("DocumentLayoutWidth", AppLayout.Default.Width),
            Height: Size("DocumentLayoutHeight", AppLayout.Default.Height),
            MaintainAspectRatio: Flag("DocumentLayoutMaintainAspectRatio", true),
            ShowStatusBar: Flag("ShowStatusBar", false),
            Screens: ScreenRules.ByAppType(Str(p?["DocumentAppType"])),
            Name: Str(p?["Name"]));
    }

    // Médias image de l'app : les entrées de References/Resources.json à Content « Image ». Name : le nom dans les formules ;
    // ResourceKind « LocalFile » : fichier de l'archive à Path (relatif au dossier msapp, séparateurs \), lu en octets ;
    // « Uri » (SampleImage, l'image d'exemple du contrôle Image) : nom seul. Fichier absent de l'archive : nom seul aussi.
    // Type de contenu d'après l'extension de Path.
    public IReadOnlyList<Media> Media()
    {
        var media = new List<Media>();
        foreach (var r in Array(Read("References/Resources.json")?["Resources"]))
        {
            if (Str(r?["Content"]) != "Image" || Str(r?["Name"]) is not { } name || media.Any(m => m.Name == name)) continue;
            var path = Str(r?["Path"])?.Replace('\\', '/').TrimStart('/');
            // suffixe sans barre tête : le chemin relatif tombe sur « msapp/Assets/… » d'un .msapr comme sur
            // « Assets/… » d'un .msapp, qui n'ont pas de préfixe commun
            var file = Str(r?["ResourceKind"]) == "LocalFile" && path != null ? Entry(path) : null;
            media.Add(new Media(name, ContentType(path), file == null ? null : Bytes(file)));
        }
        return media;
    }

    static byte[] Bytes(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }

    static string ContentType(string? path) =>
        ContentTypes.GetValueOrDefault(Path.GetExtension(path ?? "").TrimStart('.'), "application/octet-stream");

    static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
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

        // Thèmes modernes (App.Theme) : chaque entrée de References/ModernThemes.json avec, pour un thème personnalisé,
        // la clé de sa rampe, sa torsion, son dynamisme, le verrou de sa couleur principale, sa police et ses teintes
        // retouchées à la main (ColorOverrides : tableau de 16 cases, vide ou hex)
        var themes = Array(Read("References/ModernThemes.json")?["Themes"]).OfType<JsonObject>()
            .Select(t => Str(t["EntityName"]) is { Length: > 0 } name ? new ModernTheme(name,
                Key: Str(t["BasePaletteColor"]), HueTorsion: Number(t["HueTorsion"]) ?? 0, Vibrancy: Number(t["Vibrancy"]) ?? 0,
                Font: Str(t["Font"]), PrimaryLocked: t["ThemePrimaryColorLocked"]?.GetValueKind() == JsonValueKind.True,
                Overrides: Overrides(t["ColorOverrides"])) : null)
            .OfType<ModernTheme>().ToList();

        var all = Array(Read("References/DataSources.json")?["DataSources"]).OfType<JsonObject>().ToList();
        // Relations N-N : rapport par nom de schéma (déclaré dans la table 1 ou la table 2), et noms d'affichage de Studio de
        // chaque table (pour poser une colonne de relation des deux côtés, après la lecture de toutes les sources)
        var n2n = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        var displays = new Dictionary<string, JsonObject>(StringComparer.OrdinalIgnoreCase);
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
            var sourceLogical = Str(s["LogicalName"]) ?? Str(meta["LogicalName"]);
            // Rapports N-N déclarés par cette table (l'une ou l'autre suffit : le rapport porte les deux côtés), et les noms
            // d'affichage de cette table, retenus pour poser une colonne de relation de chaque côté plus bas
            foreach (var r in Array(meta["ManyToManyRelationships"]).OfType<JsonObject>())
                if (Str(r["SchemaName"]) is { } schema && Str(r["IntersectEntityName"]) != null
                    && Str(r["Entity1LogicalName"]) != null && Str(r["Entity2LogicalName"]) != null && !n2n.ContainsKey(schema))
                    n2n[schema] = r;
            if (names != null && sourceLogical != null) displays[sourceLogical] = names;
            sources.Add(new DataSource(name, sourceLogical, columns,
                Str(meta["PrimaryIdAttribute"]), Str(meta["PrimaryNameAttribute"]), Str(s["EntitySetName"])));
        }
        // Colonnes de relation N-N, posées des deux côtés quand les deux tables sont dans l'app (rapport vers une table hors de
        // l'app : non navigable, ignoré). Le nom dans les formules est la propriété de navigation de ce côté ; le nom d'affichage
        // vient de la mapping de Studio de ce côté, à défaut du nom de la table de l'autre côté (ce que Studio affiche).
        void AddRelation(string entity, string nav, string other, string otherNav, string intersect, bool entity1)
        {
            var self = sources.FirstOrDefault(s => s.LogicalName == entity && s.Columns != null);
            var target = sources.FirstOrDefault(s => s.LogicalName == other && s.Columns != null);
            if (self == null || target == null || self.Columns!.Any(c => c.Name == nav)) return;
            var display = Str(displays.TryGetValue(entity, out var map) ? map[nav] : null) ?? target.Name;
            var i = sources.IndexOf(self);
            sources[i] = self with { Columns = [.. self.Columns!, new Column(nav, display, "ManyToMany", [other],
                NtoN: new ManyToMany(intersect, entity1, otherNav))] };
        }
        foreach (var (schema, rel) in n2n)
        {
            var e1 = Str(rel["Entity1LogicalName"])!; var e2 = Str(rel["Entity2LogicalName"])!;
            var nav1 = Str(rel["Entity1NavigationPropertyName"]); var nav2 = Str(rel["Entity2NavigationPropertyName"]);
            var intersect = Str(rel["IntersectEntityName"]);
            if (nav1 == null || nav2 == null || intersect == null) continue;
            AddRelation(e1, nav1, e2, nav2, intersect, true);
            AddRelation(e2, nav2, e1, nav1, intersect, false);
        }
        return new AppData(sources, connectors, optionSets, optionValues, booleanSets, themes);
    }

    // Teintes retouchées d'un thème, alignées sur les indices de la rampe (10…160) ; null si l'entrée n'en porte pas.
    // Une case vide vaut null (la teinte vient du calcul), une case mal formée aussi plutôt que de publier n'importe quoi.
    static IReadOnlyList<string?>? Overrides(JsonNode? node)
    {
        if (node is not JsonArray array) return null;
        return array.Select(v => Hex(Str(v))).ToList();
    }

    // Hex d'une case d'override : « #rrggbb » ou « rrggbb » en minuscules, null sinon
    internal static string? Hex(string? value) =>
        value is { Length: > 0 } v && (v = v.Trim().TrimStart('#')).Length == 6 && v.All(Uri.IsHexDigit) ? v.ToLowerInvariant() : null;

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
