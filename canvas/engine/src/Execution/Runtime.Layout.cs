// Layout de l'app (Model/AppLayout, lu du .msapr) : dimensions de l'app, taille rapportée par l'hôte en Réactif.
// L'écran suit l'app par ses formules par défaut (catalogue, relevées des exports Studio) : Max(App.Width, App.MinScreenWidth)
// et Max(App.Height, App.MinScreenHeight) pour ses dimensions, Screen.Size d'après App.SizeBreakpoints, Orientation d'après
// Width et Height. App.Size reste sans valeur : absente des règles publiées des exports, et non documentée (ROADMAP, « À combler »).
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
        (ElementKind.App, "Width") => AppSize.Width,
        (ElementKind.App, "Height") => AppSize.Height,
        _ => null,
    };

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
