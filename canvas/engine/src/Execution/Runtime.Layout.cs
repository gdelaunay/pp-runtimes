// Layout de l'app (Model/AppLayout, lu du .msapr) : dimensions de l'app et de l'écran, taille rapportée par l'hôte en Réactif,
// taille et orientation de l'écran. Règles de la doc Microsoft (controls/control-screen.md, create-responsive-layout.md) :
// Screen.Orientation à Horizontal quand Width > Height ; Screen.Size = 1 + le nombre de seuils d'App.SizeBreakpoints atteints
// par Width (ScreenSize 1 à 4, puis 5, 6… au-delà). Seuils par défaut selon le type d'app : [600, 900, 1200] pour une app pour
// tablette ou web, doublés pour une app téléphone (coordonnées deux fois plus grandes).
// Ce que la doc ne donne pas reste sans valeur (ROADMAP, « À combler ») : App.Size, App.MinScreenWidth/Height, le rang d'une
// largeur exactement à un seuil, et les seuils d'un DocumentAppType autre que les deux valeurs vues dans les exports.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    readonly AppLayout _layout;
    // Taille rapportée par l'hôte (ResizeAsync), seulement en Réactif
    (double Width, double Height)? _host;

    // L'app tient sa largeur de conception en Fixe, la taille de l'hôte en Réactif (à défaut de rapport, la conception)
    (double Width, double Height) AppSize => _layout.Responsive && _host is { } host ? host : (_layout.Width, _layout.Height);

    double? LayoutValue(Element e, string property) => (e.Kind, property) switch
    {
        (ElementKind.App, "DesignWidth") => _layout.Width,
        (ElementKind.App, "DesignHeight") => _layout.Height,
        (ElementKind.App, "Width") or (ElementKind.Screen, "Width") => AppSize.Width,
        (ElementKind.App, "Height") or (ElementKind.Screen, "Height") => AppSize.Height,
        _ => null,
    };

    // Taille et orientation de l'écran, d'après ses dimensions. Calculées dans la cellule de la propriété : elles suivent donc la
    // formule de Screen.Width que l'app pose, et les lectures de la formule d'App.SizeBreakpoints
    async Task<FormulaValue?> ScreenMeasureAsync(Element e, string property, FormulaType type)
    {
        if (e.Kind != ElementKind.Screen || property is not ("Size" or "Orientation") || e.Formulas.ContainsKey(property)) return null;
        if (await PropertyAsync(e, "Width", FormulaType.Number) is not NumberValue width) return FormulaValue.NewBlank(type);
        if (property == "Orientation")
            return await PropertyAsync(e, "Height", FormulaType.Number) is NumberValue height
                ? OptionValue(width.Value > height.Value ? "Horizontal" : "Vertical", type)
                : FormulaValue.NewBlank(type);
        return await BreakpointsAsync() is { } thresholds
            ? FormulaValue.New(1d + thresholds.Count(threshold => width.Value >= threshold))
            : FormulaValue.NewBlank(type);
    }

    // Seuils de largeur (App.SizeBreakpoints) : la table que pose l'app — une colonne de nombres, sinon rien de documenté — à
    // défaut ceux du type d'app
    async Task<IReadOnlyList<double>?> BreakpointsAsync()
    {
        if (_appElement != null && Formula(_appElement, "SizeBreakpoints") is { } text
            && await EvalAsync(_appElement, text, false, null) is TableValue thresholds)
        {
            var values = Rows(thresholds).Select(Single).OfType<NumberValue>().Select(n => n.Value).ToList();
            if (values.Count > 0) return values;
        }
        return _layout.AppType switch
        {
            "DesktopOrTablet" => [600, 900, 1200],
            "Phone" => [1200, 1800, 2400],
            _ => null,
        };
    }

    // Valeur de la colonne unique d'une ligne de la table des seuils
    static FormulaValue? Single(RecordValue row) => row.Fields.ToList() is [{ Value: var value }] ? value : null;

    // Taille de la sous-fenêtre de l'hôte : en Réactif, elle alimente App.Width/Height, dont Screen.Width/Height dérivent ;
    // en Fixe rien ne change, l'hôte met le canvas de conception à l'échelle
    public async Task ResizeAsync(double width, double height)
    {
        if (!_layout.Responsive) return;
        _host = (Math.Max(0, width), Math.Max(0, height));
        Invalidate("layout");
        await SettleAsync();
    }
}
