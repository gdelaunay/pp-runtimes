// Pièces jointes modernes (écran Documents de la fixture Runtime) : sorties à vide, pièces d'Items, fichiers déposés,
// maximum atteint (LastError relevé), événements
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class AttachmentsModernTests
{
    static async Task<(Runtime, Func<string, Task<object?>>)> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Documents");
        return (runtime, async formula => (await runtime.EvalAsync(null, formula, false, null)).ToObject());
    }

    // Sans fichier : aucune pièce, compte 0, pas de téléversement
    [Fact]
    public async Task EmptyOutputs()
    {
        var (_, Eval) = await Started();
        Assert.Equal(0.0, await Eval("CountRows(attModerne.Attachments)"));
        Assert.Equal(0.0, await Eval("attModerne.AttachmentsCount"));
        Assert.Equal(false, await Eval("attModerne.IsUploading"));
        Assert.Equal("Aucune pièce jointe", await Eval("attModerne.NoAttachmentsText"));
    }

    // Pièces d'Items : elles s'affichent (le front ne lit pas leur nom, relevé « Fichier inconnu ») et comptent
    [Fact]
    public async Task ItemsPieces()
    {
        var (runtime, Eval) = await Started();
        await runtime.EvalAsync(null, """SetProperty(attModerne.Items, Table({Name:"saved.txt", Value:"appres://blobmanager/aa/1"}))""", true, null);
        Assert.Equal(1.0, await Eval("CountRows(attModerne.Attachments)"));
        Assert.Equal(1.0, await Eval("attModerne.AttachmentsCount"));
        Assert.Equal("saved.txt", await Eval("First(attModerne.Attachments).Name"));
    }

    // Fichiers déposés : `Name` reste vide (relevé : JSON de la ligne {"Value":"appres://blobmanager/…"}), le compte suit,
    // OnAddFile puis OnRemoveFile
    [Fact]
    public async Task AddedAndRemoved()
    {
        var (runtime, Eval) = await Started();
        await runtime.EvalAsync(null, """SetProperty(attModerne.Items, Table({Name:"saved.txt", Value:"appres://blobmanager/aa/1"}))""", true, null);
        Assert.Null(await runtime.FilesAsync("attModerne",
            [("saved.txt", "appres://blobmanager/aa/1"), ("a.txt", "appres://blobmanager/bb/1"), ("b.png", "appres://blobmanager/bb/2")]));
        Assert.Equal(3.0, await Eval("CountRows(attModerne.Attachments)"));
        Assert.Equal(3.0, await Eval("attModerne.AttachmentsCount"));
        Assert.Equal(1.0, await Eval("attAdd"));
        Assert.Equal("", await Eval("""First(Filter(attModerne.Attachments, Value = "appres://blobmanager/bb/1")).Name"""));
        // Retrait d'un fichier déposé
        Assert.Null(await runtime.FilesAsync("attModerne",
            [("saved.txt", "appres://blobmanager/aa/1"), ("a.txt", "appres://blobmanager/bb/1")]));
        Assert.Equal(2.0, await Eval("CountRows(attModerne.Attachments)"));
        Assert.Equal(1.0, await Eval("attRemove"));
    }

    // Maximum atteint : les fichiers en trop sont refusés, LastError porte le message, le nom du premier refusé et Kind 11,
    // puis OnError ; la liste ne bouge pas (relevé : count=2, error=1)
    [Fact]
    public async Task MaxAttachments()
    {
        var (runtime, Eval) = await Started();
        await runtime.EvalAsync(null, "SetProperty(attModerne.MaxAttachments, 2)", true, null);
        await runtime.EvalAsync(null, """SetProperty(attModerne.Items, Table({Name:"saved.txt", Value:"appres://blobmanager/aa/1"}))""", true, null);
        Assert.Null(await runtime.FilesAsync("attModerne",
            [("saved.txt", "appres://blobmanager/aa/1"), ("a.txt", "appres://blobmanager/bb/1"), ("x.txt", "appres://blobmanager/bb/2")]));
        Assert.Equal(2.0, await Eval("CountRows(attModerne.Attachments)"));
        Assert.Equal(1.0, await Eval("attError"));
        Assert.Equal("Le nombre maximal de pièces jointes a été atteint.", await Eval("attModerne.LastError.Message"));
        Assert.Equal("x.txt", await Eval("attModerne.LastError.Source"));
        Assert.Equal(11.0, await Eval("attModerne.LastError.Kind"));
    }

    // Clic sur une pièce : OnSelect, rien ne s'ouvre (relevé)
    [Fact]
    public async Task SelectPiece()
    {
        var (runtime, Eval) = await Started();
        Assert.Null(await runtime.SelectAsync("attModerne"));
        Assert.Equal(1.0, await Eval("attSelect"));
    }
}
