// Formules que Studio refuse : erreur de typage, la formule ne s'exécute pas
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class TypingTests
{
    [Theory]
    [InlineData("GroupBy(SousTaches, Absente, G)", "Absente")]
    [InlineData("GroupBy(SousTaches, Projet, Projet)", "Projet")]
    [InlineData("GroupBy(SousTaches, Projet, \"G\")", "identificateur")]
    [InlineData("Ungroup(SousTaches, Projet)", "Table")]
    [InlineData("Validate(SousTaches, Absente, 1)", "Absente")]
    [InlineData("Validate(SousTaches, \"Absente\", 1)", "Absente")]
    [InlineData("Validate(SousTaches, First(SousTaches), {Absente: 1})", "Absente")]
    [InlineData("Validate(SousTaches, 1, {Titre: \"x\"})", "argument")]
    [InlineData("Validate(SousTaches, First(SousTaches), \"x\")", "argument")]
    [InlineData("etqA.Absente", "Absente")] // instance d'un composant de bibliothèque : typée comme un composant local
    public async Task Rejected(string formula, string message)
    {
        var value = await new Runtime(Fixtures.Load("Runtime")).EvalAsync(null, formula, true, null);
        var error = Assert.IsType<ErrorValue>(value);
        Assert.Contains("formule invalide", Runtime.Errors(error));
        Assert.Contains(message, Runtime.Errors(error));
    }
}
