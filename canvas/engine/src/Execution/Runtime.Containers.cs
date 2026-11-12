// Conteneurs à disposition automatique (AutoLayout : flexbox) ou en grille (GridLayout : CSS grid) : X, Y, Width et Height d'un
// enfant valent la position calculée, relative au conteneur, padding compris (relevé : RELEVES-STUDIO « GroupContainer »).
// Le calcul part des valeurs déclarées des enfants (formule ou défaut), gardées dans leur propre cellule.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    readonly record struct Box(double X, double Y, double Width, double Height);

    // Conteneur qui place l'enfant (auto ou grille) ; null pour un conteneur manuel ou un autre parent
    Element? LayoutContainer(Element e) =>
        e.Parent != null && _elements.TryGetValue(e.Parent, out var p) && p.Control == "GroupContainer" && (IsAuto(p) || IsGrid(p)) ? p : null;

    static bool IsAuto(Element c) => c.Variant == "AutoLayout";
    static bool IsGrid(Element c) => c.Variant == "GridLayout";

    // Position calculée d'un enfant visible ; null s'il est masqué (hors du calcul, il garde ses valeurs déclarées)
    async Task<FormulaValue?> LaidOutAsync(Element e, string property)
    {
        if (property is not ("X" or "Y" or "Width" or "Height") || LayoutContainer(e) is not { } c) return null;
        var boxes = IsGrid(c) ? await GridAsync(c) : await FlexAsync(c);
        if (!boxes.TryGetValue(e.Name, out var b)) return null;
        return FormulaValue.New(Math.Round(property switch { "X" => b.X, "Y" => b.Y, "Width" => b.Width, _ => b.Height }, MidpointRounding.AwayFromZero));
    }

    // Valeur déclarée d'une propriété, sans la disposition du conteneur (cellule à part : « ~ »)
    async Task<double> DeclaredAsync(Element e, string property)
    {
        var key = await KeyAsync(e, property);
        return await CellAsync(key + "~", FormulaType.Number, ScopedRows(e, property),
            () => ComputePropertyAsync(e, property, FormulaType.Number, key, laidOut: false)) is NumberValue n ? n.Value : 0;
    }

    async Task<double> NumAsync(Element e, string property) =>
        await PropertyAsync(e, property, FormulaType.Number) is NumberValue n ? n.Value : 0;

    async Task<string?> OptionAsync(Element e, string property) =>
        await FormulaCellAsync(e, property, rowScope: true) is OptionSetValue o ? o.Option : null;

    async Task<List<Element>> LaidChildrenAsync(Element c)
    {
        var children = new List<Element>();
        foreach (var child in _elements.Values.Where(x => x.Parent == c.Name))
            if (await PropertyAsync(child, "Visible", FormulaType.Boolean) is not BooleanValue { Value: false }) children.Add(child);
        return children;
    }

    // Flexbox : axe principal (LayoutDirection), lignes (LayoutWrap), parts de l'espace restant (FillPortions, au moins
    // LayoutMinWidth/Height), JustifyContent, AlignItems et AlignInContainer d'un enfant ; lignes repliées serrées en haut
    async Task<Dictionary<string, Box>> FlexAsync(Element c)
    {
        var horizontal = await OptionAsync(c, "LayoutDirection") != "Vertical";
        var (mainName, crossName) = horizontal ? ("Width", "Height") : ("Height", "Width");
        double padL = await NumAsync(c, "PaddingLeft"), padT = await NumAsync(c, "PaddingTop");
        var innerW = await NumAsync(c, "Width") - padL - await NumAsync(c, "PaddingRight");
        var innerH = await NumAsync(c, "Height") - padT - await NumAsync(c, "PaddingBottom");
        var (mainSize, crossSize) = horizontal ? (innerW, innerH) : (innerH, innerW);
        var gap = await NumAsync(c, "LayoutGap");
        var wrap = await PropertyAsync(c, "LayoutWrap", FormulaType.Boolean) is BooleanValue { Value: true };
        var justify = await OptionAsync(c, "LayoutJustifyContent");
        var alignItems = await OptionAsync(c, "LayoutAlignItems");

        var items = new List<(Element E, double Main, double Cross, double Grow, double Min, double Max, string? Align)>();
        foreach (var child in await LaidChildrenAsync(c))
        {
            var grow = await NumAsync(child, "FillPortions");
            var max = await NumAsync(child, "LayoutMax" + mainName);
            var align = await OptionAsync(child, "AlignInContainer");
            items.Add((child, await DeclaredAsync(child, mainName), await DeclaredAsync(child, crossName), grow,
                grow > 0 ? await NumAsync(child, "LayoutMin" + mainName) : 0, max > 0 ? max : double.PositiveInfinity,
                align is null or "SetByContainer" ? alignItems : align));
        }

        // Lignes : taille hypothétique = déclarée, ou le minimum pour un enfant qui prend une part
        var lines = new List<List<int>> { new() };
        double used = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var size = items[i].Grow > 0 ? items[i].Min : items[i].Main;
            var line = lines[^1];
            if (wrap && line.Count > 0 && used + gap + size > mainSize) { lines.Add(line = []); used = 0; }
            used += (line.Count > 0 ? gap : 0) + size;
            line.Add(i);
        }

        var boxes = new Dictionary<string, Box>(StringComparer.Ordinal);
        double crossAt = 0;
        foreach (var line in lines)
        {
            // Parts : base 0, bornées par min/max, les bornées sont gelées et l'espace restant se repartage
            var sizes = line.ToDictionary(i => i, i => items[i].Grow > 0 ? 0d : items[i].Main);
            var free = mainSize - gap * Math.Max(0, line.Count - 1) - line.Where(i => items[i].Grow == 0).Sum(i => items[i].Main);
            var open = line.Where(i => items[i].Grow > 0).ToList();
            while (open.Count > 0)
            {
                var portions = open.Sum(i => items[i].Grow);
                var share = Math.Max(0, free);
                var frozen = open.Where(i => Math.Clamp(share * items[i].Grow / portions, items[i].Min, items[i].Max) != share * items[i].Grow / portions).ToList();
                if (frozen.Count == 0)
                {
                    foreach (var i in open) sizes[i] = share * items[i].Grow / portions;
                    break;
                }
                foreach (var i in frozen)
                {
                    sizes[i] = Math.Clamp(share * items[i].Grow / portions, items[i].Min, items[i].Max);
                    free -= sizes[i];
                    open.Remove(i);
                }
            }

            var total = line.Sum(i => sizes[i]) + gap * Math.Max(0, line.Count - 1);
            var rest = mainSize - total;
            var (start, between) = justify switch
            {
                "Center" => (rest / 2, 0d),
                "End" => (rest, 0d),
                "SpaceBetween" when line.Count > 1 && rest > 0 => (0d, rest / (line.Count - 1)),
                _ => (0d, 0d),
            };
            // Une ligne seule occupe toute la hauteur transversale ; repliées, chacune prend son plus grand enfant
            var lineCross = lines.Count == 1 ? crossSize : line.Max(i => items[i].Cross);
            var at = start;
            foreach (var i in line)
            {
                var item = items[i];
                var cross = item.Align == "Stretch" ? lineCross : item.Cross;
                var offset = item.Align switch { "Center" => (lineCross - cross) / 2, "End" => lineCross - cross, _ => 0d };
                var (main, crossPos) = (at, crossAt + offset);
                boxes[item.E.Name] = horizontal
                    ? new(padL + main, padT + crossPos, sizes[i], cross)
                    : new(padL + crossPos, padT + main, cross, sizes[i]);
                at += sizes[i] + gap + between;
            }
            crossAt += lineCross + gap;
        }
        return boxes;
    }

    // Grille : colonnes et lignes égales (au moins LayoutGridColumnMinWidth / RowMinHeight), l'enfant remplit sa zone ;
    // placement explicite (Start, End exclusif), sinon automatique ligne par ligne (algorithme « sparse » de CSS grid)
    async Task<Dictionary<string, Box>> GridAsync(Element c)
    {
        var columns = Math.Max(1, (int)await NumAsync(c, "LayoutGridColumns"));
        var rows = Math.Max(1, (int)await NumAsync(c, "LayoutGridRows"));
        var gap = await NumAsync(c, "LayoutGap");
        double padL = await NumAsync(c, "PaddingLeft"), padT = await NumAsync(c, "PaddingTop");
        var cellW = Math.Max(await NumAsync(c, "LayoutGridColumnMinWidth"),
            (await NumAsync(c, "Width") - padL - await NumAsync(c, "PaddingRight") - gap * (columns - 1)) / columns);
        var cellH = Math.Max(await NumAsync(c, "LayoutGridRowMinHeight"),
            (await NumAsync(c, "Height") - padT - await NumAsync(c, "PaddingBottom") - gap * (rows - 1)) / rows);

        var taken = new HashSet<(int Row, int Column)>();
        bool Free(int row, int col, int rowSpan, int colSpan) =>
            col + colSpan <= columns && Enumerable.Range(row, rowSpan).All(r => Enumerable.Range(col, colSpan).All(k => !taken.Contains((r, k))));
        void Take(int row, int col, int rowSpan, int colSpan)
        {
            for (var r = row; r < row + rowSpan; r++)
                for (var k = col; k < col + colSpan; k++) taken.Add((r, k));
        }

        // Lignes et colonnes en base 0 ; null : automatique
        var items = new List<(Element E, int? Row, int RowSpan, int? Col, int ColSpan)>();
        foreach (var child in await LaidChildrenAsync(c))
        {
            var (row, rowSpan) = await TrackAsync(child, "LayoutGridRowStart", "LayoutGridRowEnd");
            var (col, colSpan) = await TrackAsync(child, "LayoutGridColumnStart", "LayoutGridColumnEnd");
            if (col is { } k) col = Math.Min(k, columns - 1);
            items.Add((child, row, rowSpan, col, Math.Min(colSpan, columns - (col ?? 0))));
        }

        var placed = new Dictionary<string, (int Row, int Col, int RowSpan, int ColSpan)>(StringComparer.Ordinal);
        // Ligne fixée d'abord (colonne explicite, ou première libre de la ligne), puis le reste dans l'ordre, au curseur
        foreach (var (e, row, rowSpan, col, colSpan) in items.Where(i => i.Row != null))
        {
            var k = col ?? Enumerable.Range(0, columns).FirstOrDefault(k => Free(row!.Value, k, rowSpan, colSpan));
            Take(row!.Value, k, rowSpan, colSpan);
            placed[e.Name] = (row.Value, k, rowSpan, colSpan);
        }
        var (curRow, curCol) = (0, 0);
        foreach (var (e, _, rowSpan, col, colSpan) in items.Where(i => i.Row == null))
        {
            if (col is { } fixedCol)
            {
                if (fixedCol < curCol) curRow++;
                while (!Free(curRow, fixedCol, rowSpan, colSpan)) curRow++;
                curCol = fixedCol;
            }
            else
                while (!Free(curRow, curCol, rowSpan, colSpan))
                    if (++curCol + colSpan > columns) (curRow, curCol) = (curRow + 1, 0);
            Take(curRow, curCol, rowSpan, colSpan);
            placed[e.Name] = (curRow, curCol, rowSpan, colSpan);
            curCol += colSpan;
        }

        return placed.ToDictionary(p => p.Key, p => new Box(
            padL + p.Value.Col * (cellW + gap), padT + p.Value.Row * (cellH + gap),
            p.Value.ColSpan * cellW + (p.Value.ColSpan - 1) * gap, p.Value.RowSpan * cellH + (p.Value.RowSpan - 1) * gap), StringComparer.Ordinal);
    }

    // Début (base 1 dans l'app, base 0 ici) et étendue d'une piste ; sans début, automatique sur une piste
    async Task<(int? Start, int Span)> TrackAsync(Element e, string start, string end)
    {
        var s = (int)await NumAsync(e, start);
        var f = (int)await NumAsync(e, end);
        return s >= 1 ? (s - 1, f > s ? f - s : 1) : (null, 1);
    }
}
