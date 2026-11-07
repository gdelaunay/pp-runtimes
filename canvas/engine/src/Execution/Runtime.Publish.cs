// UI à l'écoute : après chaque action, un lot (Publication) avec ce qui a changé sur l'écran courant. Chaque valeur publiée
// (Spot) garde la cellule dont elle vient : seules celles dont la cellule a été invalidée sont relues, pas tout l'écran. Lignes
// de galerie par identité d'enregistrement ; seules celles de la fenêtre de la galerie (ViewportAsync) sont publiées. Nouvel
// écran : tout est envoyé. Verify : la publication incrémentale est comparée à celle de tout l'écran
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

// Lot envoyé à l'UI après une action. Screen : nouvel écran (le lot porte alors tout l'écran). Rows : identités des lignes de
// chaque galerie et de chaque liste dans l'ordre de Items (clé : galerie ou liste, et lignes des galeries englobantes,
// galSous#@1). Selected : identités des lignes sélectionnées (une pour une galerie, plusieurs pour une liste à choix
// multiple). Props : valeurs des propriétés qui se rendent, par clé de cellule (lblNom.Text#@3)
sealed record Publication(string? Screen, Dictionary<string, string[]> Rows, Dictionary<string, string[]> Selected, Dictionary<string, FormulaValue> Props)
{
    public bool IsEmpty => Screen == null && Rows.Count == 0 && Selected.Count == 0 && Props.Count == 0;
}

sealed partial class Runtime
{
    // Lignes publiées d'une galerie sans fenêtre
    public const int DefaultWindow = 50;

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
    }

    readonly Dictionary<(Part, string), Spot> _published = [];
    string? _publishedScreen;
    // Fenêtre de chaque galerie (clé : celle de Rows) : première ligne (0 = la première) et nombre de lignes
    readonly Dictionary<string, (int From, int Count)> _windows = new(StringComparer.Ordinal);
    // Lignes des galeries englobantes pendant un parcours
    readonly List<(Element Gallery, string Id)> _walk = [];

    void ResetPublication()
    {
        _published.Clear();
        _publishedScreen = null;
        _windows.Clear();
    }

    // Lignes visibles d'une galerie (clé : celle de Rows) : celles de la fenêtre sont publiées
    public async Task ViewportAsync(string key, int from, int count)
    {
        _windows[key] = (Math.Max(0, from), Math.Max(0, count));
        // Lignes de la galerie relues à la fin de l'action
        if (_published.TryGetValue((Part.Rows, key), out var spot)) spot.Cell = null;
        await SettleAsync();
    }

    async Task PublishAsync()
    {
        if (CurrentScreen == null) return;
        var batch = new Publication(null, new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));
        if (_publishedScreen != CurrentScreen)
        {
            _published.Clear();
            _publishedScreen = CurrentScreen;
            batch = batch with { Screen = CurrentScreen };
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
        if (!batch.IsEmpty) OnUpdate?.Invoke(batch);
    }

    // Cellule de la valeur toujours en cache : rien n'a changé. Sans cellule (sélection, valeur non gardée) : toujours relue
    bool Clean(Spot spot) => spot.Cell != null && _cells.TryGetValue(spot.CellKey, out var cell) && ReferenceEquals(cell, spot.Cell);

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
        var lines = await LinesAsync(g);
        var key = await LinesKeyAsync(g);
        var rows = Add(into, new Spot(Part.Rows, g, "Items", null, [.. _walk], [.. _instances], key, "=" + await KeyAsync(g, "Items")));
        rows.Cell = _cells.GetValueOrDefault(rows.CellKey);
        rows.Text = string.Join('\u0001', lines.Ids);
        rows.Visible = IsGallery(g) ? Visible(key, lines) : [];
        batch?.Rows[key] = lines.Ids;

        var selected = Add(into, new Spot(Part.Selected, g, "Selected", null, [.. _walk], [.. _instances], key, ""));
        var ids = await SelectedIdsAsync(g);
        selected.Text = string.Join('\u0001', ids);
        batch?.Selected[key] = ids;

        foreach (var visible in rows.Visible) await DiscoverRowAsync(g, lines.IndexOf(visible), visible, elements, into, batch);
    }

    // Clé des lignes d'une galerie (galerie et lignes des galeries qui l'englobent) ou d'une liste (comme ses propriétés, sans
    // propriété : cmpA/ddStatut#@3)
    async Task<string> LinesKeyAsync(Element e) => IsGallery(e) ? await SelectionKeyAsync(e) : await KeyAsync(e, null);

    // Identités des lignes sélectionnées : celle d'une galerie ; celles d'une liste (ligne de Items de même valeur)
    async Task<string[]> SelectedIdsAsync(Element e)
    {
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
        if (!_types.Globals.TryLookupSlot(e.Symbol, out var slot) || _types.Globals.GetTypeFromSlot(slot) is not RecordType type) return;
        foreach (var property in e.Props.Keys.Where(type.FieldNames.Contains))
        {
            if (inRows == (!IsGallery(e) || OutsideRows(e, property))) continue;
            var fieldType = type.GetFieldType(property);
            if (!Rendered(e, property, fieldType)) continue;
            var key = await KeyAsync(e, property);
            var value = await PropertyAsync(e, property, fieldType);
            var spot = Add(into, new Spot(Part.Prop, e, property, fieldType, [.. _walk], [.. _instances], key, key));
            spot.Cell = _cells.GetValueOrDefault(key);
            spot.Text = Canonical(value);
            batch?.Props[key] = value;
        }
    }

    // Propriété affichée par l'UI : pas les records et tables (Items, Selected, AllItems d'une galerie, Selected, SelectedItems
    // d'une liste : publiés par Rows et Selected ; Item d'un formulaire), sauf Items d'une liste (textes de ses choix)
    static bool Rendered(Element e, string property, FormulaType type) =>
        type is not (RecordType or TableType) || IsList(e) && property == "Items";

    static Spot Add(Dictionary<(Part, string), Spot> into, Spot spot) => into[(spot.Part, spot.Key)] = spot;

    string[] Visible(string key, Lines lines)
    {
        var (from, count) = _windows.GetValueOrDefault(key, (0, DefaultWindow));
        return [.. lines.Ids.Skip(from).Take(count)];
    }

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
            var value = await PropertyAsync(spot.Element, spot.Property, spot.Type!);
            spot.Cell = _cells.GetValueOrDefault(spot.CellKey);
            var text = Canonical(value);
            if (text == spot.Text) return;
            spot.Text = text;
            batch.Props[spot.Key] = value;
        });
        if (!found) _published.Remove((spot.Part, spot.Key));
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
            if (!IsGallery(g)) return;
            var visible = Visible(spot.Key, lines);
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
                Inconsistencies.Add($"publication {key.Item1} {key.Item2} : {(published == null ? "absente" : published.Text)} publiée, {spot.Text} attendue");
        foreach (var key in _published.Keys.Where(k => !full.ContainsKey(k)))
            Inconsistencies.Add($"publication {key.Item1} {key.Item2} : publiée en trop");
    }
}
