// Contrôles à modèle de ligne sans enfant YAML (ModernAvatarGroup, ModernCardGallery) : leurs formules en ThisItem.*
// (ItemName, Title…) sont publiées par ligne, comme les contrôles d'un modèle de galerie — clé `nom.propriété#ligne`.
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class RowTemplateTests
{
    [Fact]
    public async Task ItemFormulasPublishedPerRow()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        FormulaValue? name = null, title = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Rows.TryGetValue("avgModerne", out var avg) && avg.Length > 0)
                batch.Props.TryGetValue($"avgModerne.ItemName#{avg[0]}", out name);
            if (batch.Rows.TryGetValue("cdgModerne", out var cdg) && cdg.Length > 0)
                batch.Props.TryGetValue($"cdgModerne.Title#{cdg[0]}", out title);
        };
        await runtime.StartAsync();
        Assert.Equal("Ava Chen", Assert.IsType<StringValue>(name).Value);
        Assert.Equal("Watercolor Wonders", Assert.IsType<StringValue>(title).Value); // ModernCardGallerySample, défaut de Items
    }

    // Images des données d'exemple (chemins /ctrllib/… de ModernCardGallerySample) : l'image de remplacement de l'hôte
    // (RunContext.SampleUrl), blank s'il n'en a pas ; sans hôte (pas de MediaUrl), le chemin tel quel
    [Theory]
    [InlineData(true, "http://hote/ctrllib/modernCard/images/SampleCardImage.svg")]
    [InlineData(false, null)]
    public async Task SampleImagesFromHost(bool known, string? expected)
    {
        var context = RunContext.Empty with
        {
            MediaUrl = name => $"http://hote/media/{name}",
            SampleUrl = path => known ? $"http://hote{path}" : null,
        };
        var runtime = new Runtime(Fixtures.Load("Runtime"), context: context);
        FormulaValue? image = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Rows.TryGetValue("cdgModerne", out var cdg) && cdg.Length > 0)
                batch.Props.TryGetValue($"cdgModerne.Image#{cdg[0]}", out image);
        };
        await runtime.StartAsync();
        if (expected == null) Assert.IsType<BlankValue>(image);
        else Assert.Equal(expected, Assert.IsType<StringValue>(image).Value);
    }
}