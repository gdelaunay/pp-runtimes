// Objet 3D (ViewIn3D) : le navigateur charge le modèle et rapporte ce qu'il en fait.
// - OnModelLoad, une fois par chargement réussi (relevé : pas de déclenchement quand Source échoue) ;
// - clic d'une épingle : Selected est sa ligne d'Items, SelectedItems toutes les épingles, OnSelect suit (relevé). Rotation,
//   zoom et clics sur le modèle ne déclenchent ni OnChange ni OnSelect.
// Items porte les colonnes « __PinsX/Y/Z » (AppLoader.PinItems) ; aucune sortie ne les expose.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Modèle chargé : OnModelLoad
    public Task<string?> ModelAsync(string target) => ActAsync(target, false, async (e, _) =>
        e.Control == "ViewIn3D" ? await RunAsync(e, "OnModelLoad") : Error(T($"{target} : pas un objet 3D"), null));

    // Épingle cliquée (index de ligne d'Items, -1 : aucune) : Selected, puis OnSelect
    public Task<string?> PinAsync(string target, int item) => ActAsync(target, false, async (e, _) =>
    {
        if (e.Control != "ViewIn3D") return Error(T($"{target} : pas un objet 3D"), null);
        var rows = Rows(await ItemsAsync(e));
        if (item < 0 || item >= rows.Count) return Error(T($"{target} : épingle {item} introuvable"), null);
        var fields = rows[item].Fields.Where(f => !f.Name.StartsWith("__", StringComparison.Ordinal)).ToDictionary(f => f.Name, f => f.Value);
        await SetOutputAsync(e, "Selected", [fields]);
        return await RunAsync(e, "OnSelect");
    });

    // Épingles affichées : toutes les lignes d'Items, sans les colonnes lues (SelectedItems) ; Selected les vaut toutes avant
    // tout clic (blank)
    async Task<FormulaValue?> View3DPropertyAsync(Element e, string property, FormulaType type)
    {
        if (e.Control != "ViewIn3D" || property is not ("Selected" or "SelectedItems")) return null;
        if (TryInput(await KeyAsync(e, property), out var set)) return Coerce(set, type);
        if (property == "Selected") return FormulaValue.NewBlank(type);
        if (type is not TableType table) return FormulaValue.NewBlank(type);
        var rows = Rows(await ItemsAsync(e)).Select(r => r.Fields
            .Where(f => !f.Name.StartsWith("__", StringComparison.Ordinal))
            .Select(f => new NamedValue(f.Name, f.Value)));
        return FormulaValue.NewTable(table.ToRecord(), rows.Select(r => Conform(FormulaValue.NewRecordFromFields(r), table.ToRecord())));
    }
}
