// Tests Test Studio des apps de test joués sur le runtime : statut attendu de chaque cas (Passed, Failed, Skipped)
using PpCanvas.Testing;

namespace PpCanvas.Tests;

public class TestStudioTests
{
    public static TheoryData<string, string, string> Cases => new()
    {
        { "Runtime", "Démarrage", "Passed" },
        { "Runtime", "Saisie, collection, Reset", "Passed" },
        { "Runtime", "Texte d'une formule numérique", "Passed" },
        { "Runtime", "Self", "Passed" },
        { "Runtime", "Navigation et contexte", "Passed" },
        { "Runtime", "Patch, Remove, Filter à plusieurs conditions", "Passed" },
        { "Runtime", "Patch d'une ligne introuvable dans une collection", "Passed" },
        { "Runtime", "État neuf à chaque cas", "Passed" },
        { "Runtime", "Assert faux (échec)", "Failed" },
        { "Runtime", "Formule invalide (échec)", "Failed" },
        { "Runtime", "Erreur de OnTestCaseComplete (échec)", "Failed" },
        { "Runtime", "Set d'un record aux champs différents", "Passed" },
        { "Runtime", "App.ActiveScreen", "Passed" },
        { "Runtime", "Thème par défaut", "Passed" },
        { "Runtime", "Galerie", "Passed" },
        { "Runtime", "Formulaire en modification", "Passed" },
        { "Runtime", "Formulaire en création", "Passed" },
        { "Runtime", "Listes de choix", "Passed" },
        { "Runtime", "Case à cocher", "Passed" },
        { "Runtime", "Formulaire invalide", "Passed" },
        { "Runtime", "Galeries imbriquées", "Passed" },
        { "Runtime", "Sélection d'une galerie après un tri", "Passed" },
        { "Runtime", "Sélection d'une galerie après un ajout ou une suppression avant elle", "Passed" },
        { "Runtime", "Sélection d'une galerie après la suppression de sa ligne", "Passed" },
        { "Runtime", "Sélection d'une galerie après un ClearCollect", "Passed" },
        { "Runtime", "Saisie dans une ligne de galerie après un tri ou une suppression", "Passed" },
        { "Runtime", "Contrôles du modèle dans Selected", "Passed" },
        { "Runtime", "Remove et Patch d'une collection avec Selected", "Passed" },
        { "Runtime", "Collect et Update d'une collection avec Selected", "Passed" },
        { "Runtime", "Entrée changée après une saisie", "Passed" },
        { "Runtime", "Composant dans une ligne de galerie", "Passed" },
        { "Runtime", "Entrées, sortie et InputFunction par instance", "Passed" },
        { "Runtime", "OutputFunction", "Passed" },
        { "Runtime", "Action et Event", "Passed" },
        { "Runtime", "Reset et OnReset", "Passed" },
        { "Runtime", "Composant de bibliothèque", "Passed" },
        { "Runtime", "User et Param", "Passed" },
        { "Runtime", "Launch", "Passed" },
        { "Runtime", "SaveData, LoadData, ClearData", "Passed" },
        { "Runtime", "Stockage propre au cas (échec)", "Failed" },
        { "Runtime", "Errors vide sur une collection", "Passed" },
        { "Runtime", "RemoveIf, UpdateIf, Update et Remove d'une table", "Passed" },
        { "Runtime", "Regex, JSON et Distinct", "Passed" },
        { "Runtime", "GroupBy et Ungroup", "Passed" },
        { "Runtime", "Calendar, Clock, HashTags, Enable et Disable", "Passed" },
        { "Runtime", "AutoStart à l'affichage de l'écran", "Passed" },
        { "Runtime", "Start et Repeat", "Passed" },
        { "Runtime", "Écran quitté", "Passed" },
        { "Runtime", "Duration", "Passed" },
        { "Runtime", "Value à la fin sans Repeat", "Passed" },
        { "Runtime", "Redémarrage après une fin", "Passed" },
        { "Runtime", "Value au redémarrage d'un cycle en Repeat", "Passed" },
        { "Runtime", "Pause puis reprise", "Passed" },
        { "Runtime", "Reset pendant un cycle", "Passed" },
        { "Donnees", "Lignes chargées", "Passed" },
        { "Donnees", "Filtre sur un choix", "Passed" },
        { "Donnees", "Lookup et relation", "Passed" },
        { "Donnees", "Galerie et formulaire en modification", "Passed" },
        { "Donnees", "Sélection d'une galerie par la clé primaire", "Passed" },
        { "Donnees", "Formulaire en création", "Passed" },
        { "Donnees", "Patch et Remove par la clé", "Passed" },
        { "Donnees", "Choices et DataSourceInfo", "Passed" },
        { "Donnees", "Lookups et relations suivent les Patch", "Passed" },
        { "Donnees", "Defaults sur une table Dataverse", "Passed" },
        { "Donnees", "Errors et Revert sur une table Dataverse", "Passed" },
        { "Donnees", "Column propre à chaque erreur", "Passed" },
        { "Donnees", "Écritures relues par Refresh", "Passed" },
        { "Donnees", "Copie d'une table Dataverse dans une variable", "Passed" },
        { "Donnees", "Clear refusé sur une table Dataverse", "Passed" },
        { "Donnees", "Remove en échec sans Errors", "Passed" },
        { "Donnees", "Patch d'une ligne introuvable", "Passed" },
        { "Donnees", "Remove d'une ligne introuvable", "Passed" },
        { "Donnees", "Contraintes de colonne sans rejet", "Passed" },
        { "Donnees", "Relate et Unrelate", "Passed" },
        { "Donnees", "RemoveIf, UpdateIf et Update sur une table Dataverse", "Passed" },
        { "Donnees", "GroupBy, Ungroup et RecordInfo sur une table Dataverse", "Passed" },
        { "Donnees", "Noms d'affichage dans Patch sans table", "Passed" },
        { "Donnees", "Validate", "Passed" },
        { "TestStudio", "Cas 1", "Passed" },
        { "TestStudio", "Cas 2", "Passed" },
        { "TestStudio", "Casse", "Skipped" },
        { "TestStudio", "Saisie recopiée", "Passed" },
        { "TestStudio", "Échec attendu", "Failed" },
        { "TestStudio", "Sans description", "Passed" },
        { "Dataverse", "Set de records successifs", "Passed" },
        { "Dataverse", "Set de records aux champs différents", "Passed" },
        { "Dataverse", "Table Dataverse en mémoire", "Passed" },
        { "Dataverse", "Variable globale et navigation", "Passed" },
        { "Dataverse", "Notify", "Passed" },
        { "Connecteurs", "Profil", "Passed" },
        { "Connecteurs", "Arguments", "Passed" },
        { "Connecteurs", "Erreurs", "Passed" },
        { "Connecteurs", "Écriture", "Passed" },
        { "ConnecteurPerso", "Lecture", "Passed" },
        { "ConnecteurPerso", "Corps aplati", "Passed" },
        { "SharePoint", "Galerie filtrée", "Passed" },
        { "SharePoint", "Choix et nombres", "Passed" },
        { "SharePoint", "Clé numérotée", "Passed" },
        { "SharePoint", "Écritures", "Passed" },
        { "SharePoint", "Patch d'un élément introuvable", "Passed" },
        { "Tabulaire", "SQL Server, types", "Passed" },
        { "Tabulaire", "SQL Server, filtres et tri", "Passed" },
        { "Tabulaire", "SQL Server, écritures", "Passed" },
        { "Tabulaire", "Excel", "Passed" },
        { "Tabulaire", "SharePoint, colonnes tableau", "Passed" },
        { "Reactive", "Dimensions de conception avant rapport de l'hôte", "Passed" },
        { "Reactive", "Navigation", "Passed" },
        { "N2N", "Lignes liées lues des deux côtés (données de test)", "Passed" },
        { "N2N", "Relate ajoute une association", "Passed" },
        { "N2N", "Unrelate retire une association", "Passed" },
        { "N2N", "Ligne introuvable : erreur NotFound, rien de changé", "Passed" },
        { "N2N", "Association déjà présente refusée, dissociation sans objet sans effet (alignée sur Dataverse)", "Passed" },
        { "N2N", "Filtre sur une colonne N-N : non délégable, évalué sur les lignes en cache", "Passed" },
    };

