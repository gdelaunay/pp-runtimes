// Mesures du contrôle Image : OriginalWidth/Height (activées par CalculateOriginalDimensions), EXIFOrientation, et
// DisplayedWidth/Height, OffsetX/OffsetY d'après ImagePosition et la boîte de contenu (Width/Height moins Padding et bordure).
// Les dimensions viennent de l'en-tête du fichier (ImageInfo) : média de l'app (octets connus), data URI ; une URL externe
// n'est pas téléchargée (mesures blank). Sémantique ImagePosition documentée (Fill/ Fit/ Stretch/ Tile/ Center) ; le détail
// des offsets et l'interaction EXIF restent à relever au player (ROADMAP).
using Microsoft.PowerFx.Types;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    static readonly HashSet<string> ImageMeasures = new(StringComparer.Ordinal)
    {
        "OriginalWidth", "OriginalHeight", "DisplayedWidth", "DisplayedHeight", "OffsetX", "OffsetY", "EXIFOrientation",
    };

    // null si ce n'est pas une mesure du contrôle Image
    async Task<FormulaValue?> ImagePropertyAsync(Element e, string property, FormulaType type)
    {
        if (e.Control != "Image" || !ImageMeasures.Contains(property)) return null;
        var info = ImageInfo.Decode(ImageBytes(await PropertyAsync(e, "Image", Types.Image)));

        if (property == "EXIFOrientation")
            return info is { } exif ? FormulaValue.New((double)exif.Exif) : FormulaValue.NewBlank(type);
        if (info is not { } img) return FormulaValue.NewBlank(type);

        // Orientation EXIF appliquée (ApplyEXIFOrientation, défaut true) : un quart de tour échange largeur et hauteur
        var applyExif = await ImageBoolAsync(e, "ApplyEXIFOrientation", true);
        var (ow, oh) = applyExif && img.QuarterTurn ? (img.Height, img.Width) : (img.Width, img.Height);

        if (property is "OriginalWidth" or "OriginalHeight")
        {
            if (!await ImageBoolAsync(e, "CalculateOriginalDimensions", false)) return FormulaValue.NewBlank(type);
            return FormulaValue.New((double)(property == "OriginalWidth" ? ow : oh));
        }

        var position = await ImageTextAsync(e, "ImagePosition", "Fit");
        var border = await ImageNumAsync(e, "BorderThickness");
        var w = await ImageNumAsync(e, "Width") - await ImageNumAsync(e, "PaddingLeft") - await ImageNumAsync(e, "PaddingRight") - 2 * border;
        var h = await ImageNumAsync(e, "Height") - await ImageNumAsync(e, "PaddingTop") - await ImageNumAsync(e, "PaddingBottom") - 2 * border;
        var (dw, dh, ox, oy) = ImageLayout(position, ow, oh, w, h);
        return FormulaValue.New(property switch
        {
            "DisplayedWidth" => dw,
            "DisplayedHeight" => dh,
            "OffsetX" => ox,
            _ => oy,
        });
    }

    // Boîte de contenu (w, h), dimensions d'origine (ow, oh) → taille affichée et offset du coin haut-gauche de l'image.
    // Fit : proportionnel, entier dans la boîte (contain) ; Fill : proportionnel, remplit et recadre (cover) ; Stretch :
    // disproportionné ; Center et Tile : sans échelle, centrée / répétée depuis le coin.
    static (double Width, double Height, double X, double Y) ImageLayout(string position, double ow, double oh, double w, double h)
    {
        if (ow <= 0 || oh <= 0 || w <= 0 || h <= 0) return (0, 0, 0, 0);
        switch (position)
        {
            case "Stretch": return (w, h, 0, 0);
            case "Center": return (ow, oh, (w - ow) / 2, (h - oh) / 2);
            case "Tile": return (ow, oh, 0, 0);
            case "Fill":
            {
                var s = Math.Max(w / ow, h / oh);
                var (dw, dh) = (ow * s, oh * s);
                return (dw, dh, (w - dw) / 2, (h - dh) / 2);
            }
            default: // Fit
            {
                var s = Math.Min(w / ow, h / oh);
                var (dw, dh) = (ow * s, oh * s);
                return (dw, dh, (w - dw) / 2, (h - dh) / 2);
            }
        }
    }

    // Octets de l'image : un média de l'app par son nom ou l'URL que l'hôte lui donne, une data URI ; sinon null (URL externe)
    byte[]? ImageBytes(FormulaValue value)
    {
        if (value is not StringValue { Value: { } text }) return null;
        if (_media.TryGetValue(text, out var media)) return media.Content;
        if (_context.MediaUrl is { } url)
            foreach (var m in _media.Values)
                if (m.Content != null && url(m.Name) == text) return m.Content;
        if (text.StartsWith("data:", StringComparison.Ordinal))
        {
            var comma = text.IndexOf(',');
            if (comma > 0 && text[..comma].EndsWith(";base64", StringComparison.Ordinal))
                try { return Convert.FromBase64String(text[(comma + 1)..]); } catch (FormatException) { }
        }
        return null;
    }

    async Task<double> ImageNumAsync(Element e, string property) =>
        await PropertyAsync(e, property, FormulaType.Number) is NumberValue n ? n.Value : 0;

    async Task<bool> ImageBoolAsync(Element e, string property, bool fallback) =>
        await PropertyAsync(e, property, FormulaType.Boolean) is BooleanValue b ? b.Value : fallback;

    async Task<string> ImageTextAsync(Element e, string property, string fallback) =>
        await PropertyAsync(e, property, FormulaType.String) is StringValue s && s.Value.Length > 0 ? s.Value : fallback;
}
