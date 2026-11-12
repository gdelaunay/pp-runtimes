// Hauteur automatique (AutoHeight) : le moteur ne mesure pas le texte, l'hôte rapporte la hauteur rendue (MeasureAsync), que
// Height vaut en formule, arrondie à l'entier (relevé : RELEVES-DOM « Gallery », galF)
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class AutoHeightTests
{
    // Sans rapport, la hauteur déclarée ; avec, la hauteur rendue arrondie, que suivent les formules qui la lisent
    [Fact]
    public async Task MeasuredHeight()
    {
        var (runtime, props) = await Started();
        Assert.Equal("70", props["lblAuto.Height"]);
        Assert.Equal("70", props["lblSuite.Y"]);

        props.Clear();
        Assert.Null(await runtime.MeasureAsync(new Dictionary<string, double> { ["lblAuto"] = 51.6 }));
        Assert.Equal("52", props["lblAuto.Height"]);
        Assert.Equal("52", props["lblSuite.Y"]);

        // Même hauteur : rien ne change
        props.Clear();
        Assert.Null(await runtime.MeasureAsync(new Dictionary<string, double> { ["lblAuto"] = 52.2 }));
        Assert.Empty(props);
        Assert.Empty(runtime.Inconsistencies);
    }

    // AutoHeight faux : la hauteur rapportée est gardée mais Height reste la déclarée ; sans AutoHeight posé, pas de rapport
    [Fact]
    public async Task DeclaredHeight()
    {
        var (runtime, props) = await Started();
        Assert.Null(await runtime.MeasureAsync(new Dictionary<string, double> { ["lblFixe"] = 30 }));
        Assert.Equal("70", props["lblFixe.Height"]);
        Assert.Equal("lblSuite : pas de hauteur automatique ; inconnu : pas de hauteur automatique",
            await runtime.MeasureAsync(new Dictionary<string, double> { ["lblSuite"] = 30, ["inconnu"] = 30 }));
    }

    // Dans une galerie : une hauteur par ligne (pas = contenu, relevé galF : 52, 93) ; une ligne sans rapport garde la déclarée
    [Fact]
    public async Task PerRow()
    {
        var (runtime, props, rows) = await StartedWithRows();
        var ids = rows["galF"];
        Assert.Equal("70", props[$"lblF.Height#{ids[0]}"]);

        props.Clear();
        Assert.Null(await runtime.MeasureAsync(new Dictionary<string, double> { [$"lblF#{ids[0]}"] = 51.6, [$"lblF#{ids[1]}"] = 93.2 }));
        Assert.Equal("52", props[$"btnF.Y#{ids[0]}"]);
        Assert.Equal("93", props[$"btnF.Y#{ids[1]}"]);
        Assert.DoesNotContain($"btnF.Y#{ids[2]}", props.Keys);
        Assert.Equal("70", await Text(runtime, ids, 2));
        Assert.Equal("ligne introuvable", (await runtime.MeasureAsync(new Dictionary<string, double> { ["lblF#@inconnue"] = 10 }))?.Split(" : ")[1]);
        Assert.Empty(runtime.Inconsistencies);
    }

    // btnF.Y d'une ligne, lu dans la ligne (Select puis lecture de la sélection)
    static async Task<string> Text(Runtime runtime, string[] ids, int index)
    {
        await runtime.SelectAsync($"galF#{ids[index]}");
        return (await runtime.EvalAsync(null, "Text(galF.Selected.btnF.Y)", false, null)).ToObject()?.ToString() ?? "";
    }

    static async Task<(Runtime, Dictionary<string, string>)> Started()
    {
        var (runtime, props, _) = await StartedWithRows();
        return (runtime, props);
    }

    static async Task<(Runtime, Dictionary<string, string>, Dictionary<string, string[]>)> StartedWithRows()
    {
        var runtime = new Runtime(Fixtures.Load("Galeries")) { Verify = true };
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
