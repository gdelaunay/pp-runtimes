// Formulaires : mode (Edit, New, View), enregistrement affiché, cartes (DataField, Update), SubmitForm et fonctions de formulaire
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    sealed class FormState
    {
        public string Mode = "Edit";
        public RecordValue? Record;      // enregistrement affiché après un SubmitForm (sinon Item)
        public RecordValue? LastSubmit;
        public string Error = "";
    }

    // État des formulaires d'une exécution
    readonly Dictionary<string, FormState> _forms = new(StringComparer.Ordinal);

    static bool IsForm(Element e) => e.Control is "Form" or "FormViewer";

    async Task<FormState> FormAsync(Element f)
    {
        if (_forms.TryGetValue(f.Name, out var state)) return state;
        state = new FormState { Mode = await DefaultModeAsync(f) };
        return _forms[f.Name] = state;
    }

    async Task<string> DefaultModeAsync(Element f) =>
        f.Control == "FormViewer" ? "View"
        : Formula(f, "DefaultMode") is { } text && await EvalAsync(f, text, false, null, rowScope: false) is OptionSetValue mode ? mode.Option
        : "Edit";

    // Enregistrement affiché : nouveau (vide) en mode New, sinon le dernier soumis, sinon Item
    async Task<RecordValue?> FormRecordAsync(Element f)
    {
        var state = await FormAsync(f);
        if (state.Mode == "New") return _types.ItemsOf(f.Name) is { } items ? Conform(FormulaValue.NewRecordFromFields(), items.ToRecord()) : null;
        if (state.Record != null) return state.Record;
        return Formula(f, "Item") is { } text && await EvalAsync(f, text, false, null, rowScope: false) is RecordValue item ? item : null;
    }

    bool InForm(Element e, Element f)
    {
        for (var p = e.Parent; p != null; p = _elements.TryGetValue(p, out var parent) ? parent.Parent : null)
            if (p == f.Name) return true;
        return false;
    }

    async Task<FormulaValue?> FormPropertyAsync(Element f, string property, FormulaType type)
    {
        var state = await FormAsync(f);
        switch (property)
        {
            case "Mode":
                return await EvalAsync(null, $"FormMode.{state.Mode}", false, type);
            case "DisplayMode" when Formula(f, "DisplayMode") == null:
                return await EvalAsync(null, state.Mode == "View" ? "DisplayMode.View" : "DisplayMode.Edit", false, type);
            case "LastSubmit":
                return state.LastSubmit is { } last ? Coerce(last, type) : FormulaValue.NewBlank(type);
            case "Updates":
                return await UpdatesAsync(f) is { } updates ? Coerce(updates, type) : FormulaValue.NewBlank(type);
            case "Unsaved":
                return FormulaValue.New(_overrides.Keys.Any(k => _elements.TryGetValue(k[..k.IndexOf('.')], out var e) && InForm(e, f)));
            case "Valid":
                return FormulaValue.New(true);
            case "Error":
                return FormulaValue.New(state.Error);
        }
        return null;
    }

    // Modifications du formulaire : DataField de chaque carte → valeur de son Update ; null si une carte est en erreur
    async Task<RecordValue?> UpdatesAsync(Element f)
    {
        var fields = new List<NamedValue>();
        foreach (var card in _elements.Values.Where(e => e.Parent == f.Name))
        {
            if (Formula(card, "DataField") is not { } dataField || card.Formulas.GetValueOrDefault("Update") is not { } update) continue;
            var name = Text(await EvalAsync(card, dataField, false, null));
            var value = await EvalAsync(card, update.Text, false, null);
            if (value is ErrorValue) return null;
            if (name != "") fields.Add(new NamedValue(name, value));
        }
        return FormulaValue.NewRecordFromFields(fields);
    }

    async Task<FormulaValue> FormActionAsync(string action, Element f)
    {
        var state = await FormAsync(f);
        switch (action)
        {
            case "SubmitForm":
                return await SubmitAsync(f, state);
            case "NewForm" or "EditForm" or "ViewForm":
                (state.Mode, state.Record, state.Error) = (action[..^4], null, "");
                ResetFormControls(f);
                return FormulaValue.New(true);
            default:
                (state.Mode, state.Record, state.Error) = (await DefaultModeAsync(f), null, "");
                ResetFormControls(f);
                return await RunAsync(f, "OnReset");
        }
    }

    void ResetFormControls(Element f)
    {
        foreach (var e in _elements.Values.Where(e => InForm(e, f))) ResetControl(e);
    }

    // SubmitForm : Patch de l'enregistrement (mode Edit) ou Collect d'un nouveau (mode New) dans DataSource, puis OnSuccess
    // (le formulaire passe en mode Edit sur l'enregistrement soumis) ou OnFailure
    async Task<FormulaValue> SubmitAsync(Element f, FormState state)
    {
        if (Formula(f, "DataSource") is not { } source) return Error($"{f.Name} : DataSource absent", null);
        var updates = await UpdatesAsync(f);
        FormulaValue result;
        if (updates == null) result = Error($"{f.Name} : une carte est en erreur", null);
        else if (state.Mode == "New")
            result = await EvalAsync(f, $"Collect({source}, __updates)", true, null, FormulaValue.NewRecordFromFields(new NamedValue("__updates", updates)));
        else if (await FormRecordAsync(f) is { } current)
            result = await EvalAsync(f, $"Patch({source}, __record, __updates)", true, null,
                FormulaValue.NewRecordFromFields(new NamedValue("__record", current), new NamedValue("__updates", updates)));
        else result = Error($"{f.Name} : aucun enregistrement (Item)", null);

        if (result is TableValue added) result = Rows(added).LastOrDefault() is { } last ? last : result;
        if (result is not RecordValue submitted)
        {
            state.Error = result is ErrorValue error ? Errors(error) : "échec de l'enregistrement";
            return await RunAsync(f, "OnFailure");
        }
        (state.Mode, state.Record, state.LastSubmit, state.Error) = ("Edit", submitted, submitted, "");
        ResetFormControls(f);
        return await RunAsync(f, "OnSuccess");
    }
}
