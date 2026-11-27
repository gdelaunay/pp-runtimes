// Éditeur de texte enrichi (écran Detail de la fixture Runtime)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class RichTextEditorTests
{
    // HtmlText : Default avant toute saisie ; la saisie du front le remplace, OnChange à la sortie du champ
    [Fact]
    public async Task HtmlTextInputAndChange()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Detail");
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Equal("Entrez du <strong>texte enrichi</strong> ici.", await Eval("rteNote.HtmlText"));
        Assert.Null(await runtime.InputAsync("rteNote.HtmlText", FormulaValue.New("<p><strong>test</strong></p>")));
        Assert.Equal("<p><strong>test</strong></p>", await Eval("rteNote.HtmlText"));
        Assert.Null(await runtime.ChangeAsync("rteNote"));
        Assert.Equal("1 · <p><strong>test</strong></p>", await Eval("lblRte.Text"));
    }
}
