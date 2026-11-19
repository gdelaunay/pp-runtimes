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
        public string ErrorKind = "None";
    }

    // État des formulaires d'une exécution
    readonly Dictionary<string, FormState> _forms = new(StringComparer.Ordinal);

    static bool IsForm(Element e) => e.Control is "Form" or "FormViewer";

    // État du formulaire (lu par les cellules : atome f:<formulaire>, invalidé à chaque changement)
    async Task<FormState> FormAsync(Element f)
    {
        Track("f:" + f.Name);
        if (_forms.TryGetValue(f.Name, out var state)) return state;
        state = new FormState { Mode = await DefaultModeAsync(f) };
        return _forms[f.Name] = state;
    }

    // Formulaire en mode View : les contrôles de saisie qu'il contient n'acceptent pas d'écriture (rendu en lecture seule)
    async Task<bool> InFormViewAsync(Element e)
    {
        for (var p = e.Parent; p != null; p = _elements.TryGetValue(p, out var parent) ? parent.Parent : null)
            if (_elements.TryGetValue(p, out var el) && IsForm(el) && (await FormAsync(el)).Mode == "View") return true;
        return false;
    }

    async Task<string> DefaultModeAsync(Element f) =>
        f.Control == "FormViewer" ? "View"
        : await FormulaCellAsync(f, "DefaultMode", rowScope: false) is OptionSetValue mode ? mode.Option
        : "Edit";

    // Enregistrement affiché : nouveau (vide) en mode New, sinon le dernier soumis, sinon Item, réduit aux colonnes de la source
    // (Galerie.Selected porte aussi les contrôles du modèle)
    async Task<RecordValue?> FormRecordAsync(Element f)
    {
        var state = await FormAsync(f);
        var row = _types.ItemsOf(f.Name)?.ToRecord();
        if (state.Mode == "New") return row != null ? Conform(FormulaValue.NewRecordFromFields(), row) : null;
        if (state.Record != null) return state.Record;
        return await FormulaCellAsync(f, "Item", rowScope: false) is RecordValue item ? row != null ? Conform(item, row) : item : null;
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
                foreach (var e in _elements.Values.Where(e => InForm(e, f))) Track("i:" + e.Name);
                return FormulaValue.New(_overrides.Keys.Any(k => _elements.TryGetValue(k[..k.IndexOf('.')], out var e) && InForm(e, f)));
            case "Valid":
                return FormulaValue.New(await FormValidAsync(f));
            case "Error":
                return FormulaValue.New(state.Error);
            case "ErrorKind":
                return await EvalAsync(null, $"ErrorKind.{state.ErrorKind}", false, type);
        }
        return null;
    }

    // Carte de formulaire : enfant direct avec un DataField
    bool IsCard(Element e) => e.Parent != null && _elements.TryGetValue(e.Parent, out var f) && IsForm(f) && Formula(e, "DataField") != null;

    IEnumerable<Element> Cards(Element f) => _elements.Values.Where(e => e.Parent == f.Name && Formula(e, "DataField") != null);

    // Carte valide : sans erreur (requis vide ou valeur hors contrainte, relevé : Valid de la carte et du formulaire à faux)
    async Task<bool> CardValidAsync(Element card) => await CardErrorAsync(card) == "";

    // Requis renseigné : faux si Required et valeur de son Update vide (doc Microsoft : Card control, Form control)
    async Task<bool> CardFilledAsync(Element card)
    {
        if (card.Formulas.GetValueOrDefault("Update") is not { } update) return true;
        if (await EvalAsync(card, update.Text, false, null) is not (BlankValue or StringValue { Value: "" })) return true;
        return !(Formula(card, "Required") is { } required && await EvalAsync(card, required, false, null) is BooleanValue { Value: true });
    }

    // Error d'une carte : champ requis vide → « <DisplayName> est obligatoire. » (relevé) ; valeur non vide hors contrainte de
    // la colonne → message de la contrainte (« La valeur doit être de 0 à 100 ») ; sinon vide. Un e-mail invalide ou un texte non
    // numérique ne produit pas d'erreur de carte
    async Task<string> CardErrorAsync(Element card)
    {
        if (!await CardFilledAsync(card))
            return T($"{Text(await PropertyAsync(card, "DisplayName", FormulaType.String))} est obligatoire.");
        if (card.Formulas.GetValueOrDefault("Update") is not { } update || Formula(card, "DataField") is not { } dataField
            || Formula(_elements[card.Parent!], "DataSource") is not { } source || Source(FormSourceName(source)) is not { } table) return "";
        var name = Text(await EvalAsync(card, dataField, false, null));
        var column = table.Columns!.FirstOrDefault(c => c.Names.Contains(name));
        return column != null && await EvalAsync(card, update.Text, false, null) is { } value and not BlankValue ? Violation(column, value) ?? "" : "";
    }

    // Géométrie d'une carte (relevés Screen11/Screen16) : X = colonne × floor(Form.Width / NumberOfColumns) — le X du YAML est
    // l'index de colonne, les cartes suivent leur ordre en lignes de NumberOfColumns ; Y = somme des hauteurs des lignes
    // précédentes ; Height = hauteur de sa ligne (la carte la plus haute de la ligne — relevé : la carte en vue mesure 99
    // comme ses voisines sur 3 colonnes, 76 seule sur une colonne). Hauteur d'une carte : bas du contenu (max Y + Height des
    // enfants visibles). Width est déclarée : Studio l'écrit à la génération, les cartes ne s'étirent pas en largeur. Sans
    // Item (mode Edit) : tout est blank. En View, ErrorMessage sort du calcul et FieldRequired compte pour 0 (l'étoile se rend
    // 0×0) : les propriétés lues de l'extérieur restent celles d'Edit, la disposition suit le mode du formulaire.
    async Task<FormulaValue?> CardGeometryAsync(Element card, string property, FormulaType type)
    {
        if (property is not ("X" or "Y" or "Width" or "Height")) return null;
        var form = _elements[card.Parent!];
        Track("f:" + form.Name);
        if (await FormRecordAsync(form) == null) return FormulaValue.NewBlank(type);
        if (property == "Width") return null;
        var cards = Cards(form).ToList();
        var index = cards.FindIndex(c => c.Name == card.Name);
        var columns = Math.Max(1, (int)await NumAsync(form, "NumberOfColumns"));
        if (property == "X") return FormulaValue.New(index % columns * Math.Floor(await NumAsync(form, "Width") / columns));
        var heights = new List<double>();
        foreach (var c in cards) heights.Add(await CardHeightAsync(c));
        // Hauteur de chaque ligne : sa carte la plus haute ; les cartes de la ligne la prennent
        var rows = new List<double>();
        for (var row = 0; row * columns < cards.Count; row++) rows.Add(heights.Skip(row * columns).Take(columns).Max());
        if (property == "Height") return FormulaValue.New(rows[index / columns]);
        return FormulaValue.New(rows.Take(index / columns).Sum());
    }

    async Task<double> CardHeightAsync(Element card)
    {
        var view = (await FormAsync(_elements[card.Parent!])).Mode == "View";
        double bottom = 0;
        foreach (var child in _elements.Values.Where(e => e.Parent == card.Name))
        {
            if (view && child.MetadataKey == "ErrorMessage") continue;
            if (await PropertyAsync(child, "Visible", FormulaType.Boolean) is BooleanValue { Value: false }) continue;
            var height = view && child.MetadataKey == "FieldRequired" ? 0 : await NumAsync(child, "Height");
            bottom = Math.Max(bottom, await NumAsync(child, "Y") + height);
        }
        return bottom;
    }

    async Task<bool> FormValidAsync(Element f)
    {
        foreach (var card in Cards(f))
            if (!await CardValidAsync(card)) return false;
        return true;
    }

    // Modifications du formulaire : DataField de chaque carte → valeur de son Update ; null si une carte est en erreur
    async Task<RecordValue?> UpdatesAsync(Element f)
    {
        var fields = new List<NamedValue>();
        foreach (var card in Cards(f))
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
                // L'erreur survit au changement de mode (relevé en Edit) ; seuls une soumission réussie et ResetForm l'effacent
                (state.Mode, state.Record) = (action[..^4], null);
                Invalidate("f:" + f.Name);
                ResetFormControls(f);
                return FormulaValue.New(true);
            default:
                (state.Mode, state.Record, state.LastSubmit, state.Error, state.ErrorKind) = (await DefaultModeAsync(f), null, null, "", "None");
                Invalidate("f:" + f.Name);
                ResetFormControls(f);
                return await RunAsync(f, "OnReset");
        }
    }

    void ResetFormControls(Element f)
    {
        foreach (var e in _elements.Values.Where(e => InForm(e, f))) ResetControl(e);
    }

    // Nom de la source d'un formulaire (DataSource : =Taches, ='Projets pp')
    static string FormSourceName(string formula) =>
        formula.Trim() is var t && t.StartsWith('\'') && t.EndsWith('\'') ? t[1..^1].Replace("''", "'") : formula.Trim();

    // SubmitForm : mode View, sans effet. Échec : bandeau d'erreur au texte de Error (relevé au player), puis OnFailure.
    // Formulaire invalide : rien n'est écrit (Error, ErrorKind.Validation), puis OnFailure.
    // Sinon Patch de l'enregistrement (mode Edit) ou Collect d'un nouveau (mode New) dans DataSource, puis OnSuccess (le
    // formulaire repasse en Edit et réaffiche son Item, pas la ligne créée — relevé) ou OnFailure (ErrorKind.Sync, erreur notée
    // pour Errors)
    async Task<FormulaValue> SubmitAsync(Element f, FormState state)
    {
        if (state.Mode == "View") return FormulaValue.New(true);
        if (Formula(f, "DataSource") is not { } source) return Error(T($"{f.Name} : DataSource absent"), null);
        var invalid = new List<string>();
        foreach (var card in Cards(f))
            if (!await CardValidAsync(card)) invalid.Add(Text(await PropertyAsync(card, "DisplayName", FormulaType.String)));
        if (invalid.Count > 0)
        {
            // Message relevé (espaces insécables dans les guillemets) ; plusieurs champs : noms joints par « , » sous une seule
            // paire de guillemets
            var fields = string.Join(", ", invalid);
            (state.Error, state.ErrorKind) = (T($"Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « {fields} ». Veuillez la corriger et réessayer."), "Validation");
            Invalidate("f:" + f.Name);
            Notify(state.Error, "Error");
            return await RunAsync(f, "OnFailure");
        }
        var updates = await UpdatesAsync(f);
        FormulaValue result;
        if (updates == null) result = Error(T($"{f.Name} : une carte est en erreur"), null);
        else if (state.Mode == "New")
            result = await EvalAsync(f, $"Collect({source}, __updates)", true, null, FormulaValue.NewRecordFromFields(new NamedValue("__updates", updates)));
        else if (await FormRecordAsync(f) is { } current)
            result = await EvalAsync(f, $"Patch({source}, __record, __updates)", true, null,
                FormulaValue.NewRecordFromFields(new NamedValue("__record", current), new NamedValue("__updates", updates)));
        else result = Error(T($"{f.Name} : aucun enregistrement (Item)"), null);

        if (result is TableValue added) result = Rows(added).LastOrDefault() is { } last ? last : result;
        if (result is not RecordValue submitted)
        {
            state.Error = result is ErrorValue error ? Errors(error) : T($"échec de l'enregistrement");
            state.ErrorKind = "Sync";
            Invalidate("f:" + f.Name);
            SetSourceErrors(FormSourceName(source), [(state.Error, state.ErrorKind, await FormRecordAsync(f), null)]);
            Notify(state.Error, "Error");
            return await RunAsync(f, "OnFailure");
        }
        // Record à null : le formulaire réaffiche son Item (relevé) ; LastSubmit porte la ligne soumise
        (state.Mode, state.Record, state.LastSubmit, state.Error, state.ErrorKind) = ("Edit", null, submitted, "", "None");
        Invalidate("f:" + f.Name);
        ClearSourceErrors(FormSourceName(source), submitted);
        ResetFormControls(f);
        return await RunAsync(f, "OnSuccess");
    }
}
