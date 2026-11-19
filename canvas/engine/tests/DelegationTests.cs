// Délégation sur une table en mémoire de 600 lignes (Projets pp : p0…p599, priorité i, code C{i} sauf à partir de 595,
// p599 Actif ; une tâche liée à p599) : lecture non déléguée plafonnée à 500 lignes, requête déléguée (filtre, recherche, tri,
// nombre de lignes, comptage, agrégats) sur toutes les lignes, textes comparés sans tenir compte de la casse, comme Dataverse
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
            if (i >= 597) row["pptst_statut"] = i switch { 597 => "En pause", 598 => "Brouillon", _ => "Actif" };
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
    [InlineData("CountRows(ShowColumns('Projets pp', Nom)) = 500")]
    // Déléguées : toutes les lignes
    [InlineData("CountRows('Projets pp') = 600")]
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
    [InlineData("CountRows(Filter('Projets pp', \"P59\" in Nom)) = 11")]
    [InlineData("CountRows(Filter('Projets pp', Nom in [\"p598\", \"P599\", \"x\"])) = 2")]
    [InlineData("CountRows(Filter('Projets pp', Nom in Filter([\"x\"], false))) = 0")]
    [InlineData("CountRows(Search('Projets pp', \"P59\", Nom, 'Code (maker)')) = 11")]
    [InlineData("CountRows(Search('Projets pp', \"\", Nom)) = 600")]
    [InlineData("First(Sort('Projets pp', pptst_priorite, SortOrder.Descending)).Nom = \"p599\"")]
    [InlineData("First(SortByColumns('Projets pp', pptst_priorite, SortOrder.Descending)).Nom = \"p599\"")]
    [InlineData("IsBlank(First(Sort('Projets pp', 'Code (maker)')).'Code (maker)')")]
    // Choix trié sur la valeur de l'option (Brouillon 0, Actif 1, En pause 3), vides en tête (relevé)
    [InlineData("Concat(FirstN(Sort('Projets pp', Statut, SortOrder.Descending), 3), Nom, \",\") = \"p597,p599,p598\"")]
    [InlineData("IsBlank(First(Sort('Projets pp', Statut)).Statut)")]
    [InlineData("First(Filter('Projets pp', pptst_priorite > 597)).Nom = \"p598\"")]
    [InlineData("Concat(FirstN(Sort(Filter('Projets pp', pptst_priorite >= 590), pptst_priorite, SortOrder.Descending), 2), Nom, \",\") = \"p599,p598\"")]
    [InlineData("CountRows(FirstN(Filter('Projets pp', pptst_priorite >= 590), 3)) = 3")]
    [InlineData("CountIf('Projets pp', pptst_priorite >= 590) = 10")]
    [InlineData("CountIf(Filter('Projets pp', pptst_priorite >= 590), IsBlank('Code (maker)')) = 5")]
    [InlineData("Sum('Projets pp', pptst_priorite) = 179700")]
    [InlineData("Average('Projets pp', pptst_priorite) = 299")]
    [InlineData("Max('Projets pp', pptst_priorite) = 599")]
    [InlineData("Min(Filter('Projets pp', pptst_priorite >= 590), pptst_priorite) = 590")]
    [InlineData("Sum(Search('Projets pp', \"p59\", Nom), pptst_priorite) = 6004")]
    // Agrégat sans valeur : 0, comme Dataverse et Studio
    [InlineData("Sum(Filter('Projets pp', Nom = \"x\"), pptst_priorite) = 0")]
    [InlineData("Average(Filter('Projets pp', Nom = \"x\"), pptst_priorite) = 0")]
    [InlineData("Max(Filter('Projets pp', Nom = \"x\"), pptst_priorite) = 0")]
    // Après un nombre de lignes fixé, plus rien ne se délègue : Filter et Sum sur les 3 premières lignes
    [InlineData("CountRows(Filter(FirstN('Projets pp', 3), pptst_priorite > 0)) = 2")]
    [InlineData("Sum(FirstN('Projets pp', 3), pptst_priorite) = 3")]
    // Non déléguées (fonction sur la colonne, colonne comparée à la ligne, calcul agrégé) : 500 premières lignes
    [InlineData("CountRows(Filter('Projets pp', Len(Nom) = 4 && Nom = \"p599\")) = 0")]
    [InlineData("CountRows(Filter('Projets pp', Nom = Nom)) = 500")]
    [InlineData("CountIf('Projets pp', Nom = Nom) = 500")]
    [InlineData("Sum('Projets pp', pptst_priorite * 2) = 249500")]
    public async Task Query(string formula) => await AssertTrue(Runtime(), formula);

    // Ligne hors du cache, obtenue par une requête déléguée : écrite et supprimée par sa clé, sans entrer dans le cache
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
        // Le cache reste tel quel : la ligne modifiée n'y est pas ajoutée
        await AssertTrue(runtime, "CountRows(ShowColumns('Projets pp', Nom)) = 500");
    }
}
