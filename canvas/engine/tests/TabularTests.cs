// Connecteurs tabulaires de l'app Tabulaire en direct (Data/TabularStore), dans l'environnement de PP_CANVAS_CONNECTORS_ENV
// (Live) : connexions de l'app (base SQL Server, classeur Excel, liste SharePoint). Mêmes requêtes déléguées à la source et à
// la table en mémoire (Data/MemoryStore), qui doivent donner le même résultat ; écritures relues par Refresh, sur des lignes
// créées puis supprimées par le test.
using Azure.Identity;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class TabularTests
{
    // Date illisible (cellule Excel d'un autre format) : son texte gardé, lu en erreur par le runtime ; une date lisible : la date
    [Fact]
    public void UnreadableDateKept()
    {
        var columns = new[] { new PpCanvas.Model.Column("d", null, PpCanvas.Model.ColumnType.Date), new PpCanvas.Model.Column("e", null, PpCanvas.Model.ColumnType.Date) };
        var fields = TabularStore.Fields(columns, System.Text.Json.JsonDocument.Parse("""{"d": "pas une date", "e": "2026-03-15"}""").RootElement);
        Assert.Equal("pas une date", fields["d"]);
        Assert.Equal(new DateTime(2026, 3, 15), fields["e"]);
    }

    static async Task<(Runtime Runtime, Func<string, ITableStore> Store)> Live(params string[] scripts)
    {
        var app = Fixtures.Load("Tabulaire");
        var credential = new DefaultAzureCredential();
        var environment = await new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Connectors)!), app.Data, credential).EnvironmentIdAsync();
        var connections = new Connections(environment, credential);
        var runtime = new Runtime(app, scripts.Select(s => new Script(s)), RunContext.Empty with { Store = s => new TabularStore(connections, LiveSource.Real(s)) });
        return (runtime, name => new TabularStore(connections, LiveSource.Real(app.Data.Sources.Single(s => s.Name == name))));
    }

    static string? Text(FormulaValue value) => value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString();

    // Lignes créées (rows), formules évaluées en direct puis en mémoire sur les mêmes lignes (relues par la source), écritures
    // et vérification en direct, nettoyage (cleanup) ; prefix : condition déléguée qui sélectionne les lignes du test
    static async Task Compare(string table, Condition prefix, string[] rows, string[] formulas, string[] writes, string check, string cleanup)
    {
        var (live, store) = await Live([.. rows.Select(r => $"Collect({table}, {r})"), cleanup, .. formulas, .. writes, check]);
        try
        {
            foreach (var row in rows)
                if (await live.EvalAsync(null, $"Collect({table}, {row})", true, null) is ErrorValue error) Assert.Fail($"{row} : {Runtime.Errors(error)}");
            var data = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>
            {
                [table] = (await store(table).QueryAsync(new TableQuery(prefix, [], 500), 500)).Rows,
            };
            var memory = new Runtime(Fixtures.Load("Tabulaire"), formulas.Select(f => new Script(f)), RunContext.Empty with { Data = data });
            var differences = new List<string>();
            foreach (var formula in formulas)
            {
                var expected = await live.EvalAsync(null, formula, false, null);
                var actual = await memory.EvalAsync(null, formula, false, null);
                if (!(expected is StringValue e && actual is StringValue a && e.Value == a.Value))
                    differences.Add($"{formula} : source [{Text(expected)}], mémoire [{Text(actual)}]");
            }
            Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));

            foreach (var write in writes)
                if (await live.EvalAsync(null, write, true, null) is ErrorValue error) Assert.Fail($"{write} : {Runtime.Errors(error)}");
            Assert.True(await Eventually(async () => await live.EvalAsync(null, $"Refresh({table})", true, null) is not ErrorValue
                && await live.EvalAsync(null, check, false, null) is BooleanValue { Value: true }), check);
        }
        finally
        {
            await live.EvalAsync(null, cleanup, true, null);
        }
        Assert.True(await Eventually(async () => (await store(table).QueryAsync(new TableQuery(prefix, [], 1), 1)).Rows.Count == 0), "lignes du test restantes");
    }

    // Relecture après écriture : le connecteur Excel sert ses lectures d'un cache quelques secondes (relevé en direct)
    static async Task<bool> Eventually(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 12; i++)
        {
            if (await condition()) return true;
            await Task.Delay(5000);
        }
        return false;
    }

    // SQL Server : casse ignorée, accents significatifs, vides, booléens, dates, tri, recherche, agrégats délégués ($apply)
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task SqlServerMatchesMemory()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] rows =
        [
            $$$"""{Nom: "{{{code}}}-1 Alpha", Prix: 1, Stock: 3, Actif: true, DateAjout: Date(2026, 1, 10), ModifieLe: DateTime(2026, 11, 1, 9, 30, 0)}""",
            $$"""{Nom: "{{code}}-2 alpha", Prix: 2.5, Actif: false, DateAjout: Date(2026, 3, 1)}""",
            $$"""{Nom: "{{code}}-3 Beta", Actif: true}""",
            $$"""{Nom: "{{code}}-4 Élan", Prix: 10, Stock: 1, Actif: true}""",
            $$"""{Nom: "{{code}}-5", Prix: 5, Actif: false, Description: "Elan"}""",
        ];
        string[] conditions =
        [
            $"Nom = \"{code}-2 ALPHA\"", $"Nom <> \"{code}-1 alpha\"", $"StartsWith(Nom, \"{code}-4 el\")", $"StartsWith(Nom, \"{code}-4 él\")",
            "\"LPH\" in Nom", "Description = \"elan\"", "Prix > 1", "Prix <> 1", "IsBlank(Prix)", "Prix = Blank()", "!(Prix = 1)",
            "Actif", "!Actif", "DateAjout >= Date(2026, 2, 1)", "ModifieLe < DateTime(2026, 11, 1, 10, 0, 0)",
            "Prix >= 2 && Prix < 10", "Prix = 1 || !Actif",
        ];
        var table = $$"""Filter(Produits, StartsWith(Nom, "{{code}}"))""";
        string Codes(string rows) => $"Concat({rows}, Mid(Nom, {code.Length + 2}, 1), \",\")";
        string[] formulas =
        [
            .. conditions.Select(c => Codes($"SortByColumns(Filter({table}, {c}), Nom)")),
            Codes($"SortByColumns({table}, Prix, SortOrder.Ascending, Nom)"),
            Codes($"SortByColumns({table}, Prix, SortOrder.Descending, Nom)"),
            Codes($"FirstN(SortByColumns({table}, Prix, SortOrder.Descending), 2)"),
            Codes($"SortByColumns(Search({table}, \"BETA\", Nom), Nom)"),
            $"Text(Sum({table}, Prix)) & \",\" & Text(Average({table}, Prix)) & \",\" & Text(Min({table}, Prix)) & \",\" & Text(Max({table}, Prix)) & \",\" & Text(Average({table}, Stock))",
            $"Text(CountRows({table}))",
        ];
        string[] writes =
        [
            $$$"""Patch(Produits, LookUp(Produits, Nom = "{{{code}}}-2 alpha"), {Stock: 20, ModifieLe: DateTime(2026, 12, 24, 18, 0, 0)})""",
            $$$"""IfError(Patch(Produits, Defaults(Produits), {Nom: "{{{code}}}-6"}), Notify("rejet"))""",
            "Refresh(Produits)",
        ];
        var check = $$"""With({v: LookUp(Produits, Nom = "{{code}}-2 alpha")}, v.Stock = 20 && Hour(v.ModifieLe) = 18 && v.Id > 0) && First(Errors(Produits)).Column = "Actif" """;
        await Compare("Produits", new StartsWith("Nom", code), rows, formulas, writes, check, $$"""RemoveIf(Produits, StartsWith(Nom, "{{code}}"))""");
    }

    // Excel : colonne clé choisie (scenarioCode), valeurs en texte
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task ExcelMatchesMemory()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] rows =
        [
            $$$"""{scenarioCode: "{{{code}}}-1", 'Label use case': "Alpha"}""",
            $$"""{scenarioCode: "{{code}}-2", 'Label use case': "alpha"}""",
            $$"""{scenarioCode: "{{code}}-3"}""",
        ];
        var table = $$"""Filter(Tableau1, StartsWith(scenarioCode, "{{code}}"))""";
        string Codes(string rows) => $"Concat({rows}, Right(scenarioCode, 1), \",\")";
        string[] formulas =
        [
            Codes($"Filter({table}, scenarioCode = \"{code}-2\")"),
            Codes($"Filter(Tableau1, scenarioCode = \"{code.ToLowerInvariant()}-1\")"),
            Codes($"SortByColumns({table}, scenarioCode, SortOrder.Descending)"),
            $"Text(CountRows({table}))",
        ];
        string[] writes =
        [
            // Ligne visée par sa clé : juste ajoutée, elle n'est pas encore dans le cache de lecture du connecteur
            $$$"""Patch(Tableau1, {scenarioCode: "{{{code}}}-3"}, {'Label use case': "Gamma"})""",
            "Refresh(Tableau1)",
        ];
        var check = $$"""LookUp(Tableau1, scenarioCode = "{{code}}-3").'Label use case' = "Gamma" """;
        await Compare("Tableau1", new StartsWith("scenarioCode", code), rows, formulas, writes, check, $$"""RemoveIf(Tableau1, StartsWith(scenarioCode, "{{code}}"))""");
    }

    // SharePoint : choix d'une colonne de liste, lus par le connecteur (relevé : [{Value: "Choix 1"}, …])
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task SharePointChoices()
    {
        var (live, _) = await Live();
        var value = await live.EvalAsync(null, "Concat(Choices(test_transformation_Voitures.Test_x002d_choix), Value, \",\")", false, null);
        Assert.Equal("Choix 1,Choix 2,Choix 3", Text(value));
    }

    // SharePoint : colonnes tableau (choix et personnes multiples) lues
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task SharePointArrays()
    {
        var (live, _) = await Live();
        var value = await live.EvalAsync(null,
            "Concat(LookUp(test_transformation_Voitures, ID = 1).Test_x002d_choix, Value, \",\") & \"|\" & CountRows(LookUp(test_transformation_Voitures, ID = 1).Test_x002d_personnes)", false, null);
        Assert.Equal("Choix 2,Choix 3|2", Text(value));
    }
}
