// Propriétés des contrôles : valeurs calculées (galerie, formulaire, sélection), saisies (SetProperty), formules ; contrôles
// de saisie (sortie initialisée par une entrée) et listes de choix (sélection dans Items). Comportements relevés dans la doc Microsoft.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Sortie d'un contrôle de saisie → entrée qui l'initialise
    static readonly Dictionary<string, (string Output, string Input)> Inputs = new(StringComparer.Ordinal)
    {
        ["Classic/TextInput"] = ("Text", "Default"), ["ModernTextInput"] = ("Text", "Default"), ["RichTextEditor"] = ("HtmlText", "Default"),
        ["Classic/CheckBox"] = ("Value", "Default"), ["Classic/Toggle"] = ("Value", "Default"),
        ["ModernCheckbox"] = ("Checked", "Default"), ["ModernToggle"] = ("Checked", "Default"),
        ["Classic/Slider"] = ("Value", "Default"), ["ModernSlider"] = ("Value", "Default"), ["Rating"] = ("Value", "Default"),
        ["ModernRating"] = ("Value", "Default"), ["ModernNumberInput"] = ("Value", "Default"),
        ["Classic/DatePicker"] = ("SelectedDate", "DefaultDate"), ["ModernDatePicker"] = ("SelectedDate", "DefaultDate"),
        // Pièces jointes : les pièces de la ligne (Items), puis celles ajoutées ou retirées ; le contrôle moderne prend les
        // siennes dans son `Items` aussi (relevé : une pièce d'Items s'affiche, « Non enregistré »)
        ["Attachments"] = ("Attachments", "Items"), ["ModernAttachments"] = ("Attachments", "Items"),
    };

    // Sorties des contrôles de dépôt de fichiers (FilesAsync) et des lecteurs de codes-barres (ScanAsync) : rien d'autre ne
    // les écrit
    static readonly Dictionary<string, string[]> FileOutputs = new(StringComparer.Ordinal)
    {
        ["AddMedia"] = ["Media", "FileName"], ["Attachments"] = ["Attachments"], ["BarcodeReader"] = ["Barcodes"], ["Barcode"] = ["Text"], ["Camera"] = ["Photo"],
        ["Microphone"] = ["Audio"], ["PenInput"] = ["Image"],
        ["NativePenInput"] = ["Result", "Status", "ErrorCode"],
    };

    static bool IsFileOutput(Element e, string property) =>
        e.Control != null && (FileOutputs.TryGetValue(e.Control, out var outputs) && outputs.Contains(property)
            || e.Control == "Geolocation" && GeoOutputs.ContainsKey(property));

    // Sorties de Geolocation (LocateAsync) et leur valeur avant tout suivi : la forme relevée au player web (nombres à 0,
    // permissions blank, textes vides), trackingStatus « stopped » (valeur supposée : le player web ne fait qu'échouer)
    static readonly Dictionary<string, object?> GeoOutputs = new(StringComparer.Ordinal)
    {
        ["accuracy"] = 0d, ["altitude"] = 0d, ["heading"] = 0d, ["latitude"] = 0d, ["longitude"] = 0d, ["speed"] = 0d,
        ["backgroundPermission"] = null, ["foregroundPermission"] = null, ["notificationPermission"] = null,
        ["errorCode"] = "", ["errorMessage"] = "", ["timestampMs"] = "", ["isTracking"] = false, ["trackingStatus"] = "stopped",
    };

    // Sélection dans Items : entrée par défaut (Text : valeur de la colonne Value ou de la première colonne ; Record ; Table),
    // première ligne sélectionnée à défaut
    enum Pick { Text, Record, Table }
    static readonly Dictionary<string, (string Default, Pick Kind, bool First)> Selections = new(StringComparer.Ordinal)
    {
        ["Classic/DropDown"] = ("Default", Pick.Text, true), ["Classic/Radio"] = ("Default", Pick.Text, false),
        ["ListBox"] = ("Default", Pick.Text, false), ["Classic/ComboBox"] = ("DefaultSelectedItems", Pick.Table, false),
        ["ModernCombobox"] = ("DefaultSelectedItems", Pick.Table, false), ["ModernDropdown"] = ("Default", Pick.Record, false),
        ["ModernRadio"] = ("Default", Pick.Record, false), ["ModernTabList"] = ("Default", Pick.Record, true),
        // Toolbar : un bouton par ligne d'Items, le clic choisit la ligne puis joue OnSelect (Events.PickAsync)
        ["Toolbar"] = ("DefaultSelectedItems", Pick.Table, false),
    };

    // Liste à choix multiple : un choix ajoute ou retire des lignes (SelectedItems, dans l'ordre des choix), Selected est la dernière
    // choisie (relevé : ListBox, clics sur l2 puis l3 → Selected l3, 2 lignes)
    static bool Multiple(Element e) => e.Control == "ListBox";

    // Entrée d'un contrôle de saisie au moment de la saisie (forme textuelle), par clé de la saisie : l'entrée qui change ensuite
    // remplace la saisie, sans OnChange (vérifié dans Power Apps : Default changé par l'app)
    readonly Dictionary<string, string> _entries = new(StringComparer.Ordinal);
    // Sortie au dernier OnChange venu de l'UI, par clé : OnChange seulement si elle a changé depuis (vérifié dans Power Apps)
    readonly Dictionary<string, string> _committed = new(StringComparer.Ordinal);

    // État des contrôles d'une exécution
    void ResetControls()
    {
        _rows.Clear();
        _selected.Clear();
        _checked.Clear();
        _sort.Clear();
        _sortedLines.Clear();
        _search.Clear();
        _searchedLines.Clear();
        _forms.Clear();
        _entries.Clear();
        _committed.Clear();
        _loaded.Clear();
        _items.Clear();
        _heights.Clear();
        ResetTimers();
        _playback.Clear();
        _pdf.Clear();
    }

    // Valeur de la propriété dans le contexte courant (lignes des galeries, instance de composant) : une cellule (Runtime.Recalc)
    public async Task<FormulaValue> PropertyAsync(Element e, string property, FormulaType type)
    {
        var key = await KeyAsync(e, property);
        return Media(await CellAsync(key, type, ScopedRows(e, property), () => ComputePropertyAsync(e, property, type, key)), type);
    }

    // Image ou média (Audio, Video, Document du PDFViewer) d'une app : avec un hôte (RunContext.MediaUrl), le nom d'un média devient l'URL qu'il lui donne, ou blank pour un
    // média sans fichier ; une URL ou une data URI reste telle quelle, et sans hôte le nom est publié tel quel.
    // Les noms sont déclarés en texte (Typing/AppTypes) : un texte égal au nom d'un média, d'où qu'il vienne, est pris pour lui.
    // Une ressource d'exemple du player (média « Uri » comme SampleCardImage, ou chemin « /ctrllib/… » des données d'exemple
    // comme ModernCardGallerySample) devient l'image de remplacement de l'hôte (RunContext.SampleUrl), blank s'il n'en a pas.
    // Un fichier déposé (appres://blobmanager/…, RunContext.Blob) devient de même l'URL que l'hôte lui donne, typée comme la propriété (relue par une formule : X.Image)
    FormulaValue Media(FormulaValue value, FormulaType type)
    {
        if ((type != Types.Image && type != Types.Media) || value is not StringValue text) return value;
        if (_context.Blob?.Invoke(text.Value) is { } blob) return Coerce(FormulaValue.New(blob.Url), type);
        if (_context.MediaUrl is not { } url) return value;
        var sample = _media.TryGetValue(text.Value, out var media) ? media.Content == null ? media.Uri : null
            : text.Value.StartsWith("/ctrllib/", StringComparison.Ordinal) ? text.Value : null;
        if (sample != null) return _context.SampleUrl?.Invoke(sample) is { } placeholder ? Coerce(FormulaValue.New(placeholder), type) : FormulaValue.NewBlank(type);
        return media == null ? value : media.Content != null ? Coerce(FormulaValue.New(url(media.Name)), type) : FormulaValue.NewBlank(type);
    }

    // Calculée (composant, timer, écran courant, galerie, formulaire, carte, sélection), sinon valeur saisie, formule, entrée
    // qui l'initialise, défaut du catalogue
    async Task<FormulaValue> ComputePropertyAsync(Element e, string property, FormulaType type, string key, bool laidOut = true)
    {
        if (await ComponentPropertyAsync(e, property, type) is { } c) return c;
        if (TimerProperty(e, property) is { } timer) return timer;
        if (PlaybackProperty(e, property) is { } playback) return playback;
        if (PdfProperty(e, property) is { } pdf) return pdf;
        if (await View3DPropertyAsync(e, property, type) is { } view3d) return view3d;
        if (e.Kind == ElementKind.App && property == "ActiveScreen")
        {
            Track("screen");
            return CurrentScreen != null && type is RecordType screen ? new ControlRecord(this, _elements[CurrentScreen], screen) : FormulaValue.NewBlank(type);
        }
        if (e.Kind == ElementKind.Screen && property == "Name") return FormulaValue.New(e.Name);
        // Dimensions de l'app sans formule : le layout du .msapr, la taille rapportée par l'hôte en Réactif (l'écran le suit
        // par ses formules par défaut)
        if (Formula(e, property) == null && LayoutValue(e, property) is { } size)
        {
            Track("layout");
            return FormulaValue.New(size);
        }
        // Enfant d'un conteneur auto ou grille : la position calculée (Runtime.Containers)
        if (laidOut && await LaidOutAsync(e, property) is { } laid) return laid;
        // Carte de formulaire : la géométrie calculée (Runtime.Forms)
        if (laidOut && IsCard(e) && await CardGeometryAsync(e, property, type) is { } card) return card;
        // Hauteur automatique : la hauteur rendue (Runtime.Layout)
        if (await MeasuredHeightAsync(e, property, key) is { } measured) return measured;
        // Thème de l'app sans formule : le thème par défaut
        if (e.Kind == ElementKind.App && property == "Theme" && Formula(e, property) == null) return _types.ThemeValue("PowerAppsTheme");
        if (await ImagePropertyAsync(e, property, type) is { } image) return image;
        if (IsGallery(e) && await GalleryPropertyAsync(e, property, type) is { } g) return g;
        if (IsForm(e) && await FormPropertyAsync(e, property, type) is { } f) return f;
        if (property == "Valid" && IsCard(e)) return FormulaValue.New(await CardValidAsync(e));
        if (property == "Error" && IsCard(e)) return FormulaValue.New(await CardErrorAsync(e));
        if (e.Control != null && Selections.ContainsKey(e.Control) && property is "Selected" or "SelectedItems" or "SelectedText")
            return await SelectionPropertyAsync(e, property, type);
        // Pièces jointes modernes : le compte suit `Attachments` (relevé : 1 pièce jointe → AttachmentsCount 1)
        if (e.Control == "ModernAttachments" && property == "AttachmentsCount" && PropertyType(e, "Attachments") is TableType pieces)
            return FormulaValue.New((double)((await PropertyAsync(e, "Attachments", pieces) as TableValue)?.Rows.Count(r => r.IsValue) ?? 0));
        if (TryInput(key, out var value)) return Coerce(await InputOrNewEntryAsync(e, property, key, value), type);
        if (Formula(e, property) is { } text)
            return !e.Formulas.ContainsKey(property) && IsConstant(text) ? await ConstantAsync(e, text, type)
                : Coerce(await EvalAsync(e, text, false, type, rowScope: property != e.Items), type);
        if (await EntryAsync(e, property) is { } entry) return Coerce(entry, type);
        // Pièces jointes sans fichier : une table vide (relevé : CountRows 0)
        if (type is TableType empty && IsFileOutput(e, property)) return FormulaValue.NewTable(empty.ToRecord());
        // Scanneur legacy sans scan : texte vide (relevé : JSON(Barcode1.Text) vaut "") ; caméra sans photo : de même (relevé
        // après un clic sans flux)
        if ((e.Control, property) is ("Barcode", "Text") or ("Camera", "Photo")) return Coerce(FormulaValue.New(""), type);
        // Stylet natif avant toute capture : Status « idle », Result et ErrorCode vides (valeurs supposées, d'après la doc
        // des sorties : le player web ne capture pas)
        if (e.Control == "NativePenInput" && FileOutputs["NativePenInput"].Contains(property))
            return Coerce(FormulaValue.New(property == "Status" ? "idle" : ""), type);
        // Stylet : le player web ne reconnaît pas l'écriture, la sortie porte ce message dès le chargement (relevé, avant
        // comme après les traits)
        if (e.Control == "PenInput" && property == "RecognizedText")
            return FormulaValue.New(T($"La reconnaissance n’est pas prise en charge sur cette plateforme."));
        // Pièces jointes modernes : pas de téléversement en cours (l'UI dépose le fichier chez l'hôte puis envoie son URI,
        // relevé : IsUploading faux après l'ajout)
        if (e.Control == "ModernAttachments" && property == "IsUploading") return FormulaValue.New(false);
        if (e.Control == "Geolocation" && GeoOutputs.TryGetValue(property, out var initial))
            return initial switch
            {
                double n => FormulaValue.New(n),
                bool b => FormulaValue.New(b),
                string s => FormulaValue.New(s),
                _ => FormulaValue.NewBlank(type),
            };
        return FormulaValue.NewBlank(type);
    }

    // Clé d'une valeur saisie, et d'une cellule : contrôle et propriété, identité des lignes en cours des galeries qui l'englobent
    // (« #<id>#<id> » dans une galerie imbriquée : une saisie suit son enregistrement), instance pour un contrôle de composant
    async Task<string> KeyAsync(Element e, string? property)
    {
        var rows = "";
        foreach (var g in Enclosing(e, property ?? "")) rows = $"#{await RowKeyAsync(g)}{rows}";
        var key = property == null ? e.Name + rows : $"{e.Name}.{property}{rows}";
        return CurrentInstance(e) is { } instance ? $"{instance.Name}/{key}" : key;
    }

    // SetFocus : la cible du focus demandée à l'UI, en clé de contrôle. Relevé au player : sans effet et sans erreur sur
    // une galerie (même portée à un `TabIndex` positif), sur un contrôle de modèle visé hors de sa ligne, et sur un contrôle
    // dont le moteur ne publie pas de `TabIndex` — les modernes, que Studio refuse déjà à la formule — ou dont la valeur est
    // négative (les libellés par défaut). Un contrôle invisible ou d'un autre écran : sans effet non plus, faute de cible rendue
    async Task RequestFocusAsync(Element target)
    {
        if (target.Kind != ElementKind.Control || IsGallery(target) || target.Screen != CurrentScreen) return;
        for (var g = GalleryOf(target); g != null; g = OuterGallery(g))
            if (!_rows.ContainsKey(g.Name)) return;
        if (PropertyType(target, "TabIndex") is not NumberType type) return;
        if (await PropertyAsync(target, "TabIndex", type) is NumberValue { Value: >= 0 }) _focus = await KeyAsync(target, null);
    }

    // SetProperty(Ctrl.Prop, v) : valeur saisie, puis OnChange (OnCheck / OnUncheck pour un booléen)
    async Task<FormulaValue> SetPropertyAsync(string target, FormulaValue value)
    {
        var dot = target.IndexOf('.');
        if (dot < 0 || !_elements.TryGetValue(target[..dot], out var e)) return Error(T($"SetProperty : {target} inconnu"), null);
        var property = target[(dot + 1)..];
        await SetInputAsync(e, property, await KeyAsync(e, property), value);
        return await ChangeAsync(e, value);
    }

    // Valeur de l'entrée qui initialise la sortie d'un contrôle de saisie (Text ← Default), lue dans sa cellule ; null pour une
    // autre propriété
    async Task<FormulaValue?> EntryAsync(Element e, string property)
    {
        if (e.Control == null || !Inputs.TryGetValue(e.Control, out var io) || io.Output != property) return null;
        // Entrée posée par une formule ou par l'UI (SetProperty, saisie) : l'une comme l'autre initialise la sortie
        var text = Formula(e, io.Input);
        var entry = PropertyType(e, io.Input) is { } type
            ? await PropertyAsync(e, io.Input, type)
            : text is { } formula ? await EvalAsync(e, formula, false, null) : null;
        if (e.Control is "Attachments" or "ModernAttachments") return AttachmentRows(entry);
        return entry is DateValue d && await InUtcAsync(e) ? FormulaValue.NewDateOnly(d.GetConvertedValue(null).ToUniversalTime().Date) : entry;
    }

    // Pièces d'Items (pièces jointes d'une ligne : Dataverse {Name, Value}, SharePoint {DisplayName, AbsoluteUri}) → {Name, Value}
    static FormulaValue AttachmentRows(FormulaValue items)
    {
        if (items is not TableValue table) return FormulaValue.NewTable(Types.AttachmentsType.ToRecord());
        static string Text(RecordValue r, params string[] names) =>
            names.Select(n => r.Type.FieldNames.Contains(n) ? r.GetField(n) : null).OfType<StringValue>().FirstOrDefault()?.Value ?? "";
        var record = Types.AttachmentsType.ToRecord();
        return FormulaValue.NewTable(record, table.Rows.Where(r => r.IsValue).Select(r => FormulaValue.NewRecordFromFields(record,
            new NamedValue("Name", FormulaValue.New(Text(r.Value, "Name", "DisplayName"))),
            new NamedValue("Value", FormulaValue.New(Text(r.Value, "Value", "AbsoluteUri"))))));
    }

    // DatePicker classique en DateTimeZone.UTC (relevé à UTC+1 : Date(2025,3,15) s'affiche 14 mars) : SelectedDate est le jour
    // UTC de DefaultDate. Le player y met minuit UTC (Text « 2025-03-14 01:00 ») ; une DateValue Power Fx n'a pas d'heure
    async Task<bool> InUtcAsync(Element e) => e.Control == "Classic/DatePicker" && await OptionAsync(e, "DateTimeZone") == "UTC";

    // Valeur saisie, avec l'entrée du moment
    async Task SetInputAsync(Element e, string property, string key, FormulaValue value)
    {
        _overrides[key] = value;
        if (await EntryAsync(e, property) is { } entry) _entries[key] = Canonical(entry);
        else _entries.Remove(key);
        InputChanged(key);
    }

    // Valeur saisie, sauf si l'entrée a changé depuis la saisie : l'entrée, et la saisie est effacée
    async Task<FormulaValue> InputOrNewEntryAsync(Element e, string property, string key, FormulaValue input)
    {
        if (!_entries.TryGetValue(key, out var then) || await EntryAsync(e, property) is not { } now) return input;
        if (Canonical(now) == then) return input;
        if (!_fresh) RemoveInput(key);
        return now;
    }

    // Fin d'une action : saisies dont l'entrée a changé remplacées, même si rien ne les lit
    async Task SettleInputsAsync()
    {
        foreach (var key in _entries.Keys.ToList())
            if (Target(key, withProperty: true) is { } t && PropertyType(t.Element, t.Property) is { } type)
                await InRowsAsync(t.Rows, t.Instances, () => PropertyAsync(t.Element, t.Property, type));
    }

    // OnChange, puis OnCheck / OnUncheck pour une valeur booléenne
    async Task<FormulaValue> ChangeAsync(Element e, FormulaValue value)
    {
        if (await RunAsync(e, "OnChange") is ErrorValue error) return error;
        return value is BooleanValue b ? await RunAsync(e, b.Value ? "OnCheck" : "OnUncheck") : FormulaValue.New(true);
    }

    // Valeur saisie sous la clé ; la cellule qui la lit dépend de l'atome i:<clé>
    bool TryInput(string key, out FormulaValue value)
    {
        Track("i:" + key);
        return _overrides.TryGetValue(key, out value!);
    }

    // Saisie changée : sa clé, et son contrôle (i:<contrôle>, Unsaved d'un formulaire)
    void InputChanged(string key)
    {
        Invalidate("i:" + key);
        var head = key[..key.IndexOf('.')];
        Invalidate("i:" + head[(head.LastIndexOf('/') + 1)..]);
    }

    // Reset : valeurs saisies effacées ; galerie : sélection par défaut ; timer : arrêté, Value à 0
    void ResetControl(Element e)
    {
        ResetTimer(e.Name);
        RemoveInputs(k => k.StartsWith(e.Name + ".", StringComparison.Ordinal));
        foreach (var key in _selected.Keys.Where(k => k == e.Name || k.StartsWith(e.Name + "#", StringComparison.Ordinal)).ToList()) _selected.Remove(key);
        Invalidate("s:" + e.Name);
    }

    // Saisies retirées (clé « instance/contrôle.propriété… »)
    void RemoveInputs(Func<string, bool> match)
    {
        foreach (var key in _overrides.Keys.Where(match).ToList()) RemoveInput(key);
    }

    void RemoveInput(string key)
    {
        _overrides.Remove(key);
        _entries.Remove(key);
        _committed.Remove(key);
        InputChanged(key);
    }

    // ---- Listes de choix ----

    static bool IsList(Element e) => e.Control != null && Selections.ContainsKey(e.Control);

    async Task<TableValue?> ItemsAsync(Element e) => await FormulaCellAsync(e, "Items", rowScope: false) as TableValue;

    // Lignes de Items, gardées avec sa cellule (identités et positions calculées une fois par valeur de Items) ; galerie sur une
    // table : les lignes chargées seulement (pagination)
    async Task<Lines> LinesAsync(Element e)
    {
        var lines = await ItemLinesAsync(e);
        return IsDataGrid(e) ? await SearchedAsync(e, await SortedAsync(e, lines)) : Sorts(e) ? await SortedAsync(e, lines) : lines;
    }

    async Task<Lines> ItemLinesAsync(Element e)
    {
        var table = await ItemsAsync(e);
        var key = "=" + await KeyAsync(e, "Items");
        var paged = Paged(e);
        if (paged && !Sorted(e) && table != null && !_fresh)
        {
            // Relevé au player publié : une valeur de Items neuve — écriture, `Refresh` ou requête changée — recharge une
            // galerie non triée : le chargement repart de 100 et la fenêtre revient au début. Une galerie triée (Sort) garde
            // ses lignes et son défilement (relevé N10). La preview de Studio garde le chargement après une écriture ou un
            // `Refresh` (divergence, support.md#galeries). Hors évaluation complète (_fresh), où chaque recalcul fabrique une
            // valeur neuve
            if (_items.TryGetValue(key, out var seen) && !ReferenceEquals(seen, table))
            {
                _loaded.Remove(key);
                ResetWindow(await LinesKeyAsync(e));
            }
            _items[key] = table;
        }
        var loaded = paged ? LoadedRows(key, e) : int.MaxValue;
        var cached = !_fresh && _cells.TryGetValue(key, out var cell) && ReferenceEquals(cell.Value, table) ? cell : null;
        // Requête déléguée : pages lues dans la source jusqu'aux lignes chargées
        if (paged && Query(table) is { } query)
        {
            await query.LoadAsync(loaded);
            var count = Math.Min(loaded, query.Loaded.Count);
            if (cached?.Page is { } known && known.Count == count) return known;
            var lines = new Lines(this, [.. query.Loaded.Take(count)]);
            return cached == null ? lines : cached.Page = lines;
        }
        if (cached == null) return new Lines(this, [.. Rows(table).Take(loaded)]);
        var all = cached.Lines ??= new Lines(this, Rows(table));
        if (loaded >= all.Count) return all;
        return cached.Page is { } page && page.Count == loaded ? page : cached.Page = new Lines(this, [.. all.Records.Take(loaded)]);
    }

    // Lignes de Items lues par pages dans la source : requête déléguée, ou table de l'app elle-même
    static QueryTable? Query(TableValue? items) => items switch
    {
        QueryTable query => query,
        SourceTable table => table.All,
        _ => null,
    };

    // ---- Pagination ----

    // Galerie sur une table de l'app (Dataverse, liste SharePoint, table SQL, tableau Excel) : 100 lignes chargées, puis 100 de
    // plus quand la fenêtre approche de la fin (relevé dans Studio). Une collection locale donne
    // toutes ses lignes d'un coup (cas 10 et 11). Items délégué (requête, ou la table elle-même) : chaque paquet est une page
    // lue dans la source, sans plafond ; sinon (AddColumns sur une requête…), les lignes lues sont tronquées en mémoire
    const int PageSize = 100, PageMargin = 20;
    // Lignes chargées, par cellule de Items (une galerie imbriquée pagine par ligne de la galerie qui l'englobe)
    readonly Dictionary<string, int> _loaded = new(StringComparer.Ordinal);
    // Dernière valeur de Items vue, par cellule de Items : une valeur neuve remet la pagination à 100
    readonly Dictionary<string, TableValue> _items = new(StringComparer.Ordinal);
    // Galerie dont Items lit une table de l'app
    readonly Dictionary<string, bool> _paged = new(StringComparer.Ordinal);

    bool Paged(Element g)
    {
        if (_paged.TryGetValue(g.Name, out var known)) return known;
        if (!IsGallery(g) || Formula(g, "Items") is not { } text) return _paged[g.Name] = false;
        var scan = new PurityScan();
        _engine.Parse(text, Options(false)).Root.Accept(scan);
        return _paged[g.Name] = scan.Names.Any(_types.Tables.ContainsKey);
    }

    // Galerie triée : sa formule d'Items cite un Sort/SortByColumns (peu importe la profondeur). Relevé au player publié : une
    // galerie triée garde ses lignes et son défilement après une écriture ou un Refresh, une galerie non triée se recharge
    // (support.md#galeries)
    readonly Dictionary<string, bool> _sorted = new(StringComparer.Ordinal);

    bool Sorted(Element g)
    {
        if (_sorted.TryGetValue(g.Name, out var known)) return known;
        if (!IsGallery(g) || Formula(g, "Items") is not { } text) return _sorted[g.Name] = false;
        var scan = new SortScan();
        _engine.Parse(text, Options(false)).Root.Accept(scan);
        return _sorted[g.Name] = scan.Sorted;
    }

    sealed class SortScan : IdentityTexlVisitor
    {
        public bool Sorted;
        public override bool PreVisit(CallNode node)
        {
            Sorted |= node.Head.Name.Value is "Sort" or "SortByColumns";
            return true;
        }
    }

    // Atomes des sources (tables de l'app et collections) citées par les Items d'une galerie : le compteur d'opérations
    // d'écriture de la galerie se lit sur ces atomes (une écriture sur une autre source ne doit pas la recharger)
    readonly Dictionary<string, string[]> _sourceAtoms = new(StringComparer.Ordinal);

    int OpsFor(Element g)
    {
        var atoms = _sourceAtoms.TryGetValue(g.Name, out var known) ? known : SourceAtoms(g);
        return atoms.Sum(a => _ops.GetValueOrDefault(a));
    }

    string[] SourceAtoms(Element g)
    {
        if (!IsGallery(g) || Formula(g, "Items") is not { } text)
            return _sourceAtoms[g.Name] = [];
        var scan = new PurityScan();
        _engine.Parse(text, Options(false)).Root.Accept(scan);
        // Nom d'une table du .msapr ou d'une collection/variable globale : atome "v:" + nom (SourceTable et Collection s'enregistrent ainsi)
        return _sourceAtoms[g.Name] = [.. scan.Names.Where(n => _types.Tables.ContainsKey(n) || _types.Globals.TryLookupSlot(n, out _))
            .Select(n => "v:" + n).Distinct()];
    }

    // Lignes chargées ; la cellule qui les lit dépend de l'atome p:<galerie>
    int LoadedRows(string key, Element g)
    {
        Track("p:" + g.Name);
        return _loaded.GetValueOrDefault(key, PageSize);
    }

    // Fenêtre qui approche de la fin des lignes chargées : paquets de 100 jusqu'à la couvrir
    void LoadMore(string key, Element g, int end)
    {
        if (!Paged(g)) return;
        var loaded = _loaded.GetValueOrDefault(key, PageSize);
        var target = loaded;
        while (end > target - PageMargin) target += PageSize;
        if (target == loaded) return;
        _loaded[key] = target;
        Invalidate("p:" + g.Name);
    }

    static List<RecordValue> Rows(TableValue? table) => table?.Rows.Where(r => r.IsValue).Select(r => r.Value).ToList() ?? [];

    async Task<FormulaValue> SelectionPropertyAsync(Element e, string property, FormulaType type)
    {
        var selected = await SelectionAsync(e);
        if (property == "SelectedItems")
            return type is TableType t ? FormulaValue.NewTable(t.ToRecord(), selected.Select(r => Conform(r, t.ToRecord()))) : FormulaValue.NewBlank(type);
        return selected.Count > 0 ? Coerce(Multiple(e) ? selected[^1] : selected[0], type) : FormulaValue.NewBlank(type);
    }

    // Lignes sélectionnées : saisies (SetProperty sur Selected ou SelectedItems), sinon d'après l'entrée par défaut
    async Task<List<RecordValue>> SelectionAsync(Element e)
    {
        if (TryInput(await KeyAsync(e, "Selected"), out var one)) return one is RecordValue r ? [r] : [];
        if (TryInput(await KeyAsync(e, "SelectedItems"), out var many)) return many is TableValue t ? Rows(t) : [];

        var (input, kind, first) = Selections[e.Control!];
        var rows = Rows(await ItemsAsync(e));
        if (kind == Pick.Table && Formula(e, input) == null) (input, kind) = ("Default", Pick.Record);
        var initial = await FormulaCellAsync(e, input, rowScope: true);
        List<RecordValue> result = (kind, initial) switch
        {
            (Pick.Text, StringValue or NumberValue) => rows.Where(r => Text(KeyField(r)) == Text(initial)).Take(1).ToList(),
            (Pick.Record, RecordValue rec) => [rows.FirstOrDefault(r => Same(rec, r)) ?? rec],
            (Pick.Table, TableValue table) => Rows(table),
            _ => [],
        };
        return result.Count == 0 && first && rows.Count > 0 ? [rows[0]] : result;
    }

    // Valeur qui identifie une ligne : colonne Value, sinon la première
    static FormulaValue KeyField(RecordValue row)
    {
        var names = row.Type.FieldNames.ToList();
        var name = names.Contains("Value") ? "Value" : names.FirstOrDefault();
        return name == null ? FormulaValue.NewBlank() : row.GetField(name);
    }

    // Mêmes valeurs pour les champs du premier record ; records comparés champ à champ, colonnes table ignorées (choix
    // multiple, relation : le moteur ne sait pas les comparer)
    static bool Same(RecordValue a, RecordValue b) =>
        a.Fields.All(f => b.Type.FieldNames.Contains(f.Name) && SameValue(f.Value, b.GetField(f.Name)));

    static bool SameValue(FormulaValue a, FormulaValue b) => (a, b) switch
    {
        (TableValue, TableValue) => true,
        (InMemoryRecordValue x, InMemoryRecordValue y) => Same(x, y) && Same(y, x),
        _ => Equals(a.ToObject(), b.ToObject()),
    };
}
