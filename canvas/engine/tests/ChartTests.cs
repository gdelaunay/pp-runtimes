// Graphiques classiques (écran Graphiques de la fixture Runtime) : colonnes Items.*, SeriesLabels, sélection (relevés au player)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class ChartTests
{
    static async Task<(Runtime Runtime, Dictionary<string, FormulaValue> Props, Func<string, Task<object?>> Eval)> StartAsync()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartOnAsync("Graphiques");
        return (runtime, props, async formula => (await runtime.EvalAsync(null, formula, false, null)).ToObject());
    }

    // Items publié avec les colonnes lues (« __Labels », « __SeriesN ») ; SeriesLabels : noms des séries, NumberOfSeries au
    // plus ; d'un secteur, les libellés
    [Fact]
    public async Task ItemsAndSeriesLabels()
    {
        var (runtime, props, eval) = await StartAsync();
        var items = Assert.IsAssignableFrom<TableValue>(props["colVilles.Items"]);
        var first = items.Rows.First().Value;
        Assert.Equal("Cairo", first.GetField("__Labels").ToObject());
        Assert.Equal(31.0, first.GetField("__Series1").ToObject());
        Assert.Equal(39.0, first.GetField("__Series2").ToObject());
        Assert.Equal("1 / 10 / Area / ", await eval("lblGraphiques.Text"));
        await runtime.EvalAsync(null, "Set(varSeries, 3)", true, null);
        Assert.Equal("Area, Density, Population", await eval("Concat(colVilles.SeriesLabels, Value, \", \")"));
        Assert.Equal("Cairo", await eval("First(pieVilles.SeriesLabels).Value"));
    }

    // Histogramme : Selected est la ligne avec Value, Color (couleur de la série) et Label ; SelectedItems, la série ; OnSelect
    [Fact]
    public async Task BarSelection()
    {
        var (runtime, _, eval) = await StartAsync();
        Assert.Equal(true, await eval("IsBlank(colVilles.Selected)"));
        Assert.Null(await runtime.ChartAsync("colVilles", 3, 0));
        Assert.Equal("Istanbul 22", await eval("varChoix"));
        Assert.Equal("Istanbul / 22 / 65 / \"#31825dff\"", await eval("colVilles.Selected.City & \" / \" & colVilles.Selected.Value & \" / \" & colVilles.Selected.Density & \" / \" & JSON(colVilles.Selected.Color)"));
        Assert.Equal(10.0, await eval("CountRows(colVilles.SelectedItems)"));
        Assert.Equal(31.0, await eval("First(colVilles.SelectedItems).Value"));
        await runtime.EvalAsync(null, "Set(varChoix, \"\")", true, null);
        Assert.Null(await runtime.ChartAsync("colVilles", 3, 0));
        Assert.Equal("", await eval("varChoix"));
    }

    // Secteur : Selected avec la couleur du secteur ; clic hors du disque : vidé
    [Fact]
    public async Task PieSelection()
    {
        var (runtime, _, eval) = await StartAsync();
        Assert.Null(await runtime.ChartAsync("pieVilles", 5, 0));
        Assert.Equal("Moscow / 25 / \"#f7b45bff\"", await eval("pieVilles.Selected.Label & \" / \" & pieVilles.Selected.Value & \" / \" & JSON(pieVilles.Selected.Color)"));
        Assert.Null(await runtime.ChartAsync("pieVilles", -1, 0));
        Assert.Equal(true, await eval("IsBlank(pieVilles.Selected)"));
    }

    // Courbe : SelectedItems, les lignes de la série cliquée ; clic hors des courbes : vide
    [Fact]
    public async Task LineSelection()
    {
        var (runtime, _, eval) = await StartAsync();
        Assert.Null(await runtime.ChartAsync("linVilles", 0, 0));
        Assert.Equal("31,15,11", await eval("Concat(FirstN(linVilles.SelectedItems, 3), Value, \",\")"));
        Assert.Null(await runtime.ChartAsync("linVilles", -1, 0));
        Assert.Equal(0.0, await eval("CountRows(linVilles.SelectedItems)"));
    }
}
