// Typage des formules d'une app : symboles (contrôles, écrans, sources, variables), inférence des variables
// (Set, UpdateContext, Navigate, Collect, formules nommées) et des lignes des galeries et formulaires,
// puis vérification de chaque formule.
using System.Globalization;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.Binding;
using Microsoft.PowerFx.Core.Functions;
using Microsoft.PowerFx.Core.Localization;
using Microsoft.PowerFx.Core.Parser;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Core.Utils;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;

namespace PpFx;

sealed class AppChecker
{
    // Syntaxe des formules : en-US (séparateur virgule), comme les sources pa.yaml ; messages en français
    static readonly CultureInfo EnUs = new("en-US");
    static readonly CultureInfo FrFr = new("fr-FR");
    const int MaxPasses = 5;

    // Erreurs sans objet dans Studio : Table.Colonne y reste permis
    static readonly HashSet<string> Ignored = ["ErrDeprecatedDotUseShowColumns", "WarnDeferredType"];

    readonly AppModel _model;
    readonly PowerFxConfig _config;
    readonly CanvasEngine _engine;
    readonly Dictionary<string, Element> _elements;
    readonly Dictionary<string, OptionSet> _enums = new(StringComparer.Ordinal);
    readonly Dictionary<string, TableType> _tables;
    // Noms connus mais non typés : sources opaques, contrôles hors catalogue (composants)
    readonly HashSet<string> _opaque = new(StringComparer.Ordinal);
    // Choix Oui/Non de Dataverse
    readonly HashSet<string> _booleanSets;

    // Inféré au fil des passes ; un nom déclaré sans type connu est différé (erreurs qui en dépendent ignorées)
    readonly Dictionary<string, FormulaType?> _globals = new(StringComparer.Ordinal);
    readonly Dictionary<string, FormulaType?> _collections = new(StringComparer.Ordinal);
    readonly Dictionary<string, FormulaType?> _named = new(StringComparer.Ordinal);
    readonly Dictionary<string, Dictionary<string, FormulaType?>> _contexts = new(StringComparer.Ordinal);
    readonly Dictionary<string, FormulaType?> _items = new(StringComparer.Ordinal);

    public AppChecker(AppModel model)
    {
        _model = model;
        _elements = model.Elements.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _config = new PowerFxConfig(Features.PowerFxV1);
        _config.EnableSetFunction();
        _config.SymbolTable.EnableMutationFunctions();

        var builtIn = new HashSet<string>(_config.EnumStore.EnumSymbols.Select(e => e.EntityName.Value));
        var enums = new Dictionary<string, IEnumerable<string>>();
        foreach (var (name, values) in CanvasLibrary.Enums) enums[name] = values;
        foreach (var (name, values) in model.Enums ?? []) enums[name] = enums.TryGetValue(name, out var v) ? v.Union(values) : values;
        foreach (var (name, values) in enums.Where(e => !builtIn.Contains(e.Key)))
        {
            var os = Types.MakeOptionSet(name, values);
            _enums[name] = os;
            _config.AddOptionSet(os);
        }
        _booleanSets = new(model.BooleanOptionSets ?? [], StringComparer.Ordinal);
        var dataOptionSets = new Dictionary<string, OptionSet>(StringComparer.Ordinal);
        foreach (var (name, values) in model.OptionSets ?? [])
        {
            if (_enums.ContainsKey(name) || builtIn.Contains(name)) continue;
            var os = Types.MakeOptionSet(name, values, boolean: model.BooleanOptionSets?.Contains(name) == true);
            dataOptionSets[name] = os;
            _config.AddOptionSet(os);
        }

        var sources = model.DataSources ?? [];
        _tables = Types.DataSources(sources, dataOptionSets);
        foreach (var s in sources.Where(s => !_tables.ContainsKey(s.Name))) _opaque.Add(s.Name);
        foreach (var e in model.Elements.Where(e => e.Kind == "control" && e.Control == null)) _opaque.Add(e.Name);

        CanvasLibrary.AddFunctions(_config, new CanvasEngine(_config));
        _engine = new CanvasEngine(_config);
    }

