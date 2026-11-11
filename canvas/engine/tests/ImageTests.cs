// Mesures du contrôle Image (Execution/Runtime.Images, ImageInfo) : dimensions d'origine lues dans l'en-tête du fichier,
// EXIFOrientation, taille affichée et offsets d'après ImagePosition et la boîte de contenu. Fixture : banniere, PNG 8×4,
// boîte 100×60 (non proportionnelle). Sémantique ImagePosition documentée ; offsets et interaction EXIF à relever (ROADMAP).
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Testing;

namespace PpCanvas.Tests;

public class ImageTests
{
    static async Task<Dictionary<string, FormulaValue>> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch =>
        {
            foreach (var (key, value) in batch.Props) props[key] = value;
        };
        await runtime.StartAsync();
        return props;
    }

    static double Num(Dictionary<string, FormulaValue> props, string key) => Assert.IsType<NumberValue>(props[key]).Value;

    [Fact]
    public async Task OriginalDimensions()
    {
        var props = await Started();
        // CalculateOriginalDimensions vrai : dimensions du fichier (banniere 8×4)
        Assert.Equal(8, Num(props, "imgFit.OriginalWidth"));
        Assert.Equal(4, Num(props, "imgFit.OriginalHeight"));
        Assert.Equal(1, Num(props, "imgFit.EXIFOrientation"));
        // Défaut faux : OriginalWidth/Height non activées → blank
        Assert.IsType<BlankValue>(props["imgFill.OriginalWidth"]);
        Assert.IsType<BlankValue>(props["imgFill.OriginalHeight"]);
    }

    [Fact]
    public async Task LayoutByPosition()
    {
        var props = await Started();
        // Fit (contain) : échelle min(100/8, 60/4)=12.5 → 100×50, centré verticalement
        Assert.Equal(100, Num(props, "imgFit.DisplayedWidth"));
        Assert.Equal(50, Num(props, "imgFit.DisplayedHeight"));
        Assert.Equal(0, Num(props, "imgFit.OffsetX"));
        Assert.Equal(5, Num(props, "imgFit.OffsetY"));
        // Fill (cover) : échelle max=15 → 120×60, recadré horizontalement
        Assert.Equal(120, Num(props, "imgFill.DisplayedWidth"));
        Assert.Equal(60, Num(props, "imgFill.DisplayedHeight"));
        Assert.Equal(-10, Num(props, "imgFill.OffsetX"));
        Assert.Equal(0, Num(props, "imgFill.OffsetY"));
        // Stretch : remplit la boîte, sans offset
        Assert.Equal(100, Num(props, "imgStretch.DisplayedWidth"));
        Assert.Equal(60, Num(props, "imgStretch.DisplayedHeight"));
        Assert.Equal(0, Num(props, "imgStretch.OffsetX"));
        Assert.Equal(0, Num(props, "imgStretch.OffsetY"));
        // Center : taille d'origine, centrée
        Assert.Equal(8, Num(props, "imgCenter.DisplayedWidth"));
        Assert.Equal(4, Num(props, "imgCenter.DisplayedHeight"));
        Assert.Equal(46, Num(props, "imgCenter.OffsetX"));
        Assert.Equal(28, Num(props, "imgCenter.OffsetY"));
    }

    // Data URI : les octets sont décodés sans média de l'app ; PNG 2×1 en base64
    [Fact]
    public async Task DataUri()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartAsync();
        const string png2X1 = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAADUlEQVR4nGM4YWMDRAAJ3wKBms6QkAAAAABJRU5ErkJggg==";
        await runtime.EvalAsync(null, $"SetProperty(imgFit.Image, \"{png2X1}\")", true, null);
        Assert.Equal(2, Num(props, "imgFit.OriginalWidth"));
        Assert.Equal(1, Num(props, "imgFit.OriginalHeight"));
    }

    // Réactivité : changer la largeur recale la taille affichée et l'offset
    [Fact]
    public async Task WidthChange()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartAsync();
        await runtime.EvalAsync(null, "SetProperty(imgFit.Width, 200)", true, null);
        // Fit : échelle min(200/8, 60/4)=15 → 120×60, centré horizontalement
        Assert.Equal(120, Num(props, "imgFit.DisplayedWidth"));
        Assert.Equal(60, Num(props, "imgFit.DisplayedHeight"));
        Assert.Equal(40, Num(props, "imgFit.OffsetX"));
        Assert.Equal(0, Num(props, "imgFit.OffsetY"));
    }

    // Décodeur d'en-tête : dimensions et orientation EXIF par format (JPEG 10×4 orientation 6, GIF, BMP)
    const string JpegOr6 = "/9j/4AAQSkZJRgABAQAAAQABAAD/4QAiRXhpZgAATU0AKgAAAAgAAQESAAMAAAABAAYAAAAAAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAAEAAoDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDFooor7E+RP//Z";
    const string Gif = "R0lGODdhCgAEAIEAAB54yAAAAAAAAAAAACwAAAAACgAEAAAIDQABCBxIsKDBgwgJBgQAOw==";
    const string Bmp = "Qk22AAAAAAAAADYAAAAoAAAACgAAAAQAAAABABgAAAAAAIAAAADEDgAAxA4AAAAAAAAAAAAAyHgeyHgeyHgeyHgeyHgeyHgeyHgeyHgeyHgeyHgeAADIeB7IeB7IeB7IeB7IeB7IeB7IeB7IeB7IeB7IeB4AAMh4Hsh4Hsh4Hsh4Hsh4Hsh4Hsh4Hsh4Hsh4Hsh4HgAAyHgeyHgeyHgeyHgeyHgeyHgeyHgeyHgeyHgeyHgeAAA=";

    [Fact]
    public void DecodeFormats()
    {
        var jpeg = ImageInfo.Decode(Convert.FromBase64String(JpegOr6));
        Assert.Equal(new ImageInfo(10, 4, 6), jpeg);
        Assert.True(jpeg!.Value.QuarterTurn);
        Assert.Equal(new ImageInfo(10, 4, 1), ImageInfo.Decode(Convert.FromBase64String(Gif)));
        Assert.Equal(new ImageInfo(10, 4, 1), ImageInfo.Decode(Convert.FromBase64String(Bmp)));
        Assert.Null(ImageInfo.Decode(null));
        Assert.Null(ImageInfo.Decode([1, 2, 3]));
    }

    // EXIF orientation 6 (quart de tour) : ApplyEXIFOrientation (défaut true) échange largeur et hauteur d'origine
    [Fact]
    public async Task ExifQuarterTurn()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartAsync();
        await runtime.EvalAsync(null, $"SetProperty(imgFit.Image, \"data:image/jpeg;base64,{JpegOr6}\")", true, null);
        Assert.Equal(6, Num(props, "imgFit.EXIFOrientation"));
        Assert.Equal(4, Num(props, "imgFit.OriginalWidth"));
        Assert.Equal(10, Num(props, "imgFit.OriginalHeight"));
    }

    // Colonne image d'une table : record {Full, Value} résolu depuis les données de test (Photo, PNG 2×1 en data URI)
    [Fact]
    public async Task ImageColumnInRecord()
    {
        var app = Fixtures.Load("Donnees");
        var data = TestData.Load(Fixtures.Dir("Donnees"), app.Data);
        var runtime = new Runtime(app, null, RunContext.Empty with { Data = data });
        var value = await runtime.EvalAsync(null, "First('Projets pp').Photo.Value", false, null);
        var text = Assert.IsType<StringValue>(value);
        Assert.StartsWith("data:image/png;base64,", text.Value);
        Assert.Equal(new ImageInfo(2, 1, 1), ImageInfo.Decode(Convert.FromBase64String(text.Value.Split(',')[1])));
        // Full porte la même image (le retrieve ne donne que la miniature)
        var full = await runtime.EvalAsync(null, "First('Projets pp').Photo.Full", false, null);
        Assert.Equal(text.Value, Assert.IsType<StringValue>(full).Value);
    }
}
