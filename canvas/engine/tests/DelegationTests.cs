// Délégation sur une table en mémoire de 600 lignes (Projets pp : p0…p599, priorité i, code C{i} sauf à partir de 595,
// p599 Actif ; une tâche liée à p599) : lecture non déléguée plafonnée à 500 lignes, requête déléguée sur toutes les lignes,
// textes comparés sans tenir compte de la casse, comme Dataverse
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class DelegationTests
{
    static readonly Guid Last = Guid.NewGuid();

    static Runtime Runtime(params string[] scripts)
    {
        var projects = Enumerable.Range(0, 600).Select(i =>
        {
            var row = new Dictionary<string, object>
            {
                ["pptst_ppprojetid"] = i == 599 ? Last : Guid.NewGuid(), ["pptst_nom"] = $"p{i}", ["pptst_priorite"] = (double)i,
            };
            if (i < 595) row["pptst_code"] = $"C{i}";
            if (i == 599) row["pptst_statut"] = "Actif";
            return (IReadOnlyDictionary<string, object>)row;
        }).ToList();
        IReadOnlyList<IReadOnlyDictionary<string, object>> tasks =
            [new Dictionary<string, object> { ["pptst_pptacheid"] = Guid.NewGuid(), ["pptst_titre"] = "t", ["pptst_Projet"] = Last }];
        var data = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>> { ["Projets pp"] = projects, ["Tâches pp"] = tasks };
        return new Runtime(Fixtures.Load("Donnees"), scripts.Select(s => new Script(s)), RunContext.Empty with { Data = data });
    }

    static async Task AssertTrue(Runtime runtime, string formula)
    {
        var value = await runtime.EvalAsync(null, formula, true, null);
        Assert.True(value is BooleanValue { Value: true }, $"{formula} : {(value is ErrorValue e ? Execution.Runtime.Errors(e) : value.ToObject())}");
    }

    [Theory]
    // Lecture non déléguée : 500 premières lignes
    [InlineData("CountRows('Projets pp') = 500")]
    // Déléguées : toutes les lignes
    [InlineData("CountRows(Filter('Projets pp', Nom = \"p599\")) = 1")]
    [InlineData("CountRows(Filter('Projets pp', Nom = \"P599\")) = 1")]
    [InlineData("LookUp('Projets pp', Nom = \"p550\").'Code (maker)' = \"C550\"")]
    [InlineData("With({n: \"p5\" & \"99\"}, LookUp('Projets pp', Nom = n).pptst_priorite = 599)")]
    [InlineData("CountRows(Filter('Projets pp', StartsWith(Nom, \"P59\"))) = 11")]
    [InlineData("CountRows(Filter('Projets pp', pptst_priorite >= 590)) = 10")]
    [InlineData("CountRows(Filter('Projets pp', 590 <= pptst_priorite, pptst_priorite < 595)) = 5")]
    [InlineData("CountRows(Filter('Projets pp', IsBlank('Code (maker)'))) = 5")]
    [InlineData("CountRows(Filter('Projets pp', !IsBlank('Code (maker)') && pptst_priorite >= 590)) = 5")]
    [InlineData("CountRows(Filter('Projets pp', Nom = \"p598\" || Nom = \"p599\")) = 2")]
    [InlineData("CountRows(Filter('Projets pp', Statut = 'Statut (Projets pp)'.Actif)) = 1")]
    [InlineData("CountRows(Filter('Tâches pp', Projet.'Projet pp' = LookUp('Projets pp', Nom = \"p599\").'Projet pp')) = 1")]
    // Non déléguées (fonction sur la colonne, colonne comparée à la ligne) : 500 premières lignes
    [InlineData("CountRows(Filter('Projets pp', Len(Nom) = 4 && Nom = \"p599\")) = 0")]
    [InlineData("CountRows(Filter('Projets pp', Nom = Nom)) = 500")]
    public async Task Query(string formula) => await AssertTrue(Runtime(), formula);

    // Ligne hors du cache, obtenue par une requête déléguée : écrite et supprimée par sa clé
    [Fact]
    public async Task WritesOutsideCache()
    {
        string[] steps =
        [
            "Patch('Projets pp', LookUp('Projets pp', Nom = \"p599\"), {'Code (maker)': \"X\"})",
            "Remove('Projets pp', LookUp('Projets pp', Nom = \"p598\"))",
        ];
        var runtime = Runtime(steps);
        foreach (var step in steps) Assert.IsNotType<ErrorValue>(await runtime.EvalAsync(null, step, true, null));
        await AssertTrue(runtime, "LookUp('Projets pp', Nom = \"p599\").'Code (maker)' = \"X\" && IsBlank(LookUp('Projets pp', Nom = \"p598\"))");
    }
}