    public List<Diagnostic> Run()
    {
        InferTypes();
        return Verify();
    }

    // Fonctions des composants et de l'utilisateur déclarées, types des variables, collections et Items inférés
    public void InferTypes()
    {
        AddComponentFunctions();
        AddUserFunctions();
        for (var pass = 0; pass < MaxPasses; pass++)
            if (!Infer()) break;
    }

    // Pour le runtime (Runtime.cs), après InferTypes
    public PowerFxConfig Config => _config;
    public IReadOnlyDictionary<string, TableType> Tables => _tables;
    public IReadOnlyDictionary<string, FormulaType?> GlobalTypes => _globals;
    public IReadOnlyDictionary<string, FormulaType?> CollectionTypes => _collections;
    public IReadOnlyDictionary<string, FormulaType?> NamedTypes => _named;
    public IReadOnlyDictionary<string, Dictionary<string, FormulaType?>> ContextTypes => _contexts;
    public RecordType RecordOf(Element e) => Record(e);
    public static RecordType TestCaseResultType => TestCaseResult;
    public static RecordType TestSuiteResultType => TestSuiteResult;
    public static List<(string Name, string Text, int Offset)> NamedFormulas(Rule rule) => NamedFormulaTexts(rule, out _);

    // Fonctions des composants, dans l'espace de noms de la définition et/ou de chaque instance (Comp.Fn(x)) selon leur Scope :
    // hors de cet espace, l'appel est une fonction inconnue
    void AddComponentFunctions()
    {
        foreach (var e in _model.Elements)
            foreach (var (name, fn) in e.Functions ?? [])
            {
                if (fn == null || fn.Scope != "all" && fn.Scope != (e.Kind == "component" ? "definition" : "instance")) continue;
                var parameters = fn.Params.Select(p => Types.Property(p.Type, _enums)._type).ToArray();
                try { _config.AddFunction(new ComponentFunction(e.Name, name, Types.Property(fn.Returns, _enums)._type, parameters, fn.Behavior)); }
                catch (Exception) { }
            }
    }

    // Arguments vérifiés et convertis comme pour une fonction standard (Text et Boolean acceptés pour Number, vérifié par compile_canvas)
    sealed class ComponentFunction(string component, string name, DType returns, DType[] parameters, bool behavior)
        : BuiltinFunction(new DPath().Append(new DName(component)), name, name, (_) => name, FunctionCategories.Behavior,
            returns, 0, parameters.Length, parameters.Length, parameters)
    {
        public override bool IsSelfContained => !behavior;

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures()
        {
            yield return parameters.Select(_ => (TexlStrings.StringGetter)(_ => name)).ToArray();
        }
    }

    // Fonctions utilisateur de App.Formulas (Nom(x: Number): Number = …), déclarées avant toute vérification
    readonly List<(string Rule, UDF Syntax, UserDefinedFunction Function)> _udfs = [];

    // Types utilisateur (Personne := Type({Nom: Text})) puis fonctions utilisateur de App.Formulas
    void AddUserFunctions()
    {
        foreach (var (_, rule) in Rules().Where(r => r.Rule.Property == "Formulas"))
        {
            var parsed = ParseFormulas(rule);
            if (parsed.DefinedTypes.Any())
            {
                var types = DefinedTypeResolver.ResolveTypes(parsed.DefinedTypes, ReadOnlySymbolTable.Compose(_config.SymbolTable, ReadOnlySymbolTable.PrimitiveTypesTableInstance), out _);
                _config.SymbolTable.AddTypes(types);
            }
            if (!parsed.UDFs.Any()) continue;
            _engine.Current = null;
            var functions = UserDefinedFunction.CreateFunctions(parsed.UDFs.Where(u => u.IsParseValid), _engine.CreateResolver(), out _);
            foreach (var udf in functions)
            {
                try { _config.SymbolTable.AddFunction(udf); } catch (Exception) { continue; }
                if (parsed.UDFs.FirstOrDefault(u => u.Ident.Name.Value == udf.Name) is { } syntax) _udfs.Add((rule.Id, syntax, udf));
            }
        }
    }

