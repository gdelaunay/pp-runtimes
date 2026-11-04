// Tables de l'app Donnees lues en direct (Data/Dataverse), dans l'environnement de PP_CANVAS_DATAVERSE (URL, session az ou
// utilisateur d'application) ; ignorés sans lui. L'environnement contient la solution des tables pptst_ et la ligne DATA-001.
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public sealed class DataverseFactAttribute : FactAttribute
{
    public static readonly string? Url = Environment.GetEnvironmentVariable("PP_CANVAS_DATAVERSE");

    public DataverseFactAttribute()
    {
        if (Url == null) Skip = "PP_CANVAS_DATAVERSE non défini";
    }
}

public class DataverseTests
{
    static async Task<FormulaValue> Eval(string formula)
    {
        var app = Fixtures.Load("Donnees");
        var context = RunContext.Empty with { Store = new Dataverse(new Uri(DataverseFactAttribute.Url!), app.Data).Store };
        return await new Runtime(app, null, context).EvalAsync(null, formula, true, null);
    }

    [DataverseFact]
    public async Task Rows() => Assert.True(await Eval("CountRows('Projets pp') > 0") is BooleanValue { Value: true });

    // Choix, choix multiple, date et date et heure de DATA-001
    [DataverseFact]
    public async Task Values()
    {
        var value = await Eval("""
            With({p: LookUp('Projets pp', 'Code (maker)' = "DATA-001")},
                p.Statut = 'Statut (Projets pp)'.Actif && CountRows(p.Tags) = 2 && p.'Date de début' = Date(2026, 11, 1))
            """);
        Assert.True(value is BooleanValue { Value: true }, value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString());
    }

    // Lookup vers une ligne lue dans la table liée, relation 1-N
    [DataverseFact]
    public async Task Links()
    {
        var value = await Eval("""
            CountRows(Filter('Tâches pp', !IsBlank(Projet) && Projet.Nom = LookUp('Projets pp', 'Projet pp' = Projet.'Projet pp').Nom))
                = CountRows(Filter('Tâches pp', !IsBlank(Projet)))
            """);
        Assert.True(value is BooleanValue { Value: true }, value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString());
    }

    [DataverseFact]
    public async Task WritesNotSupported() =>
        Assert.Contains("non prise en charge", Runtime.Errors(Assert.IsType<ErrorValue>(await Eval("Patch('Projets pp', First('Projets pp'), {Nom: \"x\"})"))));
}
