// Exécution d'une canvas app sur l'interpréteur Power Fx : état (variables, collections, sources en mémoire, contexte des
// écrans, valeurs saisies), propriétés des contrôles gardées en cache avec leurs dépendances (Runtime.Recalc), fonctions canvas
// à effets (ICanvasHost). Types : ceux inférés par AppTypes. Contrôles : Runtime.Controls (saisie, listes), Runtime.Galleries,
// Runtime.Forms, Runtime.Components, Runtime.Timers ; tables Dataverse : Runtime.Data ; connecteurs : Runtime.Connectors ;
// autres fonctions canvas : Runtime.Functions.
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.IR;
using Microsoft.PowerFx.Core.Utils;
using Microsoft.PowerFx.Logging;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed record Trace(string Message, DateTime Timestamp);

// Données et réglages d'une exécution : lignes de chaque table Dataverse (Testing/TestData : colonne → string, double, bool,
// DateTime, Guid, liste de libellés pour un choix multiple ; choix en libellé, lookup en Guid de la ligne visée), champs de
// User(), valeurs de Param(). Store : source des lignes de chaque table (Data/Dataverse ou Data/TabularStore en direct) ; sans
// elle, ou si elle renvoie null pour une table, en mémoire avec Data. Connectors : appels des connecteurs (simulés par les
// données de test, ou en direct) ; sans lui, aucun appel simulé. MediaUrl : l'URL d'un média de l'app pour l'UI (Hosting en dev,
// autre selon l'hôte) ; sans elle, la valeur d'une image nommée reste son nom : le moteur ne construit pas d'URL. Elle n'est
// appelée que pour un média qui a des octets (Media.Content). ImageUrl : l'URL d'une image gardée par la source (colonne image
// Dataverse), que l'hôte sert en la demandant au store (ITableStore.ImageAsync) ; sans elle, le moteur la nomme lui-même (ImageLink).
// Download : téléchargement d'une image par son URL externe (http, https), pour les mesures du contrôle Image ; null : échec ; sans
// lui, rien n'est téléchargé (mesures blank). Le moteur n'accède pas au réseau lui-même. Blob : l'URL pour l'UI, le nom, le type et les octets
// d'un fichier déposé (AddMedia, Attachments) par son URI appres://blobmanager/… ; null : inconnu. SampleUrl : l'image de
// remplacement d'une ressource d'exemple du player, par son chemin (« /ctrllib/modernCard/images/SampleCardImage.svg ») ;
// null : l'hôte n'en a pas, l'image est blank
sealed record RunContext(
    IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>> Data,
    IReadOnlyDictionary<string, string> User,
    IReadOnlyDictionary<string, string> Params,
    Func<DataSource, ITableStore?>? Store = null,
    IConnectorService? Connectors = null,
    Func<string, string>? MediaUrl = null,
    IReadOnlyList<SeedAssociation>? Associations = null,
    Func<ImageLink, string>? ImageUrl = null,
    Func<Uri, Task<byte[]?>>? Download = null,
    Func<string, (string Url, string Name, string ContentType, byte[] Content)?>? Blob = null,
    Func<string, string?>? SampleUrl = null)
{
    public static readonly RunContext Empty = new(new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>(),
        new Dictionary<string, string>(), new Dictionary<string, string>());
}

// Question de Confirm : message, puis les options de son record (null : le texte par défaut de l'hôte)
sealed record Confirmation(string Message, string? Title, string? Subtitle, string? ConfirmButton, string? CancelButton);

sealed partial class Runtime : ICanvasHost, ITracer
{
    // Syntaxe des formules : en-US (séparateur virgule), comme les sources pa.yaml, quelle que soit la locale ; messages dans
    // la langue courante (I18n)
    static readonly CultureInfo EnUs = new("en-US");
    // Locale par défaut : celle des relevés
    public static readonly CultureInfo DefaultCulture = new("fr-FR");

    // Locale de l'app, celle du navigateur au player : Language(), Text, Value, Calendar.*, valeurs converties en texte
    public CultureInfo Culture { get; init; } = DefaultCulture;
    const int MaxDepth = 64;
    // Graisse CSS d'un défaut texte → option FontWeight (EvalAsync, littéral d'énumération)
    static readonly Dictionary<string, string> CssWeights = new(StringComparer.Ordinal)
    {
        ["300"] = "Lighter", ["400"] = "Normal", ["600"] = "Semibold", ["700"] = "Bold",
    };
    // Garde-fou d'une action : au-delà, c'est une boucle de formules, pas une app complexe ; l'action rend une erreur au
    // lieu de laisser le process gonfler sans fin. Réglable pour les tests
    public int MaxEvaluations { get; set; } = 100_000;

