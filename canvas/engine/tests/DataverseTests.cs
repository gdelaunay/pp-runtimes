// Tables de l'app Donnees lues en direct (Data/Dataverse), dans l'environnement de PP_CANVAS_DATAVERSE (URL, session az ou
// utilisateur d'application) ; ignorés sans lui. L'environnement contient la solution des tables pptst_ et la ligne DATA-001.
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Typing;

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
    // Runtime sur l'environnement ; scripts : formules des étapes (types des variables)
    static Runtime Live(params string[] scripts)
    {
        var app = Fixtures.Load("Donnees");
        var context = RunContext.Empty with { Store = new Dataverse(new Uri(DataverseFactAttribute.Url!), app.Data).Store };
        return new Runtime(app, scripts.Select(s => new Script(s)), context);
    }

    static async Task<FormulaValue> Eval(string formula) => await Live().EvalAsync(null, formula, true, null);

    static void AssertTrue(FormulaValue value) =>
        Assert.True(value is BooleanValue { Value: true }, value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString());

    [DataverseFact]
    public async Task Rows() => AssertTrue(await Eval("CountRows('Projets pp') > 0"));

    // Choix, choix multiple, date et date et heure de DATA-001
    [DataverseFact]
    public async Task Values()
    {
        var value = await Eval("""
            With({p: LookUp('Projets pp', 'Code (maker)' = "DATA-001")},
                p.Statut = 'Statut (Projets pp)'.Actif && CountRows(p.Tags) = 2 && p.'Date de début' = Date(2026, 11, 1))
            """);
        AssertTrue(value);
    }

    // Lookup vers une ligne lue dans la table liée, relation 1-N
    [DataverseFact]
    public async Task Links()
    {
        var value = await Eval("""
            CountRows(Filter('Tâches pp', !IsBlank(Projet) && Projet.Nom = LookUp('Projets pp', 'Projet pp' = Projet.'Projet pp').Nom))
                = CountRows(Filter('Tâches pp', !IsBlank(Projet)))
            """);
        AssertTrue(value);
    }

    // Lignes créées par le test (code unique), relues sur le serveur (Refresh), supprimées à la fin
    [DataverseFact]
    public async Task Writes()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] steps =
        [
            $$"""Collect('Projets pp', {Nom: "Runtime", 'Code (maker)': "{{code}}", Statut: 'Statut (Projets pp)'.Actif, Tags: Table({Value: 'Tags (Projets pp)'.A}), 'Date de début': Date(2026, 11, 4)})""",
            $$"""Set(gProjet, LookUp('Projets pp', 'Code (maker)' = "{{code}}"))""",
            $$"""Collect('Tâches pp', {Titre: "{{code}}", Projet: gProjet})""",
            $$"""Patch('Projets pp', gProjet, {Nom: "Runtime 2", Statut: 'Statut (Projets pp)'.'En pause'})""",
            "Refresh('Projets pp'); Refresh('Tâches pp')",
            $$"""
            With({p: LookUp('Projets pp', 'Code (maker)' = "{{code}}"), t: LookUp('Tâches pp', Titre = "{{code}}")},
                p.Nom = "Runtime 2" && p.Statut = 'Statut (Projets pp)'.'En pause' && CountRows(p.Tags) = 1 && p.'Date de début' = Date(2026, 11, 4)
                && t.Projet.Nom = "Runtime 2")
            """,
            $$"""Patch('Tâches pp', LookUp('Tâches pp', Titre = "{{code}}"), {Projet: Blank()})""",
            "Refresh('Tâches pp')",
            $$"""IsBlank(LookUp('Tâches pp', Titre = "{{code}}").Projet)""",
        ];
        string[] cleanup = [$$"""RemoveIf('Tâches pp', Titre = "{{code}}")""", $$"""RemoveIf('Projets pp', 'Code (maker)' = "{{code}}")"""];
        var runtime = Live([.. steps, .. cleanup]);
        try
        {
            foreach (var step in steps)
            {
                var value = await runtime.EvalAsync(null, step, true, null);
                if (value is ErrorValue error) Assert.Fail($"{step} : {Runtime.Errors(error)}");
                if (value is BooleanValue) AssertTrue(value);
            }
        }
        finally
        {
            foreach (var step in cleanup) await runtime.EvalAsync(null, step, true, null);
        }
        AssertTrue(await Live().EvalAsync(null, $$"""IsBlank(LookUp('Projets pp', 'Code (maker)' = "{{code}}"))""", false, null));
    }

    // Écriture refusée par le serveur (lookup vers une ligne supprimée) : erreur ErrorKind.Sync, dans Errors
    [DataverseFact]
    public async Task Rejected()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] steps =
        [
            $$"""Collect('Projets pp', {Nom: "Runtime", 'Code (maker)': "{{code}}"})""",
            $$"""Collect('Tâches pp', {Titre: "{{code}}"})""",
            $$"""Set(gProjet, LookUp('Projets pp', 'Code (maker)' = "{{code}}"))""",
            "Remove('Projets pp', gProjet)",
            $$"""IfError(Patch('Tâches pp', LookUp('Tâches pp', Titre = "{{code}}"), {Projet: gProjet}), Notify("refus"))""",
            "First(Errors('Tâches pp')).Error = ErrorKind.Sync && !IsBlank(First(Errors('Tâches pp')).Message)",
        ];
        string[] cleanup = [$$"""RemoveIf('Tâches pp', Titre = "{{code}}")"""];
        var runtime = Live([.. steps, .. cleanup]);
        try
        {
            foreach (var step in steps[..^1])
                if (await runtime.EvalAsync(null, step, true, null) is ErrorValue error) Assert.Fail($"{step} : {Runtime.Errors(error)}");
            AssertTrue(await runtime.EvalAsync(null, steps[^1], true, null));
        }
        finally
        {
            foreach (var step in cleanup) await runtime.EvalAsync(null, step, true, null);
        }
    }
}
