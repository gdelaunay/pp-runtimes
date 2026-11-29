// UI à l'écoute : après chaque action, un lot (Publication) avec ce qui a changé sur l'écran courant. Chaque valeur publiée
// (Spot) garde la cellule dont elle vient : seules celles dont la cellule a été invalidée sont relues, pas tout l'écran. Lignes
// de galerie par identité d'enregistrement ; seules celles de la fenêtre de la galerie (ViewportAsync) sont publiées. Nouvel
// écran : tout est envoyé. Verify : la publication incrémentale est comparée à celle de tout l'écran
using System.Globalization;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

// Lot envoyé à l'UI après une action. Screen : nouvel écran (le lot porte alors tout l'écran). Rows : identités des lignes de
// chaque galerie et de chaque liste dans l'ordre de Items (clé : galerie ou liste, et lignes des galeries englobantes,
// galSous#@1). Selected : identités des lignes sélectionnées (une pour une galerie, plusieurs pour une liste à choix
// multiple). Props : valeurs des propriétés qui se rendent, par clé de cellule (lblNom.Text#@3). Theme : thème moderne de
// l'app, quand il vient de changer — son record complet a son propre champ, les records n'entrant pas dans Props. Focus : cible
// de SetFocus jouée pendant l'action, en clé de contrôle (txtNom, btnOk#@3) ; le front y pose le focus, sans rien évaluer.
// Effects : effets sur le navigateur joués pendant l'action, dans l'ordre (Launch, Copy, Download, Print, Notify…).
// Transition : ScreenTransition de l'arrivée sur Screen (Fade, Cover…), null : sans animation
sealed record Publication(string? Screen, Dictionary<string, string[]> Rows, Dictionary<string, string[]> Selected,
    Dictionary<string, FormulaValue> Props, Dictionary<string, string[]> Texts, FormulaValue? Theme = null, string? Focus = null,
    IReadOnlyList<Effect>? Effects = null, string? Transition = null)
{
    public bool IsEmpty => Screen == null && Rows.Count == 0 && Selected.Count == 0 && Props.Count == 0 && Texts.Count == 0 && Theme == null && Focus == null
        && Effects == null;
}

// Effet sur le navigateur : launch (URL ; Replace : la page même), copy (texte), download (URL), print, save (SaveData : nom
// et lignes, Data), clear (ClearData : nom, null pour tout), notify (Notify : texte, Type de NotificationType, Timeout en ms,
// 0 : jusqu'à la fermeture ; Once : une fois par session, le bandeau fermé ne revient pas — bandeaux intégrés du player)
sealed record Effect(string Kind, string? Value = null, bool Replace = false, TableValue? Data = null, string? Type = null,
    double? Timeout = null, bool Once = false);

sealed partial class Runtime
{
    // Lignes visibles d'une galerie dont l'UI n'a pas encore rapporté la fenêtre ; avec la marge (WindowMargin), 50 publiées
    public const int DefaultWindow = 40;

    public Action<Publication>? OnUpdate { get; set; }

    enum Part { Prop, Rows, Selected }

    // Valeur publiée : où la relire (élément, propriété, lignes des galeries englobantes par identité, instances de composant),
    // clé, cellule dont elle vient (inchangée tant qu'elle est en cache) et forme publiée ; galerie : identités visibles
    sealed class Spot(Part part, Element element, string property, FormulaType? type, (Element Gallery, string Id)[] rows, Element[] instances, string key, string cellKey)
    {
        public Part Part => part;
        public Element Element => element;
        public string Property => property;
        public FormulaType? Type => type;
        public (Element Gallery, string Id)[] Rows => rows;
        public Element[] Instances => instances;
        public string Key => key;
        public string CellKey => cellKey;
        public Cell? Cell { get; set; }
        public string Text { get; set; } = "";
        public string[] Visible { get; set; } = [];
        // Texte par ligne d'une liste (ItemDisplayText), aligné sur les identités de Rows
        public string[] Texts { get; set; } = [];
        // Défaut constant : publié une fois, jamais relu ; valeur d'un modèle de galerie, indépendante de la ligne
        public bool Fixed { get; init; }
        public bool Template { get; init; }
    }