    readonly CanvasApp _app;
    readonly RunContext _context;
    readonly AppTypes _types;
    readonly RewriteNames _names;
    // RecalcEngine sans son recalcul (pas de SetFormula : dépendances suivies par Runtime.Recalc) : il n'expose que les fonctions
    // implémentées, dont celles de la config (ParseJSON) ; le Filter de StudioEngine ne sert qu'au typage
    readonly RecalcEngine _engine;
    readonly Element? _appElement;
    readonly Dictionary<string, Element> _elements;
    // Élément de chaque symbole (App pour l'élément App)
    readonly Dictionary<string, Element> _symbols;
    // Médias de l'app par nom (sensible à la casse, comme les noms des formules)
    readonly Dictionary<string, Media> _media = new(StringComparer.Ordinal);
    // Formules compilées, avec la table des enregistrements locaux à laquelle leurs valeurs doivent se lier et les atomes qu'elles
    // lisent (Runtime.Recalc) ; Error : formule invalide
    readonly Dictionary<string, (IExpressionEvaluator? Evaluator, ReadOnlySymbolTable? Locals, string[] Reads, string? Error)> _compiled = new(StringComparer.Ordinal);

    // État d'une exécution (Reset)
    SymbolValues _globalValues = null!;
    Dictionary<string, SymbolValues> _contextValues = null!;
    readonly Dictionary<string, FormulaValue> _overrides = new(StringComparer.Ordinal);
    // Écrans quittés par Navigate, avec la transition de l'arrivée sur le suivant (Back joue son inverse)
    readonly Stack<(string Screen, string? Transition)> _history = new();
    // Transition de la dernière navigation (ScreenTransition : Fade, Cover…), publiée avec le nouvel écran ; null : aucune
    string? _transition;
    readonly Stack<string?> _screens = new();
    int _depth;
    // Évaluations de l'action en cours (remise à zéro à chaque premier niveau), pour MaxEvaluations
    int _actionEvaluations;

    public string? CurrentScreen { get; private set; }
    public List<Trace> Traces { get; } = [];
    public List<string> Notifications { get; } = [];
    // Notification d'une erreur d'écriture (Studio : « Erreur réseau lors de l'utilisation de la fonction Patch : [T] … »)
    readonly ConditionalWeakTable<ExpressionError, string> _notices = new();
    public List<string> Launches { get; } = [];

    // Bandeau de notification (relevé au player : Information par défaut, retiré après 10 s ; Timeout 0 : jusqu'à la fermeture)
    void Notify(string text, string type, double timeout = 10000)
    {
        Notifications.Add(text);
        _effects.Add(new Effect("notify", text, Type: type, Timeout: timeout));
    }
    // Bandeau intégré du player (boutons MR, ReadNFC, ShowHostInfo) : reste jusqu'à la fermeture, et une fois fermé ne
    // revient pas de la session (relevé au player web)
    void NotifyOnce(string text, string type)
    {
        Notifications.Add(text);
        _effects.Add(new Effect("notify", text, Type: type, Timeout: 0, Once: true));
    }
    // Confirm : la question posée à l'utilisateur, la réponse de l'hôte (true : confirmé) ; sans hôte (tests), faux
    public Func<Confirmation, Task<bool>>? Confirm { get; init; }
    public List<string> AssertFailures { get; } = [];
    // Pannes du moteur (exception inattendue au typage ou pendant une évaluation), une fois chacune : l'hôte les signale
    // (cas de test en échec, journal du runtime de dev)
    public List<string> Faults { get; } = [];

    void Fault(string fault)
    {
        if (!Faults.Contains(fault)) Faults.Add(fault);
    }

    // Scripts : formules exécutées hors des éléments (étapes de test…), typées avec l'app
    public Runtime(CanvasApp app, IEnumerable<Script>? scripts = null, RunContext? context = null)
        : this(new AppTypes(app, scripts), context) { }

