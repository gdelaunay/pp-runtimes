// Exécution d'une canvas app sur l'interpréteur Power Fx : état (variables, collections, sources en mémoire, contexte des
// écrans, valeurs saisies), propriétés des contrôles évaluées à la lecture, fonctions canvas à effets (ICanvasHost).
// Types : ceux inférés par AppChecker. Hors champ : Self/Parent dans les galeries (ThisItem), composants, connecteurs.
using System.Globalization;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Logging;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;

namespace PpFx;

sealed class Runtime : ICanvasHost, ITracer
{
    static readonly CultureInfo EnUs = new("en-US");
    static readonly CultureInfo FrFr = new("fr-FR");
    const int MaxDepth = 64;

    // Propriété de sortie d'un contrôle de saisie → propriété d'entrée qui l'initialise
    static readonly Dictionary<string, string> InputOf = new(StringComparer.Ordinal)
    {
        ["Text"] = "Default", ["Value"] = "Default", ["SelectedDate"] = "DefaultDate", ["Selected"] = "Default",
        ["SelectedText"] = "Default", ["SelectedItems"] = "DefaultSelectedItems", ["HtmlText"] = "Default",
    };

    readonly AppModel _model;
    readonly AppChecker _types;
    // Moteur standard : fonctions du moteur avec leur implémentation (Filter de CanvasEngine : typage seulement)
    readonly Engine _engine;
    readonly Dictionary<string, Element> _elements;
    readonly SymbolTable _globals = new() { DebugName = "app" };
    readonly Dictionary<string, SymbolTable> _contexts = new(StringComparer.Ordinal);
    readonly Dictionary<string, IExpressionEvaluator?> _evaluators = new(StringComparer.Ordinal);
    readonly Dictionary<string, (string Text, string Error)> _invalid = new(StringComparer.Ordinal);
    readonly List<Rule> _namedFormulas;

    // État d'une exécution (Reset)
    SymbolValues _globalValues = null!;
    Dictionary<string, SymbolValues> _contextValues = null!;
    Dictionary<string, FormulaValue> _overrides = null!;
    readonly Stack<string> _history = new();
    readonly Stack<string?> _screens = new();
    int _depth;

    public string? CurrentScreen { get; private set; }
    public List<(string Message, DateTime Timestamp)> Traces { get; } = [];
    public List<string> Notifications { get; } = [];
    public List<string> AssertFailures { get; } = [];

    public Runtime(AppModel model)
    {
        _model = model;
        _types = new AppChecker(model);
        _types.InferTypes();
        _engine = new Engine(_types.Config);
        _elements = model.Elements.Where(e => e.Kind != "test").GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _namedFormulas = model.Elements.Where(e => e.Kind == "app").SelectMany(e => e.Rules ?? []).Where(r => r.Property == "Formulas").ToList();

        CanvasLibrary.AddGlobals(_globals);
        foreach (var (name, type) in _types.Tables) TryAdd(_globals, name, type, mutable: true);
        foreach (var e in _elements.Values) TryAdd(_globals, e.Kind == "app" ? "App" : e.Name, _types.RecordOf(e));
        foreach (var (name, type) in _types.NamedTypes) if (type != null) TryAdd(_globals, name, type);
        foreach (var (name, type) in _types.GlobalTypes) if (type != null) TryAdd(_globals, name, type, mutable: true);
        foreach (var (name, type) in _types.CollectionTypes) if (type != null) TryAdd(_globals, name, type, mutable: true);
        foreach (var (screen, vars) in _types.ContextTypes)
        {
            var table = new SymbolTable { DebugName = screen };
            foreach (var (name, type) in vars) if (type != null) TryAdd(table, name, type, mutable: true);
            _contexts[screen] = table;
        }
        Reset();
    }

    static void TryAdd(SymbolTable table, string name, FormulaType type, bool mutable = false)
    {
        if (table.TryLookupSlot(name, out _)) return;
        try { table.AddVariable(name, type, mutable); } catch (ArgumentException) { }
    }

    // État initial : variables et collections vides, sources vides en mémoire, aucune saisie
    public void Reset()
    {
        _globalValues = new SymbolValues(_globals);
        foreach (var name in _globals.SymbolNames.Select(n => n.Name.Value))
        {
            if (!_globals.TryLookupSlot(name, out var slot)) continue;
            var type = _globals.GetTypeFromSlot(slot);
            _globalValues.Set(slot, name == "App" ? new ControlRecord(this, _elements.Values.First(e => e.Kind == "app"), (RecordType)type)
                : _elements.TryGetValue(name, out var e) ? new ControlRecord(this, e, (RecordType)type)
                : type is TableType table ? FormulaValue.NewTable(table.ToRecord())
                : FormulaValue.NewBlank(type));
        }
        _contextValues = _contexts.ToDictionary(c => c.Key, c => new SymbolValues(c.Value), StringComparer.Ordinal);
        foreach (var (screen, values) in _contextValues)
            foreach (var name in _contexts[screen].SymbolNames.Select(n => n.Name.Value))
                if (_contexts[screen].TryLookupSlot(name, out var slot)) values.Set(slot, FormulaValue.NewBlank(_contexts[screen].GetTypeFromSlot(slot)));
        _overrides = new(StringComparer.Ordinal);
        _history.Clear();
        _screens.Clear();
        CurrentScreen = null;
        Traces.Clear();
        Notifications.Clear();
        AssertFailures.Clear();
    }

