// Galerie rendue (relevés Studio et du player « Gallery », écran Screen10) : dimensions du modèle, fenêtre de l'UI et
// VisibleIndex, défilement initial sur Default, sélection au clic d'une ligne ou d'un enfant
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class GalleryTests
{
    // Modèle : TemplateSize dans le sens du défilement, la galerie moins ses deux marges dans l'autre (verticale 300 × 400 →
    // 290 × 280, horizontale 400 × 190 → 320 × 180, TemplatePadding 5)
    [Theory]
    [InlineData("galA", "290,280,5")]
    [InlineData("galH", "320,180,5")]
    public async Task Template(string gallery, string expected)
    {
        var (_, props, _) = await Started();
        Assert.Equal(expected, string.Join(",", new[] { "TemplateWidth", "TemplateHeight", "TemplatePadding" }.Select(p => props[$"{gallery}.{p}"])));
    }

    // Illisibles en formule (relevé Studio : le label qui les lit est en erreur), mais évaluées et publiées
    [Theory]
    [InlineData("TemplateSize")]
    [InlineData("ShowScrollbar")]
    [InlineData("ShowNavigation")]
    [InlineData("NavigationStep")]
    [InlineData("Transition")]
    [InlineData("WrapCount")]
    public async Task Hidden(string prop)
    {
        var (runtime, props, _) = await Started();
        Assert.StartsWith("erreur", await Eval(runtime, $"Text(galA.{prop})"));
        if (prop != "Transition") Assert.Contains($"galA.{prop}", props.Keys);
    }

    // VisibleIndex : 1 au chargement, puis la première ligne de la fenêtre rapportée par l'UI ; Default : la galerie part
    // défilée jusqu'à sa ligne (VisibleIndex 5), et ses lignes autour sont publiées
    [Fact]
    public async Task VisibleIndex()
    {
        var (runtime, props, rows) = await Started();
        Assert.Equal("1", props["galA.VisibleIndex"]);
        Assert.Equal("5", props["galB.VisibleIndex"]);
        Assert.Contains($"lblB.Text#{rows["galB"][4]}", props.Keys);

        props.Clear();
        await runtime.ViewportAsync("galA", 1, 2);
        Assert.Equal("2", props["galA.VisibleIndex"]);
        Assert.Equal("2", await Eval(runtime, "Text(galA.VisibleIndex)"));

        // Items change sans écriture : la fenêtre reste (relevé : défilement conservé, VisibleIndex 2)
        props.Clear();
        await runtime.EvalAsync(null, "Set(gN, 40)", true, null);
        Assert.Equal("40", props["galA.AllItemsCount"]);
        Assert.DoesNotContain("galA.VisibleIndex", props.Keys);
    }

    // Fenêtre publiée : les lignes visibles et une marge de 10 de chaque côté
    [Fact]
    public async Task WindowMargin()
    {
        var (runtime, props, rows) = await Started();
        await runtime.ViewportAsync("galA", 0, 3);
        props.Clear();
        await runtime.ViewportAsync("galA", 30, 3);
        var ids = rows["galA"];
        Assert.Contains($"lblA.Text#{ids[20]}", props.Keys);
        Assert.Contains($"lblA.Text#{ids[42]}", props.Keys);
        Assert.DoesNotContain($"lblA.Text#{ids[43]}", props.Keys);
        Assert.DoesNotContain($"lblA.Text#{ids[19]}", props.Keys);
    }

    // Clic : sur une ligne, sélection puis OnSelect de la galerie ; sur un enfant, sélection de sa ligne puis son OnSelect
    // seul, Selected déjà sur sa ligne (relevé : child:1/1, gal:2)
    [Fact]
    public async Task Clicks()
    {
        var (runtime, _, rows) = await Started();
        var ids = rows["galA"];
        Assert.Null(await runtime.SelectAsync($"galA#{ids[1]}"));
        Assert.Null(await runtime.SelectAsync($"btnA#{ids[2]}"));
        Assert.Null(await runtime.SelectAsync($"lblA#{ids[3]}"));
        Assert.Equal(" gal:2 child:3/3", await Eval(runtime, "evEvents"));
        Assert.Equal("4", await Eval(runtime, "Text(galA.Selected.Value)"));
    }

    // Items recréé sans identité de ligne (AddColumns(Sequence)) : la sélection revient à la première ligne, pas à la position
    // (relevé Studio et player : 50 → 40, ligne 2 choisie)
    [Fact]
    public async Task SelectedAfterItemsRecreated()
    {
        var (runtime, _, rows) = await Started();
        Assert.Null(await runtime.SelectAsync($"galA#{rows["galA"][1]}"));
        Assert.Equal("2", await Eval(runtime, "Text(galA.Selected.Value)"));
        await runtime.EvalAsync(null, "Set(gN, 40)", true, null);
        Assert.Equal("1", await Eval(runtime, "Text(galA.Selected.Value)"));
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
        var runtime = new Runtime(Fixtures.Load("Galeries"));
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
