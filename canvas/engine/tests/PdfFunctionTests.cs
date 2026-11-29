// Fonction PDF (expérimentale, écran Detail de la fixture Runtime) : référence de blob, stable par contrôle (relevé)
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class PdfFunctionTests
{
    [Fact]
    public async Task PdfReturnsABlobReference()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Detail");
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Equal("pdf=", await Eval("lblPdfFn.Text"));
        Assert.Null(await runtime.SelectAsync("btnPdf"));
        var reference = (string)(await Eval("vPdf"))!;
        Assert.Matches(@"^appres://blobmanager/[0-9a-f]{32}/\d+$", reference);
        // La même référence à chaque appel sur le même contrôle
        Assert.Null(await runtime.SelectAsync("btnPdf"));
        Assert.Equal(reference, await Eval("vPdf"));
        Assert.Equal("pdf=" + reference[..40], await Eval("lblPdfFn.Text"));
    }
}