    readonly Dictionary<(Part, string), Spot> _published = [];
    string? _publishedScreen;
    // Thème de l'app déjà publié (`theme` du message) : renvoyé seulement quand il change
    string? _publishedTheme;
    // Cible de `SetFocus` de l'action en cours : un focus par lot, la dernière cible demandée (relevé au player)
    string? _focus;
    // Effets de l'action en cours
    readonly List<Effect> _effects = [];
    // Fenêtre de chaque galerie (clé : celle de Rows) : première ligne (0 = la première) et nombre de lignes
    readonly Dictionary<string, (int From, int Count)> _windows = new(StringComparer.Ordinal);
    // Lignes des galeries englobantes pendant un parcours
    readonly List<(Element Gallery, string Id)> _walk = [];

    void ResetPublication()
    {
        _published.Clear();
        _publishedScreen = null;
        _publishedTheme = null;
        _focus = null;
        _effects.Clear();
        _windows.Clear();
    }

    // Lignes visibles d'une galerie (clé : celle de Rows) : celles de la fenêtre sont publiées, VisibleIndex la suit
    public async Task ViewportAsync(string key, int from, int count)
    {
        var (first, rows) = (Math.Max(0, from), Math.Max(0, count));
        if (!_windows.TryGetValue(key, out var before) || before.From != first) Invalidate("w:" + key);
        _windows[key] = (first, rows);
        // Lignes de la galerie relues à la fin de l'action ; galerie sur une table : la suite si la fenêtre approche de la fin
        if (_published.TryGetValue((Part.Rows, key), out var spot))
        {
            spot.Cell = null;
            LoadMore(spot.CellKey, spot.Element, first + rows);
        }
        await SettleAsync();
    }

    // Galerie rechargée (écriture, `Refresh`, requête changée) : sa fenêtre repart du début, comme le défilement dans le player.
    // Clé : celle de Rows, propre à chaque ligne englobante, comme la cellule de Items qui a changé. Le front l'apprend par
    // VisibleIndex, revenu à 1, et remonte son défilement
    void ResetWindow(string key)
    {
        if (!_windows.TryGetValue(key, out var window) || window.From == 0) return;
        _windows[key] = (0, window.Count);
        Invalidate("w:" + key);
    }

    // Fenêtre de la galerie : celle de l'UI (ViewportAsync), sinon depuis la ligne de Default (relevé : la galerie s'affiche
    // défilée jusqu'à elle, VisibleIndex 5 pour la ligne 5), sinon depuis la première
    async Task<(int From, int Count)> WindowAsync(Element g, string key)
    {
        if (_windows.TryGetValue(key, out var window)) return window;
        var from = Formula(g, "Default") != null ? Math.Max(0, await SelectedRowAsync(g) - 1) : 0;
        return _windows[key] = (from, DefaultWindow);
    }

    // Lignes publiées : la fenêtre et une marge de chaque côté, pour que le défilement ne montre pas de ligne vide en
    // attendant la réponse
    public const int WindowMargin = 10;

    async Task<string[]> VisibleAsync(Element g, string key, Lines lines)
    {
        var (from, count) = await WindowAsync(g, key);
        var start = Math.Max(0, from - WindowMargin);
        return [.. lines.Ids.Skip(start).Take(from + count + WindowMargin - start)];
    }

