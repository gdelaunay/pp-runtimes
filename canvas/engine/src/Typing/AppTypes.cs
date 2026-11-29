// Types d'une app, que Studio déduit sans déclaration : symboles (contrôles, écrans, sources, enums, fonctions des
// composants et de l'utilisateur), variables globales (Set), de contexte (UpdateContext, Navigate), collections (Collect),
// formules nommées et lignes des galeries et formulaires, inférés par passes successives sur toutes les formules.
// Le runtime évalue ensuite chaque formule avec les symboles finaux (Globals, Contexts).
// Figé après construction : le runtime de dev partage les types d'une app entre ses sessions, qui le lisent en parallèle.
using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.Binding;
using Microsoft.PowerFx.Core.Functions;
using Microsoft.PowerFx.Core.Localization;
using Microsoft.PowerFx.Core.Parser;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Core.Utils;
using Microsoft.PowerFx.Functions;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;
using Formula = PpCanvas.Model.Formula;

namespace PpCanvas.Typing;

// Formule d'action hors de tout élément (étape de test…), typée dans la portée de l'app. Locals : enregistrements propres
// à la formule (TestCaseResult…)
sealed record Script(string Text, RecordType? Locals = null);

sealed class AppTypes
{
    // Syntaxe des formules : en-US (séparateur virgule), comme les sources pa.yaml
    static readonly CultureInfo EnUs = new("en-US");
    const int MaxPasses = 5;

    // Formule à typer : d'un élément (Owner) ou script
    sealed record Source(Element? Owner, string Property, Formula Formula, RecordType? Locals);

    readonly CanvasApp _app;
    readonly List<Source> _sources;
    readonly StudioEngine _engine;
    readonly Dictionary<string, Element> _elements;
    readonly Dictionary<string, FormulaType> _enums = new(StringComparer.Ordinal);
    readonly Dictionary<string, TableType> _tables;
    // Noms connus mais non typés : sources opaques, contrôles hors catalogue
    readonly HashSet<string> _opaque = new(StringComparer.Ordinal);

    // Inféré au fil des passes ; un nom déclaré sans type connu (null) est différé
    readonly Dictionary<string, FormulaType?> _globals = new(StringComparer.Ordinal);
    readonly Dictionary<string, FormulaType?> _collections = new(StringComparer.Ordinal);
    readonly Dictionary<string, FormulaType?> _named = new(StringComparer.Ordinal);
    readonly Dictionary<string, Dictionary<string, FormulaType?>> _contexts = new(StringComparer.Ordinal);
    readonly Dictionary<string, FormulaType?> _items = new(StringComparer.Ordinal);
    // Propriétés « Table » ou « Record » nu du catalogue hors lignes (DefaultSelectedItems, Default…) : type de leur formule
    readonly Dictionary<string, FormulaType?> _propTypes = new(StringComparer.Ordinal);
    // Celles dont la formule rend un type connu du mauvais genre : le repli opaque est définitif, pas la peine d'attendre
    readonly HashSet<string> _opaqueProps = new(StringComparer.Ordinal);
    readonly Dictionary<string, RecordType> _records = new(StringComparer.Ordinal);

    public CanvasApp App => _app;
    public PowerFxConfig Config { get; }
    // Symboles de l'app : objets globaux, sources, éléments, formules nommées, variables et collections typées
    // Pannes du typage (exception inattendue de Power Fx ou du moteur) : la déclaration ou la formule est ignorée, la panne gardée
    public List<string> Faults { get; } = [];
    public SymbolTable Globals { get; }
    // Propriétés de chaque élément, par nom : celles que le moteur évalue et publie, lisibles en formule ou non (Readable)
    public IReadOnlyDictionary<string, RecordType> Properties { get; }
    // Thèmes modernes : PowerAppsTheme (le thème par défaut) et ceux de References/ModernThemes.json
    public IReadOnlyList<string> Themes => [.. new[] { "PowerAppsTheme" }.Concat(_app.Data.Themes.Select(t => t.Name)).Distinct()];

    readonly ConcurrentDictionary<string, RecordValue> _themeValues = new(StringComparer.Ordinal);

