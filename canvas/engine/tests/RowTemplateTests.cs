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
        Assert.Equal("Première", Assert.IsType<StringValue>(title).Value);
    }
}