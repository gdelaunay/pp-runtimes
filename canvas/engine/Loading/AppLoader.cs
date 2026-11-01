// Lecture d'une canvas app (Src/*.pa.yaml, app.msapr, tests/*.yaml) : éléments (App, écrans, composants, contrôles)
// avec leurs propriétés typées d'après le catalogue, formules, sources de données, enums du catalogue.
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace PpFx;

sealed class AppLoader
{
    // Propriétés de l'App lisibles hors catalogue (App.Width…)
    static readonly Dictionary<string, string> AppOutputs = new()
    {
        ["Width"] = "Number", ["Height"] = "Number", ["Size"] = "Number", ["DesignWidth"] = "Number", ["DesignHeight"] = "Number", ["Theme"] = "Record",
    };

    // DataType des propriétés personnalisées → type du catalogue (Screen, Record, Table, média : non typés)
    static readonly Dictionary<string, string> ComponentTypes = new()
    {
        ["Text"] = "Text", ["Number"] = "Number", ["Currency"] = "Number", ["Boolean"] = "Boolean", ["DateAndTime"] = "DateTime", ["Color"] = "Color", ["Image"] = "Image",
    };

    // Propriétés de tout composant (instance et définition)
    static readonly (string Name, string Type)[] ComponentBase =
        [("X", "Number"), ("Y", "Number"), ("Width", "Number"), ("Height", "Number"), ("Visible", "Boolean"), ("Fill", "Color")];

    sealed record ComponentDef(
        Dictionary<string, string> Props,
        Dictionary<string, PropertyDef> InstanceInputs,
        Dictionary<string, PropertyDef> DefinitionInputs,
        Dictionary<string, ComponentFunction?> Functions);

    // Parent d'un contrôle : nom, écran, galerie ou formulaire dont la ligne est en portée (ThisItem), type et variante
    sealed record Container(string Name, string Screen, string? Scope, ControlDef? Control, string? Variant);

    readonly string _appDir;
    readonly Catalog _catalog = Catalog.Instance;
    readonly List<Element> _elements = [];
    readonly Dictionary<string, ComponentDef> _components = new(StringComparer.Ordinal);
    int _rules;

    AppLoader(string appDir) => _appDir = appDir;

