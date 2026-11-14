// Table de données classique dépréciée (DataGrid) : ses colonnes ne sont que dans l'archive (Controls/*.json, gabarit
// « dataColumn »). Fixture : Releves/Releves.msapp, l'app « Releves interface » publiée (dgTest : Actif, Nom, Qte sur
// colDonnees, 6 lignes), écran choisi par Param("ecran")
using PpCanvas.Execution;
using PpCanvas.Loading;

namespace PpCanvas.Tests;

public class DataGridTests
{
    static string Msapp => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", "Releves", "Releves.msapp");

    [Fact]
    public void ColumnsComeFromTheArchive()
    {
        var app = AppLoader.Load(Msapp);
        var columns = app.Elements.Where(e => e.Parent == "dgTest").ToList();
        Assert.Equal(["Actif", "Nom", "Qte"], columns.Select(c => c.Name));
        Assert.All(columns, c => Assert.Equal("DataTableColumn", c.Control));
        Assert.All(columns, c => Assert.Equal("dgTest", c.ItemScope));
        Assert.Equal("Text(ThisItem.'Qte')", columns[2].Formulas["Text"].Text);
        Assert.Equal("\"Qte\"", columns[2].Formulas["FieldDisplayName"].Text);
        Assert.Equal("298", columns[2].Defaults["Width"]);
    }

    // Lignes de colDonnees, la première sélectionnée ; cellules en texte (booléen « true »/« false », nombre « 1 »)
    [Fact]
    public async Task RowsAndCells()
    {
        var context = RunContext.Empty with { Params = new Dictionary<string, string> { ["ecran"] = "scrDataGrid" } };
        var runtime = new Runtime(AppLoader.Load(Msapp), context: context) { Verify = true };
        var props = new Dictionary<string, string>();
        var rows = new Dictionary<string, string[]>();
        var selected = new Dictionary<string, string[]>();
        runtime.OnUpdate = batch =>
        {
            foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? "";
            foreach (var (k, v) in batch.Rows) rows[k] = v;
            foreach (var (k, v) in batch.Selected) selected[k] = v;
        };
        await runtime.StartAsync();
        var ids = rows["dgTest"];
        Assert.Equal(6, ids.Length);
        Assert.Equal([ids[0]], selected["dgTest"]);
        Assert.Equal("Actif", props["Actif.FieldDisplayName"]);
        Assert.Equal("true", props[$"Actif.Text#{ids[0]}"]);
        Assert.Equal("false", props[$"Actif.Text#{ids[1]}"]);
        Assert.Equal("Bravo", props[$"Nom.Text#{ids[1]}"]);
        Assert.Equal("3", props[$"Qte.Text#{ids[2]}"]);

        Assert.Null(await runtime.SelectAsync($"dgTest#{ids[3]}"));
        Assert.Equal("Delta", (await runtime.EvalAsync(null, "dgTest.Selected.Nom", false, null)).ToObject());
        Assert.Empty(runtime.Inconsistencies);
    }
}