    static ParseUserDefinitionResult ParseFormulas(Rule rule) => UserDefinitions.Parse(rule.Text,
        new ParserOptions { NumberIsFloat = true, Culture = EnUs, AllowEqualOnlyNamedFormulas = true, AllowsSideEffects = true }, Features.PowerFxV1);

    // ---- Symboles ----

    ReadOnlySymbolTable Globals()
    {
        var g = new SymbolTable { DebugName = "app" };
        CanvasLibrary.AddGlobals(g);
        foreach (var (name, type) in _tables) g.AddVariable(name, type, mutable: true);
        foreach (var name in _opaque) TryAdd(g, name, FormulaType.Deferred);
        TryAdd(g, "PowerAppsTheme", FormulaType.Deferred);
        foreach (var e in _model.Elements.Where(e => e.Kind != "test"))
            TryAdd(g, e.Kind == "app" ? "App" : e.Name, Record(e));
        foreach (var (name, type) in _named) TryAdd(g, name, type ?? FormulaType.Deferred);
        foreach (var (name, type) in _globals) TryAdd(g, name, type ?? FormulaType.Deferred, mutable: true);
        foreach (var (name, type) in _collections) TryAdd(g, name, type ?? FormulaType.Deferred, mutable: true);
        return g;
    }

    static void TryAdd(SymbolTable table, string name, FormulaType type, bool mutable = false)
    {
        if (table.TryLookupSlot(name, out _)) return;
        try { table.AddVariable(name, type, mutable); } catch (ArgumentException) { }
    }

    readonly Dictionary<string, RecordType> _records = new(StringComparer.Ordinal);

    TableType? Items(string name) => _items.TryGetValue(name, out var t) ? t as TableType : null;

    // Record d'un élément : ses propriétés typées ; Selected, AllItems… d'après les lignes de ses Items
    RecordType Record(Element e)
    {
        if (_records.TryGetValue(e.Name, out var cached)) return cached;
        var record = RecordType.Empty();
        var items = Items(e.Name);
        foreach (var (prop, type) in e.Props ?? [])
        {
            var t = (prop, items) switch
            {
                ("Selected" or "LastSubmit" or "Updates", not null) => items.ToRecord(),
                ("SelectedItems" or "AllItems", not null) => items,
                _ => Types.Property(type, _enums),
            };
            try { record = record.Add(prop, t); } catch (ArgumentException) { }
        }
        if (e.Kind == "app" && !(e.Props ?? []).ContainsKey("ActiveScreen")) record = record.Add("ActiveScreen", Types.Opaque);
        return _records[e.Name] = record;
    }

    // Portée d'une formule : ThisItem (Studio n'expose pas les colonnes de la ligne sans ThisItem.), variables de contexte de l'écran ; Self et Parent via le moteur
    (ReadOnlySymbolTable Symbols, bool UnknownRow) Scope(Element e, Rule rule, ReadOnlySymbolTable globals)
    {
        var local = new SymbolTable { DebugName = "rule" };
        var tables = new List<ReadOnlySymbolTable> { local };

        foreach (var (name, type) in rule.Params ?? []) TryAdd(local, name, Types.Property(type, _enums));
        if (e.Kind == "test") AddTestRecords(local, rule.Property);

        var unknownRow = false;
        var scope = e.ItemScope;
        if (scope == e.Name && rule.Property == e.Items) scope = null;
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
            else
            {
                local.AddVariable("ThisItem", FormulaType.Deferred);
                unknownRow = true;
            }
        }