    // Valeurs d'un thème moderne (record, non publié tel quel : le moteur évalue les formules qui le lisent). Calculées une
    // fois par nom. Un nom que l'archive ne décrit pas — PowerAppsTheme, ou un thème retiré de l'app — vaut le thème par
    // défaut : sans clé, donc la rampe statique de Fluent.
    public RecordValue ThemeValue(string name) => _themeValues.GetOrAdd(name,
        n => Types.ThemeValue(_app.Data.Themes.FirstOrDefault(t => t.Name == n) ?? new ModernTheme(n)));
    // Variables de contexte de chaque écran
    public IReadOnlyDictionary<string, SymbolTable> Contexts { get; }
    // Tables Dataverse de l'app
    public IReadOnlyDictionary<string, TableType> Tables => _tables;
    // Formules nommées de App.Formulas, dans l'ordre de déclaration
    public IReadOnlyList<(string Name, string Text)> NamedFormulas { get; }
    // Corps des fonctions utilisateur de App.Formulas (le runtime y relève les noms lus)
    public IReadOnlyDictionary<string, string> UserFunctions => _userFunctions;
    readonly Dictionary<string, string> _userFunctions = new(StringComparer.Ordinal);

    public AppTypes(CanvasApp app, IEnumerable<Script>? scripts = null)
    {
        _app = app;
        _elements = app.Elements.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _sources = [.. app.Elements.SelectMany(e => e.Formulas.Select(f => new Source(e, f.Key, f.Value, null))),
            // Propriétés « Table » ou « Record » nu sans formule : leur défaut aussi est inféré (Items = ComboBoxSample…)
            .. app.Elements.SelectMany(e => e.Props.Where(p => p.Value is "Table" or "Record" && e.Defaults.TryGetValue(p.Key, out _))
                .Select(p => new Source(e, p.Key, new Formula(e.Defaults[p.Key], false), null))),
            .. (scripts ?? []).Select(s => new Source(null, "", new Formula(s.Text, true), s.Locals))];

        // Fonctions du moteur que Studio expose, avant la lecture des enums (MatchOptions, JSONFormat…)
        Config = new PowerFxConfig(Features.PowerFxV1);
        Config.EnableSetFunction();
        Config.SymbolTable.EnableMutationFunctions();
        Config.EnableRegExFunctions();
        Config.EnableJsonFunctions();
        Config.EnableParseJSONFunction();

        // Enums du moteur (Color, StartOfWeek…) : déjà dans Config, on retient leur type exact pour les propriétés
        // Enum:<nom> — sans elles le type retombe sur Opaque et le moteur refuse d'y contraindre la valeur d'enum
        foreach (var symbol in Config.EnumStore.EnumSymbols) _enums[symbol.EntityName.Value] = symbol.FormulaType;
        var builtIn = new HashSet<string>(_enums.Keys);
        var enums = new Dictionary<string, IEnumerable<string>>();
        foreach (var (name, values) in CanvasLibrary.Enums) enums[name] = values;
        foreach (var (name, values) in app.Enums) enums[name] = enums.TryGetValue(name, out var v) ? v.Union(values) : values;
        foreach (var (name, values) in enums.Where(e => !builtIn.Contains(e.Key)))
        {
            var os = Types.MakeOptionSet(name, values);
            _enums[name] = os.FormulaType;
            Config.AddOptionSet(os);
        }
        var dataOptionSets = new Dictionary<string, OptionSet>(StringComparer.Ordinal);
        foreach (var (name, values) in app.Data.OptionSets)
        {
            if (_enums.ContainsKey(name) || builtIn.Contains(name)) continue;
            var os = Types.MakeOptionSet(name, values, boolean: app.Data.BooleanOptionSets.Contains(name));
            dataOptionSets[name] = os;
            Config.AddOptionSet(os);
        }

        _tables = Types.DataSources(app.Data.Sources, dataOptionSets);
        foreach (var s in app.Data.Sources.Where(s => !_tables.ContainsKey(s.Name))) _opaque.Add(s.Name);
        foreach (var e in app.Elements.Where(e => e.Kind == ElementKind.Control && e.Control == null)) _opaque.Add(e.Name);

        CanvasLibrary.AddFunctions(Config, new StudioEngine(Config));
        foreach (var connector in app.Data.Connectors)
            foreach (var operation in connector.Operations)
                Config.AddFunction(ConnectorFunction.Create(connector, operation));
        _engine = new StudioEngine(Config);

        AddComponentFunctions();
        AddUserDefinitions();
        NamedFormulas = [.. _sources.Where(s => s.Owner?.Kind == ElementKind.App && s.Property == "Formulas").SelectMany(s => NamedFormulaTexts(s.Formula.Text))];
        for (var pass = 0; pass < MaxPasses; pass++)
            if (!Infer()) break;

        _records.Clear(); // les records de l'inférence portent des propriétés différées : le type final les remplace
        Globals = Symbols(final: true);
        Properties = _app.Elements.ToDictionary(e => e.Name, e => Record(e, final: true), StringComparer.Ordinal);
        Contexts = _contexts.ToDictionary(c => c.Key, c => ContextTable(c.Key, c.Value, final: true), StringComparer.Ordinal);
        // Fonctions propres à l'exécution (réécritures de Set, Calendar, Clock), hors du typage
        CanvasLibrary.AddRuntimeFunctions(Config);
    }

