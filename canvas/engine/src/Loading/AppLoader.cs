// Lecture d'une canvas app (Src/*.pa.yaml, *.msapr) : éléments (App, écrans, composants, contrôles) avec leurs
// propriétés typées d'après le catalogue et leurs formules, sources de données, enums du catalogue. Les composants des
// bibliothèques importées (libraries/<Lib>/Src/Components) sont lus comme des composants locaux.
using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using PpCanvas.Model;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace PpCanvas.Loading;

sealed class AppLoader
{
    // DataType des propriétés personnalisées → type du catalogue (Screen, Record, Table, média : non typés)
    static readonly Dictionary<string, string> ComponentTypes = new()
    {
        ["Text"] = "Text", ["Number"] = "Number", ["Currency"] = "Number", ["Boolean"] = "Boolean", ["DateAndTime"] = "DateTime", ["Color"] = "Color", ["Image"] = "Image",
    };

    // Propriétés de tout composant (instance et définition)
    static readonly (string Name, string Type)[] ComponentBase =
        [("X", "Number"), ("Y", "Number"), ("Width", "Number"), ("Height", "Number"), ("Visible", "Boolean"), ("Fill", "Color")];

    internal AppLoader(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? rules = null,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? templates = null,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? gridColumns = null)
    {
        _rules = rules ?? Empty;
        _templates = templates ?? Empty;
        _gridColumns = gridColumns ?? new Dictionary<string, IReadOnlyList<string>>();
    }

    // Colonnes des DataGrid, lues dans l'archive (Msapr.GridColumns)
    readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _gridColumns;

    static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Empty =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();
    static readonly IReadOnlyDictionary<string, string> NoStrings = new Dictionary<string, string>();

    static readonly IReadOnlyDictionary<string, ComponentFunction> NoFunctions = new Dictionary<string, ComponentFunction>();
    static readonly IReadOnlyDictionary<string, PropertyDef> NoInputs = new Dictionary<string, PropertyDef>();
    static readonly IReadOnlyDictionary<string, PropertyDef> NoOutputs = new Dictionary<string, PropertyDef>();

    sealed record ComponentDef(
        Dictionary<string, string> Props,
        Dictionary<string, PropertyDef> InstanceInputs,
        Dictionary<string, PropertyDef> DefinitionInputs,
        Dictionary<string, ComponentFunction> Functions);

    // Contenant d'un contrôle : nom, écran, galerie ou formulaire dont la ligne est en portée (ThisItem), type et variante
    sealed record Container(string Name, string Screen, string? Scope, ControlDef? Control, string? Variant);

    readonly Catalog _catalog = Catalog.Instance;
    readonly List<Element> _elements = [];
    readonly Dictionary<string, ComponentDef> _components = new(StringComparer.Ordinal);
    // Règles écrites par Studio dans le .msapp et défauts de ses gabarits (Msapr) : ce que l'app vaut réellement, plutôt que
    // les défauts du catalogue embarqué ; absents d'un .msapr, le catalogue reprend la main
    readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _rules;
    readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _templates;