    public static AppModel Load(string appDir)
    {
        var loader = new AppLoader(appDir);
        var src = Path.Combine(appDir, "Src");
        var files = Directory.EnumerateFiles(src, "*.pa.yaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(f => (File: f, Root: Parse(f))).ToList();
        foreach (var (_, root) in files) loader.ComponentDefinitions(root);
        foreach (var (_, root) in files) loader.AddFile(root);
        loader.AddTests();
        var msapr = Msapr.Find(appDir);
        var (sources, optionSets, booleanSets) = msapr?.DataSources() ?? ([], [], []);
        return new AppModel(loader._elements, loader._catalog.Enums(), sources, optionSets, booleanSets,
            msapr?.PowerFxV1 ?? false, ScreensOrder(files.FirstOrDefault(f => f.File.EndsWith("_EditorState.pa.yaml")).Root));
    }

    // Racine du document, null si le fichier n'est pas un YAML valide
    static YamlMappingNode? Parse(string file)
    {
        try
        {
            var stream = new YamlStream();
            using var reader = new StreamReader(file);
            stream.Load(reader);
            return stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode;
        }
        catch (YamlException) { return null; }
    }

    // Ordre des écrans de Studio (_EditorState.pa.yaml → ScreensOrder)
    static List<string>? ScreensOrder(YamlMappingNode? root) =>
        Get(Get(root, "EditorState"), "ScreensOrder") is YamlSequenceNode order ? order.Children.Select(n => Scalar(n) ?? "").ToList() : null;

    // ---- Composants ----

    // Composants locaux (ComponentDefinitions) : propriétés lisibles, entrées des instances et de la définition, fonctions
    // (Comp.Fn(x) typé, corps vérifié avec ses paramètres en portée). Où se trouve le corps et d'où la fonction s'appelle (relevé par compile_canvas) :
    //   OutputFunction : corps dans la définition, appel depuis l'app et le composant
    //   Action : corps (comportement) dans la définition, appel (comportement) depuis l'app
    //   InputFunction : corps sur l'instance, appel depuis le composant
    //   Event : corps (comportement) sur l'instance, appel (comportement) depuis le composant
    void ComponentDefinitions(YamlMappingNode? root)
    {
        foreach (var (name, def) in Pairs(Get(root, "ComponentDefinitions")))
        {
            if (Scalar(Get(def, "DefinitionType")) != "CanvasComponent") continue;
            var props = ComponentBase.ToDictionary(p => p.Name, p => p.Type);
            var instanceInputs = ComponentBase.ToDictionary(p => p.Name, p => new PropertyDef(p.Type));
            var definitionInputs = new Dictionary<string, PropertyDef>
            {
                ["Width"] = new("Number"), ["Height"] = new("Number"), ["Fill"] = new("Color"), ["OnReset"] = new("Behavior"),
            };
            var functions = new Dictionary<string, ComponentFunction?>();
            foreach (var (prop, p) in Pairs(Get(def, "CustomProperties")))
            {
                var type = DataType(Get(p, "DataType"));
                var returns = DataType(Get(p, "ReturnType"));
                var parameters = Parameters(p);
                switch (Scalar(Get(p, "PropertyKind")))
                {
                    case "Input":
                        props[prop] = type;
                        instanceInputs[prop] = new(type);
                        break;
                    case "Output":
                        props[prop] = type;
                        definitionInputs[prop] = new(type);
                        break;
                    case "OutputFunction":
                        functions[prop] = new(type, parameters, Scope: "all");
                        definitionInputs[prop] = new(type, Params: parameters);
                        break;
                    case "Action":
                        functions[prop] = new(returns, parameters, Behavior: true, Scope: "instance");
                        definitionInputs[prop] = new("Behavior", Params: parameters);
                        break;
                    case "InputFunction":
                        functions[prop] = new(type, parameters, Scope: "definition");
                        instanceInputs[prop] = new(type, Params: parameters);
                        break;
                    case "Event":
                        functions[prop] = new(returns, parameters, Behavior: true, Scope: "definition");
                        instanceInputs[prop] = new("Behavior", Params: parameters);
                        break;
                }
            }
            _components[name] = new ComponentDef(props, instanceInputs, definitionInputs, functions);
        }
    }

    static string DataType(YamlNode? node) => Scalar(node) is { } t && ComponentTypes.TryGetValue(t, out var type) ? type : "Untyped";

    // Paramètres d'une propriété fonction (Default ne rend pas le paramètre optionnel, vérifié par compile_canvas)
    static List<Parameter> Parameters(YamlNode prop) =>
        Get(prop, "Parameters") is YamlSequenceNode seq
            ? seq.Children.SelectMany(item => Pairs(item).Select(p => new Parameter(p.Key, DataType(Get(p.Value, "DataType"))))).ToList()
            : [];

    // ---- Éléments ----

    void AddFile(YamlMappingNode? root)
    {
        if (root == null) return;
        var (app, screen) = (_catalog.App, _catalog.Screen);
        if (Get(root, "App") is YamlMappingNode appNode)
        {
            var props = Readable(app.Inputs, app.Outputs);
            foreach (var (name, type) in AppOutputs) props[name] = type;
            Add(new Element("App", "app", "App", null, null, null, null, props, null, null), Get(appNode, "Properties"), app.Inputs);
        }
        foreach (var (name, node) in Pairs(Get(root, "Screens")))
        {
            Add(new Element(name, "screen", "Screen", null, name, null, null, Readable(screen.Inputs, screen.Outputs), null, null),
                Get(node, "Properties"), screen.Inputs);
            Children(Get(node, "Children"), new Container(name, name, null, null, null));
        }
        // Définition d'un composant : un écran dont les propriétés personnalisées (Comp.Prop) sont celles de l'élément
        foreach (var (name, node) in Pairs(Get(root, "ComponentDefinitions")))
        {
            if (!_components.TryGetValue(name, out var def)) continue;
            Add(new Element(name, "component", "Component", null, name, null, null, def.Props, null, def.Functions),
                Get(node, "Properties"), def.DefinitionInputs);
            Children(Get(node, "Children"), new Container(name, name, null, null, null));
        }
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
        var typeName = (Scalar(Get(node, "Control")) ?? "").Split('@')[0];
        // Instance d'un composant local ; sinon contrôle du catalogue, ou opaque
        if (typeName == "CanvasComponent" && _components.TryGetValue(Scalar(Get(node, "ComponentName")) ?? "", out var component))
        {
            Add(new Element(name, "control", "CanvasComponent", parent.Name, parent.Screen, parent.Scope, null, component.Props, null, component.Functions),
                Get(node, "Properties"), component.InstanceInputs);
            return;
        }
        var control = _catalog.Controls.GetValueOrDefault(typeName);
        var variant = Scalar(Get(node, "Variant"));
        var inputs = new Dictionary<string, PropertyDef>();
        var props = new Dictionary<string, string>();
        if (control != null)
        {
            var inGroup = parent.Control?.Name == "GroupContainer";
            var container = inGroup && parent.Variant == "AutoLayout" ? control.AutoLayoutInputs
                : inGroup && parent.Variant == "GridLayout" ? control.GridLayoutInputs : null;
            foreach (var group in new[] { control.Inputs, variant != null ? control.VariantInputs?.GetValueOrDefault(variant) : null, container })
                foreach (var (k, v) in group ?? []) inputs[k] = v;
            props = Readable(inputs, control.Outputs);
        }
        var replicates = control?.Nesting?.Replicates == true;
        var items = inputs.ContainsKey("Items") ? "Items" : inputs.ContainsKey("DataSource") ? "DataSource" : null;
        // Galerie : ThisItem pour ses propres formules (sauf Items) et ses descendants ; formulaire : pour ses cartes
        var ownScope = replicates && items == "Items" ? name : parent.Scope;
        var childScope = replicates ? name : parent.Scope;
        Add(new Element(name, "control", control?.Name, parent.Name, parent.Screen, ownScope, items, props, null, null),
            Get(node, "Properties"), inputs, unknownControl: control == null);
        Children(Get(node, "Children"), new Container(name, parent.Screen, childScope, control, variant));
    }

    // Propriétés lisibles (entrées et sorties, hors propriétés d'action) et leur type ; la première définition l'emporte
    static Dictionary<string, string> Readable(params Dictionary<string, PropertyDef>?[] maps)
    {
        var props = new Dictionary<string, string>();
        foreach (var map in maps)
            foreach (var (name, def) in map ?? [])
                if (def.Type is not ("Behavior" or "Formulas") && !IsEvent(name)) props.TryAdd(name, def.ModelType);
        return props;
    }

    static bool IsEvent(string property) => property.Length > 2 && property.StartsWith("On") && char.IsUpper(property[2]);

    void Add(Element element, YamlNode? properties, IReadOnlyDictionary<string, PropertyDef>? inputs, bool unknownControl = false)
    {
        var rules = new List<Rule>();
        foreach (var (property, node) in Pairs(properties))
        {
            if (Scalar(node) is not { } value || !value.StartsWith('=')) continue;
            var def = inputs?.GetValueOrDefault(property);
            // Propriété hors catalogue : formule sans type attendu.
            // Propriétés d'action : Behavior pour App et Screen ; le catalogue des contrôles type les On… en Boolean
            var behavior = def?.Type == "Behavior" || IsEvent(property);
            var parameters = def?.Params?.ToDictionary(p => p.Name, p => p.Type);
            rules.Add(new Rule(NextId(), property, value[1..], behavior, unknownControl || behavior || def == null ? null : def.ModelType, parameters));
        }
        var set = rules.Select(r => r.Property).ToHashSet();
        var defaults = (inputs ?? new Dictionary<string, PropertyDef>()).Where(p => p.Value.Default != null && !set.Contains(p.Key))
            .ToDictionary(p => p.Key, p => p.Value.Default!);
        _elements.Add(element with { Rules = rules, Defaults = defaults.Count > 0 ? defaults : null });
    }

    string NextId() => (_rules++).ToString();

    // ---- Tests ----

    // Tests Test Studio (tests/*.yaml, _app.yaml) : formules d'action d'un élément « test », sans symbole ni Self.
    // Étape : formule seule (scalaire) ou { Description, Formula } ; pas de '=' en tête
    void AddTests()
    {
        var dir = Path.Combine(_appDir, "tests");
        if (!Directory.Exists(dir)) return;
        var rules = new List<Rule>();
        void Formula(string property, YamlNode? node)
        {
            if (Scalar(node) is { } text && text.Trim().Length > 0) rules.Add(new Rule(NextId(), property, text, true, null));
        }
        foreach (var file in Directory.EnumerateFiles(dir, "*.yaml").Order(StringComparer.Ordinal))
        {
            if (Parse(file) is not { } root) continue;
            if (Path.GetFileName(file) == "_app.yaml")
            {
                foreach (var (key, value) in Pairs(root)) Formula(key, value);
                continue;
            }
            if (Get(root, "Cases") is not YamlSequenceNode cases) continue;
            foreach (var c in cases.Children.OfType<YamlMappingNode>())
                if (Get(c, "Steps") is YamlSequenceNode steps)
                    for (var i = 0; i < steps.Children.Count; i++)
                    {
                        var step = steps.Children[i];
                        Formula($"étape {i + 1}", step is YamlMappingNode ? Get(step, "Formula") : step);
                    }
        }
        _elements.Add(new Element("Tests", "test", null, null, null, null, null, [], rules, null));
    }

    // ---- YAML ----

    static YamlNode? Get(YamlNode? node, string key) =>
        node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

    static string? Scalar(YamlNode? node) => node is YamlScalarNode s ? s.Value : null;

    static IEnumerable<(string Key, YamlNode Value)> Pairs(YamlNode? node) =>
        node is YamlMappingNode map ? map.Children.Select(p => (Scalar(p.Key) ?? "", p.Value)) : [];
}
