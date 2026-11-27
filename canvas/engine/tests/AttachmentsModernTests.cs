// Pièces jointes modernes (écran Documents de la fixture Runtime), à vide
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class AttachmentsModernTests
{
    // Sans fichier : aucune pièce, compte 0, pas de téléversement
    [Fact]
    public async Task EmptyOutputs()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Documents");
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Equal(0.0, await Eval("CountRows(attModerne.Attachments)"));
        Assert.Equal(0.0, await Eval("attModerne.AttachmentsCount"));
        Assert.Equal(false, await Eval("attModerne.IsUploading"));
        Assert.Equal("Aucune pièce jointe", await Eval("attModerne.NoAttachmentsText"));
    }
}
