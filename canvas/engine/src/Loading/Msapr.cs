// Archive .msapr d'une app (zip écrit par Studio) : sources de données (colonnes, contraintes, défauts ; listes : Loading/Cdp),
// connecteurs (Loading/Wadl), choix Dataverse, thèmes modernes, layout de l'app (AppLayout), médias (References/Resources.json).
// Ouverte une fois pour toutes les lectures du chargement.
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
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
            Name:AppName());
    }

    // Gestion des erreurs au niveau des formules (AppPreviewFlagsMap.errorhandling de Properties.json) : absente ou vraie,
    // active (le défaut d'une app neuve) ; faux seulement quand Studio l'a écrit (réglage « Désactiver la gestion des
    // erreurs au niveau des formules » activé)
    public bool ErrorHandling() => Read("Properties.json")?["AppPreviewFlagsMap"]?["errorhandling"]?.GetValueKind() != JsonValueKind.False;

    // Nom d'affichage de l'app : `AppName` de Resources/PublishInfo.json (ce que Studio publie), sinon `Name` de
    // Properties.json — un nom de fichier encodé en base64 dans l'archive (« UFAtUl9EZW1v.msapp » pour « PP-R_Demo »),
    // décodé ; illisible, tel quel.
    string? AppName()
    {
        if (Read("PublishInfo.json")?["AppName"]?.GetValue<string>() is { Length: > 0 } published) return published;
        if (Str(Read("Properties.json")?["Name"]) is not { Length: > 0 } name) return null;
        var encoded = name.EndsWith(".msapp", StringComparison.OrdinalIgnoreCase) ? name[..^6] : name;
        try { return Encoding.UTF8.GetString(Convert.FromBase64String(encoded)); }
        catch (FormatException) { return name; }
    }

    // Médias de l'app : les entrées de References/Resources.json à Content « Image », « Audio », « Video » ou « Pdf » (SamplePdf). Name : le nom dans les formules ;
    // ResourceKind « LocalFile » : fichier de l'archive à Path (relatif au dossier msapp, séparateurs \), lu en octets ;
    // « Uri » (SampleImage, l'image d'exemple du contrôle Image) : son chemin chez le player, sans octets. Fichier absent de
    // l'archive : nom seul. Type de contenu d'après l'extension de Path.
    public IReadOnlyList<Media> Media()
    {
        var media = new List<Media>();
        foreach (var r in Array(Read("References/Resources.json")?["Resources"]))
        {
            if (Str(r?["Content"]) is not ("Image" or "Audio" or "Video" or "Pdf") || Str(r?["Name"]) is not { } name || media.Any(m => m.Name == name)) continue;
            var path = Str(r?["Path"])?.Replace('\\', '/').TrimStart('/');
            // suffixe sans barre tête : le chemin relatif tombe sur « msapp/Assets/… » d'un .msapr comme sur
            // « Assets/… » d'un .msapp, qui n'ont pas de préfixe commun
            var kind = Str(r?["ResourceKind"]);
            var file = kind == "LocalFile" && path != null ? Entry(path) : null;
            media.Add(new Media(name, ContentType(path), file == null ? null : Bytes(file), kind == "Uri" && path != null ? "/" + path : null));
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
        ["mp3"] = "audio/mpeg", ["wav"] = "audio/wav", ["mp4"] = "video/mp4", ["webm"] = "video/webm", ["pdf"] = "application/pdf",
    };

    // Règles matérialisées de l'app (entrées Controls/*.json d'un .msapp) : pour chaque contrôle, les valeurs que Studio
    // a écrites, y compris celles que le pa.yaml omet parce qu'elles valent le défaut du modèle (largeur, hauteur, texte,
    // défauts localisés de l'app). Un .msapr n'en porte pas : un projet dépaqueté n'a que le YAML.
    // Clé : nom du contrôle (« App » pour l'objet appinfo). Valeur : propriété → formule sans le « = ».
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Rules()
    {
        var rules = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        foreach (var entry in zip.Entries.Where(e => ControlEntry(e.FullName)))
        {
            if (Read(entry) is not JsonObject root || root["TopParent"] is not JsonObject top) continue;
            Collect(top, rules);
        }
        return rules;
    }

    // Colonnes des tables de données classiques dépréciées (DataGrid) : le pa.yaml ne les porte pas, seule l'archive les a,
    // enfants du DataGrid au gabarit « dataColumn » (règles DisplayName, FieldName, Type, Order, Width, AutoWidth…, lues par
    // Rules). Clé : nom du DataGrid ; valeur : noms de ses colonnes, dans l'ordre de l'archive
    public IReadOnlyDictionary<string, IReadOnlyList<string>> GridColumns()
    {
        var columns = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        void Walk(JsonObject node)
        {
            var children = (node["Children"] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];
            var names = children.Where(c => Str(c["Template"]?["CustomGroupControlTemplateName"]) == "dataColumn").Select(c => Str(c["Name"])).OfType<string>().ToList();
            if (names.Count > 0 && Str(node["Name"]) is { } grid) columns[grid] = names;
            foreach (var child in children) Walk(child);
        }
        foreach (var entry in zip.Entries.Where(e => ControlEntry(e.FullName)))
            if (Read(entry) is JsonObject { } root && root["TopParent"] is JsonObject top) Walk(top);
        return columns;
    }

    // Un fichier de contrôles : Controls/<id>.json à la racine du .msapp, msapp/Controls/<id>.json dans un .msapr
    static bool ControlEntry(string name)
    {
        var path = name.Replace('\\', '/');
        return path.StartsWith("Controls/", StringComparison.OrdinalIgnoreCase) && path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
    }

    static void Collect(JsonObject node, Dictionary<string, IReadOnlyDictionary<string, string>> rules)
    {
        // L'objet App n'a pas de nom dans l'archive : c'est son gabarit qui le dit
        var name = Str(node["Name"]) ?? (Str(node["Template"]?["Name"]) == "appinfo" ? "App" : null);
        if (name != null && node["Rules"] is JsonArray list)
        {
            var props = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in list.OfType<JsonObject>())
            {
                var property = Str(item["Property"]);
                var script = Str(item["InvariantScript"]);
                if (property == null || string.IsNullOrEmpty(script)) continue;
                if (Str(item["Category"]) == "Behavior" || AppLoader.IsEvent(property)) continue;
                props[property] = script;
            }
            if (props.Count > 0) rules[name] = props;
        }
        foreach (var child in (node["Children"] as JsonArray)?.OfType<JsonObject>() ?? []) Collect(child, rules);
    }

    // Défauts des gabarits utilisés par l'app (References/Templates.json) : le XML du widget porte defaultValue pour chaque
    // propriété, pour la version précisée par l'app — le catalogue embarqué est une extraction d'un autre Studio (autres
    // valeurs, autres textes). Clé : « nom@version » et « nom » (repli sans version) ; valeur : propriété → formule.
    // Ne sont retenues que les valeurs lisibles comme telles : nombre, booléen, référence d'enum (Align.Left), texte entre
    // guillemets, « %Enum.RESERVED%.Valeur ». Les clés localisées (##Label_DefaultValue_Text##) et les valeurs vides sont
    // laissées au catalogue : l'archive ne porte pas les textes de Studio.
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Templates()
    {
        // Studio prend `phoneDefaultValue` sur une app téléphone, `defaultValue` sinon (tablette, web) : les deux sont dans le
        // gabarit, et ils diffèrent souvent (Size de ModernText : 15 sur tablette, 26 sur téléphone)
        var phone = Str(Read("Properties.json")?["DocumentAppType"]) == "Phone";
        var templates = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in Array(Read("References/Templates.json")?["UsedTemplates"]).OfType<JsonObject>())
        {
            if (Str(t["Name"]) is not { } name || Str(t["Template"]) is not { } xml) continue;
            XDocument doc;
            try { doc = XDocument.Parse(xml); } catch (System.Xml.XmlException) { continue; }
            var defaults = new Dictionary<string, string>(StringComparer.Ordinal);
            // Les propriétés du gabarit lui-même (« property ») et celles qu'il hérite (« includeProperty », où sont justement
            // Size, Width, Height des contrôles modernes)
            foreach (var p in doc.Descendants().Where(e => e.Name.LocalName is "property" or "includeProperty"))
            {
                var property = p.Attribute("name")?.Value;
                var declared = (phone ? p.Attribute("phoneDefaultValue")?.Value ?? p.Attribute("defaultValue")?.Value
                    : p.Attribute("defaultValue")?.Value);
                // Une valeur que le gabarit ne donne pas lisiblement (clé localisée « ##…## », expression compliquée) laisse
                // la propriété au défaut du catalogue
                if (property != null && Defaulted(declared) is { } value) defaults.TryAdd(property, value);
            }
            if (defaults.Count == 0) continue;
            templates.TryAdd(name, defaults);
            if (Str(t["Version"]) is { } version) templates[$"{name}@{version}"] = defaults;
        }
        return templates;
    }

    static readonly Regex NumberLiteral = new(@"^-?\d+(\.\d+)?$", RegexOptions.Compiled),
        ReferenceLiteral = new(@"^\w[\w.]*\.[\w()]+$", RegexOptions.Compiled),
        QuotedLiteral = new("^\".*\"$", RegexOptions.Compiled);

    // Valeur du gabarit retenue, en formule sans le « = » ; null : on garde celle du catalogue
    static string? Defaulted(string? value)
    {
        if (value is null or "" || value.StartsWith("##")) return null;
        if (value.StartsWith('%')) return Percent(value);
        return value is "true" or "false" || NumberLiteral.IsMatch(value) || ReferenceLiteral.IsMatch(value) || QuotedLiteral.IsMatch(value)
            ? value : null;
    }

    // %Enum.RESERVED%.Valeur → Enum.Valeur
    static string? Percent(string value)
    {
        var parts = value.Split("%");
        return parts.Length == 3 && parts[1].EndsWith(".RESERVED") && parts[2].StartsWith('.')
            ? parts[1][..^".RESERVED".Length] + parts[2] : null;
    }

    // JSON d'une entrée donnée (lecture unique, refermée par l'archive)
    JsonNode? Read(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        try { return JsonNode.Parse(stream); } catch (JsonException) { return null; }
    }

    // Sources de données (References/DataSources.json, au format écrit par Studio), thèmes modernes et limite de lignes de
    // données (Properties.json)
    public AppData Data()
    {
        var sources = new List<DataSource>();
        var connectors = new List<Connector>();
        var optionSets = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var optionValues = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        var booleanSets = new HashSet<string>(StringComparer.Ordinal);
        // Lignes des données d'exemple de l'app (StaticDataSourceInfo), par nom de source
        var sample = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>(StringComparer.Ordinal);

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
            if (type == "StaticDataSourceInfo")
            {
                // Données d'exemple créées par Studio (« ComboBoxSample ») : table typée par son mini-schéma, lignes en JSON
                // dans l'entrée. Rien à y écrire : la source est là, ses lignes au chargement.
                if (Columns(s["OrderedColumnNames"], Str(s["Schema"])) is { Count: > 0 } fields)
                {
                    sources.Add(new DataSource(name, null, fields));
                    if (Sample(s["Data"]) is { } rows) sample[name] = rows;
                }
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
                var columnType = TypeOf(a);
                // Colonnes techniques (xxxname, identifiant d'une image…) : absentes des formules, sauf l'image elle-même
                if (a["IsValidForRead"]?.GetValueKind() == JsonValueKind.False || (Str(a["AttributeOf"]) != null && columnType != ColumnType.Image)) continue;
                var column = new Column(logical, Display(logical, Label(a["DisplayName"])), columnType,
                    Required: Str(a["RequiredLevel"]?["Value"]) is "ApplicationRequired" or "SystemRequired" && a["IsValidForCreate"]?.GetValueKind() != JsonValueKind.False,
                    MaxLength: Number(a["MaxLength"]), MinValue: Number(a["MinValue"]), MaxValue: Number(a["MaxValue"]),
                    Integer: Str(a["AttributeType"]) is "Integer" or "BigInt");
                if (columnType == ColumnType.Lookup)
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
                if (columnType is ColumnType.Choice or ColumnType.Choices or ColumnType.Boolean)
                {
                    if (choices.TryGetValue($"{name}|{logical}", out var set))
                        column = column with { Type = columnType == ColumnType.Choices ? ColumnType.Choices : ColumnType.Choice, OptionSet = set };
                    else if (columnType != ColumnType.Boolean)
                        column = column with { Type = ColumnType.Untyped };
                }
                columns.Add(column with { Default = DefaultValue(a, column, optionValues) });
            }
            // Relations 1-N : table des lignes liées (Projet.'Tâches pp') ; Referencing : lookup visé (pptst_projet)
            foreach (var r in Array(meta["OneToManyRelationships"]))
            {
                var nav = Str(r?["ReferencedEntityNavigationPropertyName"]);
                if (nav != null && Str(names?[nav]) is { } display)
                    columns.Add(new Column(nav, display, ColumnType.Relation,[Str(r?["ReferencingEntity"])!], Referencing: Str(r?["ReferencingAttribute"])));
            }
            // Pièces jointes (table aux notes activées) : Studio les nomme « {Attachments} » dans sa table des noms
            if (Str(names?["{Attachments}"]) is { } attachments)
                columns.Add(new Column("{Attachments}", attachments, ColumnType.Attachments));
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
            sources[i] = self with { Columns = [.. self.Columns!, new Column(nav, display, ColumnType.ManyToMany,[other],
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
        return new AppData(sources, connectors, optionSets, optionValues, booleanSets, themes, sample,
            RowLimit: Number(Read("Properties.json")?["DefaultConnectedDataSourceMaxGetRowsCount"]) is { } limit and >= 1 ? (int)limit : 500);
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
        if (column.Type == ColumnType.Boolean) return kind is JsonValueKind.True or JsonValueKind.False ? kind == JsonValueKind.True : null;
        if (column.Type != ColumnType.Choice ||column.OptionSet == null || !optionValues.TryGetValue(column.OptionSet, out var labels)) return null;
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

    static ColumnType TypeOf(JsonObject a)
    {
        var typeName = Str(a["AttributeTypeName"]?["Value"]);
        return Str(a["AttributeType"]) switch
        {
            "String" or "Memo" or "EntityName" => ColumnType.Text,
            "Integer" or "BigInt" or "Decimal" or "Double" or "Money" => ColumnType.Number,
            "Boolean" => ColumnType.Boolean,
            "DateTime" => Str(a["Format"]) == "DateOnly" ? ColumnType.Date : ColumnType.DateTime,
            "Uniqueidentifier" => ColumnType.Guid,
            "Lookup" or "Customer" or "Owner" => ColumnType.Lookup,
            "Picklist" or "State" or "Status" => ColumnType.Choice,
            _ => typeName switch
            {
                "MultiSelectPicklistType" => ColumnType.Choices,
                "ImageType" => ColumnType.Image,
                "FileType" => ColumnType.File,
                _ => ColumnType.Untyped,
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

    // Colonnes d'une table d'exemple d'après son mini-schéma (« *[Value1:s, Value2:n] ») et l'ordre publié par Studio.
    // Types : s texte, n nombre, b booléen, d date-heure, t date, g guid ; autre (ou schéma illisible) : texte.
    static List<Column>? Columns(JsonNode? order, string? schema)
    {
        if (schema is not { Length: > 2 } || schema[0] != '*' || schema[1] != '[') return null;
        var end = schema.LastIndexOf(']');
        if (end <= 1) return null;
        var fields = Split(schema[2..end]);
        var columns = new List<Column>();
        foreach (var field in fields)
        {
            var at = field.LastIndexOf(':');
            if (at <= 0) continue;
            var name = field[..at].Trim();
            var type = field[(at + 1)..].Trim();
            columns.Add(new Column(name, null, type switch
            {
                "n" => ColumnType.Number, "b" => ColumnType.Boolean, "d" => ColumnType.DateTime, "t" => ColumnType.Date, "g" => ColumnType.Guid,
                _ => ColumnType.Text,
            }));
        }
        // Ordre des colonnes de Studio quand il porte les mêmes noms (le schéma ne dit rien de l'ordre voulu)
        var names = Array(order).Select(Str).OfType<string>().ToList();
        return names.Count == columns.Count && names.All(n => columns.Any(c => c.Name == n))
            ? names.Select(n => columns.First(c => c.Name == n)).ToList() : columns.Count > 0 ? columns : null;
    }

    // Éléments d'un schéma entre crochets, sans se laisser piéger par les virgules d'un record ou d'une table imbriqués
    static List<string> Split(string schema)
    {
        var parts = new List<string>();
        var depth = 0; var start = 0;
        for (var i = 0; i < schema.Length; i++)
        {
            var c = schema[i];
            if (c is '(' or '[') depth++;
            else if (c is ')' or ']') depth--;
            else if (c == ',' && depth == 0) { parts.Add(schema[start..i]); start = i + 1; }
        }
        parts.Add(schema[start..]);
        return parts;
    }

    // Lignes d'une table d'exemple : le JSON que Studio écrit dans « Data » (une chaîne), en valeurs simples
    static IReadOnlyList<IReadOnlyDictionary<string, object>>? Sample(JsonNode? data)
    {
        if (Str(data) is not { Length: > 0 } text) return null;
        JsonNode? parsed;
        try { parsed = JsonNode.Parse(text); } catch (JsonException) { return null; }
        var rows = new List<IReadOnlyDictionary<string, object>>();
        foreach (var node in parsed as JsonArray ?? [])
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var property in node as JsonObject ?? [])
                switch (property.Value?.GetValueKind())
                {
                    case JsonValueKind.String: values[property.Key] = property.Value!.GetValue<string>(); break;
                    case JsonValueKind.Number: values[property.Key] = property.Value!.GetValue<double>(); break;
                    case JsonValueKind.True: values[property.Key] = true; break;
                    case JsonValueKind.False: values[property.Key] = false; break;
                }
            if (values.Count > 0) rows.Add(values);
        }
        return rows.Count > 0 ? rows : null;
    }
}