        if (e.Screen != null && _contexts.TryGetValue(e.Screen, out var ctx))
        {
            var c = new SymbolTable { DebugName = "context" };
            foreach (var (name, type) in ctx) TryAdd(c, name, type ?? FormulaType.Deferred, mutable: true);
            tables.Add(c);
        }
        tables.Add(globals);
        return (ReadOnlySymbolTable.Compose([.. tables]), unknownRow);
    }

    CheckResult Check(Element e, Rule rule, string text, ParserOptions options, ReadOnlySymbolTable globals, FormulaType? expected, out bool unknownRow)
    {
        var (symbols, unknown) = Scope(e, rule, globals);
        unknownRow = unknown;
        _engine.Current = symbols;
        _engine.SelfType = e.Kind is "app" or "test" ? null : Record(e);
        _engine.ParentType = e.Parent != null && _elements.TryGetValue(e.Parent, out var parent) ? Record(parent) : null;
        var check = new CheckResult(_engine).SetText(text, options).SetBindingInfo(symbols).SetDefaultErrorCulture(FrFr);
        if (expected != null) check.SetExpectedReturnValue(expected, allowCoerceTo: true);
        check.ApplyErrors();
        return check;
    }

    static ParserOptions Options(bool behavior) => new() { AllowsSideEffects = behavior, NumberIsFloat = true, Culture = EnUs };

    IEnumerable<(Element Element, Rule Rule)> Rules() =>
        _model.Elements.SelectMany(e => (e.Rules ?? []).Select(r => (e, r)));

    // App.Formulas : formules nommées (Nom = expression;), avec leur position dans le texte
    static List<(string Name, string Text, int Offset)> NamedFormulaTexts(Rule rule, out IEnumerable<Microsoft.PowerFx.Core.Errors.TexlError> errors)
    {
        var parsed = ParseFormulas(rule);
        errors = parsed.Errors ?? [];
        return parsed.NamedFormulas.Select(nf =>
        {
            var span = nf.Formula.ParseTree.GetCompleteSpan();
            return (nf.Ident.Name.Value, rule.Text[span.Min..span.Lim], span.Min);
        }).ToList();
    }

    // ---- Inférence ----

    // Une passe : types des variables, formules nommées et Items d'après les formules ; true si quelque chose a changé
    bool Infer()
    {
        var changed = false;
        var globals = Globals();
        foreach (var (e, rule) in Rules())
        {
            if (rule.Property == "Formulas")
            {
                foreach (var (name, text, _) in NamedFormulaTexts(rule, out _))
                {
                    var nf = Safe(() => Check(e, rule, text, Options(false), globals, null, out _));
                    changed |= Merge(_named, name, nf?.Binding is { } nb ? Known(nb.GetType(nf.Parse.Root)) : null);
                }
                continue;
            }
            var check = Safe(() => Check(e, rule, rule.Text, Options(rule.Behavior), globals, null, out _));
            if (check?.Binding is not { } binding) continue;

            if (rule.Property == e.Items && Known(binding.GetType(check.Parse.Root)) is { IsTable: true } table)
                changed |= Merge(_items, e.Name, table);

            if (!rule.Behavior) continue;
            foreach (var call in Calls(check.Parse.Root))
            {
                var args = call.Args.ChildNodes;
                switch (call.Head.Name.Value)
                {
                    case "Set" when args.Count == 2 && args[0] is FirstNameNode v:
                        changed |= Merge(_globals, v.Ident.Name.Value, Known(binding.GetType(args[1])));
                        break;
                    case "UpdateContext" when args.Count == 1 && e.Screen != null:
                        changed |= Context(e.Screen, args[0], binding);
                        break;
                    case "Navigate" when args.Count == 3 && args[0] is FirstNameNode screen:
                        changed |= Context(screen.Ident.Name.Value, args[2], binding);
                        break;
                    case "Collect" or "ClearCollect" when args.Count >= 2 && args[0] is FirstNameNode c && !_tables.ContainsKey(c.Ident.Name.Value):
                        changed |= Merge(_collections, c.Ident.Name.Value, null);
                        foreach (var item in args.Skip(1))
                        {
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

    static CheckResult? Safe(Func<CheckResult> check)
    {
        try { return check(); } catch (Exception) { return null; }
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
    // (le moteur signalera l'écart, comme Studio)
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
        var visitor = new NodeCollector();
        root.Accept(visitor);
        return visitor.Calls;
    }

    // ---- Vérification ----

    List<Diagnostic> Verify()
    {
        var diagnostics = new List<Diagnostic>();
        var globals = Globals();
        foreach (var (e, rule) in Rules())
        {
            if (rule.Property == "Formulas")
            {
                diagnostics.AddRange(NamedFormulas(e, rule, globals));
                continue;
            }
            CheckResult check;
            bool unknownRow;
            try
            {
                var expected = rule.Behavior ? null : Types.Expected(rule.Expected);
                check = Check(e, rule, rule.Text, Options(rule.Behavior), globals, expected, out unknownRow);
            }
            catch (Exception ex)
            {
                diagnostics.Add(new Diagnostic(rule.Id, 0, rule.Text.Length, "warning", "EngineException", $"formule non vérifiée : {ex.Message}"));
                continue;
            }
            // Enums : Studio accepte une valeur d'un autre enum (vérifié par compile_canvas), rien à contrôler
            diagnostics.AddRange(Report(rule, check, unknownRow, 0));
            if (rule.Behavior) diagnostics.AddRange(NotResettable(rule, check));
            diagnostics.AddRange(TestFunctions(e, rule, check));
        }
        return diagnostics;
    }

    IEnumerable<Diagnostic> Report(Rule rule, CheckResult check, bool unknownRow, int offset)
    {
        var binding = check.Binding;
        var fuzzy = binding != null ? FuzzySpans(check.Parse.Root, binding, unknownRow) : [];
        var errors = check.Errors.Where(e => !e.IsWarning && !Ignored.Contains(e.MessageKey)).ToList();
        var calls = Calls(check.Parse.Root);
        foreach (var error in errors)
        {
            var span = error.Span;
            if (span != null && fuzzy.Any(f => span.Min < f.Lim && f.Min < span.Lim)) continue;
            // « Arguments non valides » : redondant avec l'erreur précise de l'argument, qui est signalée (ou ignorée)
            if (error.MessageKey == "ErrInvalidArgs_Func" && span != null
                && calls.FirstOrDefault(c => c.Head.Token.Span.Min == span.Min) is { } call
                && (errors.Any(o => o != error && o.Span != null && o.Span.Min >= call.GetCompleteSpan().Min && o.Span.Lim <= call.GetCompleteSpan().Lim)
                    || fuzzy.Any(f => f.Min >= call.GetCompleteSpan().Min && f.Lim <= call.GetCompleteSpan().Lim)))
                continue;
            // Cascade d'une autre erreur (opérande de type Error) : seule la cause est signalée
            var cascade = error.MessageKey == "ErrInvalidDot"
                ? errors.Any(o => o != error && o.Span?.Lim == span?.Min)
                : (error.MessageArgs ?? []).Any(a => a?.ToString() == "Error") && errors.Any(o => o != error && o.Span != null && span != null && o.Span.Lim <= span.Lim);
            if (cascade) continue;
            // Set d'un record (ou d'une table) aux champs différents : Studio fait l'union (vérifié par compile_canvas).
            // Record pour une table (CountRows({a:1})) : refusé par Studio, signalé
            if (error.MessageKey == "ErrBadType_ExpectedType_ProvidedType"
                && (error.MessageArgs ?? []).Select(a => a?.ToString()).ToList() is [var expectedKind and ("Record" or "Table"), var providedKind]
                && providedKind == expectedKind)
                continue;
            var args = (error.MessageArgs ?? []).Select(a => a?.ToString() ?? "").ToList();
            // Choix comparé à un texte (Statut = "Actif") : simple avertissement dans Studio
            if (error.MessageKey == "ErrIncompatibleTypesForEquality_Left_Right"
                && args.Any(a => a == "Text") && args.Any(a => a.StartsWith("OptionSetValue")))
                continue;
            // Ligne de galerie passée à Patch(T, ThisItem, …) : IsSelected n'est pas une colonne de la table, Studio l'ignore
            if (error.MessageKey == "ErrColDNE_Name" && args is ["IsSelected", ..]) continue;
            // Booléen dans un choix Oui/Non (Patch(…, {Actif: true})) : accepté par Studio
            if (error.MessageKey == "ErrTypeError_Arg_Expected_Found" && args.Count >= 3 && args[2] == "Boolean"
                && _booleanSets.Any(s => args[1].Contains($"({s})")))
                continue;
            // Comparaison de valeurs simples de types différents (1 = "1") : erreur en Power Fx 1.0, avertissement en mode compatibilité
            // (vérifié par compile_canvas) ; records et tables restent en erreur
            var severity = !_model.PowerFxV1 && error.MessageKey == "ErrIncompatibleTypesForEquality_Left_Right"
                && !args.Any(a => a is "Record" or "Table") ? "warning" : "error";
            yield return new Diagnostic(rule.Id, (span?.Min ?? 0) + offset, (span?.Lim ?? rule.Text.Length) + offset, severity, error.MessageKey, error.Message);
        }
    }

    // Contrôles acceptés par Reset : relevé par compile_canvas sur les 113 contrôles du catalogue (le catalogue donne à tort
    // une propriété Reset à Classic/Icon). Tout autre contrôle du catalogue est refusé ; composants et contrôles hors catalogue : non signalés
    static readonly HashSet<string> ResettableControls = ["AddMedia", "Attachments", "Audio", "BarcodeScanner", "BusinessCardReader",
        "Classic/CheckBox", "Classic/ComboBox", "Classic/DatePicker", "Classic/DropDown", "Classic/Radio", "Classic/Slider", "Classic/TextInput",
        "Classic/Toggle", "FluidGrid", "FormProcessor", "Gallery", "ListBox", "Lookup", "Microphone", "ModernAttachments", "ModernCheckbox",
        "ModernCombobox", "ModernDataGrid", "ModernDatePicker", "ModernDropdown", "ModernNumberInput", "ModernRadio", "ModernRating",
        "ModernSlider", "ModernTabList", "ModernTextInput", "ModernToggle", "ObjectDetector", "PenInput", "PowerBI", "Rating",
        "ReceiptProcessor", "RichTextEditor", "SpinButton", "Switch", "TextRecognizer", "Timer", "Video"];

    IEnumerable<Diagnostic> NotResettable(Rule rule, CheckResult check)
    {
        foreach (var call in Calls(check.Parse.Root))
        {
            if (call.Head.Name.Value != "Reset" || call.Args.ChildNodes is not [FirstNameNode target]) continue;
            if (!_elements.TryGetValue(target.Ident.Name.Value, out var el) || el.Kind != "control" || el.Control is null or "CanvasComponent"
                || ResettableControls.Contains(el.Control)) continue;
            var span = target.GetCompleteSpan();
            yield return new Diagnostic(rule.Id, span.Min, span.Lim, "error", "ErrNotResettable", $"La fonction attend un contrôle réinitialisable comme entrée ({el.Control} ne l'est pas).");
        }
    }

    // ---- Tests (Test Studio) ----

    // Enregistrements de résultat (champs de la doc Microsoft, Working with Test Studio), relevés dans Studio : TestCaseResult
    // dans OnTestCaseComplete seulement, TestSuiteResult dans OnTestSuiteComplete seulement ; TestCaseInfo reconnu nulle part
    static readonly RecordType TestCaseResult = RecordType.Empty()
        .Add("TestCaseName", FormulaType.String).Add("TestCaseDescription", FormulaType.String).Add("TestCaseId", FormulaType.String)
        .Add("TestSuiteName", FormulaType.String).Add("TestSuiteDescription", FormulaType.String).Add("TestSuiteId", FormulaType.String)
        .Add("StartTime", FormulaType.DateTime).Add("EndTime", FormulaType.DateTime)
        .Add("Traces", RecordType.Empty().Add("Message", FormulaType.String).Add("Timestamp", FormulaType.DateTime).ToTable())
        .Add("Success", FormulaType.Boolean).Add("TestFailureMessage", FormulaType.String);

    static readonly RecordType TestSuiteResult = RecordType.Empty()
        .Add("TestSuiteName", FormulaType.String).Add("TestSuiteDescription", FormulaType.String).Add("TestSuiteId", FormulaType.String)
        .Add("StartTime", FormulaType.DateTime).Add("EndTime", FormulaType.DateTime)
        .Add("TestsPassed", FormulaType.Number).Add("TestsFailed", FormulaType.Number);

    static void AddTestRecords(SymbolTable table, string property)
    {
        if (property == "OnTestCaseComplete") TryAdd(table, "TestCaseResult", TestCaseResult);
        if (property == "OnTestSuiteComplete") TryAdd(table, "TestSuiteResult", TestSuiteResult);
    }

    // Propriétés que SetProperty peut affecter, par contrôle : table de la doc Microsoft (function-setproperty). Studio refuse
    // les autres propriétés de ces contrôles, celles d'un Label et d'un écran ; contrôles hors de la table (modernes…) non vérifiés
    static readonly Dictionary<string, string[]> SettableProperties = new(StringComparer.Ordinal)
    {
        ["Classic/TextInput"] = ["Text"], ["RichTextEditor"] = ["HtmlText"], ["Classic/Toggle"] = ["Value"], ["Classic/CheckBox"] = ["Value"],
        ["Classic/Slider"] = ["Value"], ["Rating"] = ["Value"], ["Classic/DatePicker"] = ["SelectedDate"], ["Classic/Radio"] = ["Selected", "SelectedText"],
        ["Classic/DropDown"] = ["Selected", "SelectedText"], ["Classic/ComboBox"] = ["Selected", "SelectedItems"], ["ListBox"] = ["Selected", "SelectedItems"],
        ["Label"] = [],
    };

    // Assert et SetProperty hors des tests ; cible de SetProperty : propriété affectable d'un contrôle (messages de Studio)
    IEnumerable<Diagnostic> TestFunctions(Element e, Rule rule, CheckResult check)
    {
        foreach (var call in Calls(check.Parse.Root))
        {
            var name = call.Head.Name.Value;
            if (!call.Head.Namespace.IsRoot || !CanvasLibrary.TestOnly.Contains(name)) continue;
            var head = call.Head.Token.Span;
            if (e.Kind != "test")
            {
                yield return new Diagnostic(rule.Id, head.Min, head.Lim, "error", "ErrTestOnlyFunction",
                    "Fonction de test dans une propriété qui n'est pas un test. Vous ne pouvez pas utiliser cette propriété pour appeler des fonctions de test uniquement.");
                continue;
            }
            if (name != "SetProperty" || call.Args.ChildNodes.Count == 0) continue;
            var target = call.Args.ChildNodes[0];
            var span = target.GetCompleteSpan();
            if (target is DottedNameNode { Left: FirstNameNode owner } dotted)
            {
                var ownerName = owner.Ident.Name.Value;
                if (_elements.TryGetValue(ownerName, out var el))
                {
                    var property = dotted.Right.Name.Value;
                    var refused = el.Kind is "screen" or "app"
                        || el.Control != null && SettableProperties.TryGetValue(el.Control, out var settable) && !settable.Contains(property);
                    if (refused)
                        yield return new Diagnostic(rule.Id, span.Min, span.Lim, "error", "ErrSetPropertyNotSettable",
                            $"La propriété {ownerName}.{property} ne peut pas être utilisée dans une automatisation de test.");
                    continue;
                }
                // Nom inconnu : déjà signalé par le moteur
                if (!_globals.ContainsKey(ownerName) && !_named.ContainsKey(ownerName) && !_tables.ContainsKey(ownerName)) continue;
            }
            yield return new Diagnostic(rule.Id, span.Min, span.Lim, "error", "ErrSetPropertyTarget", "L'appel de la fonction SetProperty n'est pas valide.");
        }
    }

    // Noeuds dont le type n'est pas connu (sources opaques, champs non typés, ligne inconnue) : erreurs qui les touchent ignorées
    List<Span> FuzzySpans(TexlNode root, TexlBinding binding, bool unknownRow)
    {
        var visitor = new NodeCollector();
        root.Accept(visitor);
        var fuzzy = new HashSet<TexlNode>();
        foreach (var node in visitor.Names)
        {
            var type = binding.GetType(node);
            var isFuzzy = type.Kind is DKind.UntypedObject or DKind.Deferred
                || (node is FirstNameNode f && (_opaque.Contains(f.Ident.Name.Value) || (unknownRow && type.IsError)))
                || (node is DottedNameNode d && fuzzy.Contains(d.Left))
                || (node is CallNode c && !c.Head.Namespace.IsRoot
                    && (CanvasLibrary.Namespaces.Contains(c.Head.Namespace.Name.Value) || _opaque.Contains(c.Head.Namespace.Name.Value)));
            if (isFuzzy) fuzzy.Add(node);
        }
        return fuzzy.Select(n => n.GetCompleteSpan()).ToList();
    }

    // App.Formulas : formules nommées et corps des fonctions utilisateur (paramètres en portée, type de retour attendu)
    IEnumerable<Diagnostic> NamedFormulas(Element e, Rule rule, ReadOnlySymbolTable globals)
    {
        var formulas = NamedFormulaTexts(rule, out var errors);
        foreach (var error in errors)
            yield return new Diagnostic(rule.Id, error.TextSpan.Min, error.TextSpan.Lim, "error", error.MessageKey, error.ShortMessage ?? error.ToString());
        foreach (var (_, text, offset) in formulas)
            foreach (var d in Sub(e, rule, text, offset, false, globals, null)) yield return d;

        foreach (var (_, syntax, fn) in _udfs.Where(u => u.Rule == rule.Id))
        {
            var span = syntax.Body.GetCompleteSpan();
            var parameters = new SymbolTable { DebugName = fn.Name };
            foreach (var arg in syntax.Args.OrderBy(a => a.ArgIndex))
                TryAdd(parameters, arg.NameIdent.Name.Value, FormulaType.Build(fn.ParamTypes[arg.ArgIndex]));
            var scope = ReadOnlySymbolTable.Compose(parameters, globals);
            var returns = fn.ReturnType.Kind == DKind.Void ? null : FormulaType.Build(fn.ReturnType);
            foreach (var d in Sub(e, rule, rule.Text[span.Min..span.Lim], span.Min, syntax.IsImperative, scope, returns)) yield return d;
        }
    }

    IEnumerable<Diagnostic> Sub(Element e, Rule rule, string text, int offset, bool behavior, ReadOnlySymbolTable globals, FormulaType? expected)
    {
        var sub = rule with { Text = text, Expected = null };
        CheckResult check;
        try { check = Check(e, sub, text, Options(behavior), globals, expected, out _); }
        catch (Exception) { yield break; }
        foreach (var d in Report(sub, check, false, offset)) yield return d with { Rule = rule.Id };
    }

    sealed class NodeCollector : IdentityTexlVisitor
    {
        public readonly List<CallNode> Calls = [];
        public readonly List<TexlNode> Names = [];
        public override void Visit(FirstNameNode node) => Names.Add(node);
        public override void PostVisit(DottedNameNode node) => Names.Add(node);
        public override void PostVisit(CallNode node)
        {
            Calls.Add(node);
            Names.Add(node);
        }
    }
}