    // App lue depuis un chemin : dossier dépaqueté (Src/*.pa.yaml, *.msapr), dossier d'export classique (manifest.json +
    // un seul .msapp rangé quelque part dessous), archive .msapp — mêmes entrées que le .msapr, sans le préfixe msapp/ —
    // ou .zip d'export (le dossier classique compressé : le .msapp unique dessous est extrait puis suivi).
    // Une app en archive ne porte ni tests/ ni libraries/ : les bibliothèques ne passent alors que par --libraries.
    public static CanvasApp Load(string path, string? libraries = null)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full) && !Directory.Exists(full)) throw new FileNotFoundException(T($"{full} : chemin introuvable"));
        if (full.EndsWith(".msapp", StringComparison.OrdinalIgnoreCase)) return LoadArchive(full, libraries);
        if (full.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(full)) return LoadExportZip(full, libraries);
        var src = Path.Combine(full, "Src");
        if (Directory.Exists(src))
        {
            var files = Directory.EnumerateFiles(src, "*.pa.yaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
                .Select(f => (File: f, Root: Parse(f))).ToList();
            using var msapr = Msapr.Find(full);
            return Build(files, msapr, libraries ?? Path.Combine(full, "..", "..", "libraries"));
        }
        if (FindMsapp(full) is { } msapp) return LoadArchive(msapp, libraries);
        throw new DirectoryNotFoundException(T($"{full} : dossier Src absent, ce n'est pas une canvas app"));
    }

    // Archive .msapp : Src/*.pa.yaml en tête d'entrée, Msapr ouvert sur l'archive elle-même (les lectures Msapr finissent
    // par suffixe, le préfixe msapp/ du .msapr n'est pas nécessaire)
    static CanvasApp LoadArchive(string msapp, string? libraries)
    {
        using var zip = ZipFile.OpenRead(msapp);
        var files = zip.Entries
            .Where(e => IsSource(e.FullName))
            .OrderBy(e => e.FullName.Replace('\\', '/'), StringComparer.Ordinal)
            .Select(e => (File: $"{Path.GetFileName(msapp)}!{e.FullName.Replace('\\', '/')}", Root: Parse(e, msapp)))
            .ToList();
        if (files.Count == 0) throw new InvalidDataException(T($"{msapp} : aucun Src/*.pa.yaml dans l'archive, ce n'est pas une canvas app"));
        return Build(files, new Msapr(zip), libraries);
    }

    // Zip d'export (dossier classique compressé) : manifest.json + Microsoft.PowerApps/apps/<id>/<guid>-document.msapp.
    // Un seul .msapp comme au dossier ; extrait dans le cache d'empreinte, la voie archive ordinaire reprend.
    static CanvasApp LoadExportZip(string zipPath, string? libraries)
    {
        using var outer = ZipFile.OpenRead(zipPath);
        var found = outer.Entries.Where(e => e.FullName.Replace('\\', '/').EndsWith(".msapp", StringComparison.OrdinalIgnoreCase))
            .Take(2).ToList();
        if (found.Count == 0) throw new InvalidDataException(T($"{zipPath} : aucun .msapp dans l'archive d'export"));
        if (found.Count > 1) throw new InvalidDataException(T($"{zipPath} : plusieurs .msapp dans l'archive d'export, on ne devine pas"));
        // Taille déclarée dans le zip falsifiable : la limite se vérifie aussi en lisant
        if (found[0].Length > MaxExtractedBytes) throw TooLarge(zipPath);
        using var inner = new MemoryStream();
        using (var stream = found[0].Open())
        {
            var buffer = new byte[81920];
            for (int read; (read = stream.Read(buffer)) > 0;)
            {
                if (inner.Length + read > MaxExtractedBytes) throw TooLarge(zipPath);
                inner.Write(buffer, 0, read);
            }
        }
        return LoadArchive(Staging.Stage(inner.ToArray(), Path.GetFileName(found[0].FullName.Replace('\\', '/'))), libraries);
    }

    // .msapp extrait d'un zip d'export : borne contre une bombe de décompression
    const long MaxExtractedBytes = 512L * 1024 * 1024;

    static InvalidDataException TooLarge(string zipPath) =>
        new(T($"{zipPath} : .msapp décompressé au-delà de {MaxExtractedBytes / 1024 / 1024} Mo"));

    // Pièce commune des deux voies : définitions de composants d'abord (les bibliothèques s'y ajoutent), fichiers de l'app
    // ensuite, puis App défaut, règles de type et rendu
    static CanvasApp Build(List<(string File, YamlMappingNode? Root)> files, Msapr? msapr, string? librariesDir)
    {
        var loader = msapr == null ? new AppLoader() : new AppLoader(msapr.Rules(), msapr.Templates(), msapr.GridColumns());
        foreach (var (_, root) in files) loader.ComponentDefinitions(root);
        // Composants des bibliothèques importées (libraries/<Lib>/Src/Components, structure d'un projet pp-toolkit) : chargés
        // comme des composants locaux. Une définition de l'app du même nom l'emporte
        var library = librariesDir == null ? []
            : LibraryRoots(librariesDir, files.Select(f => f.Root))
                .Select(root => (Root: root, Names: loader.ComponentDefinitions(root, unique: true))).ToList();
        foreach (var (_, root) in files) loader.AddFile(root);
        foreach (var (root, names) in library) loader.AddFile(root, names);

        var editorState = files.FirstOrDefault(f => f.File.EndsWith("_EditorState.pa.yaml", StringComparison.OrdinalIgnoreCase)).Root;
        var screens = loader._elements.Where(e => e.Kind == ElementKind.Screen).Select(e => e.Name).ToList();
        var layout = msapr?.Layout() ?? AppLayout.Default;
        if (!loader._elements.Any(e => e.Kind == ElementKind.App)) loader.App(null, loader._catalog.App);
        loader.ApplyAppDefaults(layout.Screens);
        loader.OrderColumns();
        return new CanvasApp(loader._elements, ScreensOrder(editorState, screens), msapr?.Data() ?? AppData.Empty, loader._catalog.Enums(),
            layout, msapr?.Media() ?? [], msapr?.ErrorHandling() ?? true);
    }

    // Colonnes d'une `DataTable` dans leur ordre d'affichage (relevé du player) : `Order` croissant, −1 par défaut, égalités dans
    // l'ordre du YAML. Chaque colonne reprend la place d'une colonne de la même table, le reste des éléments ne bouge pas.
    void OrderColumns()
    {
        static double Order(Element column) =>
            double.TryParse(column.Formulas.GetValueOrDefault("Order")?.Text ?? column.Defaults.GetValueOrDefault("Order"), CultureInfo.InvariantCulture, out var order) ? order : -1;

        foreach (var table in _elements.Where(e => e.Control is "DataTable" or "DataGrid").ToList())
        {
            var slots = Enumerable.Range(0, _elements.Count).Where(i => _elements[i].Parent == table.Name && _elements[i].Control == "DataTableColumn").ToList();
            var ordered = slots.Select(i => _elements[i]).OrderBy(Order).ToList();
            for (var k = 0; k < slots.Count; k++) _elements[slots[k]] = ordered[k];
        }
    }

    // Source d'un fichier pa.yaml dans l'archive : sous Src/, l'un ou l'autre des séparateurs
    static bool IsSource(string entry)
    {
        var path = entry.Replace('\\', '/');
        return path.StartsWith("Src/", StringComparison.OrdinalIgnoreCase) && path.EndsWith(".pa.yaml", StringComparison.OrdinalIgnoreCase);
    }

    // Un dossier que le chargeur ouvre : Src dépaqueté, .msapp seul à la racine, ou dossier d'export classique
    // (manifest.json + un .msapp unique sous Microsoft.PowerApps/apps). Même règle pour la page (Folders.IsApp) et
    // pour le chargement : ce que l'explorateur marque ouvrable s'ouvre, rien de plus.
    public static bool LooksLikeApp(string dir)
    {
        var src = Path.Combine(dir, "Src");
        return (Directory.Exists(src) && Directory.EnumerateFiles(src, "*.pa.yaml").Any()) || FindMsapp(dir) != null;
    }

    // Le .msapp du dossier, s'il n'y en a qu'un à la racine — sinon sous le manifeste d'export, où deux font un refus.
    // Le balayage profond ne se paie que sur les dossiers d'export reconnus
    static string? FindMsapp(string dir)
    {
        var top = Directory.EnumerateFiles(dir, "*.msapp").Take(2).ToList();
        if (top.Count == 1) return top[0];
        if (top.Count > 1) return null;
        if (!File.Exists(Path.Combine(dir, "manifest.json"))) return null;
        var apps = Path.Combine(dir, "Microsoft.PowerApps", "apps");
        if (!Directory.Exists(apps)) return null;
        var found = Directory.EnumerateFiles(apps, "*.msapp", SearchOption.AllDirectories).Take(2).ToList();
        return found.Count == 1 ? found[0] : null;
    }

    // Les règles que Studio pose selon le type de l'app (minima d'écran, seuils de taille) deviennent des défauts de l'App :
    // les formules par défaut du catalogue les lisent (Screen.Width = Max(App.Width, App.MinScreenWidth), Screen.Size…).
    // Une formule que l'app pose elle-même sur ces propriétés l'emporte (Execution.Runtime.Formula).
    void ApplyAppDefaults(ScreenRules rules)
    {
        var index = _elements.FindIndex(e => e.Kind == ElementKind.App);
        var app = _elements[index];
        var defaults = new Dictionary<string, string>(app.Defaults, StringComparer.Ordinal)
        {
            ["MinScreenWidth"] = Number(rules.MinWidth),
            ["MinScreenHeight"] = Number(rules.MinHeight),
            ["SizeBreakpoints"] = "[" + string.Join(", ", rules.SizeBreakpoints.Select(Number)) + "]",
        };
        _elements[index] = app with { Defaults = defaults };
    }

    static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

    // Racines des .pa.yaml des composants des bibliothèques dont l'app, ou un composant d'une bibliothèque lue, a des instances
    // (ComponentLibraryUniqueName) ; bibliothèque absente du dossier : aucune racine, ses instances restent opaques
    static List<YamlMappingNode?> LibraryRoots(string librariesDir, IEnumerable<YamlMappingNode?> roots)
    {
        var files = new List<YamlMappingNode?>();
        var pending = new Queue<string>(roots.SelectMany(Libraries));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (pending.TryDequeue(out var name))
        {
            var components = Path.Combine(librariesDir, name, "Src", "Components");
            if (!seen.Add(name) || !Directory.Exists(components)) continue;
            foreach (var root in Directory.EnumerateFiles(components, "*.pa.yaml").Order(StringComparer.Ordinal).Select(Parse))
            {
                files.Add(root);
                foreach (var lib in Libraries(root)) pending.Enqueue(lib);
            }
        }
        return files;
    }

    // Noms de bibliothèques cités par les instances d'un fichier
    static IEnumerable<string> Libraries(YamlNode? node) => node switch
    {
        YamlMappingNode map => map.Children.SelectMany(p =>
            Scalar(p.Key) == "ComponentLibraryUniqueName" && Scalar(p.Value) is { } lib ? new[] { lib } : Libraries(p.Value)),
        YamlSequenceNode seq => seq.Children.SelectMany(Libraries),
        _ => [],
    };

    static YamlMappingNode? Parse(string file) => Parse(() => new StreamReader(file), file);

    static YamlMappingNode? Parse(ZipArchiveEntry entry, string archive) => Parse(() => new StreamReader(entry.Open()), $"{archive}!{entry.FullName}");

    static YamlMappingNode? Parse(Func<StreamReader> open, string display)
    {
        try
        {
            var stream = new YamlStream();
            using var reader = open();
            stream.Load(reader);
            return stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode;
        }
        catch (YamlException e) { throw InvalidYaml(display, e); }
    }

    public static InvalidDataException InvalidYaml(string file, YamlException e) =>
        new(T($"{file} (ligne {e.Start.Line}) : YAML invalide, {(e.InnerException ?? e).Message}"), e);

    // Ordre des écrans de Studio (_EditorState.pa.yaml → ScreensOrder), puis les écrans qu'il ne cite pas
    static List<string> ScreensOrder(YamlMappingNode? editorState, List<string> screens)
    {
        var order = Get(Get(editorState, "EditorState"), "ScreensOrder") is YamlSequenceNode seq
            ? seq.Children.Select(Scalar).Where(s => s != null && screens.Contains(s)).Select(s => s!).ToList()
            : [];
        return [.. order, .. screens.Except(order)];
    }

    // ---- Composants ----

    // Composants locaux (ComponentDefinitions) : propriétés lisibles, entrées des instances et de la définition, fonctions.
    // Où se trouve le corps d'une fonction et d'où elle s'appelle (relevé par compile_canvas) :
    //   OutputFunction : corps dans la définition, appel depuis l'app et le composant
    //   Action : corps (comportement) dans la définition, appel (comportement) depuis l'app
    //   InputFunction : corps sur l'instance, appel depuis le composant
    //   Event : corps (comportement) sur l'instance, appel (comportement) depuis le composant
    // Définitions d'un fichier ; unique (fichier de bibliothèque) : une définition déjà lue l'emporte. Noms retenus
    HashSet<string> ComponentDefinitions(YamlMappingNode? root, bool unique = false)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, def) in Pairs(Get(root, "ComponentDefinitions")))
        {
            if (Scalar(Get(def, "DefinitionType")) != "CanvasComponent") continue;
            if (unique && _components.ContainsKey(name)) continue;
            var props = ComponentBase.ToDictionary(p => p.Name, p => p.Type);
            var instanceInputs = ComponentBase.ToDictionary(p => p.Name, p => new PropertyDef(p.Type));
            var definitionInputs = new Dictionary<string, PropertyDef>
            {
                ["Width"] = new("Number"), ["Height"] = new("Number"), ["Fill"] = new("Color"), ["OnReset"] = new("Behavior"),
            };
            var functions = new Dictionary<string, ComponentFunction>();
            foreach (var (prop, p) in Pairs(Get(def, "CustomProperties")))
            {
                var type = DataType(Get(p, "DataType"));
                var returns = DataType(Get(p, "ReturnType"));
                var parameters = Parameters(p);
                // Valeur par défaut d'une entrée, corps par défaut d'une fonction de l'instance : formule de l'instance à défaut
                var fallback = Scalar(Get(p, "Default")) is ['=', .. var f] ? f : null;
                switch (Scalar(Get(p, "PropertyKind")))
                {
                    case "Input":
                        props[prop] = type;
                        instanceInputs[prop] = new(type, fallback);
                        break;
                    case "Output":
                        props[prop] = type;
                        definitionInputs[prop] = new(type);
                        break;
                    case "OutputFunction":
                        functions[prop] = new(type, parameters, false, FunctionScope.All);
                        definitionInputs[prop] = new(type, Params: parameters);
                        break;
                    case "Action":
                        functions[prop] = new(returns, parameters, true, FunctionScope.Instance);
                        definitionInputs[prop] = new("Behavior", Params: parameters);
                        break;
                    case "InputFunction":
                        functions[prop] = new(type, parameters, false, FunctionScope.Definition);
                        instanceInputs[prop] = new(type, fallback, Params: parameters);
                        break;
                    case "Event":
                        functions[prop] = new(returns, parameters, true, FunctionScope.Definition);
                        instanceInputs[prop] = new("Behavior", fallback, Params: parameters);
                        break;
                }
            }
            _components[name] = new ComponentDef(props, instanceInputs, definitionInputs, functions);
            names.Add(name);
        }
        return names;
    }

    static string DataType(YamlNode? node) => Scalar(node) is { } t && ComponentTypes.TryGetValue(t, out var type) ? type : "Untyped";

    // Paramètres d'une propriété fonction (Default ne rend pas le paramètre optionnel, vérifié par compile_canvas)
    static List<Parameter> Parameters(YamlNode prop) =>
        Get(prop, "Parameters") is YamlSequenceNode seq
            ? seq.Children.SelectMany(item => Pairs(item).Select(p => new Parameter(p.Key, DataType(Get(p.Value, "DataType"))))).ToList()
            : [];

    // ---- Éléments ----

    // library : définitions retenues d'un fichier de bibliothèque (App et écrans ignorés, définitions écartées sautées)
    void AddFile(YamlMappingNode? root, HashSet<string>? library = null)
    {
        if (root == null) return;
        if (library == null)
        {
            var (app, screen) = (_catalog.App, _catalog.Screen);
            if (Get(root, "App") is YamlMappingNode appNode) App(Get(appNode, "Properties"), app);
            foreach (var (name, node) in Pairs(Get(root, "Screens")))
            {
                Add(name, ElementKind.Screen, "Screen", null, name, null, null, Readable(screen.Inputs, screen.Outputs), NoFunctions,
                    Get(node, "Properties"), screen.Inputs ?? NoInputs, screen.Outputs);
                Children(Get(node, "Children"), new Container(name, name, null, null, null));
            }
        }
        // Définition d'un composant : un écran dont les propriétés personnalisées (Comp.Prop) sont celles de l'élément
        foreach (var (name, node) in Pairs(Get(root, "ComponentDefinitions")))
        {
            if (library != null && !library.Contains(name)) continue;
            if (!_components.TryGetValue(name, out var def)) continue;
            Add(name, ElementKind.Component, "Component", null, name, null, null, def.Props, def.Functions, Get(node, "Properties"), def.DefinitionInputs);
            Children(Get(node, "Children"), new Container(name, name, null, null, null));
        }
    }

    // Objet App : propriétés du catalogue (pas de Size : elle n'existe pas dans Power Apps, relevé) et les formules de ses
    // Properties. Studio écrit toujours un nœud App ; un projet qui n'en a pas en a quand même un objet : les formules par
    // défaut des écrans lisent ses propriétés (Max(App.Width, App.MinScreenWidth), Screen.Size)
    void App(YamlNode? properties, ControlDef app)
    {
        var props = Readable(app.Inputs, app.Outputs);
        Add("App", ElementKind.App, "App", null, null, null, null, props, NoFunctions, properties, app.Inputs ?? NoInputs, app.Outputs);
    }

    void Children(YamlNode? seq, Container parent)
    {
        if (seq is not YamlSequenceNode items) return;
        foreach (var item in items.Children)
            foreach (var (name, node) in Pairs(item)) Control(name, node, parent);
    }

    void Control(string name, YamlNode node, Container parent)
    {
        if (node is not YamlMappingNode) return;
        var reference = Scalar(Get(node, "Control")) ?? "";
        var typeName = reference.Split('@')[0];
        // Instance d'un composant (local, ou de bibliothèque dont la définition a été trouvée) ; sinon contrôle du catalogue,
        // ou opaque (type inconnu)
        var componentName = Scalar(Get(node, "ComponentName")) ?? "";
        if (typeName == "CanvasComponent" && _components.TryGetValue(componentName, out var component))
        {
            Add(name, ElementKind.Control, "CanvasComponent", parent.Name, parent.Screen, parent.Scope, null, component.Props, component.Functions,
                Get(node, "Properties"), component.InstanceInputs, component: componentName);
            return;
        }
        // Colonne d'une Table OneGrid : gabarit interne absent du catalogue, chargée en colonne de table de données
        if (typeName == "TableDataField" && parent.Control?.Name == "Table")
        {
            TableField(name, Get(node, "Properties"), parent);
            return;
        }
        var control = _catalog.Controls.GetValueOrDefault(typeName);
        var variant = Scalar(Get(node, "Variant"));
        var inputs = new Dictionary<string, PropertyDef>();
        var props = new Dictionary<string, string>();
        if (control != null)
        {
            // Entrées : celles du contrôle, de sa variante et de son conteneur (disposition automatique ou grille)
            var inGroup = parent.Control?.Name == "GroupContainer";
            var container = inGroup && parent.Variant == "AutoLayout" ? control.AutoLayoutInputs
                : inGroup && parent.Variant == "GridLayout" ? control.GridLayoutInputs : null;
            foreach (var group in new[] { control.Inputs, variant != null ? control.VariantInputs?.GetValueOrDefault(variant) : null, container })
                foreach (var (k, v) in group ?? []) inputs[k] = v;
            props = Readable(inputs, control.Outputs);
        }
        // DataGrid (colonnes de l'archive) et Table OneGrid (enfants TableDataField) : leurs colonnes sont leur modèle, répété
        // par ligne, comme une DataTable
        var replicates = control?.Nesting?.Replicates == true || typeName is "DataGrid" or "Table";
        var items = inputs.ContainsKey("Items") ? "Items" : inputs.ContainsKey("DataSource") ? "DataSource" : null;
        // Galerie : ThisItem pour ses propres formules (sauf Items) et ses descendants ; formulaire : pour ses cartes.
        // Liste moderne (replicates faux) : ThisItem par ligne pour ses propres formules (ItemDisplayText), sans répliquer d'enfants
        var perRow = replicates || inputs.ContainsKey("ItemDisplayText") || control?.Name is "ModernAvatarGroup" or "ModernCardGallery";
        var ownScope = perRow && items == "Items" ? name : parent.Scope;
        var childScope = replicates ? name : parent.Scope;
        // Galerie imbriquée : ses Items dans la portée de la galerie ou du formulaire qui l'englobe
        var outerScope = ownScope == name ? parent.Scope : null;
        if (typeName == "ModernDataGridColumn" && variant == "DateTime") DateTimeColumn(Get(node, "Properties"));
        if (control?.Name is "BarChart" or "LineChart" or "PieChart" or "Legend") ChartItems(name, control, Get(node, "Properties"));
        if (control?.Name is "ViewIn3D") PinItems(control, Get(node, "Properties"));
        Add(name, ElementKind.Control, control?.Name, parent.Name, parent.Screen, ownScope, items, props, NoFunctions, Get(node, "Properties"), inputs,
            control?.Outputs, outerScope: outerScope, template: Template(reference), variant: variant, metadataKey: Scalar(Get(node, "MetadataKey")));
        Children(Get(node, "Children"), new Container(name, parent.Screen, childScope, control, variant));
        if (typeName == "DataGrid") GridColumns(name, parent.Screen);
    }

    // Colonnes d'un DataGrid, que seule l'archive porte (Msapr.GridColumns) : chacune devient une colonne de table de données
    // (DataTableColumn) — en-tête DisplayName, cellule Text(ThisItem.<FieldName>) (relevé : tout type rendu en texte, booléen en
    // « true »/« false », variante textualViewCard) ; Width, AutoWidth, Order, IsHyperlink viennent de ses règles
    void GridColumns(string grid, string screen)
    {
        if (!_gridColumns.TryGetValue(grid, out var columns) || _catalog.Controls.GetValueOrDefault("DataTableColumn") is not { } column) return;
        foreach (var name in columns)
        {
            var rules = _rules.GetValueOrDefault(name) ?? NoStrings;
            var field = Unquote(rules.GetValueOrDefault("FieldName"));
            if (field == null) continue;
            var properties = new YamlMappingNode
            {
                { "FieldDisplayName", "=" + (rules.GetValueOrDefault("DisplayName") ?? rules["FieldName"]) },
                { "Text", $"=Text(ThisItem.'{field.Replace("'", "''")}')" },
            };
            Add(name, ElementKind.Control, column.Name, grid, screen, grid, null, Readable(column.Inputs, column.Outputs), NoFunctions, properties,
                column.Inputs ?? NoInputs, column.Outputs);
        }
    }

    // Colonne d'une Table OneGrid (TableDataField, relevé : FieldDisplayName, FieldName, FieldType, Order) : une colonne de
    // table de données, en-tête FieldDisplayName, FieldName (tri) et FieldType (mise en forme par le front) ; sans FieldName,
    // ignorée. Cellule selon FieldType : date (D, d) en ISO local, nombre et devise (n, $) en nombre invariant, multi-choix
    // (*[…]) valeurs jointes par « , », sinon Text du champ
    void TableField(string name, YamlNode? properties, Container table)
    {
        if (_catalog.Controls.GetValueOrDefault("DataTableColumn") is not { } column
            || properties is not YamlMappingNode map || Scalar(Get(map, "FieldName")) is not { } rule
            || Unquote(rule.TrimStart('=')) is not { } field) return;
        var type = Unquote(Scalar(Get(map, "FieldType"))?.TrimStart('=')) ?? "s";
        var value = $"ThisItem.'{field.Replace("'", "''")}'";
        var text = type switch
        {
            // Champ vide : cellule vide (Text d'un blank formaté donnerait « 0 » ou 1899-12-30)
            "D" or "d" => $"If(IsBlank({value}), \"\", Text({value}, \"yyyy-mm-ddThh:mm:ss\"))",
            "n" or "$" => $"If(IsBlank({value}), \"\", Text({value}, \"0.##########\", \"en-US\"))",
            _ when type.StartsWith("*[", StringComparison.Ordinal) => $"Concat({value}, Text(Value), \", \")",
            _ => $"Text({value})",
        };
        var cell = new YamlMappingNode
        {
            { "FieldDisplayName", Scalar(Get(map, "FieldDisplayName")) ?? "=" + rule.TrimStart('=') },
            { "FieldName", rule },
            { "FieldType", $"=\"{type.Replace("\"", "\"\"")}\"" },
            { "Text", "=" + text },
        };
        var inputs = new Dictionary<string, PropertyDef>(column.Inputs ?? []) { ["FieldType"] = new("Text") };
        Add(name, ElementKind.Control, column.Name, table.Name, table.Screen, table.Scope, null, Readable(inputs, column.Outputs), NoFunctions, cell,
            inputs, column.Outputs);
    }

    // Colonne date-heure d'une ModernDataGrid : le player ignore son Text et affiche le champ FieldName à son format (relevé) ;
    // la cellule publie la date en ISO local, que le front met au format de la locale
    static void DateTimeColumn(YamlNode? properties)
    {
        if (properties is not YamlMappingNode map || Scalar(Get(map, "FieldName")) is not { } rule || Unquote(rule.TrimStart('=')) is not { } field) return;
        map.Children[new YamlScalarNode("Text")] = new YamlScalarNode($"=Text(ThisItem.'{field.Replace("'", "''")}', \"yyyy-mm-ddThh:mm:ss\")");
    }

    // Colonnes d'un graphique ou d'une légende : Studio écrit Items et une formule par colonne lue (Items.Labels,
    // Items.Series1…9, Items.Series pour un secteur, Items.Value pour une légende), évaluée sur chaque ligne. Items devient
    // Items et ces colonnes, nommées « __Labels »… (le front les lit ; Selected et SelectedItems les retirent). SeriesLabels
    // d'un histogramme ou d'une courbe : le nom des colonnes de séries, NumberOfSeries au plus, « Series1 » sans colonne ;
    // d'un secteur : le libellé de chaque ligne, 100 au plus (relevé et code du player)
    static void ChartItems(string name, ControlDef control, YamlNode? properties)
    {
        if (properties is not YamlMappingNode map) return;
        var columns = map.Children.Select(p => (Key: Scalar(p.Key) ?? "", Rule: Scalar(p.Value)))
            .Where(p => p.Key.StartsWith("Items.", StringComparison.Ordinal) && p.Rule?.StartsWith('=') == true)
            .Select(p => (Column: p.Key[6..], Formula: p.Rule![1..])).ToList();
        foreach (var (column, _) in columns) map.Children.Remove(new YamlScalarNode("Items." + column));
        if (columns.Count == 0) return;
        var items = Scalar(Get(map, "Items")) is { } rule && rule.StartsWith('=') ? rule[1..] : control.Inputs?.GetValueOrDefault("Items")?.Default;
        if (items == null) return;
        var projected = $"AddColumns({items}, {string.Join(", ", columns.Select(c => $"'__{c.Column}', {c.Formula}"))})";
        map.Children[new YamlScalarNode("Items")] = new YamlScalarNode("=" + projected);
        if (control.Name == "PieChart")
            map.Children[new YamlScalarNode("SeriesLabels")] = new YamlScalarNode($"=ForAll(FirstN({projected}, 100), {{Value: Text(ThisRecord.'__Labels')}})");
        else if (control.Name != "Legend")
        {
            var series = Enumerable.Range(1, 9).Select(i => columns.FirstOrDefault(c => c.Column == $"Series{i}").Formula).TakeWhile(f => f != null)
                .Select(f => $"{{Value: \"{f!.Trim().Trim('\'').Replace("\"", "\"\"")}\"}}").ToList();
            map.Children[new YamlScalarNode("SeriesLabels")] = new YamlScalarNode(series.Count == 0 ? "=Table({Value: \"Series1\"})"
                : $"=FirstN(Table({string.Join(", ", series)}), {name}.NumberOfSeries)");
        }
    }

    // Épingles d'un objet 3D : PinsX/Y/Z sont des formules évaluées sur chaque ligne d'Items (relevé : « ThisItem.X », écrit
    // ThisRecord dans une projection), qui deviennent les colonnes « __PinsX/Y/Z » d'Items (le front les lit ; Selected et
    // SelectedItems les retirent)
    static void PinItems(ControlDef control, YamlNode? properties)
    {
        if (properties is not YamlMappingNode map) return;
        var pins = new[] { "PinsX", "PinsY", "PinsZ" }
            .Select(p => (Name: p, Rule: Scalar(Get(map, p))))
            .Where(p => p.Rule?.StartsWith('=') == true)
            .Select(p => (p.Name, Formula: ThisRecord(p.Rule![1..]))).ToList();
        foreach (var (name, _) in pins) map.Children.Remove(new YamlScalarNode(name));
        if (pins.Count == 0) return;
        var items = Scalar(Get(map, "Items")) is { } rule && rule.StartsWith('=') ? rule[1..] : control.Inputs?.GetValueOrDefault("Items")?.Default;
        if (items == null) return;
        map.Children[new YamlScalarNode("Items")] =
            new YamlScalarNode($"=AddColumns({items}, {string.Join(", ", pins.Select(p => $"'__{p.Name}', {p.Formula}"))})");
    }

    // `ThisItem` de Studio → `ThisRecord`, le nom de la ligne dans une projection (AddColumns)
    static string ThisRecord(string formula) => Regex.Replace(formula, @"\bThisItem\b", "ThisRecord");

    // Texte d'une règle « "…" » (guillemets doublés à l'intérieur) ; null si ce n'en est pas un
    static string? Unquote(string? rule) =>
        rule is { Length: >= 2 } && rule[0] == '"' && rule[^1] == '"' ? rule[1..^1].Replace("\"\"", "\"") : null;

    // Défauts du gabarit de l'app pour une référence « Type@version » (le nom du catalogue, en minuscules dans l'archive)
    IReadOnlyDictionary<string, string> Template(string reference)
    {
        var at = reference.IndexOf('@');
        var name = (at < 0 ? reference : reference[..at]).ToLowerInvariant();
        return _templates.GetValueOrDefault(at < 0 ? name : reference.ToLowerInvariant())
            ?? _templates.GetValueOrDefault(name) ?? NoStrings;
    }

    // Propriétés lisibles (entrées et sorties, hors propriétés d'action) et leur type ; la première définition l'emporte
    static Dictionary<string, string> Readable(params Dictionary<string, PropertyDef>?[] maps)
    {
        var props = new Dictionary<string, string>();
        foreach (var map in maps)
            foreach (var (name, def) in map ?? [])
                if (def.Type is not ("Behavior" or "Formulas")) props.TryAdd(name, TypeOf(def));
        return props;
    }

    // Type du modèle : nom du catalogue, Enum:<nom> pour un enum
    static string TypeOf(PropertyDef def) =>
        def.Type == "Enum" && def.Enum is { } name ? $"Enum:{name}" : def.Type ?? "Untyped";

    internal static bool IsEvent(string property) => property.Length > 2 && property.StartsWith("On", StringComparison.Ordinal) && char.IsUpper(property[2]);



    void Add(string name, ElementKind kind, string? control, string? parent, string? screen, string? itemScope, string? items,
        IReadOnlyDictionary<string, string> props, IReadOnlyDictionary<string, ComponentFunction> functions,
        YamlNode? properties, IReadOnlyDictionary<string, PropertyDef> inputs, IReadOnlyDictionary<string, PropertyDef>? outputs = null,
        string? component = null, string? outerScope = null, IReadOnlyDictionary<string, string>? template = null, string? variant = null,
        string? metadataKey = null)
    {
        var formulas = new Dictionary<string, Formula>();
        foreach (var (property, node) in Pairs(properties))
        {
            if (Scalar(node) is not { } value || !value.StartsWith('=')) continue;
            var def = inputs.GetValueOrDefault(property);
            // Propriété d'action : Behavior au catalogue ; hors catalogue (contrôle opaque), d'après son nom
            var behavior = def == null ? IsEvent(property) : def.Type == "Behavior";
            formulas[property] = new Formula(value[1..], behavior, def?.Params?.ToDictionary(p => p.Name, p => p.Type));
        }
        // Formules par défaut des propriétés sans formule : la règle que Studio a écrite dans le .msapp, sinon le défaut du
        // gabarit de l'app, sinon celui du catalogue (entrées et sorties : Screen.Size et Screen.Orientation sont des sorties).
        var rules = _rules.GetValueOrDefault(name) ?? NoStrings;
        var defaults = new Dictionary<string, string>();
        foreach (var (property, def) in inputs.Concat(outputs ?? NoOutputs))
        {
            if (formulas.ContainsKey(property)) continue;
            if ((rules.GetValueOrDefault(property) ?? template?.GetValueOrDefault(property) ?? def.Default) is { } value) defaults.TryAdd(property, value);
        }
        _elements.Add(new Element(name, kind, control, parent, screen, itemScope, items, props, formulas, defaults, functions, component, outerScope, variant, metadataKey));
    }

    // ---- YAML ----

    static YamlNode? Get(YamlNode? node, string key) =>
        node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

    static string? Scalar(YamlNode? node) => node is YamlScalarNode s ? s.Value : null;

    static IEnumerable<(string Key, YamlNode Value)> Pairs(YamlNode? node) =>
        node is YamlMappingNode map ? map.Children.Select(p => (Scalar(p.Key) ?? "", p.Value)) : [];
}
