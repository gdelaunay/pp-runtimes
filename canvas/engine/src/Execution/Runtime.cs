// Exécution d'une canvas app sur l'interpréteur Power Fx : état (variables, collections, sources en mémoire, contexte des
// écrans, valeurs saisies), propriétés des contrôles évaluées à la lecture, fonctions canvas à effets (ICanvasHost).
// Types : ceux inférés par AppTypes. Hors champ : Self/Parent dans les galeries (ThisItem), composants, connecteurs.
using System.Globalization;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Logging;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed record Trace(string Message, DateTime Timestamp);

sealed class Runtime : ICanvasHost, ITracer
{
    // Syntaxe des formules : en-US (séparateur virgule), comme les sources pa.yaml ; messages en français
    static readonly CultureInfo EnUs = new("en-US");
    static readonly CultureInfo FrFr = new("fr-FR");
    const int MaxDepth = 64;

    // Propriété de sortie d'un contrôle de saisie → propriété d'entrée qui l'initialise
    static readonly Dictionary<string, string> InputOf = new(StringComparer.Ordinal)
    {
        ["Text"] = "Default", ["Value"] = "Default", ["SelectedDate"] = "DefaultDate", ["Selected"] = "Default",
        ["SelectedText"] = "Default", ["SelectedItems"] = "DefaultSelectedItems", ["HtmlText"] = "Default",
    };

    readonly CanvasApp _app;
    readonly AppTypes _types;
    // Moteur standard : fonctions du moteur avec leur implémentation (le Filter de StudioEngine ne sert qu'au typage)
    readonly Engine _engine;
    readonly Element? _appElement;
    readonly Dictionary<string, Element> _elements;
    // Élément de chaque symbole (App pour l'élément App)
    readonly Dictionary<string, Element> _symbols;
    // Formules compilées, avec la table des enregistrements locaux à laquelle leurs valeurs doivent se lier ; Error : formule invalide
    readonly Dictionary<string, (IExpressionEvaluator? Evaluator, ReadOnlySymbolTable? Locals, string? Error)> _compiled = new(StringComparer.Ordinal);

    // État d'une exécution (Reset)
    SymbolValues _globalValues = null!;
    Dictionary<string, SymbolValues> _contextValues = null!;
    readonly Dictionary<string, FormulaValue> _overrides = new(StringComparer.Ordinal);
    readonly Stack<string> _history = new();
    readonly Stack<string?> _screens = new();
    int _depth;

    public string? CurrentScreen { get; private set; }
    public List<Trace> Traces { get; } = [];
    public List<string> Notifications { get; } = [];
    public List<string> AssertFailures { get; } = [];

    // Scripts : formules exécutées hors des éléments (étapes de test…), typées avec l'app
    public Runtime(CanvasApp app, IEnumerable<Script>? scripts = null)
    {
        _app = app;
        _types = new AppTypes(app, scripts);
        _engine = new Engine(_types.Config);
        _elements = app.Elements.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _symbols = _elements.Values.GroupBy(e => e.Symbol).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _appElement = app.Elements.FirstOrDefault(e => e.Kind == ElementKind.App);
        Reset();
    }

    // État initial : variables et collections vides, sources vides en mémoire, aucune saisie
    public void Reset()
    {
        var globals = _types.Globals;
        _globalValues = new SymbolValues(globals);
        foreach (var name in globals.SymbolNames.Select(n => n.Name.Value))
        {
            if (!globals.TryLookupSlot(name, out var slot)) continue;
            var type = globals.GetTypeFromSlot(slot);
            _globalValues.Set(slot, _symbols.TryGetValue(name, out var e) ? new ControlRecord(this, e, (RecordType)type)
                : type is TableType table ? FormulaValue.NewTable(table.ToRecord())
                : FormulaValue.NewBlank(type));
        }
        _contextValues = _types.Contexts.ToDictionary(c => c.Key, c => Blank(c.Value), StringComparer.Ordinal);
        _overrides.Clear();
        _history.Clear();
        _screens.Clear();
        CurrentScreen = null;
        Traces.Clear();
        Notifications.Clear();
        AssertFailures.Clear();
    }

