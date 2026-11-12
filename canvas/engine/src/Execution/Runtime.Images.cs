// Mesures du contrôle Image : OriginalWidth/Height, EXIFOrientation, DisplayedWidth/Height et OffsetX/OffsetY d'après
// ImagePosition et la boîte Width × Height. Les dimensions viennent de l'en-tête du fichier (ImageInfo) : média de l'app
// (octets connus), data URI ; une URL externe n'est pas téléchargée (mesures blank).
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

    // null si ce n'est pas une mesure du contrôle Image. Relevé au player (image 300×100, contrôle 200×200) :
    // - CalculateOriginalDimensions faux (le défaut) : toutes les mesures valent 0, sauf EXIFOrientation ;
    // - OriginalWidth/Height sont toujours orientées (quart de tour EXIF appliqué), quelle que soit ApplyEXIFOrientation ;
    // - ApplyEXIFOrientation faux ramène EXIFOrientation à 1 ;
    // - Displayed*/Offset* se calculent sur l'orientation inverse de celle rendue : dimensions brutes du fichier si
    //   l'orientation est appliquée, orientées sinon. Bizarrerie du player, reproduite telle quelle.
    async Task<FormulaValue?> ImagePropertyAsync(Element e, string property, FormulaType type)
    {
        if (e.Control != "Image" || !ImageMeasures.Contains(property)) return null;
        if (ImageInfo.Decode(ImageBytes(await PropertyAsync(e, "Image", Types.Image))) is not { } img) return FormulaValue.NewBlank(type);

        var applyExif = await ImageBoolAsync(e, "ApplyEXIFOrientation", true);
        if (property == "EXIFOrientation") return FormulaValue.New(applyExif ? (double)img.Exif : 1);
        if (!await ImageBoolAsync(e, "CalculateOriginalDimensions", false)) return FormulaValue.New(0d);

        var (ow, oh) = img.QuarterTurn ? (img.Height, img.Width) : (img.Width, img.Height);
        if (property is "OriginalWidth" or "OriginalHeight") return FormulaValue.New((double)(property == "OriginalWidth" ? ow : oh));

        var (lw, lh) = applyExif ? (img.Width, img.Height) : (ow, oh);
        // Boîte : Width × Height brut, Padding et bordure n'entrent pas dans les mesures (le rendu, lui, insère l'image dans le padding)
        var position = await ImageTextAsync(e, "ImagePosition", "Fit");
        var (dw, dh, ox, oy) = ImageLayout(position, lw, lh, await ImageNumAsync(e, "Width"), await ImageNumAsync(e, "Height"));
        return FormulaValue.New(property switch
        {
            "DisplayedWidth" => dw,
            "DisplayedHeight" => dh,
            "OffsetX" => ox,
            _ => oy,
        });
    }

    // Boîte (w, h), dimensions de l'image (ow, oh) → taille affichée et offset du coin haut-gauche, sans arrondi, négatif
    // quand l'image déborde. Fit : proportionnel, entier dans la boîte (contain) ; Fill : proportionnel, remplit et recadre
    // (cover) ; Stretch : disproportionné ; Center : sans échelle, centrée ; Tile : sans échelle, depuis le coin.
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
