// ItemDisplayText des listes modernes (ModernDropdown/Combobox/Radio/TabList) : ThisItem par ligne sans réplication des
// enfants (nesting.replicates faux au catalogue). Évalué par ligne (ThisItem = la ligne) et publié dans le canal texts, aligné
// sur les identités de rows. Fixture ddModerne : ItemDisplayText = "[" & ThisItem.Value & "]". Le rendu et le défaut exact
// (Value1 vs Value) restent à relever en Studio (ROADMAP).
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class ItemDisplayTextTests
{
    static async Task<(Runtime Runtime, Dictionary<string, string[]> Texts)> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var texts = new Dictionary<string, string[]>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Texts) texts[k] = v; };
        await runtime.StartAsync();
        return (runtime, texts);
    }

    [Fact]
    public async Task PerRow()
    {
        var (_, texts) = await Started();
        Assert.Equal(["[Rouge]", "[Bleu]", "[Vert]"], texts["ddModerne"]);
    }

    // Réactivité : changer Items recalcule le texte de chaque ligne
    // Réactivité : Items dépend d'une globale ; la changer recalcule le texte de chaque ligne (ddReactif, Items = gCouleurs)
    [Fact]
    public async Task ItemsChange()
    {
        var (runtime, texts) = await Started();
        await runtime.EvalAsync(null, "Set(gCouleurs, Table({Value: \"Un\"}, {Value: \"Deux\"}))", true, null);
        Assert.Equal(["Un", "Deux"], texts["ddReactif"]);
        await runtime.EvalAsync(null, "Set(gCouleurs, Table({Value: \"Trois\"}))", true, null);
        Assert.Equal(["Trois"], texts["ddReactif"]);
    }
}
