// Graphiques classiques (BarChart, LineChart, PieChart) : le front dessine Items (colonnes « __Labels », « __SeriesN »,
// AppLoader.ChartItems) et rapporte le clic d'un élément (ChartAsync). Comportement du player (Charts.js, relevé) :
// - histogramme : Selected est la ligne cliquée, avec Value (valeur de la série), Color (couleur de la série) et Label ;
//   SelectedItems, les lignes de la série avec Value ;
// - courbe : SelectedItems, les lignes de la série cliquée avec Value ; un clic hors des courbes la vide ;
// - secteur : Selected est la ligne, avec Value, Color (couleur du secteur) et Label ; un clic hors du disque la vide.
// OnSelect suit un changement de sélection seulement. Les colonnes « __ » n'apparaissent pas dans les sorties.
using Rgb = System.Drawing.Color;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    static bool IsChart(Element e) => e.Control is "BarChart" or "LineChart" or "PieChart";

    // Élément et série cliqués de chaque graphique ; absent : rien de sélectionné
    readonly Dictionary<string, (int Item, int Series)> _charts = new(StringComparer.Ordinal);

    // Palette du player sans ItemColorSet (Charts.js)
    static readonly Rgb[] ChartPalette =
    [
        Rgb.FromArgb(1, 176, 241), Rgb.FromArgb(146, 208, 81), Rgb.FromArgb(112, 48, 160), Rgb.FromArgb(253, 193, 0),
        Rgb.FromArgb(176, 0, 0), Rgb.FromArgb(0, 210, 210), Rgb.FromArgb(119, 119, 119), Rgb.FromArgb(255, 131, 6),
        Rgb.FromArgb(2, 33, 97), Rgb.FromArgb(0, 175, 82),
    ];

    // Clic d'un élément (item, series) ; item négatif : clic hors des données
    public Task<string?> ChartAsync(string target, int item, int series) => ActAsync(target, false, async (e, _) =>
    {
        if (!IsChart(e)) return Error(T($"{target} : pas un graphique"), null);
        var rows = Rows(await ItemsAsync(e));
        if (item < 0)
        {
            if (e.Control == "BarChart" || !_charts.Remove(e.Name)) return FormulaValue.New(true);
            await SetChartOutputAsync(e, e.Control == "PieChart" ? "Selected" : "SelectedItems", null);
            return FormulaValue.New(true);
        }
        if (item >= rows.Count) return Error(T($"{target} : élément {item} introuvable"), null);
        var previous = _charts.TryGetValue(e.Name, out var p) ? p : (Item: -1, Series: -1);
        var same = e.Control == "LineChart" ? previous.Series == series : previous == (item, series);
        if (same) return FormulaValue.New(true);
        _charts[e.Name] = (item, series);
        var column = e.Control == "PieChart" ? "__Series" : $"__Series{series + 1}";
        var colors = ChartColors(await FormulaCellAsync(e, "ItemColorSet", rowScope: false) as TableValue);
        if (e.Control != "LineChart")
        {
            var color = colors[(e.Control == "PieChart" ? item : series) % colors.Length];
            var label = Field(rows[item], "__Labels") is { } l and not BlankValue ? l
                : FormulaValue.New(e.Control == "PieChart" ? $"Item({item + 1})" : $"[{item + 1}]");
            var selected = ChartRow(rows[item], column);
            selected["Color"] = FormulaValue.New(color);
            selected["Label"] = label;
            await SetChartOutputAsync(e, "Selected", [selected]);
        }
        if (e.Control != "PieChart") await SetChartOutputAsync(e, "SelectedItems", [.. rows.Select(r => ChartRow(r, column))]);
        return await RunAsync(e, "OnSelect");
    });

    // Ligne d'une sortie : les colonnes de la source, et Value (valeur de la série)
    static Dictionary<string, FormulaValue> ChartRow(RecordValue row, string column)
    {
        var fields = row.Fields.Where(f => !f.Name.StartsWith("__", StringComparison.Ordinal)).ToDictionary(f => f.Name, f => f.Value);
        fields["Value"] = Field(row, column) ?? FormulaValue.NewBlank(FormulaType.Number);
        return fields;
    }

    static FormulaValue? Field(RecordValue row, string name) => row.Fields.FirstOrDefault(f => f.Name == name)?.Value;

    // Sortie posée comme une saisie (Selected : la première ligne ; SelectedItems : toutes) ; null : vide
    async Task SetChartOutputAsync(Element e, string property, List<Dictionary<string, FormulaValue>>? rows)
    {
        if (PropertyType(e, property) is not { } type) return;
        var key = await KeyAsync(e, property);
        RecordValue Make(Dictionary<string, FormulaValue> fields, RecordType record) =>
            Conform(FormulaValue.NewRecordFromFields(fields.Select(f => new NamedValue(f.Key, f.Value))), record);
        _overrides[key] = type switch
        {
            TableType table => FormulaValue.NewTable(table.ToRecord(), (rows ?? []).Select(r => Make(r, table.ToRecord()))),
            RecordType record when rows is [var first, ..] => Make(first, record),
            _ => FormulaValue.NewBlank(type),
        };
        InputChanged(key);
    }

    // Couleurs d'ItemColorSet comme le player : aucune, la palette par défaut ; une seule, cinq éclaircies et cinq assombries
    // (ColorFade par pas de 15 %) ; sinon telles quelles
    static Rgb[] ChartColors(TableValue? set)
    {
        var colors = Rows(set).Select(r => r.Fields.FirstOrDefault()?.Value).OfType<ColorValue>().Select(c => c.Value).ToArray();
        return colors.Length switch
        {
            0 => ChartPalette,
            1 => [.. Enumerable.Range(0, 5).Select(i => Fade(colors[0], .15 * i)), .. Enumerable.Range(1, 5).Select(i => Fade(colors[0], -.15 * i))],
            _ => colors,
        };
    }

    // ColorFade : vers le blanc (positif) ou le noir (négatif)
    static Rgb Fade(Rgb c, double f)
    {
        int Channel(int v) => (int)Math.Round(f >= 0 ? v + (255 - v) * f : v * (1 + f));
        return Rgb.FromArgb(c.A, Channel(c.R), Channel(c.G), Channel(c.B));
    }
}
