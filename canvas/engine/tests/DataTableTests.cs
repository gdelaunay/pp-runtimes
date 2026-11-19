// Table de données (relevés Studio et du player « DataTable et ModernDataGrid », écran Screen14) : colonnes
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

    // Colonnes d'une DataTable dans l'ordre d'affichage : Order croissant, −1 par défaut, égalités dans l'ordre du YAML
    [Fact]
    public void ColumnOrder()
    {
        var app = Fixtures.Load("Tables");
        Assert.Equal(["dtCt", "dtCd", "dtCe", "dtCn"], app.Elements.Where(e => e.Parent == "dtA").Select(e => e.Name));
    }

    // Date-heure en texte : format court de la locale, « 01/01/2026 08:30 » en fr-FR
    [Fact]
    public async Task DateTimeText()
    {
        var (_, props, _) = await Started();
        Assert.Equal("01/01/2026 08:30", props["dtCe.Text"]); // formule sans ThisItem : valeur commune à toutes les lignes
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
        // Colonne date-heure : le Text posé est ignoré, la cellule publie le champ en ISO (le front le met au format du player)
        Assert.Equal("2026-01-02T00:00:00", props[$"mdgCd.Text#{ids[1]}"]);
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
        // Tout décocher : SelectedItems devient une table vide (plus blank), Selected redevient blank
        Assert.Null(await runtime.PickAsync("mdg", []));
        Assert.Equal("table vide", await Eval(runtime, "If(IsBlank(mdg.SelectedItems), \"blank\", If(IsEmpty(mdg.SelectedItems), \"table vide\", \"plein\"))"));
        Assert.Equal("vide", await Eval(runtime, "If(IsBlank(mdg.Selected), \"vide\", \"plein\")"));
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

    // Recherche (Searchable) : sous-chaîne sans la casse sur toutes les colonnes ; une ligne cochée puis masquée reste sélectionnée
    [Fact]
    public async Task GridSearch()
    {
        var (runtime, _, rows) = await Started();
        var items = rows["mdg"].ToArray();
        Assert.Null(await runtime.PickAsync("mdg", [items[2]]));
        Assert.Null(await runtime.SearchAsync("mdg", "LIGNE 1"));
        Assert.Equal(11, rows["mdg"].Length); // lignes 1 et 10 à 19
        Assert.Equal("1", await Eval(runtime, "Text(CountRows(mdg.SelectedItems))"));
        Assert.Null(await runtime.SearchAsync("mdg", ""));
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

    // Curseur : OnChange au premier affichage de l'écran, une fois pour Default 0, deux pour Default 30 (relevé)
    [Fact]
    public async Task SliderOnChangeAtFirstDisplay()
    {
        var (runtime, _, _) = await Started();
        Assert.Equal("1", await Eval(runtime, "Text(gSl0)"));
        Assert.Equal("2", await Eval(runtime, "Text(gSl30)"));
    }

    // ComboBox : SearchText est la saisie de recherche, gardée
    [Fact]
    public async Task ComboSearchText()
    {
        var (runtime, props, _) = await Started();
        Assert.Equal("blank", await Eval(runtime, "If(IsBlank(cbA.SearchText), \"blank\", \"saisi\")"));
        Assert.Null(await runtime.InputAsync("cbA.SearchText", FormulaValue.New("be")));
        Assert.Equal("be", await Eval(runtime, "cbA.SearchText"));
        Assert.Equal("be", props["cbA.SearchText"]);
    }

    // ComboBox : DisplayFields et SearchFields publiés (le front en tire le texte des lignes et le filtre)
    [Fact]
    public async Task ComboFieldsPublished()
    {
        var (_, props, _) = await Started();
        Assert.True(props.ContainsKey("cbA.DisplayFields"));
        Assert.True(props.ContainsKey("cbA.SearchFields"));
    }

    // Toggle désactivé : Default s'applique quand même (relevé)
    [Fact]
    public async Task ToggleDefaultAppliesWhenDisabled()
    {
        var (runtime, _, _) = await Started();
        Assert.Equal("true", await Eval(runtime, "Text(tgDis.Value)"));
    }

    // Second clic sur le timer pendant le décompte : arrêt et retour à 0, sans OnTimerStart ; troisième clic : redémarrage
    [Fact]
    public async Task TimerSecondClickStopsAndResets()
    {
        var runtime = new Runtime(Fixtures.Load("Tables")) { Clock = () => 0 };
        await runtime.StartAsync();
        Assert.Null(await runtime.SelectAsync("tmrA"));
        Assert.Equal("1", await Eval(runtime, "Text(gStart)"));
        Assert.Null(await runtime.SelectAsync("tmrA"));
        Assert.Equal("1", await Eval(runtime, "Text(gStart)"));
        Assert.Equal("0", await Eval(runtime, "Text(tmrA.Value)"));
        Assert.Null(runtime.NextTimerWake);
        Assert.Null(await runtime.SelectAsync("tmrA"));
        Assert.Equal("2", await Eval(runtime, "Text(gStart)"));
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

    // DateTimeZone.UTC (relevé à UTC+1 : Date(2025,3,15) s'affiche 14 mars) : SelectedDate est le jour UTC de DefaultDate ; une
    // date saisie reste ce jour
    [Fact]
    public async Task DatePickerUtc()
    {
        var (runtime, _, _) = await Started();
        var shown = new DateTime(2025, 3, 15).ToUniversalTime().ToString("yyyy-MM-dd");
        Assert.Equal(shown, await Eval(runtime, "Text(dpUtc.SelectedDate, \"yyyy-mm-dd\")"));
        Assert.Null(await runtime.InputAsync("dpUtc.SelectedDate", FormulaValue.New("2025-03-20")));
        Assert.Equal("2025-03-20", await Eval(runtime, "Text(dpUtc.SelectedDate, \"yyyy-mm-dd\")"));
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
