// Galeries : ligne courante (évaluée ou sélectionnée), ThisItem, Selected, AllItems, Select d'une ligne. Galerie imbriquée :
// une sélection et des saisies par ligne de la galerie qui l'englobe. Sélection et saisies suivent l'enregistrement tant qu'il
// est présent (RowId) ; une fois disparu, leur sort dépend des écritures de l'action (SelectedRowAsync, support.md#galeries)
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Ligne en cours d'évaluation par galerie (1 = première) ; ligne sélectionnée (état d'une exécution), par galerie et lignes
    // des galeries qui l'englobent (SelectionKeyAsync) : son identité, et sa dernière position connue
    Dictionary<string, int> _rows = new(StringComparer.Ordinal);
    readonly Dictionary<string, (string? Id, int Row, int Writes, int Ops)> _selected = new(StringComparer.Ordinal);
    // Identité des enregistrements sans clé primaire
    readonly ConditionalWeakTable<RecordValue, string> _recordIds = new();
    int _lastRecordId;

    static bool IsGallery(Element e) => e.IsGallery;

    // Grille moderne : lignes cochées (plusieurs, dans l'ordre des coches ; Selected : la dernière cochée) et tri par colonne
    static bool IsDataGrid(Element e) => e.Control == "ModernDataGrid";
    // Tri par colonne : la grille moderne et la Table OneGrid
    static bool Sorts(Element e) => e.Control is "ModernDataGrid" or "Table";
    // Sélection par lignes cochées, sans ligne par défaut (blank avant le premier choix) : la grille moderne, la galerie de
    // cartes et la Table OneGrid (relevés : SelectedItems dans l'ordre des choix, Selected la dernière ajoutée ; l'UI envoie
    // l'ensemble choisi)
    static bool Checks(Element e) => e.Control is "ModernDataGrid" or "ModernCardGallery" or "Table";
    readonly Dictionary<string, List<string>> _checked = new(StringComparer.Ordinal);
    // Tri : colonne, sens, et comparaison du texte (colonne de devise : tri textuel, relevé au player)
    readonly Dictionary<string, (string Column, bool Descending, bool Textual)> _sort = new(StringComparer.Ordinal);
    readonly Dictionary<string, (Lines Source, (string, bool, bool) Sort, Lines Result)> _sortedLines = new(StringComparer.Ordinal);
    // Recherche de la grille (`Searchable`) : texte saisi et lignes qui le contiennent
    readonly Dictionary<string, string> _search = new(StringComparer.Ordinal);
    readonly Dictionary<string, (Lines Source, string Text, Lines Result)> _searchedLines = new(StringComparer.Ordinal);

    // Identités des lignes cochées encore présentes (même masquées par la recherche), dans l'ordre des coches
    async Task<string[]> CheckedIdsAsync(Element g)
    {
        Track("s:" + g.Name);
        var lines = await OrderedLinesAsync(g);
        return _checked.TryGetValue(await SelectionKeyAsync(g), out var ids) ? [.. ids.Where(id => lines.IndexOf(id) > 0)] : [];
    }

    // Case cochée ou décochée (PickAsync) : la dernière ajoutée devient Selected
    async Task<bool> CheckAsync(Element g, IReadOnlyList<string> ids)
    {
        var key = await SelectionKeyAsync(g);
        var before = await CheckedIdsAsync(g);
        _checked[key] = [.. before.Where(ids.Contains), .. ids.Where(id => !before.Contains(id)).Distinct()];
        Invalidate("s:" + g.Name);
        return !(await CheckedIdsAsync(g)).SequenceEqual(before);
    }

    // Lignes dans l'ordre du tri de la grille (stable, valeurs vides en premier) ; sans tri, celles de Items
    async Task<Lines> SortedAsync(Element g, Lines lines)
    {
        Track("o:" + g.Name);
        if (!_sort.TryGetValue(g.Name, out var sort)) return lines;
        if (_sortedLines.TryGetValue(g.Name, out var known) && ReferenceEquals(known.Source, lines) && known.Sort == sort) return known.Result;
        var records = sort.Descending ? lines.Records.OrderByDescending(r => Sortable(r, sort), SortKeys.Instance) : lines.Records.OrderBy(r => Sortable(r, sort), SortKeys.Instance);
        var result = new Lines(this, [.. records]);
        if (!_fresh) _sortedLines[g.Name] = (lines, sort, result);
        return result;
    }

    static object? Sortable(RecordValue row, (string Column, bool Descending, bool Textual) sort)
    {
        var value = row.Type.FieldNames.Contains(sort.Column) ? row.GetField(sort.Column).ToObject() : null;
        return sort.Textual && value != null ? Convert.ToString(value, CultureInfo.InvariantCulture) : value;
    }

    // Lignes de la grille dans l'ordre du tri, avant la recherche : celles où se tiennent les cases cochées
    async Task<Lines> OrderedLinesAsync(Element g) => await SortedAsync(g, await ItemLinesAsync(g));

    // Lignes où se lisent la sélection : celles de la grille avant recherche (les cochées masquées restent sélectionnées), sinon
    // celles de la galerie
    async Task<Lines> SelectionLinesAsync(Element g) => Checks(g) ? await OrderedLinesAsync(g) : await LinesAsync(g);

    // Lignes qui contiennent le texte recherché dans une colonne (sous-chaîne, sans tenir compte de la casse) ; sans recherche, toutes
    async Task<Lines> SearchedAsync(Element g, Lines lines)
    {
        Track("o:" + g.Name);
        if (!_search.TryGetValue(g.Name, out var text) || text.Length == 0) return lines;
        if (_searchedLines.TryGetValue(g.Name, out var known) && ReferenceEquals(known.Source, lines) && known.Text == text) return known.Result;
        var found = lines.Records.Where(r => r.Fields.Any(f => Convert.ToString(f.Value.ToObject(), CultureInfo.CurrentCulture)?.Contains(text, StringComparison.CurrentCultureIgnoreCase) == true));
        var result = new Lines(this, [.. found]);
        if (!_fresh) _searchedLines[g.Name] = (lines, text, result);
        return result;
    }

    // Recherche saisie dans la barre de la grille (`Searchable`) ; vide : toutes les lignes
    public Task<string?> SearchAsync(string target, string text) => ActAsync(target, false, true, async (e, _) =>
    {
        if (!IsDataGrid(e)) return Error(T($"{target} : pas une grille"), null);
        if (text.Length == 0) _search.Remove(e.Name);
        else _search[e.Name] = text;
        Invalidate("o:" + e.Name);
        // Lignes relues à la fin de l'action, comme pour le tri
        if (_published.TryGetValue((Part.Rows, await LinesKeyAsync(e)), out var spot)) spot.Cell = null;
        return FormulaValue.New(true);
    });

    sealed class SortKeys : IComparer<object?>
    {
        public static readonly SortKeys Instance = new();
        public int Compare(object? a, object? b) => (a, b) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            (string x, string y) => string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase),
            (IComparable x, _) when a.GetType() == b.GetType() => x.CompareTo(b),
            (IConvertible x, IConvertible y) when a is not string && b is not string => Convert.ToDouble(x).CompareTo(Convert.ToDouble(y)),
            _ => string.Compare(a.ToString(), b.ToString(), StringComparison.CurrentCultureIgnoreCase),
        };
    }

    // Tri d'une colonne de la grille ou de la Table (en-tête) : champ `FieldName` de la colonne ; sans colonne, retour à l'ordre de Items
    public Task<string?> SortAsync(string target, string? column, bool descending) => ActAsync(target, false, true, async (e, _) =>
    {
        if (!Sorts(e)) return Error(T($"{target} : pas une grille"), null);
        if (column == null) _sort.Remove(e.Name);
        else
        {
            if (!_elements.TryGetValue(column, out var col) || col.Parent != e.Name || Formula(col, "FieldName") is not { } text)
                return Error(T($"{target} : colonne {column} introuvable"), null);
            var field = await EvalAsync(col, text, false, FormulaType.String, rowScope: false);
            var variant = Formula(col, "FieldVariantName") is { } v ? await EvalAsync(col, v, false, FormulaType.String, rowScope: false) : null;
            _sort[e.Name] = (field is StringValue s ? s.Value : "", descending, variant is StringValue { Value: "currencyColumn" });
        }
        Invalidate("o:" + e.Name);
        // Lignes relues à la fin de l'action : l'ordre change sans que la cellule de Items change
        if (_published.TryGetValue((Part.Rows, await LinesKeyAsync(e)), out var spot)) spot.Cell = null;
        return FormulaValue.New(true);
    });

    // Galerie dont la ligne est en portée de l'élément
    Element? GalleryOf(Element e) =>
        e.ItemScope is { } scope && _elements.TryGetValue(scope, out var g) && IsGallery(g) ? g : null;

    // Galerie qui englobe une galerie imbriquée
    Element? OuterGallery(Element g) =>
        g.OuterScope is { } scope && _elements.TryGetValue(scope, out var outer) && IsGallery(outer) ? outer : null;

    // Propriété d'une galerie évaluée hors de ses lignes : Items, Default, et toute formule sans ThisItem (X, Visible…, Selected) ;
    // les autres sont propres à chaque ligne (TemplateFill…)
    static bool OutsideRows(Element g, string property) =>
        property == g.Items || property == "Default" || Formula(g, property)?.Contains("ThisItem") != true;

    // Galeries dont la ligne en cours compte pour la propriété de l'élément, de la plus proche à la plus externe ; élément d'un
    // composant : puis celles qui englobent l'instance en cours
    IEnumerable<Element> Enclosing(Element e, string property)
    {
        for (var g = IsGallery(e) ? (OutsideRows(e, property) ? OuterGallery(e) : e) : GalleryOf(e); g != null; g = OuterGallery(g))
            yield return g;
        if (CurrentInstance(e) is { } instance)
            foreach (var g in Enclosing(instance, "")) yield return g;
    }

    // Select(contrôle) : son OnSelect. Select(galerie, ligne, contrôle?) : sélectionne la ligne, puis OnSelect du contrôle
    // (ou de la galerie) dans cette ligne. Un contrôle de galerie sélectionne aussi sa ligne
    async Task<FormulaValue> SelectAsync(Element e, int? row, Element? child)
    {
        if (IsGallery(e))
        {
            var index = row ?? await RowAsync(e);
            await SelectRowAsync(e, index);
            return await InRowAsync(e.Name, index, () => RunAsync(child ?? e, "OnSelect"));
        }
        if ((GalleryOf(e) ?? (CurrentInstance(e) is { } instance ? GalleryOf(instance) : null)) is { } g) await SelectRowAsync(g, await RowAsync(g));
        // Clic sur un timer : il démarre (relevé : OnTimerStart 1) ; pendant le décompte, il s'arrête et revient à 0 (OnSelect
        // seul, pas d'OnTimerStart) ; le clic suivant le redémarre. Puis OnSelect
        if (e.Control == "Timer")
        {
            if (_running.ContainsKey(e.Name)) ResetTimer(e.Name);
            else if (await StartTimerAsync(e) is ErrorValue started) return started;
        }
        // Bouton MR : dans le player web, le clic pose un bandeau jaune (relevé), puis OnSelect
        if (MrMessage(e.Control) is { } mr) NotifyOnce(mr, "Warning");
        // Header : sans OnSelect, seul son logo réagit au clic
        return await RunAsync(e, e.Control == "Header" ? "OnSelectLogo" : "OnSelect");
    }

    // Message du bandeau d'un bouton MR dans le player web (relevé) : l'app mobile Power Apps est requise, sur un appareil
    // compatible avec la réalité mixte
    static string? MrMessage(string? control) => control switch
    {
        "ViewInMR" or "ViewShapeInMR" => T($"Pour afficher cet objet dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations."),
        "MeasureInMR" => T($"Pour effectuer une mesure dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations."),
        "AnnotateInMR" => T($"Pour marquer votre espace, ouvrez cette application dans l’application mobile Power Apps sur un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations."),
        _ => null,
    };

    async Task SelectRowAsync(Element g, int row)
    {
        _selected[await SelectionKeyAsync(g)] = ((await LinesAsync(g)).IdAt(row), row, _writes, OpsFor(g));
        Invalidate("s:" + g.Name);
    }

    // Fin d'une action : la sélection d'une galerie dont la source a été écrite est relue, pour que le sort de la sélection
    // compte les opérations de cette action seule (deux Remove dans deux actions ≠ deux dans la même). Galeries du premier
    // niveau : une galerie imbriquée se relit dans la ligne de sa galerie englobante.
    async Task SettleSelectionsAsync()
    {
        foreach (var (key, selected) in _selected.ToList())
            if (_elements.TryGetValue(key, out var g) && OuterGallery(g) == null && OpsFor(g) != selected.Ops)
                await SelectedRowAsync(g);
    }

    // Ligne de la galerie : celle en cours d'évaluation, sinon la ligne sélectionnée
    async Task<int> RowAsync(Element g) => _rows.TryGetValue(g.Name, out var row) ? row : await SelectedRowAsync(g);

    // Ligne sélectionnée : choisie (Select), là où est son enregistrement ; enregistrement disparu (supprimé, reculé par une
    // écriture, recharge) : le sort dépend du nombre d'opérations d'écriture sur la source depuis la dernière lecture
    // (support.md#galeries, relevés N1 et N10 au player publié) :
    // - deux opérations ou plus dans la même action (Remove du sélectionné accompagné d'une autre écriture) : première ligne ;
    // - une seule opération : galerie triée (Sort) ou table de l'app (rechargée par l'écriture) : sélection perdue ;
    //   sinon (collection, Remove seul ou ClearCollect) : la ligne à la même position, qui devient la sélection.
    // Sans écriture (requête changée, recherche) : la ligne à la même position, bornée à la dernière. Cas de la dernière ligne
    // (une opération) : collection, la nouvelle dernière ; table de l'app, plus aucune sélection. Sinon Default, sinon la
    // première ; 0 si vide. Position et comptes relevés à la lecture, hors évaluation complète.
    async Task<int> SelectedRowAsync(Element g)
    {
        Track("s:" + g.Name);
        if (Checks(g)) return (await CheckedIdsAsync(g)) is [.., var last] ? (await OrderedLinesAsync(g)).IndexOf(last) : 0;
        var lines = await LinesAsync(g);
        var key = await SelectionKeyAsync(g);
        if (_selected.TryGetValue(key, out var selected))
        {
            var ops = OpsFor(g);
            var written = ops - selected.Ops; // opérations d'écriture sur la source depuis la dernière lecture
            // Galerie triée sur une table : toute écriture depuis la lecture perd la sélection (une opération, relevé N10 : le
            // tri garde ses lignes mais ne suit plus l'identité) ou retombe sur la première ligne (plusieurs opérations, N1).
            if (Paged(g) && Sorted(g) && written >= 1)
            {
                var sorted = written >= 2 ? 1 : 0;
                if (!_fresh) _selected[key] = (sorted > 0 ? lines.IdAt(sorted) : null, sorted, _writes, ops);
                return sorted;
            }
            if (selected.Id != null && lines.IndexOf(selected.Id) is > 0 and var found)
            {
                if (!_fresh && (found != selected.Row || selected.Writes != _writes)) _selected[key] = (selected.Id, found, _writes, ops);
                return found;
            }
            if (selected.Row == 0) return 0; // dernière ligne d'une table supprimée : la sélection reste perdue
            if (lines.Count == 0) return 0; // liste vide (recherche sans résultat) : la sélection reprend quand elle se remplit
            // Recharge d'une pagination : le record est encore dans la table complète mais hors des lignes chargées (une
            // galerie non triée revient en haut, sa première ligne est sélectionnée, relevé N10). Le distinguer d'une ligne
            // réellement supprimée (au-delà du compte total) : celle-là ne laisse rien à sélectionner, la table → vide.
            var items = await ItemsAsync(g);
            var full = Query(items) is { } query ? (query.More ? int.MaxValue : query.Loaded.Count) : items != null ? Rows(items).Count : lines.Count;
            var reloaded = Paged(g) && !Sorted(g) && selected.Row > lines.Count && selected.Row <= full;
            var position = written switch
            {
                >= 2 => 1, // Remove accompagné d'une autre écriture dans la même action → première ligne (table et collection)
                1 when reloaded => 1, // table non triée rechargée par une écriture : retour en haut, première ligne
                1 => Paged(g) ? 0 : Math.Min(selected.Row, lines.Count), // table (Remove seul) : perdue ; collection : position
                _ when Recreated(selected.Id, lines) => 1, // Items recréé sans identité de ligne (AddColumns…) : première ligne
                _ => Math.Min(selected.Row, lines.Count), // sans écriture (requête changée) : la ligne à la position, bornée
            };
            if (!_fresh) _selected[key] = (position > 0 ? lines.IdAt(position) : null, position, _writes, ops);
            return position;
        }
        if (await FormulaCellAsync(g, "Default", rowScope: false) is RecordValue d && lines.Records.FindIndex(r => Same(d, r)) is var index and >= 0)
            return index + 1;
        return lines.Count > 0 ? 1 : 0;
    }

    // Items recréé de zéro : le sélectionné n'a pas de clé (identité « @n », numérotée dans l'ordre des lignes) et toutes les
    // lignes actuelles sont plus récentes que lui. Un filtre garde les enregistrements, dont au moins un précède le sélectionné.
    static bool Recreated(string? selectedId, Lines lines) =>
        selectedId is ['@', ..] && int.TryParse(selectedId.AsSpan(1), out var n)
        && lines.Ids.All(id => id is ['@', ..] && int.TryParse(id.AsSpan(1), out var m) && m > n);

    // Identité d'un enregistrement : clé primaire d'une table du .msapr (ligne relue, copiée dans une collection), sinon
    // l'enregistrement lui-même (collection : recréé, même identique, c'est une autre ligne ; vérifié dans Power Apps)
    internal string RowId(RecordValue row)
    {
        foreach (var source in _app.Data.Sources)
            if (source.PrimaryKey is { } key && KeyOf(row, key) is { } id)
                return $"{key}={Convert.ToString(id, CultureInfo.InvariantCulture)}";
        return _recordIds.GetValue(row, _ => "@" + ++_lastRecordId);
    }

    // Identité de la ligne en cours de la galerie, pour les clés (KeyAsync) ; galerie vide : 0
    async Task<string> RowKeyAsync(Element g)
    {
        var row = await RowAsync(g);
        return (await LinesAsync(g)).IdAt(row) ?? row.ToString(CultureInfo.InvariantCulture);
    }

    // Lignes en cours des galeries qui englobent la galerie (« #<id>#<id> »)
    async Task<string> OuterRowsAsync(Element g)
    {
        var rows = "";
        for (var outer = OuterGallery(g); outer != null; outer = OuterGallery(outer)) rows = $"#{await RowKeyAsync(outer)}{rows}";
        return rows;
    }

    async Task<string> SelectionKeyAsync(Element g) => g.Name + await OuterRowsAsync(g);

    async Task<T> InRowAsync<T>(string gallery, int row, Func<Task<T>> action)
    {
        var had = _rows.TryGetValue(gallery, out var previous);
        _rows[gallery] = row;
        try { return await action(); }
        finally
        {
            if (had) _rows[gallery] = previous;
            else _rows.Remove(gallery);
        }
    }

    async Task<FormulaValue?> GalleryPropertyAsync(Element g, string property, FormulaType type)
    {
        switch (property)
        {
            case "Selected":
                var rows = (await SelectionLinesAsync(g)).Records;
                var index = await SelectedRowAsync(g);
                return index > 0 ? SelectedRecord(g, rows[index - 1], index, type) : FormulaValue.NewBlank(type);
            case "SelectedItems" when Checks(g) && type is TableType checkedType:
                var picked = await CheckedIdsAsync(g);
                var all2 = await SelectionLinesAsync(g);
                // Blank tant que rien n'a été coché ; une table vide une fois la dernière case décochée (relevé)
                if (picked.Length == 0) return _checked.ContainsKey(await SelectionKeyAsync(g)) ? FormulaValue.NewTable(checkedType.ToRecord()) : FormulaValue.NewBlank(type);
                return FormulaValue.NewTable(checkedType.ToRecord(), picked.Select(id => Conform(all2.Records[all2.IndexOf(id) - 1], checkedType.ToRecord())));
            case "__Row":
                var all = (await SelectionLinesAsync(g)).Records;
                var selected = await SelectedRowAsync(g);
                return selected > 0 ? Coerce(all[selected - 1], type) : FormulaValue.NewBlank(type);
            case "__Copy":
                var copied = (await SelectionLinesAsync(g)).Records;
                var at = await SelectedRowAsync(g);
                return at > 0 ? Copy(SelectedRecord(g, copied[at - 1], at, type)) : FormulaValue.NewBlank(type);
            case "AllItems":
                // Galerie sur une table : les lignes chargées seulement (Runtime.Controls : pagination)
                if (Paged(g) && type is TableType paged) return FormulaValue.NewTable(paged.ToRecord(), (await LinesAsync(g)).Records.Select(r => Conform(r, paged.ToRecord())));
                return await ItemsAsync(g) is { } table ? Coerce(table, type) : FormulaValue.NewBlank(type);
            case "AllItemsCount":
                return FormulaValue.New((double)(await LinesAsync(g)).Count);
            // Modèle : TemplateSize dans le sens du défilement, la galerie moins ses deux marges dans l'autre (relevé : verticale
            // 300 × 400 → 290 × 280, horizontale 400 × 190 → 320 × 180)
            case "TemplateHeight" or "TemplateWidth":
                var along = await Horizontal(g) == (property == "TemplateWidth");
                return FormulaValue.New(along
                    ? await NumAsync(g, "TemplateSize")
                    : await NumAsync(g, property == "TemplateWidth" ? "Width" : "Height") - 2 * await NumAsync(g, "TemplatePadding"));
            // Première ligne au moins en partie visible (1 = la première), d'après la fenêtre de l'UI
            case "VisibleIndex":
                var window = await LinesKeyAsync(g);
                Track("w:" + window);
                return FormulaValue.New((double)(await WindowAsync(g, window)).From + 1);
        }
        return null;
    }

    async Task<bool> Horizontal(Element g) => await OptionAsync(g, "Layout") == "Horizontal";

    // Selected : la ligne, et les contrôles du modèle lus dans cette ligne
    FormulaValue SelectedRecord(Element g, RecordValue row, int index, FormulaType type)
    {
        if (type is not RecordType record) return Coerce(row, type);
        var controls = _types.TemplateControls(g).Where(c => record.FieldNames.Contains(c.Name)).ToDictionary(c => c.Name);
        if (controls.Count == 0) return Coerce(row, type);
        var columns = Conform(row, record);
        return FormulaValue.NewRecordFromFields(record, record.FieldNames.Select(name => new NamedValue(name,
            controls.TryGetValue(name, out var c) && record.GetFieldType(name) is RecordType ct
                ? new ControlRecord(this, c, ct, (g.Name, index))
                : columns.GetField(name))));
    }

    // Selected copié : les contrôles du modèle remplacés par leurs valeurs du moment (Collect(T, Galerie.Selected) : vérifié
    // dans Power Apps, la collection garde la valeur saisie au moment du Collect)
    static FormulaValue Copy(FormulaValue value) => value is RecordValue record
        ? FormulaValue.NewRecordFromFields(record.Type, record.Type.FieldNames.Select(name => new NamedValue(name,
            record.GetField(name) is ControlRecord control
                ? FormulaValue.NewRecordFromFields(control.Type, control.Type.FieldNames.Select(p => new NamedValue(p, control.GetField(p))))
                : record.GetField(name))))
        : value;

    // Propriété d'un contrôle de modèle lue dans une ligne donnée (Galerie.Selected.contrôle)
    internal Task<FormulaValue> PropertyInRowAsync(Element e, string property, FormulaType type, string gallery, int row) =>
        InRowAsync(gallery, row, () => PropertyAsync(e, property, type));

    // ThisItem d'un élément de galerie (sa ligne, avec IsSelected si la formule s'en sert : sans, la ligne reste celle de la
    // table pour Patch(T, ThisItem, …)) ou de formulaire (son enregistrement) ; null si inconnu
    async Task<RecordValue?> ThisItemAsync(string scope, bool isSelected)
    {
        if (!_elements.TryGetValue(scope, out var owner) || _types.ItemsOf(scope) is not { } items) return null;
        var type = items.ToRecord();
        if (IsForm(owner)) return await FormRecordAsync(owner) is { } record ? Conform(record, type) : null;
        // Liste moderne : sa ligne courante (ItemDisplayText évalué par ligne, InRowAsync), sans IsSelected
        if (IsList(owner))
        {
            var listRows = (await LinesAsync(owner)).Records;
            var at = _rows.GetValueOrDefault(owner.Name);
            return at >= 1 && at <= listRows.Count ? Conform(listRows[at - 1], type) : null;
        }
        if (!IsGallery(owner)) return null;
        var rows = (await LinesAsync(owner)).Records;
        var row = await RowAsync(owner);
        if (row < 1 || row > rows.Count) return null;
        if (!isSelected) return Conform(rows[row - 1], type);
        var withSelected = type.FieldNames.Contains("IsSelected") ? type : type.Add("IsSelected", FormulaType.Boolean);
        var selected = FormulaValue.New(row == await SelectedRowAsync(owner));
        return FormulaValue.NewRecordFromFields(withSelected, Conform(rows[row - 1], withSelected).Fields
            .Select(f => f.Name == "IsSelected" ? new NamedValue("IsSelected", selected) : f));
    }
}
