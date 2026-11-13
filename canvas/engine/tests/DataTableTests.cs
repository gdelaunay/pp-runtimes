// Table de données (relevé RELEVES-STUDIO et RELEVES-DOM « DataTable et ModernDataGrid », écran Screen14) : colonnes
// répétées par ligne comme le modèle d'une galerie, défauts relevés, première ligne sélectionnée puis ligne cliquée
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class DataTableTests
{
    // Défauts relevés (thème de l'app de test : celui par défaut) ; en-têtes de colonne sans ligne, cellules par ligne
    [Fact]
    public async Task Published()
    {
        var (_, props, rows) = await Started();
        Assert.Equal("13", props["dtA.HeadingSize"]);
        Assert.Equal("13", props["dtA.Size"]);
        Assert.Equal("N", props["dtCn.FieldDisplayName"]);
        Assert.Equal("198", props["dtCn.Width"]);
        var ids = rows["dtA"];
        Assert.Equal(30, ids.Length);
        Assert.Equal("1", props[$"dtCn.Text#{ids[0]}"]);
        Assert.Equal("Ligne 2", props[$"dtCt.Text#{ids[1]}"]);
        Assert.Equal("01/01/2026", props[$"dtCd.Text#{ids[0]}"]);
    }

    // Selected : la première ligne au chargement, puis la ligne cliquée
    [Fact]
    public async Task Selection()
    {
        var (runtime, _, rows) = await Started();
        Assert.Equal("1", await Eval(runtime, "Text(dtA.Selected.n)"));
        Assert.Null(await runtime.SelectAsync($"dtA#{rows["dtA"][2]}"));
        Assert.Equal("3", await Eval(runtime, "Text(dtA.Selected.n)"));
    }

    // Grille moderne : rien de coché ni sélectionné au chargement ; cases cochées dans l'ordre, Selected = la dernière, OnChange
    // à chaque changement (relevé)
    [Fact]
    public async Task GridChecks()
    {
        var (runtime, props, rows) = await Started();
        var ids = rows["mdg"];
        Assert.Equal("1", props[$"mdgCn.Value#{ids[0]}"]);
        Assert.Equal("Ligne 2", props[$"mdgCt.Text#{ids[1]}"]);
        Assert.Equal("vide", await Eval(runtime, "If(IsBlank(mdg.Selected), \"vide\", \"plein\")"));
        Assert.Equal("vide", await Eval(runtime, "If(IsBlank(mdg.SelectedItems), \"vide\", \"plein\")"));

        Assert.Null(await runtime.PickAsync("mdg", [ids[1]]));
        Assert.Null(await runtime.PickAsync("mdg", [ids[1], ids[3]]));
        Assert.Equal("2", await Eval(runtime, "Text(CountRows(mdg.SelectedItems))"));
        Assert.Equal("4", await Eval(runtime, "Text(mdg.Selected.n)"));
        Assert.Equal("2", await Eval(runtime, "Text(gChg)"));

        // Même sélection : pas d'OnChange
        Assert.Null(await runtime.PickAsync("mdg", [ids[1], ids[3]]));
        Assert.Equal("2", await Eval(runtime, "Text(gChg)"));
        // Décocher la dernière : la précédente redevient Selected
        Assert.Null(await runtime.PickAsync("mdg", [ids[1]]));
        Assert.Equal("2", await Eval(runtime, "Text(mdg.Selected.n)"));
        Assert.Equal("3", await Eval(runtime, "Text(gChg)"));
    }

    // Tri d'une colonne (FieldName) : les lignes changent d'ordre, leurs identités restent ; sans colonne, l'ordre de Items
    [Fact]
    public async Task GridSort()
    {
        var (runtime, _, rows) = await Started();
        var items = rows["mdg"].ToArray();
        Assert.Null(await runtime.SortAsync("mdg", "mdgCt", true));
        Assert.Equal(items[8], rows["mdg"][0]); // « Ligne 9 » : dernier du texte
        Assert.Null(await runtime.SortAsync("mdg", "mdgCn", false));
        Assert.Equal(items, rows["mdg"]);
        Assert.NotNull(await runtime.SortAsync("mdg", "inconnue", false));
        Assert.Null(await runtime.SortAsync("mdg", null, false));
        Assert.Equal(items, rows["mdg"]);
    }

    // ListBox (relevé Screen12) : choix multiple, un choix ajoute ; Selected = le dernier, SelectedItems dans l'ordre des choix ;
    // OnChange à chaque changement ; rien de sélectionné au chargement
    [Fact]
    public async Task ListBoxMultiple()
    {
        var (runtime, _, rows) = await Started();
        var ids = rows["lbxA"];
        Assert.Equal("0", await Eval(runtime, "Text(CountRows(lbxA.SelectedItems))"));
        Assert.Equal("vide", await Eval(runtime, "If(IsBlank(lbxA.Selected), \"vide\", \"plein\")"));
        Assert.Null(await runtime.PickAsync("lbxA", [ids[1]]));
        Assert.Null(await runtime.PickAsync("lbxA", [ids[1], ids[2]]));
        Assert.Equal("2", await Eval(runtime, "Text(CountRows(lbxA.SelectedItems))"));
        Assert.Equal("l3", await Eval(runtime, "lbxA.Selected.Value"));
        Assert.Equal("2", await Eval(runtime, "Text(gChg)"));
        Assert.Equal([ids[1], ids[2]], rows["sel:lbxA"]);
        // Même sélection : pas d'OnChange
        Assert.Null(await runtime.PickAsync("lbxA", [ids[1], ids[2]]));
        Assert.Equal("2", await Eval(runtime, "Text(gChg)"));
    }

    // Radio : un seul choix, Selected blank sans Default ; Rating : Value 3 par défaut, saisie puis OnChange
    [Fact]
    public async Task RadioAndRating()
    {
        var (runtime, props, rows) = await Started();
        Assert.Equal("vide", await Eval(runtime, "If(IsBlank(rdoA.Selected), \"vide\", \"plein\")"));
        Assert.Null(await runtime.PickAsync("rdoA", [rows["rdoA"][1]]));
        Assert.Equal("y", await Eval(runtime, "rdoA.Selected.Value"));
        Assert.Equal("1", await Eval(runtime, "Text(gChg)"));
        Assert.Equal("3", await Eval(runtime, "Text(rtgA.Value)"));
        Assert.Null(await runtime.InputAsync("rtgA.Value", FormulaValue.New(5.0)));
        Assert.Null(await runtime.ChangeAsync("rtgA"));
        Assert.Equal("5", await Eval(runtime, "Text(rtgA.Value)"));
        Assert.Equal("2", await Eval(runtime, "Text(gChg)"));
    }

    // Timer (relevé Screen12) : un clic le démarre (OnTimerStart), Value suit l'horloge de l'hôte à chaque réveil et le texte compte
    // les secondes ; à l'échéance, OnTimerEnd et arrêt (Value = Duration)
    [Fact]
    public async Task TimerClickStartsAndCounts()
    {
        double now = 0;
        var runtime = new Runtime(Fixtures.Load("Tables")) { Clock = () => now };
        var props = new Dictionary<string, string>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? ""; };
        await runtime.StartAsync();
        Assert.Equal("0", props["tmrA.Value"]);
        Assert.Equal("00:00:00", props["tmrA.Text"]);
        Assert.Null(await runtime.SelectAsync("tmrA"));
        Assert.Equal("1", await Eval(runtime, "Text(gStart)"));
        Assert.Equal(1000, runtime.NextTimerWake);
        now = 2300;
        await runtime.AdvanceTimersAsync();
        Assert.Equal("2300", props["tmrA.Value"]);
        Assert.Equal("00:00:02", props["tmrA.Text"]);
        Assert.Equal("0", await Eval(runtime, "Text(gEnd)"));
        now = 5100;
        await runtime.AdvanceTimersAsync();
        Assert.Equal("5000", props["tmrA.Value"]);
        Assert.Equal("1", await Eval(runtime, "Text(gEnd)"));
        Assert.Null(runtime.NextTimerWake);
    }

    // DatePicker (relevé Screen12) : SelectedDate vient de DefaultDate ; la date validée (OK) devient SelectedDate, puis OnChange
    [Fact]
    public async Task DatePickerCommit()
    {
        var (runtime, _, _) = await Started();
        Assert.Equal("2026-11-12", await Eval(runtime, "Text(dpA.SelectedDate, \"yyyy-mm-dd\")"));
        Assert.Null(await runtime.InputAsync("dpA.SelectedDate", FormulaValue.New("2026-11-20")));
        Assert.Null(await runtime.ChangeAsync("dpA"));
        Assert.Equal("2026-11-20", await Eval(runtime, "Text(dpA.SelectedDate, \"yyyy-mm-dd\")"));
        Assert.Equal("1", await Eval(runtime, "Text(gChg)"));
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
        var runtime = new Runtime(Fixtures.Load("Tables"));
        var props = new Dictionary<string, string>();
        var rows = new Dictionary<string, string[]>();
        runtime.OnUpdate = batch =>
        {
            foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? "";
            foreach (var (k, v) in batch.Rows) rows[k] = v;
            foreach (var (k, v) in batch.Selected) rows["sel:" + k] = v;
        };
        await runtime.StartAsync();
        return (runtime, props, rows);
    }
}
