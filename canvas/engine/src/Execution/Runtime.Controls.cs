// Propriétés des contrôles : valeurs calculées (galerie, formulaire, sélection), saisies (SetProperty), formules ; contrôles
// de saisie (sortie initialisée par une entrée) et listes de choix (sélection dans Items). Comportements relevés dans la doc Microsoft.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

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
    };

    // État des contrôles d'une exécution
    void ResetControls()
    {
        _rows.Clear();
        _selected.Clear();
        _forms.Clear();
    }

    // Calculée (galerie, formulaire, sélection), sinon valeur saisie, formule, entrée qui l'initialise, défaut du catalogue
    public async Task<FormulaValue> PropertyAsync(Element e, string property, FormulaType type)
    {
        if (IsGallery(e) && await GalleryPropertyAsync(e, property, type) is { } g) return g;
        if (IsForm(e) && await FormPropertyAsync(e, property, type) is { } f) return f;
        if (e.Control != null && Selections.ContainsKey(e.Control) && property is "Selected" or "SelectedItems" or "SelectedText")
            return await SelectionPropertyAsync(e, property, type);
        if (_overrides.TryGetValue(await KeyAsync(e, property), out var value)) return Coerce(value, type);
        if (Formula(e, property) is { } text) return Coerce(await EvalAsync(e, text, false, type, rowScope: property != e.Items), type);
        if (e.Control != null && Inputs.TryGetValue(e.Control, out var io) && io.Output == property && Formula(e, io.Input) is { } initial)
            return Coerce(await EvalAsync(e, initial, false, null), type);
        return FormulaValue.NewBlank(type);
    }

    // Clé d'une valeur saisie : contrôle et propriété, et ligne pour un contrôle de galerie
    async Task<string> KeyAsync(Element e, string property) =>
        GalleryOf(e) is { } g ? $"{e.Name}.{property}#{await RowAsync(g)}" : $"{e.Name}.{property}";

    // SetProperty(Ctrl.Prop, v) : valeur saisie, puis OnChange (OnCheck / OnUncheck pour un booléen)
    async Task<FormulaValue> SetPropertyAsync(string target, FormulaValue value)
    {
        var dot = target.IndexOf('.');
        if (dot < 0 || !_elements.TryGetValue(target[..dot], out var e)) return Error($"SetProperty : {target} inconnu", null);
        _overrides[await KeyAsync(e, target[(dot + 1)..])] = value;
        if (await RunAsync(e, "OnChange") is ErrorValue error) return error;
        return value is BooleanValue b ? await RunAsync(e, b.Value ? "OnCheck" : "OnUncheck") : FormulaValue.New(true);
    }

    // Reset : valeurs saisies effacées ; galerie : sélection par défaut
    void ResetControl(Element e)
    {
        foreach (var key in _overrides.Keys.Where(k => k.StartsWith(e.Name + ".", StringComparison.Ordinal)).ToList()) _overrides.Remove(key);
        _selected.Remove(e.Name);
    }

    // ---- Listes de choix ----

    async Task<TableValue?> ItemsAsync(Element e) =>
        Formula(e, "Items") is { } text && await EvalAsync(e, text, false, null, rowScope: false) is TableValue table ? table : null;

    static List<RecordValue> Rows(TableValue? table) => table?.Rows.Where(r => r.IsValue).Select(r => r.Value).ToList() ?? [];

    async Task<FormulaValue> SelectionPropertyAsync(Element e, string property, FormulaType type)
    {
        var selected = await SelectionAsync(e);
        if (property == "SelectedItems")
            return type is TableType t ? FormulaValue.NewTable(t.ToRecord(), selected.Select(r => Conform(r, t.ToRecord()))) : FormulaValue.NewBlank(type);
        return selected.Count > 0 ? Coerce(selected[0], type) : FormulaValue.NewBlank(type);
    }

    // Lignes sélectionnées : saisies (SetProperty sur Selected ou SelectedItems), sinon d'après l'entrée par défaut
    async Task<List<RecordValue>> SelectionAsync(Element e)
    {
        if (_overrides.TryGetValue(await KeyAsync(e, "Selected"), out var one)) return one is RecordValue r ? [r] : [];
        if (_overrides.TryGetValue(await KeyAsync(e, "SelectedItems"), out var many)) return many is TableValue t ? Rows(t) : [];

        var (input, kind, first) = Selections[e.Control!];
        var rows = Rows(await ItemsAsync(e));
        if (kind == Pick.Table && Formula(e, input) == null) (input, kind) = ("Default", Pick.Record);
        var initial = Formula(e, input) is { } text ? await EvalAsync(e, text, false, null) : null;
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

    // Mêmes valeurs pour les champs du premier record
    static bool Same(RecordValue a, RecordValue b) =>
        a.Fields.All(f => b.Type.FieldNames.Contains(f.Name) && Equals(f.Value.ToObject(), b.GetField(f.Name).ToObject()));
}