    // Démarrage : App.OnStart, puis l'écran de départ (App.StartScreen, sinon le premier) et son OnVisible
    public async Task<string?> StartAsync()
    {
        var app = _elements.Values.FirstOrDefault(e => e.Kind == "app");
        if (app != null && await RunRuleAsync(app, "OnStart") is ErrorValue error) return Errors(error);
        var start = app?.Rules?.FirstOrDefault(r => r.Property == "StartScreen") is { } rule
            && await EvalAsync(app, rule.Text, false, null) is ControlRecord { Element.Kind: "screen" } s ? s.Element.Name
            : _model.Screens?.FirstOrDefault(_elements.ContainsKey) ?? _elements.Values.FirstOrDefault(e => e.Kind == "screen")?.Name;
        return start == null ? null : await ShowAsync(start) is ErrorValue e2 ? Errors(e2) : null;
    }

    async Task<FormulaValue> ShowAsync(string screen)
    {
        CurrentScreen = screen;
        return await RunRuleAsync(_elements[screen], "OnVisible");
    }

    Task<FormulaValue> RunRuleAsync(Element e, string property) =>
        e.Rules?.FirstOrDefault(r => r.Property == property) is { } rule
            ? EvalAsync(e, rule.Text, true, null)
            : Task.FromResult<FormulaValue>(FormulaValue.New(true));

    public static string Errors(ErrorValue error) => string.Join(" ; ", error.Errors.Select(e => e.Message));

    // ---- Évaluation ----

    // Formule évaluée dans l'état courant. Owner : élément de la formule (Self, Parent, contexte de son écran) ; null : test,
    // sur l'écran courant. Locals : enregistrements propres à la formule (TestCaseResult…)
    public async Task<FormulaValue> EvalAsync(Element? owner, string text, bool behavior, FormulaType? expected, RecordValue? locals = null)
    {
        if (_depth >= MaxDepth) return Error("référence circulaire ou imbrication trop profonde", expected);
        var screen = owner?.Screen ?? CurrentScreen;
        var key = $"{screen}\u0001{owner?.Name}\u0001{behavior}\u0001{expected?._type}\u0001{locals?.Type._type}\u0001{text}";
        var localTable = locals == null ? null : ReadOnlySymbolTable.NewFromRecord(locals.Type, "locals");
        if (!_evaluators.TryGetValue(key, out var evaluator))
        {
            var symbols = Compose(localTable, screen);
            var check = new CheckResult(_engine)
                .SetText(Rewrite(text, owner, behavior), Options(behavior))
                .SetBindingInfo(symbols)
                .SetDefaultErrorCulture(FrFr);
            if (expected != null) check.SetExpectedReturnValue(expected, allowCoerceTo: true);
            check.ApplyErrors();
            evaluator = check.IsSuccess ? check.GetEvaluator() : null;
            if (evaluator == null) _invalid[key] = (text, string.Join(" ; ", check.Errors.Where(e => !e.IsWarning).Select(e => e.Message)));
            _evaluators[key] = evaluator;
        }
        if (evaluator == null) return Error($"formule invalide : {_invalid[key].Error}", expected);

        var values = new List<ReadOnlySymbolValues>();
        if (locals != null) values.Add(ReadOnlySymbolValues.NewFromRecord(localTable!, locals));
        if (screen != null && _contextValues.TryGetValue(screen, out var ctx)) values.Add(ctx);
        values.Add(_globalValues);
        var config = new RuntimeConfig(ReadOnlySymbolValues.Compose([.. values]));
        config.AddService<ICanvasHost>(this);
        config.AddService<ITracer>(this);

        _depth++;
        _screens.Push(screen);
        try
        {
            if (_depth == 1) await RefreshNamedFormulasAsync();
            return await evaluator.EvalAsync(CancellationToken.None, config);
        }
        catch (Exception ex)
        {
            return Error(ex.Message, expected);
        }
        finally
        {
            _screens.Pop();
            _depth--;
        }
    }