    // ---- Déclarations ----

    // Fonctions des composants, dans l'espace de noms de la définition et/ou de chaque instance (Comp.Fn(x)) selon leur portée :
    // hors de cet espace, l'appel est une fonction inconnue
    void AddComponentFunctions()
    {
        foreach (var e in _app.Elements)
            foreach (var (name, fn) in e.Functions)
            {
                var here = e.Kind == ElementKind.Component ? FunctionScope.Definition : FunctionScope.Instance;
                if (fn.Scope != FunctionScope.All && fn.Scope != here) continue;
                var parameters = fn.Params.Select(p => Types.Property(p.Type, _enums)._type).ToArray();
                try { Config.AddFunction(new ComponentFunctionInfo(e.Name, name, Types.Property(fn.Returns, _enums)._type, parameters, fn.Behavior)); }
                catch (Exception ex) { Faults.Add(T($"fonction {e.Name}.{name} : {ex}")); }
            }
    }

    // Arguments vérifiés et convertis comme pour une fonction standard (Text et Boolean acceptés pour Number, vérifié par compile_canvas).
    // Exécution : confiée à l'ICanvasHost sous le nom « composant.fonction »
    sealed class ComponentFunctionInfo(string component, string name, DType returns, DType[] parameters, bool behavior)
        : BuiltinFunction(new DPath().Append(new DName(component)), name, name, (_) => name, FunctionCategories.Behavior,
            returns, 0, parameters.Length, parameters.Length, parameters), IFunctionInvoker
    {
        readonly int _arity = parameters.Length;

        public Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel) =>
            info.FunctionServices?.GetService(typeof(ICanvasHost)) is ICanvasHost host
                ? host.InvokeAsync($"{component}.{Name}", info.Args, info.ReturnType)
                : Task.FromResult<FormulaValue>(FormulaValue.NewError(new ExpressionError { Message = T($"{component}.{Name} : pas de runtime"), Kind = ErrorKind.NotSupported }, info.ReturnType));

