// Conteneurs auto et grille (Execution/Runtime.Containers) : X, Y, Width, Height des enfants publiés et lus en formule valent
// la position calculée, relative au conteneur (valeurs relevées : RELEVES-STUDIO « GroupContainer »)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class ContainerTests
{
    [Theory]
    [InlineData("b1", "0,0,50,30"), InlineData("b2", "50,0,80,40"), InlineData("b3", "130,0,60,20")]
    [InlineData("ce1", "95,0,50,30"), InlineData("ce2", "155,0,80,40"), InlineData("ce3", "245,0,60,20")]
    [InlineData("p1", "5,5,50,30"), InlineData("p2", "65,5,80,40"), InlineData("p3", "155,5,60,20")]
    [InlineData("f1", "0,0,150,30"), InlineData("f2", "150,0,190,40"), InlineData("f3", "340,0,60,20")]
    [InlineData("t1", "0,0,133,30"), InlineData("t2", "133,0,133,40"), InlineData("t3", "267,0,133,20")]
    [InlineData("a1", "0,0,50,100"), InlineData("a2", "50,30,80,40"), InlineData("a3", "130,0,60,20")]
    [InlineData("w1", "0,0,200,30"), InlineData("w2", "200,0,200,40"), InlineData("w3", "0,40,400,20")]
    [InlineData("v1", "0,0,50,30"), InlineData("v2", "0,135,80,40"), InlineData("v3", "0,280,60,20")]
    [InlineData("m2", "0,0,80,40"), InlineData("m3", "80,0,60,20")]
    [InlineData("gP1", "106,104,188,88"), InlineData("gP2", "8,8,90,88"), InlineData("gP3", "8,104,90,88")]
    [InlineData("n1", "7,9,50,30")]
    public async Task Positions(string child, string box)
    {
        var props = await Started();
        Assert.Equal(box, string.Join(",", new[] { "X", "Y", "Width", "Height" }.Select(p => props[$"{child}.{p}"])));
    }

    // Lue en formule, la position est celle du calcul ; elle suit un changement du conteneur
    [Fact]
    public async Task ReadInFormula()
    {
        var runtime = new Runtime(Fixtures.Load("Conteneurs"));
        await runtime.StartAsync();
        Assert.Equal("150,190", await Text(runtime, "lblX.Text"));
        await runtime.EvalAsync(null, "SetProperty(f3.Width, 20)", true, null);
        Assert.Equal("150,230", await Text(runtime, "f2.X & \",\" & f2.Width"));
    }

    static async Task<string> Text(Runtime runtime, string formula) =>
        ((StringValue)await runtime.EvalAsync(null, formula, false, null)).Value;

    static async Task<Dictionary<string, string>> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Conteneurs"));
        var props = new Dictionary<string, string>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? ""; };
        await runtime.StartAsync();
        return props;
    }
}