    async Task PublishAsync()
    {
        if (CurrentScreen == null) return;
        var batch = new Publication(null, new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));
        if (_publishedScreen != CurrentScreen)
        {
            _published.Clear();
            _publishedScreen = CurrentScreen;
            batch = batch with { Screen = CurrentScreen, Transition = _transition };
            await DiscoverScreenAsync(_published, batch);
        }
        else
        {
            // Lignes d'abord, des galeries externes aux internes : une ligne disparue emporte ses valeurs
            foreach (var spot in _published.Values.Where(s => s.Part == Part.Rows).OrderBy(s => s.Rows.Length).ToList())
                if (_published.ContainsKey((Part.Rows, spot.Key)) && !Clean(spot)) await RefreshRowsAsync(spot, batch);
            foreach (var spot in _published.Values.Where(s => s.Part != Part.Rows).ToList())
                if (_published.ContainsKey((spot.Part, spot.Key)) && !Clean(spot)) await RefreshAsync(spot, batch);
        }
        if (Verify) await CheckPublicationAsync();
        // Thème de l'app : son record complet, hors des cellules puisque les records ne se rendent pas. La valeur passe par sa
        // cellule, relue seulement si une dépendance a changé ; renvoyée seulement si elle a changé
        if (_appElement != null)
        {
            var theme = await PropertyAsync(_appElement, "Theme", Types.Theme());
            var text = Canonical(theme);
            if (text != _publishedTheme)
            {
                _publishedTheme = text;
                batch = batch with { Theme = theme };
            }
        }
        if (_focus != null) batch = batch with { Focus = _focus };
        if (_effects.Count > 0) batch = batch with { Effects = [.. _effects] };
        if (!batch.IsEmpty) OnUpdate?.Invoke(batch);
        _focus = null;
        _effects.Clear();
    }

    // Cellule de la valeur toujours en cache : rien n'a changé. Sans cellule (sélection, valeur non gardée) : toujours relue
    bool Clean(Spot spot) => spot.Fixed || spot.Cell != null && _cells.TryGetValue(spot.CellKey, out var cell) && ReferenceEquals(cell, spot.Cell);

    // ---- Parcours ----

    // Propriétés de l'App et des éléments de l'écran courant
    async Task DiscoverScreenAsync(Dictionary<(Part, string), Spot> into, Publication? batch)
    {
        _walk.Clear();
        if (_appElement != null) await DiscoverElementAsync(_appElement, inRows: false, into, batch);
        await DiscoverScopeAsync(ScopeElements(CurrentScreen!), null, into, batch);
    }

    // Éléments d'un écran (lui compris) ou d'une définition de composant (ses contrôles)
    List<Element> ScopeElements(string screen) => [.. _elements.Values.Where(e => e.Screen == screen && e.Kind != ElementKind.Component)];

    // Éléments d'une portée : hors galerie (gallery null), ou dans la ligne en cours de la galerie ; contrôles d'un composant
    // par instance
    async Task DiscoverScopeAsync(List<Element> elements, string? gallery, Dictionary<(Part, string), Spot> into, Publication? batch)
    {
        foreach (var e in elements.Where(e => Container(e) == gallery))
        {
            await DiscoverElementAsync(e, inRows: false, into, batch);
            if (IsGallery(e) || IsList(e)) await DiscoverLinesAsync(e, elements, into, batch);
            if (Definition(e) is { } def)
                await InInstanceAsync(e, async () =>
                {
                    await DiscoverScopeAsync(ScopeElements(def.Name), null, into, batch);
                    return true;
                });
        }
    }

    // Galerie dont les lignes contiennent l'élément
    string? Container(Element e) => (IsGallery(e) ? OuterGallery(e) : GalleryOf(e))?.Name;

    // Lignes d'une galerie ou d'une liste, lignes sélectionnées ; galerie : puis le contenu des lignes visibles
    async Task DiscoverLinesAsync(Element g, List<Element> elements, Dictionary<(Part, string), Spot> into, Publication? batch)
    {
        // DataGrid et Table OneGrid sans Items : aucune ligne publiée, l'UI affiche l'état « non connectée » (relevé)
        if (g.Control is "DataGrid" or "Table" && Formula(g, "Items") == null) return;
        var lines = await LinesAsync(g);
        var key = await LinesKeyAsync(g);
        var rows = Add(into, new Spot(Part.Rows, g, "Items", null, [.. _walk], [.. _instances], key, "=" + await KeyAsync(g, "Items")));
        rows.Cell = _cells.GetValueOrDefault(rows.CellKey);
        rows.Text = string.Join('\u0001', lines.Ids);
        rows.Visible = IsGallery(g) ? await VisibleAsync(g, key, lines) : [];
        batch?.Rows[key] = lines.Ids;

        var selected = Add(into, new Spot(Part.Selected, g, "Selected", null, [.. _walk], [.. _instances], key, ""));
        var ids = await SelectedIdsAsync(g);
        selected.Text = string.Join('\u0001', ids);
        batch?.Selected[key] = ids;

        // Liste moderne : texte d'affichage par ligne (ItemDisplayText, ThisItem par ligne) ; Table OneGrid : son total de lignes
        if (IsList(g) || g.Control == "Table")
        {
            var texts = IsList(g) ? await ListTextsAsync(g, lines) : await RowCountAsync(g, lines);
            rows.Texts = texts;
            if (batch != null) batch.Texts[key] = texts;
        }

        foreach (var visible in rows.Visible) await DiscoverRowAsync(g, lines.IndexOf(visible), visible, elements, into, batch);
    }

    // ItemDisplayText d'une liste, évalué par ligne (ThisItem = la ligne) ; le défaut du catalogue sinon. Évaluation directe
    // avec ThisItem en locals : la clé de cellule d'une liste ne porte pas sa ligne (Enclosing), le cache ne distinguerait pas
    async Task<string[]> ListTextsAsync(Element list, Lines lines)
    {
        var formula = Formula(list, "ItemDisplayText");
        var texts = new string[lines.Count];
        for (var i = 0; i < lines.Count; i++)
        {
            if (formula == null) { texts[i] = ""; continue; }
            var locals = FormulaValue.NewRecordFromFields(new NamedValue("ThisItem", lines.Records[i]));
            var value = await EvalAsync(list, formula, false, FormulaType.String, locals);
            // Blank ou erreur : libellé vide, sans repli sur une autre colonne (relevé)
            texts[i] = value switch
            {
                StringValue s => s.Value,
                ErrorValue or BlankValue => "",
                _ => value.ToObject()?.ToString() ?? "",
            };
        }
        return texts;
    }

    // Clé des lignes d'une galerie (galerie et lignes des galeries qui l'englobent) ou d'une liste (comme ses propriétés, sans
    // propriété : cmpA/ddStatut#@3)
    async Task<string> LinesKeyAsync(Element e) => IsGallery(e) ? await SelectionKeyAsync(e) : await KeyAsync(e, null);

    // Identités des lignes sélectionnées : celle d'une galerie ; celles d'une liste (ligne de Items de même valeur)
    async Task<string[]> SelectedIdsAsync(Element e)
    {
        if (Checks(e)) return await CheckedIdsAsync(e);
        var lines = await LinesAsync(e);
        if (IsGallery(e)) return lines.IdAt(await SelectedRowAsync(e)) is { } id ? [id] : [];
        return [.. (await SelectionAsync(e))
            .Select(r => lines.Records.FindIndex(x => ReferenceEquals(x, r)) is var i and >= 0 ? i : lines.Records.FindIndex(x => Same(r, x)))
            .Where(i => i >= 0).Select(i => lines.Ids[i])];
    }

    async Task DiscoverRowAsync(Element g, int row, string id, List<Element> elements, Dictionary<(Part, string), Spot> into, Publication? batch)
    {
        _walk.Add((g, id));
        try
        {
            await InRowAsync(g.Name, row, async () =>
            {
                await DiscoverElementAsync(g, inRows: true, into, batch);
                await DiscoverScopeAsync(elements, g.Name, into, batch);
                return true;
            });
        }
        finally { _walk.RemoveAt(_walk.Count - 1); }
    }

    // Propriétés de l'élément qui se rendent ; d'une galerie, celles hors de ses lignes, ou celles propres à chaque ligne (inRows)
    async Task DiscoverElementAsync(Element e, bool inRows, Dictionary<(Part, string), Spot> into, Publication? batch)
    {
        if (!_types.Properties.TryGetValue(e.Name, out var type)) return;
        foreach (var property in e.Props.Keys.Where(type.FieldNames.Contains))
        {
            if (inRows == (!IsGallery(e) || OutsideRows(e, property))) continue;
            var fieldType = type.GetFieldType(property);
            if (!Rendered(e, property, fieldType)) continue;
            if (IsFixed(e, property))
            {
                // Clé sans ligne : la même valeur pour toutes les lignes, publiée à la première
                var fixedKey = $"{Prefix(e)}{e.Name}.{property}";
                if (into.ContainsKey((Part.Prop, fixedKey))) continue;
                var constant = e.Defaults.TryGetValue(property, out var text) ? await ConstantAsync(e, text, fieldType) : FormulaValue.NewBlank(fieldType);
                Add(into, new Spot(Part.Prop, e, property, fieldType, [], [], fixedKey, fixedKey) { Fixed = true }).Text = Canonical(constant);
                batch?.Props[fixedKey] = constant;
                continue;
            }
            if (_walk.Count > 0 && RowIndependent(e, property))
            {
                // Contrôle de modèle, valeur indépendante de la ligne : une cellule pour le modèle, publiée à la première ligne
                var templateKey = $"{Prefix(e)}{e.Name}.{property}";
                if (into.ContainsKey((Part.Prop, templateKey))) continue;
                var shared = await TemplateValueAsync(e, property, fieldType);
                var template = Add(into, new Spot(Part.Prop, e, property, fieldType, [], [.. _instances], templateKey, TemplateCell(e, property)) { Template = true });
                template.Cell = _cells.GetValueOrDefault(template.CellKey);
                template.Text = Canonical(shared);
                batch?.Props[templateKey] = shared;
                continue;
            }
            var key = await KeyAsync(e, property);
            var value = await PropertyAsync(e, property, fieldType);
            // Item d'un formulaire : publié sans ses colonnes de navigation (tables paresseuses d'une ligne de source, leur
            // contenu change sans invalider la cellule) ; le front n'en lit que la présence (chargement)
            if (IsForm(e) && property == "Item") value = WithoutNavigation(value);
            var spot = Add(into, new Spot(Part.Prop, e, property, fieldType, [.. _walk], [.. _instances], key, key));
            spot.Cell = _cells.GetValueOrDefault(key);
            spot.Text = Canonical(value);
            batch?.Props[key] = value;
        }
    }

    // Propriété dont la valeur ne vient que de sa formule (ou de son défaut) : pas l'état d'un contrôle (galerie, formulaire,
    // carte, liste, timer, instance de composant, position d'un enfant de conteneur auto ou grille, hauteur automatique), ni la
    // sortie d'un contrôle de saisie. Les autres propriétés ne se saisissent pas depuis l'UI (InputAsync)
    bool FormulaOnly(Element e, string property) =>
        e.Kind == ElementKind.Control && e.Control is { } control && control != "Timer" && !IsGallery(e) && !IsForm(e) && !IsCard(e)
        && !IsList(e) && Definition(e) == null && !(Inputs.TryGetValue(control, out var io) && io.Output == property) && !IsFileOutput(e, property)
        && !(control == "Image" && ImageMeasures.Contains(property))
        && !(property is "X" or "Y" or "Width" or "Height" && LayoutContainer(e) != null)
        && !(property == "Height" && AutoSized(e));

    // Sans formule de l'app, défaut constant du catalogue (Runtime.Recalc : IsConstant) ou aucun (vide) : la même valeur partout
    // et toujours
    bool IsFixed(Element e, string property) =>
        FormulaOnly(e, property) && !e.Formulas.ContainsKey(property) && (!e.Defaults.TryGetValue(property, out var text) || IsConstant(text));

    // Propriété d'un contrôle de modèle de galerie dont la valeur ne dépend pas de la ligne : sa formule ne lit ni ThisItem, ni
    // Parent, ni un contrôle des lignes des galeries qui l'englobent, ni une fonction volatile ; Self.X seulement si X n'en dépend
    // pas non plus. Contrôle d'un composant : ni le composant (ses entrées peuvent dépendre de la ligne de l'instance), ni ses
    // autres contrôles
    readonly Dictionary<string, bool> _rowIndependent = new(StringComparer.Ordinal);

    bool RowIndependent(Element e, string property, HashSet<string>? seen = null)
    {
        var memo = $"{e.Name}.{property}";
        if (_rowIndependent.TryGetValue(memo, out var known)) return known;
        if (!FormulaOnly(e, property) || Formula(e, property) is not { } text) return _rowIndependent[memo] = false;
        seen ??= new(StringComparer.Ordinal);
        if (!seen.Add(property)) return false;
        var scan = new RowScan();
        _engine.Parse(text, Options(false)).Root.Accept(scan);
        var galleries = Enclosing(e, property).ToHashSet();
        var independent = !scan.Parent && !scan.Volatile && !scan.BareSelf && !scan.Names.Contains("ThisItem")
            && !(InDefinition(e) && scan.Names.Any(n => n == e.Screen || _elements.TryGetValue(n, out var c) && c.Screen == e.Screen))
            && !scan.Names.Any(n => _elements.TryGetValue(n, out var x) && InRowsOf(x, galleries))
            && scan.SelfProperties.All(p => IsFixed(e, p) || RowIndependent(e, p, seen));
        return _rowIndependent[memo] = independent;
    }

    // Élément répété dans les lignes d'une des galeries
    bool InRowsOf(Element x, HashSet<Element> galleries)
    {
        for (var g = IsGallery(x) ? OuterGallery(x) : GalleryOf(x); g != null; g = OuterGallery(g))
            if (galleries.Contains(g)) return true;
        return false;
    }

    // Préfixe de l'instance en cours pour un contrôle de composant
    string Prefix(Element e) => CurrentInstance(e) is { } instance ? instance.Name + "/" : "";

    string TemplateCell(Element e, string property) => $"≡{Prefix(e)}{e.Name}.{property}";

    // Valeur pour le modèle : la formule évaluée hors de toute ligne, gardée comme une cellule (réactive)
    Task<FormulaValue> TemplateValueAsync(Element e, string property, FormulaType type) =>
        CellAsync(TemplateCell(e, property), type, [], async () => Coerce(await EvalAsync(e, Formula(e, property)!, false, type), type));

    // Noms lus par une formule ; Self.X, Self seul, Parent, fonction volatile
    sealed class RowScan : IdentityTexlVisitor
    {
        public bool Parent, Volatile, BareSelf;
        public readonly HashSet<string> Names = new(StringComparer.Ordinal);
        public readonly HashSet<string> SelfProperties = new(StringComparer.Ordinal);
        public override void Visit(ParentNode node) => Parent = true;
        public override void Visit(SelfNode node) => BareSelf = true;
        public override void Visit(FirstNameNode node) => Names.Add(node.Ident.Name.Value);

        public override bool PreVisit(DottedNameNode node)
        {
            if (node.Left is not SelfNode) return true;
            SelfProperties.Add(node.Right.Name.Value);
            return false;
        }

        public override bool PreVisit(CallNode node)
        {
            Volatile |= Runtime.Volatile.Contains(node.Head.Name.Value);
            return true;
        }
    }

    // Propriété affichée par l'UI : pas les records et tables (Items, Selected, AllItems d'une galerie, Selected, SelectedItems
    // d'une liste : publiés par Rows et Selected), sauf Items d'une liste (textes de ses choix) et Item d'un formulaire (blank
    // ou record : le front affiche le chargement sans record)
    // Colonnes affichées et cherchées d'une ComboBox : tables de textes, lues par le front ; pièces d'Attachments ; données,
    // séries et couleurs d'un graphique et d'une légende
    static bool Rendered(Element e, string property, FormulaType type) =>
        type is not (RecordType or TableType) || IsList(e) && property == "Items" || IsForm(e) && property == "Item"
        || (IsChart(e) || e.Control == "Legend") && property is "Items" or "SeriesLabels" or "ItemColorSet"
        || e.Control == "ViewIn3D" && property == "Items"
        || e.Control == "Classic/ComboBox" && property is "DisplayFields" or "SearchFields"
        || e.Control == "Attachments" && property == "Attachments";

    // Record sans ses tables (récursif) : les colonnes de navigation d'une ligne se chargent à la demande et changent sans
    // que la cellule qui porte la ligne soit invalidée. Un contrôle (ControlRecord) reste tel quel : son nom canonique
    static FormulaValue WithoutNavigation(FormulaValue value)
    {
        if (value is not RecordValue record || value is ControlRecord) return value;
        return FormulaValue.NewRecordFromFields(record.Fields.Where(f => f.Value is not TableValue).Select(f => new NamedValue(f.Name, WithoutNavigation(f.Value))));
    }

    static Spot Add(Dictionary<(Part, string), Spot> into, Spot spot) => into[(spot.Part, spot.Key)] = spot;

    // ---- Relecture ----

    Task<bool> InSpotAsync(Spot spot, Func<Task> action) => InRowsAsync(spot.Rows, spot.Instances, action);

    // Dans un contexte : instances (la plus proche d'abord), puis la position actuelle de chaque ligne, des galeries externes aux
    // internes. Une ligne disparue : false
    async Task<bool> InRowsAsync((Element Gallery, string Id)[] rows, Element[] instances, Func<Task> action)
    {
        var (savedRows, savedInstances) = (_rows, _instances);
        (_rows, _instances) = (new(StringComparer.Ordinal), new Stack<Element>(instances.Reverse()));
        try
        {
            foreach (var (g, id) in rows)
            {
                var row = (await LinesAsync(g)).IndexOf(id);
                if (row == 0) return false;
                _rows[g.Name] = row;
            }
            await action();
            return true;
        }
        finally { (_rows, _instances) = (savedRows, savedInstances); }
    }

    async Task RefreshAsync(Spot spot, Publication batch)
    {
        var found = await InSpotAsync(spot, async () =>
        {
            if (spot.Part == Part.Selected)
            {
                var ids = await SelectedIdsAsync(spot.Element);
                var selected = string.Join('\u0001', ids);
                if (selected == spot.Text) return;
                spot.Text = selected;
                batch.Selected[spot.Key] = ids;
                return;
            }
            var value = spot.Template ? await TemplateValueAsync(spot.Element, spot.Property, spot.Type!) : await PropertyAsync(spot.Element, spot.Property, spot.Type!);
            if (IsForm(spot.Element) && spot.Property == "Item") value = WithoutNavigation(value);
            spot.Cell = _cells.GetValueOrDefault(spot.CellKey);
            var text = Canonical(value);
            if (text == spot.Text) return;
            spot.Text = text;
            batch.Props[spot.Key] = value;
        });
        if (!found) _published.Remove((spot.Part, spot.Key));
    }

    // Total de lignes d'une Table OneGrid, pour son pied (relevé : « Nb de lignes : 307 » avec 26 lignes chargées) : CountRows
    // de Items, délégué à la source d'une table paginée ; sinon les lignes. Publié en texte unique de la table
    async Task<string[]> RowCountAsync(Element g, Lines lines)
    {
        var count = Paged(g) && Formula(g, "Items") is { } items
            && await EvalAsync(g, $"CountRows({items})", false, null, rowScope: false) is NumberValue n ? n.Value : lines.Count;
        return [count.ToString(CultureInfo.InvariantCulture)];
    }

    // Lignes d'une galerie ou d'une liste : nouvel ordre publié ; galerie : lignes sorties de la fenêtre retirées avec leurs
    // valeurs, lignes entrées parcourues
    async Task RefreshRowsAsync(Spot spot, Publication batch)
    {
        var found = await InSpotAsync(spot, async () =>
        {
            var g = spot.Element;
            var lines = await LinesAsync(g);
            spot.Cell = _cells.GetValueOrDefault(spot.CellKey);
            var text = string.Join('\u0001', lines.Ids);
            if (text != spot.Text)
            {
                spot.Text = text;
                batch.Rows[spot.Key] = lines.Ids;
            }
            if (IsList(g) || g.Control == "Table")
            {
                var texts = IsList(g) ? await ListTextsAsync(g, lines) : await RowCountAsync(g, lines);
                if (!texts.SequenceEqual(spot.Texts))
                {
                    spot.Texts = texts;
                    batch.Texts[spot.Key] = texts;
                }
            }
            if (!IsGallery(g)) return;
            var visible = await VisibleAsync(g, spot.Key, lines);
            var gone = spot.Visible.Except(visible).ToHashSet(StringComparer.Ordinal);
            if (gone.Count > 0) Drop(spot.Rows, g, gone);
            _walk.Clear();
            _walk.AddRange(spot.Rows);
            foreach (var id in visible.Except(spot.Visible)) await DiscoverRowAsync(g, lines.IndexOf(id), id, ScopeElements(g.Screen!), _published, batch);
            spot.Visible = visible;
        });
        if (!found) _published.Remove((Part.Rows, spot.Key));
    }

    // Valeurs publiées des lignes retirées de la galerie (sous les mêmes lignes englobantes)
    void Drop((Element Gallery, string Id)[] outer, Element g, HashSet<string> ids)
    {
        var depth = outer.Length;
        foreach (var (key, _) in _published.Where(p => p.Value.Rows.Length > depth && p.Value.Rows[depth].Gallery == g
            && ids.Contains(p.Value.Rows[depth].Id) && p.Value.Rows.Take(depth).SequenceEqual(outer)).ToList())
            _published.Remove(key);
    }

    // Publication incrémentale comparée à celle de tout l'écran (valeurs en cache, vérifiées par VerifyAsync)
    async Task CheckPublicationAsync()
    {
        var full = new Dictionary<(Part, string), Spot>();
        await DiscoverScreenAsync(full, null);
        foreach (var (key, spot) in full)
            if (!_published.TryGetValue(key, out var published) || published.Text != spot.Text)
                Inconsistencies.Add(published == null
                    ? T($"publication {key.Item1} {key.Item2} : absente, {spot.Text} attendue")
                    : T($"publication {key.Item1} {key.Item2} : {published.Text} publiée, {spot.Text} attendue"));
        // Valeur d'un modèle de galerie publiée avant que ses lignes ne disparaissent : elle reste (constante, ou relue avec sa cellule)
        foreach (var key in _published.Where(p => !p.Value.Fixed && !p.Value.Template && !full.ContainsKey(p.Key)).Select(p => p.Key))
            Inconsistencies.Add(T($"publication {key.Item1} {key.Item2} : publiée en trop"));
    }
}