    // App déjà typée (types partagés entre les sessions du runtime de dev)
    public Runtime(AppTypes types, RunContext? context = null)
    {
        var app = types.App;
        _app = app;
        _layout = app.Layout;
        _context = context ?? RunContext.Empty;
        _types = types;
        _engine = new RecalcEngine(_types.Config);
        _engine.IRTransformList.Add(new Delegation(this));
        _elements = app.Elements.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        _names = new RewriteNames(n => _elements.TryGetValue(n, out var e) && e.Kind is ElementKind.Control or ElementKind.Screen,
            _types.Tables.ContainsKey, n => _types.Globals.TryLookupSlot(n, out _), n => _elements.TryGetValue(n, out var e) && IsGallery(e),
            (collection, gallery) => _types.Globals.TryLookupSlot(collection, out var slot) && _types.Globals.GetTypeFromSlot(slot) is TableType t
                && _types.TemplateControls(_elements[gallery]).Any(c => t.ToRecord().FieldNames.Contains(c.Name)));
        _symbols = _elements.Values.GroupBy(e => e.Symbol).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        foreach (var media in app.Media) _media[media.Name] = media;
        _appElement = app.Elements.FirstOrDefault(e => e.Kind == ElementKind.App);
        DeclareNamedFormulas();
        Reset();
    }

    // État initial : variables et collections vides, tables Dataverse avec les données de test, aucune saisie, aucune valeur en cache
    public void Reset()
    {
        ResetCells();
        // Associations N-N de départ (données de test) : repris dans le suivi en mémoire avant la construction des tables
        _associations = new Associations();
        foreach (var a in _context.Associations ?? []) _associations.Seed(a.Intersect, a.One, a.Two);
        var globals = _types.Globals;
        _globalValues = new SymbolValues(globals);
        foreach (var name in globals.SymbolNames.Select(n => n.Name.Value))
        {
            if (!globals.TryLookupSlot(name, out var slot)) continue;
            var type = globals.GetTypeFromSlot(slot);
            _globalValues.Set(slot, _symbols.TryGetValue(name, out var e) ? new ControlRecord(this, e, (RecordType)type)
                : _types.Themes.Contains(name) ? _types.ThemeValue(name)
                : _media.ContainsKey(name) ? FormulaValue.New(name)
                : type is TableType table ? _types.Tables.ContainsKey(name) ? DataTable(name, table) : new Collection(this, "v:" + name, table.ToRecord(), [])
                : FormulaValue.NewBlank(type));
        }
        _contextValues = _types.Contexts.ToDictionary(c => c.Key, c => Blank(c.Value), StringComparer.Ordinal);
        _overrides.Clear();
        ResetControls();
        _host = null;
        _history.Clear();
        _transition = null;
        _screens.Clear();
        CurrentScreen = null;
        Traces.Clear();
        Notifications.Clear();
        Launches.Clear();
        AssertFailures.Clear();
        Faults.Clear();
        Faults.AddRange(_types.Faults);
        _saved.Clear();
        _sourceErrors.Clear();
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
        var shown = start == null ? null : await ShowAsync(start) is ErrorValue e ? Errors(e) : null;
        await SettleAsync();
        return shown;
    }

    // Transition du retour : l'écran quitté repart par où l'autre est venu (Cover ↔ UnCoverRight, UnCover ↔ CoverRight)
    static string? Inverse(string? transition) => transition switch
    {
        "Cover" => "UnCoverRight",
        "UnCoverRight" => "Cover",
        "UnCover" => "CoverRight",
        "CoverRight" => "UnCover",
        _ => transition,
    };

    async Task<FormulaValue> ShowAsync(string screen)
    {
        CurrentScreen = screen;
        Invalidate("screen");
        if (await RunAsync(_elements[screen], "OnVisible") is ErrorValue error) return error;
        return await ShowTimersAsync(screen) is ErrorValue timers ? timers : await ShowSlidersAsync(screen);
    }

    // Formule d'une propriété de l'élément ; sans formule : true
    Task<FormulaValue> RunAsync(Element e, string property) =>
        e.Formulas.GetValueOrDefault(property) is { } formula
            ? EvalAsync(e, formula.Text, formula.Behavior, null)
            : Task.FromResult<FormulaValue>(FormulaValue.New(true));

    public static string Errors(ErrorValue error) => string.Join(" ; ", error.Errors.Select(e => e.Message));

    // ---- Évaluation ----

