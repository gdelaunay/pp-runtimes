// Réactivité (Execution/Runtime.Recalc) : valeurs envoyées à l'UI à l'écoute après chaque action, coût d'une action
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class RecalcTests
{
    // Valeurs envoyées pendant l'action, par nom
    static async Task<Dictionary<string, string>> Updates(Runtime runtime, Func<Task> action)
    {
        var updates = new Dictionary<string, string>();
        runtime.OnUpdate = (name, value) => updates[name] = value is StringValue s ? s.Value : value.ToObject()?.ToString() ?? "";
        await action();
        return updates;
    }

    static Task Step(Runtime runtime, string formula) => runtime.EvalAsync(null, formula, true, null);

    // UI à l'écoute dès le démarrage
    static async Task<Runtime> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime")) { OnUpdate = (_, _) => { } };
        await runtime.StartAsync();
        return runtime;
    }

    // Au démarrage, tout l'écran ; ensuite, seulement ce qui change
    [Fact]
    public async Task ScreenThenChanges()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var start = await Updates(runtime, () => runtime.StartAsync());
        Assert.Equal("Tâches (2) — Ana — 1", start["lblTitre.Text"]);
        Assert.Equal("Nouvelle", start["txtNom.Text"]);
        Assert.Equal("Accueil", start["App.ActiveScreen"]);

        Assert.Equal(new Dictionary<string, string> { ["txtNom.Text"] = "Alpha" },
            await Updates(runtime, () => Step(runtime, "SetProperty(txtNom.Text, \"Alpha\")")));
    }

    // Collect dans une collection lue par une formule nommée, elle-même lue par un libellé ; Reset d'une saisie
    [Fact]
    public async Task WriteReachesDependents()
    {
        var runtime = await Started();
        await Step(runtime, "SetProperty(txtNom.Text, \"Alpha\")");
        Assert.Equal(new Dictionary<string, string> { ["lblTitre.Text"] = "Tâches (3) — Ana — 1", ["txtNom.Text"] = "Nouvelle" },
            await Updates(runtime, () => Step(runtime, "Select(btnAjouter)")));
    }

    // Valeurs d'une propriété de contrôle de galerie, ligne par ligne (clé : propriété, puis identité des lignes)
    static string[] InRows(Dictionary<string, string> updates, string property) =>
        [.. updates.Where(u => u.Key.StartsWith(property + "#", StringComparison.Ordinal)).Select(u => u.Value)];

    // Nouvel écran : tout est envoyé, contrôles de galerie ligne par ligne ; puis la sélection d'une ligne
    [Fact]
    public async Task GalleryRows()
    {
        var runtime = await Started();
        var screen = await Updates(runtime, () => Step(runtime, "Navigate(Liste)"));
        Assert.Equal("Liste", screen["App.ActiveScreen"]);
        Assert.Equal(["Écrire *", "Relire"], InRows(screen, "lblNom.Text"));
        Assert.Equal(["P1 : 2", "P2 : 1"], InRows(screen, "lblCompte.Text"));
        Assert.Equal(["a", "b", "c"], InRows(screen, "txtSous.Text"));

        var selected = await Updates(runtime, () => Step(runtime, "Select(galTaches, 2)"));
        Assert.Equal(["Écrire", "Relire *"], InRows(selected, "lblNom.Text"));
        Assert.Equal("Relire", selected["txtCarteNom.Text"]);
    }

    // Une ligne garde son nom quand sa position change : une suppression avant elle ne renvoie pas ses valeurs
    [Fact]
    public async Task GalleryRowKeepsItsName()
    {
        var runtime = await Started();
        await Step(runtime, "Navigate(Galeries)");
        var removed = await Updates(runtime, () => Step(runtime, "Remove(colItems, First(colItems))"));
        Assert.Empty(InRows(removed, "lblItem.Text"));
    }

    // Coût en évaluations de formules : un écran affiché la première fois, puis revisité (valeurs en cache), une saisie (seulement
    // ce qui en dépend)
    [Fact]
    public async Task ActionCostIsLocal()
    {
        var runtime = await Started();
        async Task<int> Cost(string formula)
        {
            var before = runtime.Evaluations;
            await Step(runtime, formula);
            return runtime.Evaluations - before;
        }
        var first = await Cost("Navigate(Liste)");
        await Cost("Navigate(Accueil)");
        var again = await Cost("Navigate(Liste)");
        var input = await Cost("SetProperty(txtSous.Text, \"z\")");
        Assert.True(first < 300 && again < first / 10 && input <= 2, $"écran : {first}, revisité : {again}, saisie : {input}");
    }
}