    static SymbolValues Blank(SymbolTable table)
    {
        var values = new SymbolValues(table);
        foreach (var name in table.SymbolNames.Select(n => n.Name.Value))
            if (table.TryLookupSlot(name, out var slot)) values.Set(slot, FormulaValue.NewBlank(table.GetTypeFromSlot(slot)));
        return values;
    }

    // Démarrage : App.OnStart, puis l'écran de départ (App.StartScreen, sinon le premier) et son OnVisible. Renvoie l'erreur
    public async Task<string?> StartAsync()
    {
        if (_appElement != null && await RunAsync(_appElement, "OnStart") is ErrorValue error) return Errors(error);
        var start = _appElement?.Formulas.GetValueOrDefault("StartScreen") is { } formula
            && await EvalAsync(_appElement, formula.Text, false, null) is ControlRecord { Element.Kind: ElementKind.Screen } s ? s.Element.Name
            : _app.Screens.FirstOrDefault();
        return start == null ? null : await ShowAsync(start) is ErrorValue e ? Errors(e) : null;
    }

    async Task<FormulaValue> ShowAsync(string screen)
    {
        CurrentScreen = screen;
        return await RunAsync(_elements[screen], "OnVisible");
    }

    // Formule d'une propriété de l'élément ; sans formule : true
    Task<FormulaValue> RunAsync(Element e, string property) =>
        e.Formulas.GetValueOrDefault(property) is { } formula
            ? EvalAsync(e, formula.Text, formula.Behavior, null)
            : Task.FromResult<FormulaValue>(FormulaValue.New(true));

    public static string Errors(ErrorValue error) => string.Join(" ; ", error.Errors.Select(e => e.Message));

    // ---- Évaluation ----

