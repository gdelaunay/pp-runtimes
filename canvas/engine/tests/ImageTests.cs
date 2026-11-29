// Mesures du contrôle Image (Execution/Runtime.Images, ImageInfo) : dimensions d'origine lues dans l'en-tête du fichier,
// EXIFOrientation, taille affichée et offsets d'après ImagePosition et la boîte Width × Height. Fixture : banniere, PNG 8×4,
// boîte 100×60 (non proportionnelle) ; les valeurs relevées au player (PNG 300×100 dans 200×200) dans Studio*.
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Model;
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
        await runtime.StartOnAsync("Formes");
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
        await runtime.StartOnAsync("Formes");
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
        await runtime.StartOnAsync("Formes");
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
        // WebP : dimensions lues, orientation 0 (relevé au player : gif=1 bmp=1 webp=0)
        Assert.Equal(new ImageInfo(1, 1, 0), ImageInfo.Decode(Webp(1, 1)));
        Assert.Null(ImageInfo.Decode(null));
        Assert.Null(ImageInfo.Decode([1, 2, 3]));
    }

    // ─── Relevés du player : image 300×100 dans un contrôle 200×200 (relevé Studio, 4.1) ───

    // En-têtes synthétiques : le décodeur ne lit que l'en-tête (PNG : IHDR ; JPEG : SOF, sans APP1)
    static string Png(int w, int h)
    {
        byte[] b = [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
            (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h];
        return "data:image/png;base64," + Convert.ToBase64String(b);
    }

    static byte[] Bytes(string dataUri) => Convert.FromBase64String(dataUri.Split(',')[1]);

    // En-tête VP8X : RIFF, taille, « WEBP », « VP8X », taille du bloc, drapeaux, largeur et hauteur moins 1 (24 bits)
    static byte[] Webp(int w, int h)
    {
        byte[] b = [(byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P',
            (byte)'V', (byte)'P', (byte)'8', (byte)'X', 10, 0, 0, 0, 0, 0, 0, 0,
            (byte)(w - 1), (byte)((w - 1) >> 8), (byte)((w - 1) >> 16), (byte)(h - 1), (byte)((h - 1) >> 8), (byte)((h - 1) >> 16)];
        return b;
    }

    static string JpegWithoutExif(int w, int h)
    {
        byte[] b = [0xFF, 0xD8, 0xFF, 0xC0, 0, 17, 8, (byte)(h >> 8), (byte)h, (byte)(w >> 8), (byte)w, 3,
            1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1, 0xFF, 0xD9];
        return "data:image/jpeg;base64," + Convert.ToBase64String(b);
    }

    // imgFit sur l'image donnée, boîte 200×200 ; renvoie les mesures (DW, DH, OX, OY, OW, OH, EXIF)
    static async Task<double[]> Measure(string image, string settings = "")
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartOnAsync("Formes");
        await runtime.EvalAsync(null, $"SetProperty(imgFit.Image, \"{image}\"); SetProperty(imgFit.Width, 200); SetProperty(imgFit.Height, 200)" + settings, true, null);
        return [.. new[] { "DisplayedWidth", "DisplayedHeight", "OffsetX", "OffsetY", "OriginalWidth", "OriginalHeight", "EXIFOrientation" }
            .Select(p => Num(props, "imgFit." + p))];
    }

    // URL externe : téléchargée par l'hôte (RunContext.Download), une fois ; injoignable ou sans hôte : mesures à 0, EXIFOrientation à 1 (relevé au player)
    [Fact]
    public async Task ExternalUrl()
    {
        const string Url = "https://exemple.test/image.png", Missing = "https://exemple.test/absente.png";
        var downloads = new List<string>();
        var context = RunContext.Empty with
        {
            Download = uri =>
            {
                downloads.Add(uri.ToString());
                return Task.FromResult(uri.ToString() == Url ? Bytes(Png(300, 100)) : null);
            },
        };
        foreach (var (ctx, image, width) in new[] { (context, Url, (double?)300), (context, Missing, null), (RunContext.Empty, Url, null) })
        {
            var runtime = new Runtime(Fixtures.Load("Runtime"), null, ctx);
            var props = new Dictionary<string, FormulaValue>();
            runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
            await runtime.StartOnAsync("Formes");
            await runtime.EvalAsync(null, $"SetProperty(imgFit.Image, \"{image}\"); SetProperty(imgFit.Width, 200); SetProperty(imgFit.Height, 200)", true, null);
            if (width is { } w)
            {
                Assert.Equal(w, Num(props, "imgFit.OriginalWidth"));
                Assert.Equal(Third, Num(props, "imgFit.DisplayedHeight"), 9);
            }
            else
            {
                Assert.Equal(0d, Num(props, "imgFit.OriginalWidth"));
                Assert.Equal(0d, Num(props, "imgFit.DisplayedHeight"));
                Assert.Equal(1d, Num(props, "imgFit.EXIFOrientation"));
            }
        }
        Assert.Equal([Url, Missing], downloads.Where(d => d.StartsWith("https://exemple.test/")));
    }

    const double Third = 200d / 3; // 66,66666667 au player : pas d'arrondi

    [Theory]
    [InlineData("Fit", 200, Third, 0, Third)]
    [InlineData("Fill", 600, 200, -200, 0)]
    [InlineData("Stretch", 200, 200, 0, 0)]
    [InlineData("Center", 300, 100, -50, 50)]
    [InlineData("Tile", 300, 100, 0, 0)]
    public async Task StudioPositions(string position, double dw, double dh, double ox, double oy)
    {
        var m = await Measure(Png(300, 100), $"; SetProperty(imgFit.ImagePosition, ImagePosition.{position})");
        Same([dw, dh, ox, oy, 300, 100, 1], m);
    }

    // Padding et bordure n'entrent pas dans les mesures : la boîte est Width × Height
    [Fact]
    public async Task StudioPaddingAndBorderIgnored()
    {
        const string pad = "; SetProperty(imgFit.PaddingLeft, 10); SetProperty(imgFit.PaddingRight, 30); SetProperty(imgFit.PaddingTop, 5);" +
            " SetProperty(imgFit.PaddingBottom, 15); SetProperty(imgFit.BorderThickness, 4)";
        Same([200, Third, 0, Third, 300, 100, 1], await Measure(Png(300, 100), pad));
        Same([600, 200, -200, 0, 300, 100, 1], await Measure(Png(300, 100), pad + "; SetProperty(imgFit.ImagePosition, ImagePosition.Fill)"));
    }

    // CalculateOriginalDimensions faux : toutes les mesures à 0 (pas blank), EXIFOrientation inchangée
    [Fact]
    public async Task StudioNoCalculation() =>
        Same([0, 0, 0, 0, 0, 0, 1], await Measure(Png(300, 100), "; SetProperty(imgFit.CalculateOriginalDimensions, false)"));

    // JPEG sans segment EXIF : EXIFOrientation 0 (1 pour un PNG)
    [Fact]
    public async Task StudioJpegWithoutExif() =>
        Same([200, Third, 0, Third, 300, 100, 0], await Measure(JpegWithoutExif(300, 100)));

    // EXIF 6 (JpegOr6 : 10×4 brut, 4×10 orienté) : Original* toujours orientées ; Displayed*/Offset* sur l'orientation
    // inverse du rendu (brute si appliquée, orientée sinon) ; ApplyEXIFOrientation faux → EXIFOrientation 1
    [Fact]
    public async Task StudioExifQuarterTurn()
    {
        const string jpeg = "data:image/jpeg;base64," + JpegOr6;
        Same([200, 80, 0, 60, 4, 10, 6], await Measure(jpeg));
        Same([80, 200, 60, 0, 4, 10, 1], await Measure(jpeg, "; SetProperty(imgFit.ApplyEXIFOrientation, false)"));
    }

    static void Same(double[] expected, double[] actual) => Assert.Equal(expected, actual, (x, y) => Math.Abs(x - y) < 1e-9);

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
    // Colonne image gardée par la source (Dataverse en direct : SourceImage) : Value et Full en URL distinctes, données par
    // l'hôte ; les mesures du contrôle téléchargent le format réel par le store
    [Fact]
    public async Task SourceImageColumn()
    {
        var app = Fixtures.Load("Donnees");
        var data = TestData.Load(Fixtures.Dir("Donnees"), app.Data);
        var store = new ImageStore(Bytes(Png(2, 1)), Bytes(Png(8, 4)));
        var context = RunContext.Empty with
        {
            Data = data,
            Store = s => s.Name == "Projets pp" ? store.Over(s, data[s.Name]) : null,
            ImageUrl = link => $"http://hote/{link.Source}/{link.Key}/{link.Column}/{(link.Full ? "full" : "thumb")}/{link.Version}",
        };
        var runtime = new Runtime(app, null, context);
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (key, value) in batch.Props) props[key] = value; };
        await runtime.StartAsync();

        var value = Assert.IsType<StringValue>(await runtime.EvalAsync(null, "First('Projets pp').Photo.Value", false, null)).Value;
        var full = Assert.IsType<StringValue>(await runtime.EvalAsync(null, "First('Projets pp').Photo.Full", false, null)).Value;
        Assert.Matches("^http://hote/Projets pp/[0-9a-f-]{36}/pptst_photo/thumb/7$", value);
        Assert.Equal(value.Replace("/thumb/", "/full/"), full);
        Assert.Equal(full, Assert.IsType<StringValue>(props["imgPhoto.Image"]).Value);
        // La colonne seule (Image: =First('Projets pp').Photo) : la miniature
        Assert.Equal(value, Assert.IsType<StringValue>(props["imgMiniature.Image"]).Value);
        Assert.Equal(8, Num(props, "imgPhoto.OriginalWidth"));
        Assert.Equal(4, Num(props, "imgPhoto.OriginalHeight"));
        // Une requête par image (miniature, format réel), gardée ensuite
        Assert.Equal([false, true], store.Requests.Order());
    }

    // Store en mémoire dont la colonne Photo est gardée par la source, comme Dataverse : SourceImage dans les lignes, octets
    // servis par ImageAsync (miniature, format réel)
    sealed class ImageStore(byte[] thumbnail, byte[] full)
    {
        public List<bool> Requests { get; } = [];
        byte[] Thumbnail { get; } = thumbnail;
        byte[] Full { get; } = full;

        public ITableStore Over(DataSource source, IEnumerable<IReadOnlyDictionary<string, object>> rows) => new Store(this, new MemoryStore(source,
            rows.Select(r => (IReadOnlyDictionary<string, object>)r.ToDictionary(c => c.Key, c => c.Key == "pptst_photo" ? new SourceImage("7") : c.Value))));

        sealed class Store(ImageStore images, MemoryStore inner) : ITableStore
        {
            public IReadOnlyList<IReadOnlyDictionary<string, object>> Read(int limit) => inner.Read(limit);
            public Task<Page> QueryAsync(TableQuery query, int size, string? next = null) => inner.QueryAsync(query, size, next);
            public Task<double> AggregateAsync(TableQuery query, Aggregate aggregate, string? column) => inner.AggregateAsync(query, aggregate, column);
            public Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values) => inner.InsertAsync(values);
            public Task UpdateAsync(object key, IReadOnlyDictionary<string, object?> changes) => inner.UpdateAsync(key, changes);
            public Task<bool> DeleteAsync(object key) => inner.DeleteAsync(key);
            public IReadOnlyCollection<object> RelatedKeys(string navigation, object key, int limit) => inner.RelatedKeys(navigation, key, limit);
            public Task RelateAsync(string navigation, object key, object relatedKey) => inner.RelateAsync(navigation, key, relatedKey);
            public Task UnrelateAsync(string navigation, object key, object relatedKey) => inner.UnrelateAsync(navigation, key, relatedKey);
            public IReadOnlyList<SourceAttachment> Attachments(object key) => inner.Attachments(key);
            public Task AttachAsync(object key, string name, string contentType, byte[] content) => inner.AttachAsync(key, name, contentType, content);
            public Task DetachAsync(object key, string id) => inner.DetachAsync(key, id);

            public Task<byte[]?> ImageAsync(object key, string column, bool full)
            {
                images.Requests.Add(full);
                return Task.FromResult<byte[]?>(full ? images.Full : images.Thumbnail);
            }
        }
    }
}
