// Galeries : ligne courante (évaluée ou sélectionnée), ThisItem, Selected, AllItems, Select d'une ligne. Galerie imbriquée :
// une sélection et des saisies par ligne de la galerie qui l'englobe. Sélection et saisies suivent l'enregistrement (RowId),
// pas la position (vérifié dans Power Apps : tri, ajout, suppression, Refresh)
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
    readonly Dictionary<string, (string? Id, int Row, int Writes)> _selected = new(StringComparer.Ordinal);
    // Identité des enregistrements sans clé primaire
    readonly ConditionalWeakTable<RecordValue, string> _recordIds = new();
    int _lastRecordId;

    static bool IsGallery(Element e) => e.Control == "Gallery";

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
        for (var g = IsGallery(e) && OutsideRows(e, property) ? OuterGallery(e) : GalleryOf(e); g != null; g = OuterGallery(g))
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
        return await RunAsync(e, "OnSelect");
    }

    async Task SelectRowAsync(Element g, int row)
    {
        _selected[await SelectionKeyAsync(g)] = ((await LinesAsync(g)).IdAt(row), row, _writes);
        Invalidate("s:" + g.Name);
    }

    // Ligne de la galerie : celle en cours d'évaluation, sinon la ligne sélectionnée
    async Task<int> RowAsync(Element g) => _rows.TryGetValue(g.Name, out var row) ? row : await SelectedRowAsync(g);

    // Ligne sélectionnée : choisie (Select), là où est son enregistrement ; enregistrement disparu (supprimé, recréé) : la ligne
    // à sa dernière position, qui devient la sélection (vérifié dans Power Apps ; le `Remove` du sélectionné avec renommage du
    // suivant dans la même action retombe sur la première ligne, au player publié comme en preview — divergence non départagée,
    // voir support.md#galeries). Cas de la dernière ligne : collection, la nouvelle dernière ; table de l'app, plus aucune
    // sélection (relevé). Sinon Default, sinon la première ; 0 si vide.
    // La position (et le compte d'écritures) est relevée à la lecture, hors évaluation complète : sans lecture entre deux
    // suppressions, c'est celle d'avant la première
    async Task<int> SelectedRowAsync(Element g)
    {
        Track("s:" + g.Name);
        var lines = await LinesAsync(g);
        var key = await SelectionKeyAsync(g);
        if (_selected.TryGetValue(key, out var selected))
        {
            if (selected.Id != null && lines.IndexOf(selected.Id) is > 0 and var found)
            {
                if (!_fresh && (found != selected.Row || selected.Writes != _writes)) _selected[key] = (selected.Id, found, _writes);
                return found;
            }
            if (selected.Row == 0) return 0; // dernière ligne d'une table supprimée : la sélection reste perdue
            if (lines.Count == 0) return 0; // liste vide (recherche sans résultat) : la sélection reprend quand elle se remplit
            // Table de l'app, enregistrement ôté par une écriture depuis la lecture, en dernière position : plus de sélection.
            // Sans écriture (requête changée), la ligne à la même position, bornée comme pour une collection. Une écriture
            // recharge la galerie : une sélection au-delà des 100 lignes chargées est perdue (non relevé)
            var position = Paged(g) && selected.Row > lines.Count && selected.Writes != _writes ? 0 : Math.Min(selected.Row, lines.Count);
            if (!_fresh) _selected[key] = (position > 0 ? lines.IdAt(position) : null, position, _writes);
            return position;
        }
        if (await FormulaCellAsync(g, "Default", rowScope: false) is RecordValue d && lines.Records.FindIndex(r => Same(d, r)) is var index and >= 0)
            return index + 1;
        return lines.Count > 0 ? 1 : 0;
    }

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
                var rows = (await LinesAsync(g)).Records;
                var index = await SelectedRowAsync(g);
                return index > 0 ? SelectedRecord(g, rows[index - 1], index, type) : FormulaValue.NewBlank(type);
            case "__Row":
                var all = (await LinesAsync(g)).Records;
                var selected = await SelectedRowAsync(g);
                return selected > 0 ? Coerce(all[selected - 1], type) : FormulaValue.NewBlank(type);
            case "__Copy":
                var copied = (await LinesAsync(g)).Records;
                var at = await SelectedRowAsync(g);
                return at > 0 ? Copy(SelectedRecord(g, copied[at - 1], at, type)) : FormulaValue.NewBlank(type);
            case "AllItems":
                // Galerie sur une table : les lignes chargées seulement (Runtime.Controls : pagination)
                if (Paged(g) && type is TableType paged) return FormulaValue.NewTable(paged.ToRecord(), (await LinesAsync(g)).Records.Select(r => Conform(r, paged.ToRecord())));
                return await ItemsAsync(g) is { } table ? Coerce(table, type) : FormulaValue.NewBlank(type);
            case "AllItemsCount":
                return FormulaValue.New((double)(await LinesAsync(g)).Count);
        }
        return null;
    }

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
