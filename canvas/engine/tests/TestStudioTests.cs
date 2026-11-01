// Tests Test Studio des apps de test joués sur le runtime : statut attendu de chaque cas (Passed, Failed, Skipped)
using PpCanvas.Loading;
using PpCanvas.Testing;

namespace PpCanvas.Tests;

public class TestStudioTests
{
    public static TheoryData<string, string, string> Cases => new()
    {
        { "Runtime", "Démarrage", "Passed" },
        { "Runtime", "Saisie, collection, Reset", "Passed" },
        { "Runtime", "Self", "Passed" },
        { "Runtime", "Navigation et contexte", "Passed" },
        { "Runtime", "Patch, Remove, Filter à plusieurs conditions", "Passed" },
        { "Runtime", "État neuf à chaque cas", "Passed" },
        { "Runtime", "Assert faux (échec)", "Failed" },
        { "Runtime", "Formule invalide (échec)", "Failed" },
        { "Runtime", "Galerie", "Passed" },
        { "Runtime", "Formulaire en modification", "Passed" },
        { "Runtime", "Formulaire en création", "Passed" },
        { "Runtime", "Listes de choix", "Passed" },
        { "Runtime", "Case à cocher", "Passed" },
        { "TestStudio", "Cas 1", "Passed" },
        { "TestStudio", "Cas 2", "Passed" },
        { "TestStudio", "Casse", "Skipped" },
        { "TestStudio", "Saisie recopiée", "Passed" },
        { "TestStudio", "Échec attendu", "Failed" },
        { "TestStudio", "Sans description", "Passed" },
        { "Dataverse", "Set de records successifs", "Passed" },
        { "Dataverse", "Set de records aux champs différents (écart connu)", "Failed" },
        { "Dataverse", "Table Dataverse en mémoire", "Passed" },
        { "Dataverse", "Variable globale et navigation", "Passed" },
        { "Dataverse", "Notify", "Passed" },
    };

    static readonly Dictionary<string, Task<List<SuiteReport>>> Reports = [];

    static Task<List<SuiteReport>> Report(string app)
    {
        lock (Reports)
        {
            if (!Reports.TryGetValue(app, out var report))
                Reports[app] = report = new TestRunner(Fixtures.Load(app), TestLoader.Load(Fixtures.Dir(app))).RunAsync();
            return report;
        }
    }

    [Theory, MemberData(nameof(Cases))]
    public async Task Case(string app, string name, string expected)
    {
        var c = (await Report(app)).SelectMany(s => s.Cases).Single(c => c.Name == name);
        Assert.True(c.Status.ToString() == expected, $"{c.Status} : {c.Message}");
    }

    // Tous les cas des apps de test ont un statut attendu
    [Theory, InlineData("Runtime"), InlineData("TestStudio"), InlineData("Dataverse")]
    public async Task AllCasesCovered(string app)
    {
        var expected = Cases.Select(row => (object[])row).Where(d => (string)d[0] == app).Select(d => (string)d[1]);
        Assert.Equal(expected.Order(), (await Report(app)).SelectMany(s => s.Cases).Select(c => c.Name).Order());
    }

    // _app.yaml : OnTestCaseStart et OnTestCaseComplete encadrent chaque cas
    [Fact]
    public async Task TestCaseHooks()
    {
        var c = (await Report("TestStudio")).SelectMany(s => s.Cases).Single(c => c.Name == "Saisie recopiée");
        Assert.Equal(["start", "case done"], c.Traces.Select(t => t.Message));
    }
}