        public override bool IsSelfContained => !behavior;

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures()
        {
            yield return Enumerable.Repeat<TexlStrings.StringGetter>(_ => Name, _arity).ToArray();
        }
    }

    // Types utilisateur (Personne := Type({Nom: Text})) et fonctions utilisateur (Nom(x: Number): Number = …) de App.Formulas
    void AddUserDefinitions()
    {
        foreach (var source in _sources.Where(s => s.Owner?.Kind == ElementKind.App && s.Property == "Formulas"))
        {
            var parsed = ParseFormulas(source.Formula.Text);
            if (parsed.DefinedTypes.Any())
            {
                var types = DefinedTypeResolver.ResolveTypes(parsed.DefinedTypes, ReadOnlySymbolTable.Compose(Config.SymbolTable, ReadOnlySymbolTable.PrimitiveTypesTableInstance), out _);
                Config.SymbolTable.AddTypes(types);
            }
            if (!parsed.UDFs.Any()) continue;
            foreach (var udf in parsed.UDFs.Where(u => u.IsParseValid))
            {
                var span = udf.Body.GetCompleteSpan();
                _userFunctions[udf.Ident.Name.Value] = source.Formula.Text[span.Min..span.Lim];
            }
            _engine.Current = null;
            foreach (var udf in UserDefinedFunction.CreateFunctions(parsed.UDFs.Where(u => u.IsParseValid), _engine.CreateResolver(), out _))
                try { Config.SymbolTable.AddFunction(udf); } catch (Exception ex) { Faults.Add(T($"fonction {udf.Name} : {ex}")); }
        }
    }

    static ParseUserDefinitionResult ParseFormulas(string text) => UserDefinitions.Parse(text,
        new ParserOptions { NumberIsFloat = true, Culture = EnUs, AllowEqualOnlyNamedFormulas = true, AllowsSideEffects = true }, Features.PowerFxV1);

    // App.Formulas : formules nommées (Nom = expression;)
    static IEnumerable<(string Name, string Text)> NamedFormulaTexts(string text) =>
        ParseFormulas(text).NamedFormulas.Select(nf =>
        {
            var span = nf.Formula.ParseTree.GetCompleteSpan();
            return (nf.Ident.Name.Value, text[span.Min..span.Lim]);
        });

    // ---- Symboles ----

    // En cours d'inférence, les noms sans type connu sont différés ; à la fin (final), seuls les noms typés sont déclarés
    SymbolTable Symbols(bool final)
    {
        var g = new SymbolTable { DebugName = "app" };
        CanvasLibrary.AddGlobals(g);
        foreach (var (name, type) in _tables) g.AddVariable(name, type, mutable: true);
        if (!final)
        {
            foreach (var name in _opaque) TryAdd(g, name, FormulaType.Deferred);
        }
        foreach (var theme in Themes) TryAdd(g, theme, Types.Theme());
        foreach (var e in _app.Elements) TryAdd(g, e.Symbol, Readable(e, final));
        // Médias de l'app : un nom par image (un élément du même nom l'emporte). Le moteur refuse DType.Image comme type de
        // variable globale (UnsupportedType) : le nom est un texte, et c'est le type de la propriété qui dit si une valeur
        // désigne un média (Runtime.Controls.Media)
        foreach (var media in _app.Media) TryAdd(g, media.Name, FormulaType.String);
        Declare(g, _named, final);
        Declare(g, _globals, final, mutable: true);
        Declare(g, _collections, final, mutable: true);
        return g;
    }

    SymbolTable ContextTable(string screen, Dictionary<string, FormulaType?> vars, bool final)
    {
        var table = new SymbolTable { DebugName = screen };
        Declare(table, vars, final, mutable: true);
        return table;
    }

    static void Declare(SymbolTable table, Dictionary<string, FormulaType?> types, bool final, bool mutable = false)
    {
        foreach (var (name, type) in types)
            if (type != null || !final) TryAdd(table, name, type ?? FormulaType.Deferred, mutable);
    }

    static void TryAdd(SymbolTable table, string name, FormulaType type, bool mutable = false)
    {
        if (table.TryLookupSlot(name, out _)) return;
        try { table.AddVariable(name, type, mutable); } catch (ArgumentException) { }
    }

    TableType? Items(string name) => _items.TryGetValue(name, out var t) ? t as TableType : null;

    // Lignes d'une galerie ou d'un formulaire (type de ThisItem), d'après ses Items ou son DataSource
    public TableType? ItemsOf(string name) => Items(name);

    // Propriétés de galerie illisibles en formule (relevé Studio, trois variantes : le label qui les lit est en erreur) ;
    // le moteur les évalue et les publie quand même (Properties)
    static readonly HashSet<string> GalleryHidden = ["TemplateSize", "ShowScrollbar", "ShowNavigation", "NavigationStep", "Transition", "WrapCount"];

    // Record d'un élément vu des formules : ses propriétés, moins celles illisibles
    RecordType Readable(Element e, bool final)
    {
        var record = Record(e, final);
        if (e.Control != "Gallery") return record;
        return record.FieldNames.Where(f => !GalleryHidden.Contains(f))
            .Aggregate(RecordType.Empty(), (r, f) => r.Add(f, record.GetFieldType(f)));
    }

    // Record d'un élément : ses propriétés typées ; Selected, AllItems… d'après les lignes de ses Items
    RecordType Record(Element e, bool final)
    {
        if (_records.TryGetValue(e.Name, out var cached)) return cached;
        var record = RecordType.Empty();
        var items = Items(e.Name);
        foreach (var (prop, type) in e.Props)
        {
            var t = (prop, items) switch
            {
                ("ActiveScreen", _) when e.Kind == ElementKind.App => ScreenRecord(final),
                ("Selected", not null) when e.IsGallery => SelectedRecord(e, items.ToRecord(), final),
                // Graphique : la ligne sans les colonnes lues (« __Labels »…), avec Value ; Selected avec Color et Label (Runtime.Charts)
                ("Selected", not null) when e.Control is "BarChart" or "PieChart" =>
                    ChartRow(items).Add("Color", FormulaType.Color).Add("Label", FormulaType.String),
                ("SelectedItems", not null) when e.Control is "BarChart" or "LineChart" => ChartRow(items).ToTable(),
                // Objet 3D : la ligne d'Items sans les colonnes lues (« __PinsX »…), avec ou sans sélection (Runtime.View3D)
                ("Selected", not null) when e.Control == "ViewIn3D" => PinRow(items),
                ("SelectedItems", not null) when e.Control == "ViewIn3D" => PinRow(items).ToTable(),
                ("Selected" or "LastSubmit" or "Updates", not null) => items.ToRecord(),
                ("SelectedItems" or "AllItems", not null) => items,
                // Pièces jointes : nom et URI de chaque fichier (relevé : Name, et Value dont Len vaut 55)
                ("Attachments", _) when e.Control == "Attachments" => Types.AttachmentsType,
                // Pièces jointes modernes : même forme supposée (non relevée, le contrôle n'a été vu qu'à vide)
                ("Attachments", _) when e.Control == "ModernAttachments" => Types.AttachmentsType,
                // Pièces jointes modernes : LastError typé ; les trois « Last…File » n'exposent aucune colonne (relevé Studio :
                // « Aucune suggestion », un ThisItem.Name sur une galerie d'Attachments est refusé)
                ("LastError", _) when e.Control == "ModernAttachments" => Types.AttachmentErrorType,
                ("LastAddedFile" or "LastRemovedFile" or "LastSelectedFile", _) when e.Control == "ModernAttachments" => RecordType.Empty(),
                ("Barcodes", _) when e.Control == "BarcodeReader" => Types.BarcodesType,
                ("AvailableDevices", _) when e.Control == "Camera" => Types.DevicesType,
                _ => type is "Table" or "Record" ? TableProperty(e, prop, items, final) : Types.Property(type, _enums),
            };
            // Type différé : le champ est absent du record pendant l'inférence (le moteur refuse un champ Deferred) —
            // une lecture attend le type inféré au lieu de figer un type en aval
            try { record = record.Add(prop, t); } catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { }
        }
        if (e.Kind == ElementKind.App && !e.Props.ContainsKey("ActiveScreen")) record = record.Add("ActiveScreen", ScreenRecord(final));
        // Réécritures de Patch et Collect avec Galerie.Selected : ligne seule ; ligne et valeurs des contrôles copiées
        if (e.IsGallery && items != null)
            record = record.Add("__Row", items.ToRecord()).Add("__Copy", SelectedRecord(e, items.ToRecord(), final));
        return _records[e.Name] = record;
    }

    static RecordType ChartRow(TableType items) =>
        items.FieldNames.Where(f => !f.StartsWith("__", StringComparison.Ordinal) && f != "Value")
            .Aggregate(RecordType.Empty(), (r, f) => r.Add(f, items.GetFieldType(f))).Add("Value", FormulaType.Number);

    static RecordType PinRow(TableType items) =>
        items.FieldNames.Where(f => !f.StartsWith("__", StringComparison.Ordinal))
            .Aggregate(RecordType.Empty(), (r, f) => r.Add(f, items.GetFieldType(f)));

    // Propriété « Table » ou « Record » nu : son schéma vient de l'app (formule ou défaut, inféré). Sans type inféré :
    // différée pendant l'inférence si une formule peut encore le donner (absente du record, une lecture ne fige pas un type
    // en aval), opaque sinon et à la fin — une formule qui n'y entre pas part en erreur publiée, comme avant
    FormulaType TableProperty(Element e, string prop, TableType? items, bool final) =>
        prop == e.Items && items != null ? items
        : _propTypes.TryGetValue(e.Name + "." + prop, out var t) && t != null ? t
        : !final && (e.Formulas.ContainsKey(prop) || e.Defaults.ContainsKey(prop)) && !_opaqueProps.Contains(e.Name + "." + prop) ? FormulaType.Deferred
        : Types.Opaque;

    // Selected d'une galerie : la ligne, et les contrôles du modèle (Galerie.Selected.txtNom.Text : vérifié dans Studio)
    RecordType SelectedRecord(Element gallery, RecordType row, bool final)
    {
        foreach (var c in TemplateControls(gallery))
            if (!row.FieldNames.Contains(c.Name))
                try { row = row.Add(c.Name, Record(c, final)); } catch (ArgumentException) { }
        return row;
    }

    // Contrôles du modèle d'une galerie (galeries imbriquées comprises)
    public IEnumerable<Element> TemplateControls(Element gallery) =>
        _app.Elements.Where(c => c.Name != gallery.Name && c.Kind == ElementKind.Control
            && (c.ItemScope == gallery.Name || c.IsGallery && c.OuterScope == gallery.Name));

    // App.ActiveScreen : propriétés d'un écran et Name (vérifié par compile_canvas)
    FormulaType ScreenRecord(bool final) =>
        _app.Elements.FirstOrDefault(s => s.Kind == ElementKind.Screen) is { } screen ? Record(screen, final).Add("Name", FormulaType.String) : Types.Opaque;

    // Portée d'une formule : paramètres, enregistrements locaux, ThisItem (Studio n'expose pas les colonnes de la ligne
    // sans ThisItem.), variables de contexte de l'écran ; Self et Parent via le moteur
    ReadOnlySymbolTable Scope(Source source, ReadOnlySymbolTable globals)
    {
        var local = new SymbolTable { DebugName = "formula" };
        var tables = new List<ReadOnlySymbolTable> { local };
        foreach (var (name, type) in source.Formula.Params ?? new Dictionary<string, string>()) TryAdd(local, name, Types.Property(type, _enums));
        if (source.Locals != null) tables.Add(ReadOnlySymbolTable.NewFromRecord(source.Locals));

        var e = source.Owner;
        var scope = e?.ItemScope;
        // Items d'une galerie : ThisItem de la galerie qui l'englobe
        if (scope == e?.Name && source.Property == e?.Items) scope = e?.OuterScope;
        if (scope != null)
        {
            if (Items(scope) is { } items)
            {
                var row = items.ToRecord();
                // Galerie : la ligne expose aussi IsSelected
                if (_elements.TryGetValue(scope, out var owner) && owner.Items == "Items" && !row.FieldNames.Contains("IsSelected"))
                    row = row.Add("IsSelected", FormulaType.Boolean);
                local.AddVariable("ThisItem", row);
            }
            else local.AddVariable("ThisItem", FormulaType.Deferred);
        }

        if (e?.Screen != null && _contexts.TryGetValue(e.Screen, out var ctx)) tables.Add(ContextTable(e.Screen, ctx, final: false));
        tables.Add(globals);
        return ReadOnlySymbolTable.Compose([.. tables]);
    }

    CheckResult? Check(Source source, string text, bool behavior, ReadOnlySymbolTable globals)
    {
        try
        {
            var e = source.Owner;
            var symbols = Scope(source, globals);
            _engine.Current = symbols;
            _engine.SelfType = e == null || e.Kind == ElementKind.App ? null : Readable(e, final: false);
            _engine.ParentType = e?.Parent != null && _elements.TryGetValue(e.Parent, out var parent) ? Readable(parent, final: false) : null;
            var check = new CheckResult(_engine).SetText(text, new ParserOptions { AllowsSideEffects = behavior, NumberIsFloat = true, Culture = EnUs })
                .SetBindingInfo(symbols);
            check.ApplyErrors();
            return check;
        }
        catch (Exception ex)
        {
            var fault = T($"typage de {source.Owner?.Name} « {text} » : {ex}");
            if (!Faults.Contains(fault)) Faults.Add(fault);
            return null;
        }
    }

    // ---- Inférence ----

    // Une passe : types des variables, formules nommées et Items d'après les formules ; true si quelque chose a changé
    bool Infer()
    {
        var changed = false;
        var globals = Symbols(final: false);
        foreach (var source in _sources)
        {
            if (source.Owner?.Kind == ElementKind.App && source.Property == "Formulas")
            {
                foreach (var (name, text) in NamedFormulaTexts(source.Formula.Text))
                {
                    var nf = Check(source, text, false, globals);
                    changed |= Merge(_named, name, nf?.Binding is { } nb ? Known(nb.GetType(nf.Parse.Root)) : null);
                }
                continue;
            }
            var check = Check(source, source.Formula.Text, source.Formula.Behavior, globals);
            if (check?.Binding is not { } binding) continue;

            var e = source.Owner;
            // Propriétés « Table » ou « Record » nu : le type de leur formule fait le schéma ; Items (ou DataSource) : les lignes
            if (e != null && e.Props.GetValueOrDefault(source.Property) is "Table" or "Record")
            {
                var key = e.Name + "." + source.Property;
                var type = Known(binding.GetType(check.Parse.Root));
                if (type != null && (e.Props[source.Property] == "Table" ? type.IsTable : type.IsRecord))
                    changed |= source.Property == e.Items ? Merge(_items, e.Name, type) : Merge(_propTypes, key, type);
                else if (type != null) _opaqueProps.Add(key);
            }

            if (!source.Formula.Behavior) continue;
            foreach (var call in Calls(check.Parse.Root))
            {
                var args = call.Args.ChildNodes;
                switch (call.Head.Name.Value)
                {
                    case "Set" when args.Count == 2 && args[0] is FirstNameNode v:
                        changed |= Merge(_globals, v.Ident.Name.Value, Known(binding.GetType(args[1])));
                        break;
                    case "UpdateContext" when args.Count == 1 && e?.Screen != null:
                        changed |= Context(e.Screen, args[0], binding);
                        break;
                    case "Navigate" when args.Count == 3 && args[0] is FirstNameNode screen:
                        changed |= Context(screen.Ident.Name.Value, args[2], binding);
                        break;
                    case "Collect" or "ClearCollect" when args.Count >= 2 && args[0] is FirstNameNode c && !_tables.ContainsKey(c.Ident.Name.Value):
                        changed |= Merge(_collections, c.Ident.Name.Value, null);
                        foreach (var item in args.Skip(1))
                        {
                            // Record : ses champs connus seulement — un champ non typé (Form1.LastSubmit.Titre, record sans
                            // schéma) ne_pollue pas la colonne, les autres écritures lui donnent leur type
                            if (item is RecordNode record)
                            {
                                var fields = new List<TypedName>();
                                for (var i = 0; i < record.Ids.Count; i++)
                                    if (Known(binding.GetType(record.ChildNodes[i])) is { } field && field.Kind != DKind.UntypedObject)
                                        fields.Add(new TypedName(field, record.Ids[i].Name));
                                if (fields.Count > 0) changed |= Merge(_collections, c.Ident.Name.Value, DType.CreateTable([.. fields]));
                                continue;
                            }
                            if (Known(binding.GetType(item)) is not { } it) continue;
                            var rows = it.IsTable ? it : it.IsRecord ? it.ToTable() : DType.CreateTable(new TypedName(it, new DName("Value")));
                            changed |= Merge(_collections, c.Ident.Name.Value, rows);
                        }
                        break;
                }
            }
        }
        if (changed) _records.Clear();
        return changed;
    }

    bool Context(string screen, TexlNode arg, TexlBinding binding)
    {
        if (arg is not RecordNode record) return false;
        if (!_contexts.TryGetValue(screen, out var ctx)) _contexts[screen] = ctx = new(StringComparer.Ordinal);
        var changed = false;
        for (var i = 0; i < record.Ids.Count; i++)
            changed |= Merge(ctx, record.Ids[i].Name.Value, Known(binding.GetType(record.ChildNodes[i])));
        return changed;
    }

    // Type exploitable pour l'inférence : ni erreur, ni inconnu, ni Blank()
    static DType? Known(DType type) =>
        type.IsError || type.Kind is DKind.Unknown or DKind.Deferred or DKind.ObjNull or DKind.Void ? null : type;

    // Déclare le nom ; avec un type : union des colonnes des records et tables, sinon le premier type reste
    // (le moteur signalera l'écart à l'exécution, comme Studio)
    static bool Merge(Dictionary<string, FormulaType?> map, string name, DType? type)
    {
        if (!map.TryGetValue(name, out var current) || current == null)
        {
            if (type == null) return map.TryAdd(name, null);
            map[name] = FormulaType.Build(type);
            return true;
        }
        if (type == null) return false;
        var union = DType.Union(current._type, type, useLegacyDateTimeAccepts: false, Features.PowerFxV1);
        if (union.IsError || union == current._type || union.Kind != current._type.Kind) return false;
        map[name] = FormulaType.Build(union);
        return true;
    }

    static List<CallNode> Calls(TexlNode root)
    {
        var visitor = new CallCollector();
        root.Accept(visitor);
        return visitor.Calls;
    }

    sealed class CallCollector : IdentityTexlVisitor
    {
        public readonly List<CallNode> Calls = [];
        public override void PostVisit(CallNode node) => Calls.Add(node);
    }
}
