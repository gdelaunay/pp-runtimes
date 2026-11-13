// Table de données (relevé RELEVES-STUDIO et RELEVES-DOM « DataTable et ModernDataGrid », écran Screen14) : colonnes
// répétées par ligne comme le modèle d'une galerie, défauts relevés, première ligne sélectionnée puis ligne cliquée
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class DataTableTests
{
    // Défauts relevés (thème de l'app de test : celui par défaut) ; en-têtes de colonne sans ligne, cellules par ligne
    [Fact]
    public async Task Published()
    {
        var (_, props, rows) = await Started();
        Assert.Equal("13", props["dtA.HeadingSize"]);
        Assert.Equal("13", props["dtA.Size"]);
        Assert.Equal("N", props["dtCn.FieldDisplayName"]);
        Assert.Equal("198", props["dtCn.Width"]);
        var ids = rows["dtA"];
        Assert.Equal(30, ids.Length);
        Assert.Equal("1", props[$"dtCn.Text#{ids[0]}"]);
        Assert.Equal("Ligne 2", props[$"dtCt.Text#{ids[1]}"]);
        Assert.Equal("01/01/2026", props[$"dtCd.Text#{ids[0]}"]);
    }

    // Selected : la première ligne au chargement, puis la ligne cliquée
    [Fact]
    public async Task Selection()
    {
        var (runtime, _, rows) = await Started();
        Assert.Equal("1", await Eval(runtime, "Text(dtA.Selected.n)"));
        Assert.Null(await runtime.SelectAsync($"dtA#{rows["dtA"][2]}"));
        Assert.Equal("3", await Eval(runtime, "Text(dtA.Selected.n)"));
    }

    static async Task<string> Eval(Runtime runtime, string formula) =>
        await runtime.EvalAsync(null, formula, false, null) switch
        {
            StringValue s => s.Value,
            ErrorValue e => "erreur : " + string.Join(", ", e.Errors.Select(x => x.Message)),
            var v => $"{v}",
        };

    static async Task<(Runtime, Dictionary<string, string>, Dictionary<string, string[]>)> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Tables"));
        var props = new Dictionary<string, string>();
        var rows = new Dictionary<string, string[]>();
        runtime.OnUpdate = batch =>
        {
            foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? "";
            foreach (var (k, v) in batch.Rows) rows[k] = v;
        };
        await runtime.StartAsync();
        return (runtime, props, rows);
    }
}