    // Formule évaluée dans l'état courant. Owner : élément de la formule (Self, Parent, contexte de son écran) ; null : script,
    // sur l'écran courant. Locals : enregistrements propres à la formule (TestCaseResult…) ; à défaut, ThisItem de la galerie
    // ou du formulaire de l'élément (rowScope = false : Items de la galerie elle-même et ses propriétés propres, ThisItem de la
    // galerie qui l'englobe)
    public async Task<FormulaValue> EvalAsync(Element? owner, string text, bool behavior, FormulaType? expected, RecordValue? locals = null, bool rowScope = true)
    {
        if (_depth >= MaxDepth)
        {
            _overflow = true;
            return Error(T($"référence circulaire ou imbrication trop profonde"), expected);
        }
        // Littéral texte constant là où une énumération fermée est attendue : le libellé vide donne vide, un libellé qui
        // nomme une option donne cette option — pas une erreur de coercion. Défauts texte du catalogue relevés dans Studio :
        // « "" » des BorderStyle/FontWeight, « "no" »/« "yes" »/« "Reflow" » de PowerAppsOneGrid (même coercion que l'entrée
        // JSON, Hosting/JsonValues) ; ceux du composant de code BarcodeReader, en minuscules ou en mots (« "solid" »,
        // « "Select to scan" ») et en graisse CSS (« "600" ») : l'option de même nom sans casse ni espaces, la graisse par son
        // poids. Un libellé non vide qui ne nomme aucune option reste une formule invalide.
        if (expected is OptionSetValueType options)
        {
            var literal = text.Trim();
            if (literal.Length >= 2 && literal[0] == '"' && literal[^1] == '"')
            {
                var label = literal[1..^1].Replace("\"\"", "\"");
                if (label == "") return FormulaValue.NewBlank(expected);
                if (options.TryGetValue(new DName(label), out var option)) return option;
                var name = CssWeights.GetValueOrDefault(label, label.Replace(" ", ""));
                if (options.LogicalNames.FirstOrDefault(o => string.Equals(o, name, StringComparison.OrdinalIgnoreCase)) is { } match
                    && options.TryGetValue(match, out var loose)) return loose;
            }
        }
        // ThisItem : seulement pour une formule qui le lit (Studio n'expose pas les colonnes de la ligne sans ThisItem.)
        if (locals == null && text.Contains("ThisItem") && (rowScope ? owner?.ItemScope : owner?.OuterScope) is { } scope
            && await ThisItemAsync(scope, text.Contains("IsSelected")) is { } row)
            locals = FormulaValue.NewRecordFromFields(new NamedValue("ThisItem", row));
        var screen = owner?.Screen ?? CurrentScreen;
        var key = $"{screen}\u0001{owner?.Name}\u0001{behavior}\u0001{expected?._type}\u0001{locals?.Type._type}\u0001{text}";
        if (!_compiled.TryGetValue(key, out var compiled)) _compiled[key] = compiled = Compile(owner, text, behavior, expected, locals?.Type, screen);
        if (compiled.Evaluator is not { } evaluator) return Error(T($"formule invalide : {compiled.Error}"), expected);

        var values = new List<ReadOnlySymbolValues>();
        if (locals != null) values.Add(ReadOnlySymbolValues.NewFromRecord(compiled.Locals!, locals));
        if (screen != null && _contextValues.TryGetValue(screen, out var ctx)) values.Add(ctx);
        values.Add(_globalValues);
        var config = new RuntimeConfig(ReadOnlySymbolValues.Compose([.. values]));
        config.AddService<ICanvasHost>(this);
        config.AddService<IConnectorHost>(this);
        config.AddService<ITracer>(this);
        config.SetCulture(Culture);

        if (_depth == 0 && !_acting && !_settling) { _overflow = false; _actionEvaluations = 0; }
        _depth++;
        _screens.Push(screen);
        Evaluations++;
        try
        {
            if (++_actionEvaluations > MaxEvaluations)
            {
                _overflow = true;
                return Error(T($"trop d'évaluations dans une action : boucle de formules ?"), expected);
            }
            // Lectures : formules nommées à jour avant l'évaluation ; l'App et les scripts voient le contexte de l'écran courant
            foreach (var atom in compiled.Reads)
            {
                if (!_fresh && _named.ContainsKey(atom) && !_cells.ContainsKey(atom)) await NamedFormulaAsync(atom);
                Track(atom);
            }
            if (owner?.Screen == null) Track("screen");
            var result = await evaluator.EvalAsync(CancellationToken.None, config);
            // Écriture en échec non gérée dans une action (clic, étape de test) : notifiée comme dans Studio, une fois, avec sa
            // première erreur ; pas les autres erreurs (Set(x, 1/0) : aucune notification, vérifié dans Power Apps)
            if (behavior && _depth == 1 && result is ErrorValue { Errors: [var first, ..] } && _notices.TryGetValue(first, out var notice))
                Notify(notice, "Error");
            return result;
        }
        // Refus d'une source ou panne du réseau (mode direct) : erreur de formule. Toute autre exception est une panne du
        // moteur : rendue en erreur pour ne pas arrêter l'app, et gardée dans Faults
        catch (Exception ex)
        {
            if (ex is not (RejectedException or HttpRequestException or OperationCanceledException)) Fault(T($"{owner?.Name} « {text} » : {ex}"));
            return Error(ex.Message, expected);
        }
        finally
        {
            _screens.Pop();
            _depth--;
            // Fin d'une action : cache vérifié, UI à l'écoute mise à jour
            if (_depth == 0 && !_acting) await SettleAsync();
        }
    }