    // Cache des valeurs vérifié après chaque action : une dépendance oubliée y laisse une valeur périmée (Inconsistencies)
    static readonly Dictionary<string, Task<(List<SuiteReport> Suites, IReadOnlyList<string> Inconsistencies)>> Runs = [];

    static Task<(List<SuiteReport> Suites, IReadOnlyList<string> Inconsistencies)> Run(string app)
    {
        lock (Runs)
        {
            if (!Runs.TryGetValue(app, out var run))
            {
                var loaded = Fixtures.Load(app);
                var runner = new TestRunner(loaded, TestLoader.Load(Fixtures.Dir(app), loaded), verify: true);
                Runs[app] = run = runner.RunAsync().ContinueWith(t => (t.Result, runner.Inconsistencies));
            }
            return run;
        }
    }

    static async Task<List<SuiteReport>> Report(string app) => (await Run(app)).Suites;

    static async Task<CaseReport> Case(string app, string name) => (await Report(app)).SelectMany(s => s.Cases).Single(c => c.Name == name);

    [Theory, MemberData(nameof(Cases))]
    public async Task Status(string app, string name, string expected)
    {
        var c = await Case(app, name);
        Assert.True(c.Status.ToString() == expected, $"{c.Status} : {c.Message}");
    }

    // Apps de test dont les suites sont jouées (liste explicite : une app oubliée dans Cases doit faire échouer AllCasesCovered)
    public static TheoryData<string> Apps => ["Runtime", "Reactive", "Donnees", "TestStudio", "Dataverse", "Connecteurs", "ConnecteurPerso", "SharePoint", "Tabulaire", "N2N"];

    // Tous les cas des apps de test ont un statut attendu ; aucune suite en erreur (OnTestSuiteComplete)
    [Theory, MemberData(nameof(Apps))]
    public async Task AllCasesCovered(string app)
    {
        var expected = Cases.Select(row => (object[])row).Where(d => (string)d[0] == app).Select(d => (string)d[1]);
        var suites = await Report(app);
        Assert.Equal(expected.Order(), suites.SelectMany(s => s.Cases).Select(c => c.Name).Order());
        Assert.All(suites, s => Assert.Null(s.Error));
    }

    // Toute valeur en cache est celle d'une évaluation complète, sans cache
    [Theory, MemberData(nameof(Apps))]
    public async Task CacheMatchesFullEvaluation(string app) => Assert.Empty((await Run(app)).Inconsistencies);

    // _app.yaml : OnTestCaseStart et OnTestCaseComplete encadrent chaque cas
    [Fact]
    public async Task TestCaseHooks() =>
        Assert.Equal(["start", "case done"], (await Case("TestStudio", "Saisie recopiée")).Traces.Select(t => t.Message));

    // Launch : sans effet, noté dans le rapport
    [Fact]
    public async Task LaunchIsReported() =>
        Assert.Equal(["https://example.com"], (await Case("Runtime", "Launch")).Launches);
}
