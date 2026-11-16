// Layout de l'app (Model/AppLayout, lu du .msapr) : dimensions de l'app, taille rapportée par l'hôte en Réactif.
// L'écran suit l'app par ses formules par défaut (catalogue, relevées des exports Studio) : Max(App.Width, App.MinScreenWidth)
// et Max(App.Height, App.MinScreenHeight) pour ses dimensions, Screen.Size d'après App.SizeBreakpoints, Orientation d'après
// Width et Height. Pas d'App.Size : elle n'existe pas dans Power Apps (relevé : erreur de formule).
// Hauteur automatique (AutoHeight) : le moteur ne mesure pas le texte, l'hôte rapporte la hauteur rendue (MeasureAsync).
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

    // Hauteurs rendues des contrôles à hauteur automatique, par clé de cellule de Height (une par ligne de galerie)
    readonly Dictionary<string, double> _heights = new(StringComparer.Ordinal);

    // L'app pose AutoHeight : Height peut venir du rendu, elle n'est donc ni constante ni commune aux lignes d'une galerie
    static bool AutoSized(Element e) => e.Formulas.ContainsKey("AutoHeight");

    // Height d'un contrôle dont AutoHeight est vrai : la hauteur rendue rapportée par l'hôte ; null sans rapport (la valeur
    // déclarée vaut alors). Texte vide : la hauteur déclarée (relevé : ErrorMessage vide garde 10, la carte mesure 99)
    async Task<FormulaValue?> MeasuredHeightAsync(Element e, string property, string key)
    {
        if (property != "Height" || !AutoSized(e)) return null;
        if (await PropertyAsync(e, "AutoHeight", FormulaType.Boolean) is not BooleanValue { Value: true }) return null;
        if (await PropertyAsync(e, "Text", FormulaType.String) is BlankValue or StringValue { Value: "" }) return null;
        Track("h:" + key);
        return _heights.TryGetValue(key, out var height) ? FormulaValue.New(height) : null;
    }

    // Hauteurs rendues, par cible de contrôle (lblTexte, lblTexte#@3) ; arrondies à l'entier comme au player (relevé : 2 lignes
    // de 20,8 px + 10 de padding → 52)
    public async Task<string?> MeasureAsync(IReadOnlyDictionary<string, double> heights)
    {
        var errors = new List<string>();
        foreach (var (target, height) in heights)
        {
            if (Target(target, withProperty: false) is not { } t || !AutoSized(t.Element))
            {
                errors.Add(T($"{target} : pas de hauteur automatique"));
                continue;
            }
            var rounded = Math.Round(Math.Max(0, height), MidpointRounding.AwayFromZero);
            var found = await InRowsAsync(t.Rows, t.Instances, async () =>
            {
                var key = await KeyAsync(t.Element, "Height");
                if (_heights.TryGetValue(key, out var known) && known == rounded) return;
                _heights[key] = rounded;
                Invalidate("h:" + key);
            });
            if (!found) errors.Add(T($"{target} : ligne introuvable"));
        }
        await SettleAsync();
        return errors.Count > 0 ? string.Join(" ; ", errors) : null;
    }
}
