// ItemDisplayText des listes modernes (ModernDropdown/Combobox/Radio/TabList) : ThisItem par ligne sans réplication des
// enfants (nesting.replicates faux au catalogue). Évalué par ligne (ThisItem = la ligne) et publié dans le canal texts, aligné
// sur les identités de rows. Fixture ddModerne : ItemDisplayText = "[" & ThisItem.Value & "]". Relevé Studio : défaut
// ThisItem.Value1 (Dropdown, Combobox) ou ThisItem.Value (Radio, TabList), libellé blank ou en erreur → vide, sans repli.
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

    // Défaut du catalogue : ThisItem.Value1 pour un Combobox (cmbModerne, Items en Value1), ThisItem.Value pour Radio et TabList
    [Fact]
    public async Task CatalogDefault()
    {
        var (_, texts) = await Started();
        Assert.Equal(["Pommes", "Poires"], texts["cmbModerne"]);
        Assert.Equal(["Oui", "Non"], texts["radModerne"]);
        Assert.Equal(["Onglet 1", "Onglet 2"], texts["tabModerne"]);
    }

    // Libellé en erreur ou blank : vide, la ligne reste (relevé : aucun repli sur une autre colonne)
    [Fact]
    public async Task ErrorOrBlankIsEmpty()
    {
        var (runtime, texts) = await Started();
        await runtime.EvalAsync(null, "Set(gCouleurs, Table({Value: Text(1/0)}, {Value: Blank()}, {Value: \"c\"}))", true, null);
        Assert.Equal(["", "", "c"], texts["ddReactif"]);
    }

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