    ReadOnlySymbolTable Compose(ReadOnlySymbolTable? locals, string? screen)
    {
        var tables = new List<ReadOnlySymbolTable>();
        if (locals != null) tables.Add(locals);
        if (screen != null && _contexts.TryGetValue(screen, out var ctx)) tables.Add(ctx);
        tables.Add(_globals);
        return ReadOnlySymbolTable.Compose([.. tables]);
    }

    static ParserOptions Options(bool behavior) => new() { AllowsSideEffects = behavior, NumberIsFloat = true, Culture = EnUs };

    static FormulaValue Error(string message, FormulaType? type) =>
        FormulaValue.NewError(new ExpressionError { Message = message, Kind = ErrorKind.Custom }, type ?? FormulaType.Blank);

    // Formules nommées (App.Formulas) recalculées avant chaque évaluation de premier niveau, dans l'ordre de déclaration
    async Task RefreshNamedFormulasAsync()
    {
        foreach (var rule in _namedFormulas)
            foreach (var (name, text, _) in AppChecker.NamedFormulas(rule))
            {
                if (!_globals.TryLookupSlot(name, out var slot)) continue;
                var value = await EvalAsync(null, text, false, _globals.GetTypeFromSlot(slot));
                if (value is not ErrorValue) _globalValues.Set(slot, value);
            }
    }

    // Réécritures propres à l'exécution : Self et Parent → nom du contrôle ; SetProperty(Ctrl.Prop, v) → SetProperty("Ctrl.Prop", v)
    // (la cible doit rester un nom, pas une valeur) ; Filter(T, c1, c2) → Filter(T, (c1) && (c2)) (une condition pour le moteur)
    string Rewrite(string text, Element? owner, bool behavior)
    {
        var parse = _engine.Parse(text, Options(behavior));
        var visitor = new RewriteCollector();
        parse.Root.Accept(visitor);
        var edits = new List<(Span Span, string Text)>();
        foreach (var node in visitor.Self)
            if (owner != null) edits.Add((node.GetCompleteSpan(), owner.Name));
        foreach (var node in visitor.Parent)
            if (owner?.Parent != null) edits.Add((node.GetCompleteSpan(), owner.Parent));
        foreach (var target in visitor.SetPropertyTargets)
            edits.Add((target.GetCompleteSpan(), $"\"{target.Left}.{target.Right.Name.Value}\""));
        foreach (var conditions in visitor.FilterConditions)
        {
            var spans = conditions.Select(c => c.GetCompleteSpan()).ToList();
            edits.Add((new Span(spans[0].Min, spans[0].Min), "("));
            for (var i = 1; i < spans.Count; i++) edits.Add((new Span(spans[i - 1].Lim, spans[i].Min), ") && ("));
            edits.Add((new Span(spans[^1].Lim, spans[^1].Lim), ")"));
        }
        // De la fin vers le début ; à même position, le remplacement avant l'insertion
        foreach (var (span, replacement) in edits.OrderByDescending(e => e.Span.Min).ThenByDescending(e => e.Span.Lim))
            text = text[..span.Min] + replacement + text[span.Lim..];
        return text;
    }

    sealed class RewriteCollector : IdentityTexlVisitor
    {
        public readonly List<SelfNode> Self = [];
        public readonly List<ParentNode> Parent = [];
        public readonly List<DottedNameNode> SetPropertyTargets = [];
        public readonly List<TexlNode[]> FilterConditions = [];
        public override void Visit(SelfNode node) => Self.Add(node);
        public override void Visit(ParentNode node) => Parent.Add(node);
        public override bool PreVisit(CallNode node)
        {
            if (node.Head.Name.Value == "SetProperty" && node.Args.ChildNodes is [DottedNameNode { Left: FirstNameNode } target, ..])
                SetPropertyTargets.Add(target);
            if (node.Head.Name.Value == "Filter" && node.Args.ChildNodes.Count > 2)
                FilterConditions.Add([.. node.Args.ChildNodes.Skip(1)]);
            return true;
        }
    }

    // ---- Propriétés des contrôles ----

    // Valeur saisie (SetProperty), sinon formule de la propriété, sinon celle de l'entrée qui l'initialise, sinon défaut du catalogue
    public async Task<FormulaValue> PropertyAsync(Element e, string property, FormulaType type)
    {
        if (_overrides.TryGetValue($"{e.Name}.{property}", out var value)) return Coerce(value, type);
        if (Formula(e, property) is { } text) return await EvalAsync(e, text, false, type);
        if (InputOf.TryGetValue(property, out var input) && Formula(e, input) is { } initial)
            return Coerce(await EvalAsync(e, initial, false, null), type);
        return FormulaValue.NewBlank(type);
    }

