// Propriétés « Table » ou « Record » nu du catalogue (71 tables, 82 records, dont Items et Default des listes) : leur
// schéma vient de l'app — formule ou défaut du catalogue, inféré — et non d'un repli opaque qui refuse la valeur
// (ROADMAP « À combler »). Démontré sur les listes modernes de l'écran Accueil (rendues par le front) et deux cas de
// l'écran Liste : défaut sans formule, erreur légitime.
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class BareTableTests
{
    static async Task<(Runtime Runtime, Publication Screen)> Started(string screen = "Accueil")
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var batches = new List<Publication>();
        runtime.OnUpdate = batches.Add;
        Assert.Null(await runtime.StartAsync());
        if (screen != "Accueil")
        {
            Assert.False(await runtime.EvalAsync(null, $"Navigate({screen})", true, null) is ErrorValue);
            return (runtime, batches.Last(b => b.Screen == screen));
        }
        return (runtime, batches.First(b => b.Screen == screen));
    }

    // Colonne Value des lignes publiées (une table de choix)
    static string[] Values(FormulaValue value, string column = "Value") =>
        Assert.IsAssignableFrom<TableValue>(value).Rows.Select(r => Assert.IsAssignableFrom<RecordValue>(r.Value).GetField(column)).Cast<StringValue>().Select(v => v.Value).ToArray();

    [Fact]
    public async Task ModernListItemsPublished()
    {
        var (runtime, screen) = await Started();
        Assert.Equal(["Rouge", "Bleu", "Vert"], Values(screen.Props["ddModerne.Items"]));
        Assert.Equal(["Pommes", "Poires"], Values(screen.Props["cmbModerne.Items"], "Value1"));
        Assert.Equal(["Oui", "Non"], Values(screen.Props["radModerne.Items"]));
        Assert.Equal(["Onglet 1", "Onglet 2"], Values(screen.Props["tabModerne.Items"]));
        // Default (Record nu) : typé par sa formule, plus en erreur ; un record ne se publie pas (sélection par identités)
        Assert.DoesNotContain("ddModerne.Default", screen.Props.Keys);

        // Lignes et sélection : l'entrée par défaut désigne sa ligne (Default record, DefaultSelectedItems table)
        Assert.Equal([screen.Rows["ddModerne"][1]], screen.Selected["ddModerne"]);
        Assert.Equal(screen.Rows["cmbModerne"], screen.Selected["cmbModerne"]);
        Assert.Equal([screen.Rows["radModerne"][1]], screen.Selected["radModerne"]);
        Assert.Equal([screen.Rows["tabModerne"][0]], screen.Selected["tabModerne"]);
        // Sans entrée : aucune sélection pour un Dropdown (relevé), la première ligne pour un TabList (ci-dessus)
        Assert.Empty(screen.Selected["ddReactif"]);

        // Le type inféré se lit dans les formules : colonnes accessibles
        Assert.Equal(3d, Assert.IsType<NumberValue>(await runtime.EvalAsync(null, "CountRows(ddModerne.Items)", false, null)).Value);
        Assert.Equal("Pommes", Assert.IsType<StringValue>(await runtime.EvalAsync(null, "First(cmbModerne.Items).Value1", false, null)).Value);

        // Choix depuis l'UI : la ligne désignée par son identité devient la sélection
        var batches = new List<Publication>();
        runtime.OnUpdate = batches.Add;
        Assert.Null(await runtime.PickAsync("ddModerne", [screen.Rows["ddModerne"][2]]));
        var picked = batches.Last();
        Assert.Equal([screen.Rows["ddModerne"][2]], picked.Selected["ddModerne"]);
    }

    // Inférence en aval : une variable initialisée depuis une colonne d'Items prend le type de la colonne (script typé avec l'app)
    [Fact]
    public async Task ItemsTypeFlowsToVariables()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"), [new Script("Set(depuisItems, First(ddModerne.Items).Value)")]);
        Assert.Null(await runtime.StartAsync());
        Assert.False(await runtime.EvalAsync(null, "Set(depuisItems, First(ddModerne.Items).Value)", true, null) is ErrorValue);
        Assert.Equal("Rouge", Assert.IsType<StringValue>(await runtime.EvalAsync(null, "depuisItems", false, null)).Value);
    }

    // Items sans formule : le défaut du catalogue (ModernTabList : une table inline) est inféré comme une formule
    [Fact]
    public async Task DefaultItemsInferred()
    {
        var (_, screen) = await Started("Liste");
        var values = Values(screen.Props["tabDefaut.Items"]);
        Assert.Equal(3, values.Length);
        Assert.StartsWith("Article", values[0]); // espaces insécables du défaut catalogue
        Assert.Equal([screen.Rows["tabDefaut"][0]], screen.Selected["tabDefaut"]);
    }

    // Une formule qui n'est pas une table reste une erreur publiée : le correctif ne masque pas l'erreur de typage
    [Fact]
    public async Task InvalidItemsStillError()
    {
        var (_, screen) = await Started("Liste");
        Assert.IsType<ErrorValue>(screen.Props["ddTexte.Items"]);
    }
}
