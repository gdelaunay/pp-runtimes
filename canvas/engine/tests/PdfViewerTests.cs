// Visionneuse PDF (écran Documents de la fixture Runtime)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class PdfViewerTests
{
    // Document par défaut (SamplePdf : ressource « Uri » du .msapr) : le fichier de remplacement de l'hôte, blank s'il n'en a
    // pas ; une URL reste telle quelle
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SamplePdfFromHost(bool known)
    {
        var context = RunContext.Empty with
        {
            MediaUrl = name => $"http://hote/media/{name}",
            SampleUrl = path => known ? $"http://hote{path}" : null,
        };
        var runtime = new Runtime(Fixtures.Load("Runtime"), context: context);
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartOnAsync("Documents");
        if (known) Assert.Equal("http://hote/ctrllib/pdfViewer/data/SamplePdf.pdf", Assert.IsType<StringValue>(props["pdfDoc.Document"]).Value);
        else Assert.IsType<BlankValue>(props["pdfDoc.Document"]);
        await runtime.EvalAsync(null, "Set(varPdf, 2)", true, null);
        Assert.Equal("https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf", Assert.IsType<StringValue>(props["pdfDoc.Document"]).Value);
    }

    // Sorties : PageCount rapporté par le navigateur (0 avant), CurrentPage 0 et CurrentFindText vide (relevé)
    [Fact]
    public async Task PageCount()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Documents");
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Equal(0.0, await Eval("pdfDoc.PageCount"));
        Assert.Null(await runtime.PdfAsync("pdfDoc", 3));
        Assert.Equal(3.0, await Eval("pdfDoc.PageCount"));
        Assert.Equal(0.0, await Eval("pdfDoc.CurrentPage"));
        Assert.Equal("", await Eval("pdfDoc.CurrentFindText"));
        Assert.Equal("3 pages, page 0", await Eval("lblPdfPages.Text"));
    }
}