    (IExpressionEvaluator? Evaluator, ReadOnlySymbolTable? Locals, string[] Reads, string? Error) Compile(Element? owner, string text, bool behavior,
        FormulaType? expected, RecordType? localsType, string? screen)
    {
        var locals = localsType == null ? null : ReadOnlySymbolTable.NewFromRecord(localsType, "locals");
        var options = Options(behavior);
        CheckResult Check(string formula, FormulaType? type)
        {
            var result = new CheckResult(_engine)
                .SetText(FormulaRewriter.Rewrite(_engine, formula, options, owner, _names), options)
                .SetBindingInfo(Symbols(locals, screen))
                .SetDefaultErrorCulture(ErrorCulture);
            if (type != null) result.SetExpectedReturnValue(type, allowCoerceTo: true);
            result.ApplyErrors();
            return result;
        }
        var check = Check(text, expected);
        // Colonne image d'une table (record {Full, Value}) là où une image est attendue : sa miniature, comme Studio
        // (Image: =ThisItem.Photo ; .Full pour le format réel)
        if (!check.IsSuccess && expected == Types.Image && Check(text, null) is { IsSuccess: true, ReturnType: RecordType image }
            && image.FieldNames.Contains("Full") && image.FieldNames.Contains("Value") && image.GetFieldType("Value") == Types.Image)
            check = Check($"({text}).Value", expected);
        if (check.IsSuccess && ReadsManyInRowScope(check)) return (null, locals, [], ManyInRowScope);
        return check.IsSuccess
            ? (check.GetEvaluator(), locals, Reads(check.Parse.Root, screen), null)
            : (null, locals, [], string.Join(" ; ", check.Errors.Where(e => !e.IsWarning).Select(e => e.Message)));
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

    // ---- Propriétés des contrôles ----

    // Formule de la propriété (hors propriété d'action), sinon défaut du catalogue
    static string? Formula(Element e, string property) =>
        e.Formulas.GetValueOrDefault(property) is { Behavior: false } formula ? formula.Text : e.Defaults.GetValueOrDefault(property);

    // Valeur vers le type attendu (le moteur vérifie le type attendu sans convertir la valeur) : valeur simple en texte
    // (Text: =5, SetProperty(txt.Text, 5) : acceptés par Studio), record et table ramenés aux colonnes du type
    FormulaValue Coerce(FormulaValue value, FormulaType type)
    {
        if (value is ErrorValue || value.Type == type || value is BlankValue) return value;
        // Une valeur d'énumération dans une propriété de texte : son libellé (les familles du menu Police, notamment)
        if (type == FormulaType.String && value is OptionSetValue option) return FormulaValue.New(option.Option);
        if (type == FormulaType.String && value is BooleanValue b) return FormulaValue.New(b.Value ? "true" : "false");
        // Nombre en texte : à la locale, comme Text (« 1,5 » en français)
        if (type == FormulaType.String && value is PrimitiveValue<double> or PrimitiveValue<decimal>)
            return FormulaValue.New(Convert.ToString(value.ToObject(), Culture) ?? "");
        // Date et date-heure en texte : formats courts de la locale (relevé fr-FR « 01/01/2026 08:30 », en-US « 1/1/2026 8:30 AM »)
        if (type == FormulaType.String && value is DateValue date) return FormulaValue.New(date.GetConvertedValue(null).ToString("d", Culture));
        if (type == FormulaType.String && value is DateTimeValue dateTime) return FormulaValue.New(dateTime.GetConvertedValue(null).ToString("g", Culture));
        // Texte dans une propriété Image (URL, data URI, nom de média) : le même texte, typé Image (exigé par les lectures typées)
        if ((type == Types.Image || type == Types.Media) && value is StringValue url) return new StringValue(IRContext.NotInSource(type), url.Value);
        if (type is RecordType rt && value is RecordValue record) return Conform(record, rt);
        if (type is TableType tt && value is TableValue table)
            return FormulaValue.NewTable(tt.ToRecord(), Rows(table).Select(r => Conform(r, tt.ToRecord())));
        return value;
    }

    // Record aux colonnes du type : champ par son nom, sinon par son nom d'affichage (record écrit avec les noms d'une table
    // Dataverse, que le moteur ne traduit pas hors de Patch), champs absents vides, valeurs converties
    RecordValue Conform(RecordValue record, RecordType type) =>
        FormulaValue.NewRecordFromFields(type, type.FieldNames.Select(n =>
        {
            var field = type.GetFieldType(n);
            var name = record.Type.FieldNames.Contains(n) ? n
                : type._type.DisplayNameProvider?.TryGetDisplayName(new DName(n), out var display) == true ? display.Value : null;
            var value = name != null && record.Type.FieldNames.Contains(name) ? record.GetField(name) : FormulaValue.NewBlank(field);
            return new NamedValue(n, value.Type == field ? value : Coerce(value, field));
        }));

    // ---- Fonctions canvas ----

    public async Task<FormulaValue> InvokeAsync(string name, IReadOnlyList<FormulaValue> args, FormulaType returnType)
    {
        var ok = FormulaValue.New(true);
        switch (name)
        {
            case "Select" when args is [ControlRecord c, ..]:
                var row = args.Count > 1 && args[1] is NumberValue n ? (int)n.Value : (int?)null;
                var child = args.Count > 2 && args[2] is ControlRecord inRow ? inRow.Element : null;
                return await SelectAsync(c.Element, row, child) is ErrorValue error ? error : ok;
            case "__Set" when args is [StringValue variable, var value]:
                if (!_types.Globals.TryLookupSlot(variable.Value, out var slot)) return Error(T($"Set : {variable.Value} inconnu"), returnType);
                if (value is ErrorValue setValueError) return setValueError;
                _globalValues.Set(slot, Stored(Coerce(value, _types.Globals.GetTypeFromSlot(slot)), "v:" + variable.Value));
                Invalidate("v:" + variable.Value);
                return ok;
            case "SetProperty" when args is [StringValue target, var value]:
                return await SetPropertyAsync(target.Value, value) is ErrorValue setError ? setError : ok;
            case "Reset" when args is [ControlRecord { Element.Component: not null } component]:
                return await ResetComponentAsync(component.Element) is ErrorValue resetError ? resetError : ok;
            case "Reset" when args is [ControlRecord c]:
                ResetControl(c.Element);
                return ok;
            case var call when call.IndexOf('.') is > 0 and var dot:
                return await CallComponentAsync(call[..dot], call[(dot + 1)..], args, returnType);
            case "SubmitForm" or "NewForm" or "EditForm" or "ViewForm" or "ResetForm" when args is [ControlRecord { Element.Items: "DataSource" } form]:
                return await FormActionAsync(name, form.Element) is ErrorValue formError ? formError : ok;
            case "Navigate" when args is [ControlRecord { Element.Kind: ElementKind.Screen } screen, ..]:
            {
                var transition = args.Count > 1 && args[1] is OptionSetValue { Option: not "None" } t ? t.Option : null;
                if (CurrentScreen != null)
                {
                    if (await RunAsync(_elements[CurrentScreen], "OnHidden") is ErrorValue hidden) return hidden;
                    _history.Push((CurrentScreen, transition));
                }
                if (args.Count > 2 && args[2] is RecordValue context) await UpdateContextAsync(screen.Element.Name, context);
                _transition = transition;
                return await ShowAsync(screen.Element.Name) is ErrorValue visible ? visible : ok;
            }
            // Back(transition?) : sans argument, l'inverse de la transition de l'aller (Fade : fondu entrant, relevé)
            case "Back":
            {
                if (_history.Count == 0) return ok;
                if (CurrentScreen != null && await RunAsync(_elements[CurrentScreen], "OnHidden") is ErrorValue h) return h;
                var (previous, forward) = _history.Pop();
                _transition = args.Count > 0 ? args[0] is OptionSetValue { Option: not "None" } t ? t.Option : null : Inverse(forward);
                return await ShowAsync(previous) is ErrorValue v ? v : ok;
            }
            case "UpdateContext" when args is [RecordValue record]:
                if (_screens.Peek() is { } current) await UpdateContextAsync(current, record);
                return ok;
            case "Notify" when args.Count > 0:
                Notify(Text(args[0]), args.Count > 1 && args[1] is OptionSetValue type ? type.Option : "Information",
                    args.Count > 2 && args[2] is NumberValue or DecimalValue ? Math.Max(0, Convert.ToDouble(args[2].ToObject(), CultureInfo.InvariantCulture)) : 10000);
                return ok;
            // ReadNFC : fonction mobile, dans le navigateur elle échoue (relevé au player web). Gestion des erreurs active :
            // l'erreur est rendue ; désactivée : bandeau rose et record vide (doc Microsoft)
            case "ReadNFC":
            {
                var message = T($"Échec de ReadNFC : la lecture de la balise n’est pas prise en charge dans le navigateur Web.");
                if (_app.ErrorHandling) return Error(message, returnType);
                NotifyOnce(message, "Error");
                return FormulaValue.NewBlank(returnType);
            }
            // ShowHostInfo(HostInfo.OfflineSync) : la page de statut hors connexion n'existe que sur mobile ou Windows ;
            // dans le navigateur, bandeau gris quel que soit le réglage des erreurs (relevé au player web)
            case "ShowHostInfo":
                NotifyOnce(T($"La page de statut hors connexion s’applique uniquement lors de l’exécution de l’application sur un lecteur mobile ou Windows."), "Information");
                return ok;
            case "Confirm" when args.Count > 0:
            {
                string? Option(string field) => args.Count > 1 && args[1] is RecordValue options && options.Type.FieldNames.Contains(field)
                    && options.GetField(field) is var v and not BlankValue ? Text(v) : null;
                var question = new Confirmation(Text(args[0]), Option("Title"), Option("Subtitle"), Option("ConfirmButton"), Option("CancelButton"));
                return FormulaValue.New(Confirm != null && await Confirm(question));
            }
            case "Assert" when args.Count > 0:
                if (args[0] is not BooleanValue { Value: true })
                    AssertFailures.Add(args.Count > 1 ? Text(args[1]) : args[0] is ErrorValue err ? Errors(err) : "Assert");
                return ok;
            // Enable, Disable : signaux aux valeurs fixes, sans capteur
            case "Concurrent" or "Exit" or "RequestHide" or "Enable" or "Disable":
                return ok;
            // Effets sur le navigateur, joués par l'UI (Publication.Effects)
            case "Copy" when args is [var copied]:
                _effects.Add(new Effect("copy", Text(copied)));
                return ok;
            case "Download" when args is [var address]:
                _effects.Add(new Effect("download", Text(address)));
                return ok;
            case "Print":
                _effects.Add(new Effect("print"));
                return ok;
            case "SetFocus" when args is [ControlRecord { Element: { } target }]:
                await RequestFocusAsync(target);
                return ok;
        }
        if (await InvokeMoreAsync(name, args, returnType) is { } more) return more;
        return Error(T($"{name} : non pris en charge par le runtime"), returnType);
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
        {
            if (!table.TryLookupSlot(field.Name, out var slot)) continue;
            var atom = $"c:{screen}.{field.Name}";
            _contextValues[screen].Set(slot, Stored(field.Value, atom));
            Invalidate(atom);
        }
    }

    static string Text(FormulaValue value) => value switch
    {
        StringValue s => s.Value,
        ErrorValue e => Errors(e),
        BlankValue => "",
        _ => Convert.ToString(value.ToObject(), CultureInfo.InvariantCulture) ?? "",
    };
}
