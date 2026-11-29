// Objet 3D (écran Detail de la fixture Runtime) : épingles d'Items (PinsX/Y/Z), OnModelLoad, Selected et OnSelect (relevés)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class View3DTests
{
    static async Task<(Runtime Runtime, Dictionary<string, FormulaValue> Props, Func<string, Task<object?>> Eval)> StartAsync()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartOnAsync("Detail");
        return (runtime, props, async formula => (await runtime.EvalAsync(null, formula, false, null)).ToObject());
    }

    // Items publié avec les colonnes lues « __PinsX/Y/Z », jamais exposées par Selected ni SelectedItems
    [Fact]
    public async Task PinsAndOutputs()
    {
        var (runtime, props, eval) = await StartAsync();
        if (props["v3dModele.Items"] is ErrorValue error) Assert.Fail(error.Errors.First().Message);
        var items = Assert.IsAssignableFrom<TableValue>(props["v3dModele.Items"]);
        var first = items.Rows.First().Value;
        Assert.Equal("P1", first.GetField("Nom").ToObject());
        Assert.Equal(0.0, first.GetField("__PinsX").ToObject());
        Assert.Equal(1.0, first.GetField("__PinsY").ToObject());
        Assert.Equal(0.0, first.GetField("__PinsZ").ToObject());
        Assert.Equal(true, await eval("IsBlank(v3dModele.Selected)"));
        Assert.Equal(2.0, await eval("CountRows(v3dModele.SelectedItems)"));
        Assert.Equal("0 · 0 · aucune", await eval("lblV3d.Text"));
    }

    // Modèle chargé : OnModelLoad, une fois par chargement
    [Fact]
    public async Task ModelLoadFiresOnLoad()
    {
        var (runtime, _, eval) = await StartAsync();
        Assert.Null(await runtime.ModelAsync("v3dModele"));
        Assert.Null(await runtime.ModelAsync("v3dModele"));
        Assert.Equal("2 · 0 · aucune", await eval("lblV3d.Text"));
    }

    // Clic d'une épingle : Selected prend sa ligne, OnSelect suit ; une ligne hors d'Items est une erreur
    [Fact]
    public async Task PinSelection()
    {
        var (runtime, _, eval) = await StartAsync();
        Assert.Null(await runtime.PinAsync("v3dModele", 1));
        Assert.Equal("0 · 1 · P2", await eval("lblV3d.Text"));
        Assert.Equal("P2 / 1 / 0 / 0", await eval("v3dModele.Selected.Nom & \" / \" & v3dModele.Selected.PX & \" / \" & v3dModele.Selected.PY & \" / \" & v3dModele.Selected.PZ"));
        Assert.Equal(2.0, await eval("CountRows(v3dModele.SelectedItems)"));
        Assert.Null(await runtime.PinAsync("v3dModele", 0));
        Assert.Equal("0 · 2 · P1", await eval("lblV3d.Text"));
        Assert.NotNull(await runtime.PinAsync("v3dModele", 5));
        Assert.NotNull(await runtime.PinAsync("v3dModele", -1));
        Assert.Equal("0 · 2 · P1", await eval("lblV3d.Text"));
    }

    // Un autre contrôle : erreur pour les deux messages
    [Fact]
    public async Task OtherControlIsAnError()
    {
        var (runtime, _, _) = await StartAsync();
        Assert.NotNull(await runtime.ModelAsync("rteNote"));
        Assert.NotNull(await runtime.PinAsync("rteNote", 0));
    }
}
