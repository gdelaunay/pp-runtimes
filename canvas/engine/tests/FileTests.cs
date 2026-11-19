// Dépôt de fichiers (relevé « Releves interface ») : AddMedia (Media, FileName, OnChange) et Attachments (table Name/Value,
// OnAddFile, OnRemoveFile) par FilesAsync ; un fichier déposé s'affiche par l'URL que l'hôte lui donne (RunContext.Blob)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class FileTests
{
    [Fact]
    public async Task AddMedia()
    {
        var blobs = new Blobs();
        var (runtime, props) = await Started(blobs);
        Assert.Equal("||", props["lblPhoto.Text"]);
        Assert.Equal("", props["imgPhoto.Image"]);

        var first = blobs.Add("logo.png", "image/png", [1, 2, 3])!;
        Assert.Matches("^appres://blobmanager/[0-9a-f]{32}/1$", first);
        Assert.Null(await runtime.FilesAsync("amPhoto", [("logo.png", first)]));
        Assert.Equal($"logo.png|{first}|1", props["lblPhoto.Text"]);
        Assert.Equal("http://hote/blob/1", props["imgPhoto.Image"]);

        // Une autre image : même identifiant, numéro suivant (relevé /1 puis /2)
        var second = blobs.Add("photo.jpg", "image/jpeg", [4])!;
        Assert.Equal(first[..^1] + "2", second);
        Assert.Null(await runtime.FilesAsync("amPhoto", [("photo.jpg", second)]));
        Assert.Equal($"photo.jpg|{second}|2", props["lblPhoto.Text"]);
        Assert.Empty(runtime.Inconsistencies);
    }

    [Fact]
    public async Task Attachments()
    {
        var blobs = new Blobs();
        var (runtime, props) = await Started(blobs);
        Assert.Equal("nb=0 noms= tailles= + -", props["lblPieces.Text"]);

        var uri = blobs.Add("ASSA.jpg", "image/jpeg", [1])!;
        Assert.Null(await runtime.FilesAsync("attPieces", [("ASSA.jpg", uri)]));
        Assert.Equal("nb=1 noms=ASSA.jpg tailles=55 +1 -", props["lblPieces.Text"]);

        Assert.Null(await runtime.FilesAsync("attPieces", []));
        Assert.Equal("nb=0 noms= tailles= +1 -1", props["lblPieces.Text"]);
        Assert.NotNull(await runtime.FilesAsync("lblPieces", []));
        Assert.Empty(runtime.Inconsistencies);
    }

    // Items : les pièces de la ligne (ici au format SharePoint) en {Name, Value}, puis les ajouts
    [Fact]
    public async Task AttachmentsFromItems()
    {
        var (runtime, props) = await Started(new Blobs());
        Assert.True(props.ContainsKey("attLigne.Attachments")); // publiée : le front l'affiche
        Assert.Equal("a.pdf|https://x/a.pdf", (await runtime.EvalAsync(null, "First(attLigne.Attachments).Name & \"|\" & First(attLigne.Attachments).Value", false, null) as StringValue)?.Value);
        Assert.Null(await runtime.FilesAsync("attLigne", [("a.pdf", "https://x/a.pdf"), ("b.txt", "appres://blobmanager/" + new string('b', 32) + "/1")]));
        Assert.Equal(2.0, (await runtime.EvalAsync(null, "CountRows(attLigne.Attachments)", false, null) as NumberValue)?.Value);
        // La pièce enregistrée retirée puis remise : OnUndoRemoveFile (« Undo remove » au player), pas OnAddFile
        Assert.Null(await runtime.FilesAsync("attLigne", []));
        Assert.Null(await runtime.FilesAsync("attLigne", [("a.pdf", "https://x/a.pdf")]));
        Assert.Equal(1.0, (await runtime.EvalAsync(null, "varAnnulations", false, null) as NumberValue)?.Value);
    }

    // Colonne {Attachments} d'une table (en mémoire) : un fichier déposé joint à la création, relu {DisplayName, Id, Value}, puis
    // retiré quand il manque à la table écrite
    [Fact]
    public async Task SourceAttachments()
    {
        var blobs = new Blobs();
        var dropped = blobs.Add("a.txt", "text/plain", "bonjour"u8.ToArray())!;
        var context = RunContext.Empty with { Blob = uri => blobs.Number(uri) is { } n ? ($"http://hote/blob/{n}", blobs.Find(n)!.Name, blobs.Find(n)!.ContentType, blobs.Find(n)!.Content) : null };
        var runtime = new Runtime(Fixtures.Load("Donnees"), context: context);
        async Task<FormulaValue> Eval(string formula) => await runtime.EvalAsync(null, formula, true, null);
        Assert.IsNotType<ErrorValue>(await Eval($$"""Collect('Projets pp', {Nom: "x", Attachments: Table({Name: "a.txt", Value: "{{dropped}}"})})"""));
        var first = await Eval("""First(First('Projets pp').Attachments).DisplayName & "|" & StartsWith(First(First('Projets pp').Attachments).Value, "appres://datasources/Projets%20pp/table/pptst_ppprojet/rows/")""");
        Assert.Equal("a.txt|true", (first as StringValue)?.Value);
        Assert.IsNotType<ErrorValue>(await Eval("Patch('Projets pp', First('Projets pp'), {Attachments: Filter(First('Projets pp').Attachments, false)})"));
        Assert.Equal(true, (await Eval("IsEmpty(First('Projets pp').Attachments)") as BooleanValue)?.Value);
    }

    // Plafond par app : le dépôt qui le dépasserait est refusé, sans rien consommer
    [Fact]
    public void BlobsCapped()
    {
        var blobs = new Blobs();
        Assert.NotNull(blobs.Add("a.bin", "application/octet-stream", new byte[Blobs.MaxTotalBytes - 1]));
        Assert.Null(blobs.Add("b.bin", "application/octet-stream", new byte[2]));
        Assert.NotNull(blobs.Add("c.bin", "application/octet-stream", new byte[1]));
    }

    [Fact]
    public async Task HeaderLogo()
    {
        var blobs = new Blobs();
        var (runtime, props) = await Started(blobs);
        Assert.Equal("", props["hdrApp.Logo"]);
        Assert.Null(await runtime.FilesAsync("amPhoto", [("logo.png", blobs.Add("logo.png", "image/png", [1])!)]));
        Assert.Equal("http://hote/blob/1", props["hdrApp.Logo"]);
        // Le Header n'a pas d'OnSelect : son clic est celui du logo
        Assert.Null(await runtime.SelectAsync("hdrApp"));
        Assert.Null(await runtime.SelectAsync("hdrApp"));
        Assert.Equal("2", Assert.IsType<StringValue>(await runtime.EvalAsync(null, "Text(varLogo)", false, null)).Value);
        Assert.Empty(runtime.Inconsistencies);
    }

    // Toolbar (relevé) : une ligne par bouton d'Items ; chaque clic choisit sa ligne et joue OnSelect, même ligne répétée
    [Fact]
    public async Task ToolbarItems()
    {
        var runtime = new Runtime(Fixtures.Load("Fichiers"));
        var rows = new Dictionary<string, string[]>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Rows) rows[k] = v; };
        await runtime.StartAsync();
        Assert.Equal(4, rows["tbOutils"].Length);
        Assert.Null(await runtime.PickAsync("tbOutils", [rows["tbOutils"][1]]));
        Assert.Null(await runtime.PickAsync("tbOutils", [rows["tbOutils"][1]]));
        Assert.Null(await runtime.PickAsync("tbOutils", [rows["tbOutils"][3]]));
        Assert.Equal("edit;edit;info;", Assert.IsType<StringValue>(await runtime.EvalAsync(null, "varOutils", false, null)).Value);
        Assert.Empty(runtime.Inconsistencies);
    }

    static async Task<(Runtime, Dictionary<string, string>)> Started(Blobs blobs)
    {
        var app = Fixtures.Load("Fichiers");
        var context = RunContext.Empty with
        {
            MediaUrl = name => $"http://hote/media/{name}",
            Blob = uri => blobs.Number(uri) is { } n ? ($"http://hote/blob/{n}", blobs.Find(n)!.Name, blobs.Find(n)!.ContentType, blobs.Find(n)!.Content) : null,
        };
        var runtime = new Runtime(app, context: context) { Verify = true };
        var props = new Dictionary<string, string>();
        runtime.OnUpdate = batch =>
        {
            foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? "";
        };
        await runtime.StartAsync();
        return (runtime, props);
    }
}