    // Formule évaluée dans l'état courant. Owner : élément de la formule (Self, Parent, contexte de son écran) ; null : script,
    // sur l'écran courant. Locals : enregistrements propres à la formule (TestCaseResult…)
    public async Task<FormulaValue> EvalAsync(Element? owner, string text, bool behavior, FormulaType? expected, RecordValue? locals = null)
    {
        if (_depth >= MaxDepth) return Error("référence circulaire ou imbrication trop profonde", expected);
        var screen = owner?.Screen ?? CurrentScreen;
        var key = $"{screen}\u0001{owner?.Name}\u0001{behavior}\u0001{expected?._type}\u0001{locals?.Type._type}\u0001{text}";
        if (!_compiled.TryGetValue(key, out var compiled)) _compiled[key] = compiled = Compile(owner, text, behavior, expected, locals?.Type, screen);
        if (compiled.Evaluator is not { } evaluator) return Error($"formule invalide : {compiled.Error}", expected);

        var values = new List<ReadOnlySymbolValues>();
        if (locals != null) values.Add(ReadOnlySymbolValues.NewFromRecord(compiled.Locals!, locals));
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

    (IExpressionEvaluator? Evaluator, ReadOnlySymbolTable? Locals, string? Error) Compile(Element? owner, string text, bool behavior,
        FormulaType? expected, RecordType? localsType, string? screen)
    {
        var locals = localsType == null ? null : ReadOnlySymbolTable.NewFromRecord(localsType, "locals");
        var options = Options(behavior);
        var check = new CheckResult(_engine)
            .SetText(FormulaRewriter.Rewrite(_engine, text, options, owner), options)
            .SetBindingInfo(Symbols(locals, screen))
            .SetDefaultErrorCulture(FrFr);
        if (expected != null) check.SetExpectedReturnValue(expected, allowCoerceTo: true);
        check.ApplyErrors();
        return check.IsSuccess
            ? (check.GetEvaluator(), locals, null)
            : (null, locals, string.Join(" ; ", check.Errors.Where(e => !e.IsWarning).Select(e => e.Message)));
    }

    ReadOnlySymbolTable Symbols(ReadOnlySymbolTable? locals, string? screen)
    {
        var tables = new List<ReadOnlySymbolTable>();
        if (locals != null) tables.Add(locals);
        if (screen != null && _types.Contexts.TryGetValue(screen, out var ctx)) tables.Add(ctx);
        tables.Add(_types.Globals);
        return ReadOnlySymbolTable.Compose([.. tables]);
    }

    static ParserOptions Options(bool behavior) => new() { AllowsSideEffects = behavior, NumberIsFloat = true, Culture = EnUs };

    static FormulaValue Error(string message, FormulaType? type) =>
        FormulaValue.NewError(new ExpressionError { Message = message, Kind = ErrorKind.Custom }, type ?? FormulaType.Blank);

    // Formules nommées (App.Formulas) recalculées avant chaque évaluation de premier niveau, dans l'ordre de déclaration
    async Task RefreshNamedFormulasAsync()
    {
        foreach (var (name, text) in _types.NamedFormulas)
        {
            if (!_types.Globals.TryLookupSlot(name, out var slot)) continue;
            var value = await EvalAsync(null, text, false, _types.Globals.GetTypeFromSlot(slot));
            if (value is not ErrorValue) _globalValues.Set(slot, value);
        }
    }

    // ---- Propriétés des contrôles ----

    // Valeur saisie (SetProperty), sinon formule de la propriété, sinon celle de l'entrée qui l'initialise, sinon défaut du catalogue
    public async Task<FormulaValue> PropertyAsync(Element e, string property, FormulaType type)
    {
        if (_overrides.TryGetValue($"{e.Name}.{property}", out var value)) return Coerce(value, type);
        if (Formula(e, property) is { } text) return Coerce(await EvalAsync(e, text, false, type), type);
        if (InputOf.TryGetValue(property, out var input) && Formula(e, input) is { } initial)
            return Coerce(await EvalAsync(e, initial, false, null), type);
        return FormulaValue.NewBlank(type);
    }

    static string? Formula(Element e, string property) =>
        e.Formulas.GetValueOrDefault(property) is { Behavior: false } formula ? formula.Text : e.Defaults.GetValueOrDefault(property);

    // Valeur simple vers le type de la propriété (Text: =5, SetProperty(txt.Text, 5) : acceptés par Studio ; le moteur
    // vérifie le type attendu sans convertir la valeur)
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
                return await RunAsync(c.Element, "OnSelect") is ErrorValue error ? error : ok;
            case "SetProperty" when args is [StringValue target, var value]:
                _overrides[target.Value] = value;
                return ok;
            case "Reset" when args is [ControlRecord c]:
                foreach (var key in _overrides.Keys.Where(k => k.StartsWith(c.Element.Name + ".", StringComparison.Ordinal)).ToList()) _overrides.Remove(key);
                return ok;
            case "Navigate" when args is [ControlRecord { Element.Kind: ElementKind.Screen } screen, ..]:
                if (CurrentScreen != null)
                {
                    if (await RunAsync(_elements[CurrentScreen], "OnHidden") is ErrorValue hidden) return hidden;
                    _history.Push(CurrentScreen);
                }
                if (args.Count > 2 && args[2] is RecordValue context) await UpdateContextAsync(screen.Element.Name, context);
                return await ShowAsync(screen.Element.Name) is ErrorValue visible ? visible : ok;
            case "Back":
                if (_history.Count == 0) return ok;
                if (CurrentScreen != null && await RunAsync(_elements[CurrentScreen], "OnHidden") is ErrorValue h) return h;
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
        Traces.Add(new Trace(message, DateTime.UtcNow));
        return Task.CompletedTask;
    }

    async Task UpdateContextAsync(string screen, RecordValue record)
    {
        if (!_types.Contexts.TryGetValue(screen, out var table)) return;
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
}