    static string? Formula(Element e, string property) =>
        e.Rules?.FirstOrDefault(r => r.Property == property && !r.Behavior)?.Text
        ?? (e.Defaults?.TryGetValue(property, out var text) == true ? text : null);

    // Valeur simple vers le type de la propriété (SetProperty(txt.Text, 5) : accepté par Studio)
    static FormulaValue Coerce(FormulaValue value, FormulaType type)
    {
        if (value is ErrorValue || value.Type == type || value is BlankValue) return value;
        if (type == FormulaType.String && value is PrimitiveValue<double> or PrimitiveValue<decimal> or BooleanValue)
            return FormulaValue.New(Convert.ToString(value.ToObject(), CultureInfo.InvariantCulture) ?? "");
        return value;
    }

    // ---- Fonctions canvas ----

    public async Task<FormulaValue> InvokeAsync(string name, IReadOnlyList<FormulaValue> args, FormulaType returnType)
    {
        var ok = FormulaValue.New(true);
        switch (name)
        {
            case "Select" when args is [ControlRecord c, ..]:
                return await RunRuleAsync(c.Element, "OnSelect") is ErrorValue error ? error : ok;
            case "SetProperty" when args is [StringValue target, var value]:
                _overrides[target.Value] = value;
                return ok;
            case "Reset" when args is [ControlRecord c]:
                foreach (var key in _overrides.Keys.Where(k => k.StartsWith(c.Element.Name + ".", StringComparison.Ordinal)).ToList()) _overrides.Remove(key);
                return ok;
            case "Navigate" when args is [ControlRecord { Element.Kind: "screen" } screen, ..]:
                if (CurrentScreen != null)
                {
                    if (await RunRuleAsync(_elements[CurrentScreen], "OnHidden") is ErrorValue hidden) return hidden;
                    _history.Push(CurrentScreen);
                }
                if (args.Count > 2 && args[2] is RecordValue context) await UpdateContextAsync(screen.Element.Name, context);
                return await ShowAsync(screen.Element.Name) is ErrorValue visible ? visible : ok;
            case "Back":
                if (_history.Count == 0) return ok;
                if (CurrentScreen != null && await RunRuleAsync(_elements[CurrentScreen], "OnHidden") is ErrorValue h) return h;
                return await ShowAsync(_history.Pop()) is ErrorValue v ? v : ok;
            case "UpdateContext" when args is [RecordValue record]:
                if (_screens.Peek() is { } current) await UpdateContextAsync(current, record);
                return ok;
            case "Notify" when args.Count > 0:
                Notifications.Add(Text(args[0]));
                return ok;
            case "Assert" when args.Count > 0:
                if (args[0] is not BooleanValue { Value: true })
                    AssertFailures.Add(args.Count > 1 ? Text(args[1]) : args[0] is ErrorValue err ? Errors(err) : "Assert");
                return ok;
            case "Param":
                return FormulaValue.NewBlank(returnType);
            case "Concurrent" or "Launch" or "Copy" or "Download" or "Print" or "Exit" or "SetFocus" or "RequestHide":
                return ok;
        }
        return Error($"{name} : non pris en charge par le runtime", returnType);
    }

    // Trace : fonction du moteur, journal fourni par le runtime
    public Task LogAsync(string message, TraceSeverity severity, RecordValue customRecord, CancellationToken cancellationToken)
    {
        Traces.Add((message, DateTime.UtcNow));
        return Task.CompletedTask;
    }

    async Task UpdateContextAsync(string screen, RecordValue record)
    {
        if (!_contexts.TryGetValue(screen, out var table)) return;
        await foreach (var field in record.GetFieldsAsync(CancellationToken.None))
            if (table.TryLookupSlot(field.Name, out var slot)) _contextValues[screen].Set(slot, field.Value);
    }

    static string Text(FormulaValue value) => value switch
    {
        StringValue s => s.Value,
        ErrorValue e => Errors(e),
        BlankValue => "",
        _ => Convert.ToString(value.ToObject(), CultureInfo.InvariantCulture) ?? "",
    };

    // Contrôle, écran ou App : propriétés évaluées à chaque lecture
    public sealed class ControlRecord(Runtime runtime, Element element, RecordType type) : RecordValue(type)
    {
        public Element Element => element;

        public override bool TryGetField(FormulaType fieldType, string fieldName, out FormulaValue result)
        {
            result = runtime.PropertyAsync(element, fieldName, fieldType).GetAwaiter().GetResult();
            return true;
        }

        public override async Task<(bool Result, FormulaValue Value)> TryGetFieldAsync(FormulaType fieldType, string fieldName, CancellationToken cancellationToken) =>
            (true, await runtime.PropertyAsync(element, fieldName, fieldType));

        public override object ToObject() => element.Name;
    }
}
