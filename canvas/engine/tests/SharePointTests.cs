// Liste SharePoint de l'app SharePoint lue en direct (Data/TabularStore), dans l'environnement de PP_CANVAS_CONNECTORS_ENV
// (Live) : connexion SharePoint active, liste test_transformation_Voitures (sandbox : lignes créées puis supprimées par le test)
using Azure.Identity;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class SharePointTests
{
    const string List = "test_transformation_Voitures";

    static async Task<(Runtime Runtime, ITableStore Store)> Live(params string[] scripts)
    {
        var app = Fixtures.Load("SharePoint");
        var credential = new DefaultAzureCredential();
        var environment = await new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Connectors)!), app.Data, credential).EnvironmentIdAsync();
        var connections = new Connections(environment, credential);
        var source = app.Data.Sources.Single(s => s.Name == List);
        var runtime = new Runtime(app, scripts.Select(s => new Script(s)), RunContext.Empty with { Store = s => new TabularStore(connections, LiveSource.Real(s)) });
        return (runtime, new TabularStore(connections, LiveSource.Real(source)));
    }

    // Liste simulée de 600 lignes (v0…v599, kilométrage i ; v599 : marque « Élan », sans kilométrage)
    static Runtime Memory()
    {
        var rows = Enumerable.Range(0, 600).Select(i =>
        {
            var row = new Dictionary<string, object> { ["ID"] = (double)(i + 1), ["Title"] = $"v{i}" };
            if (i < 599) row["field_7"] = (double)i;
            else row["field_2"] = "Élan";
            return (IReadOnlyDictionary<string, object>)row;
        }).ToList();
        return new Runtime(Fixtures.Load("SharePoint"), [], RunContext.Empty with { Data = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>> { [List] = rows } });
    }

    // Délégués (filtre, recherche par LookUp, tri) : toutes les lignes ; non délégués sur une liste (CountRows, Search, IsBlank,
    // in sur du texte) : 500 premières lignes, comme Power Apps
    [Theory]
    [InlineData("LookUp(" + List + ", Title = \"v599\").ID = 600")]
    [InlineData("First(Sort(Filter(" + List + ", cr96f_kilometrage >= 0), cr96f_kilometrage, SortOrder.Descending)).Title = \"v598\"")]
    [InlineData("CountRows(Filter(" + List + ", cr96f_marque = \"Élan\")) = 1")]
    [InlineData("CountRows(Filter(" + List + ", cr96f_marque = \"Elan\")) = 0")]
    [InlineData("CountRows(Filter(" + List + ", StartsWith(cr96f_marque, \"él\"))) = 1")]
    [InlineData("CountRows(" + List + ") = 500")]
    [InlineData("CountRows(Filter(" + List + ", cr96f_kilometrage >= 0)) = 500")]
    [InlineData("CountRows(Search(" + List + ", \"v59\", Title)) = 1")]
    [InlineData("CountRows(Filter(" + List + ", IsBlank(cr96f_kilometrage))) = 0")]
    // Comparaison à Blank() : déléguée, contrairement à IsBlank (vérifié dans Power Apps)
    [InlineData("CountRows(Filter(" + List + ", cr96f_kilometrage = Blank())) = 1")]
    [InlineData("CountRows(Filter(" + List + ", \"59\" in Title)) = 5")]
    public async Task Delegation(string formula)
    {
        var value = await Memory().EvalAsync(null, formula, false, null);
        Assert.True(value is BooleanValue { Value: true }, $"{formula} : {Text(value)}");
    }

    static string? Text(FormulaValue value) => value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString();

    // Délégation : mêmes lignes filtrées et triées par SharePoint et par la table simulée (Data/MemoryStore), qui doit donner le
    // même résultat (casse, accents, colonnes vides) ; écritures relues par Refresh (choix compris)
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task DelegationMatchesMemory()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] rows =
        [
            $$$"""{Title: "{{{code}}}-1", cr96f_marque: "Alpha", cr96f_kilometrage: 1, cr96f_moteur: {Value: "Diesel"}}""",
            $$"""{Title: "{{code}}-2", cr96f_marque: "alpha", cr96f_kilometrage: 2}""",
            $$"""{Title: "{{code}}-3", cr96f_marque: "Beta"}""",
            $$"""{Title: "{{code}}-4", cr96f_marque: "Élan", cr96f_kilometrage: 10}""",
            $$"""{Title: "{{code}}-5", cr96f_kilometrage: 5}""",
        ];
        string[] conditions =
        [
            "cr96f_marque = \"alpha\"", "cr96f_marque <> \"Alpha\"", "StartsWith(cr96f_marque, \"AL\")", "cr96f_marque = \"Elan\"",
            "StartsWith(cr96f_marque, \"él\")", "cr96f_marque in [\"ALPHA\", \"beta\"]", "\"LPH\" in cr96f_marque",
            "cr96f_kilometrage > 1", "cr96f_kilometrage <> 1", "IsBlank(cr96f_kilometrage)", "cr96f_kilometrage = Blank()",
            "cr96f_marque = Blank()", "!(cr96f_kilometrage = 1)",
            "cr96f_kilometrage >= 2 && cr96f_kilometrage < 10", "cr96f_kilometrage = 1 || cr96f_marque = \"Beta\"",
        ];
        // Lignes du test (F), dans l'ordre donné par la source ; critère final sur le titre pour départager les égalités
        var table = $$"""Filter({{List}}, StartsWith(Title, "{{code}}"))""";
        string Codes(string rows) => $"Concat({rows}, Right(Title, 1), \",\")";
        string[] formulas =
        [
            .. conditions.Select(c => Codes($"SortByColumns(Filter({table}, {c}), Title)")),
            Codes($"SortByColumns({table}, cr96f_marque, SortOrder.Ascending, Title, SortOrder.Descending)"),
            Codes($"SortByColumns({table}, cr96f_kilometrage, SortOrder.Descending, Title)"),
            Codes($"FirstN(SortByColumns({table}, cr96f_kilometrage, SortOrder.Descending), 2)"),
            $"Text(CountRows({table}))",
        ];
        string cleanup = $$"""RemoveIf({{List}}, StartsWith(Title, "{{code}}"))""";
        string[] writes =
        [
            $$$"""Patch({{{List}}}, LookUp({{{List}}}, Title = "{{{code}}}-2"), {cr96f_kilometrage: 20, cr96f_moteur: {Value: "Essence"}})""",
            $"Refresh({List})",
        ];
        var check = $$"""With({v: LookUp({{List}}, Title = "{{code}}-2")}, v.cr96f_kilometrage = 20 && v.cr96f_moteur.Value = "Essence" && v.ID > 0)""";
        var (live, store) = await Live([.. rows.Select(r => $"Collect({List}, {r})"), cleanup, .. formulas, .. writes, check]);
        try
        {
            foreach (var row in rows)
                if (await live.EvalAsync(null, $"Collect({List}, {row})", true, null) is ErrorValue error) Assert.Fail($"{row} : {Runtime.Errors(error)}");
            var app = Fixtures.Load("SharePoint");
            var data = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>
            {
                [List] = (await store.QueryAsync(new TableQuery(new StartsWith("Title", code), [], 500), 500)).Rows,
            };
            var memory = new Runtime(app, formulas.Select(f => new Script(f)), RunContext.Empty with { Data = data });
            var differences = new List<string>();
            foreach (var formula in formulas)
            {
                var expected = await live.EvalAsync(null, formula, false, null);
                var actual = await memory.EvalAsync(null, formula, false, null);
                if (!(expected is StringValue e && actual is StringValue a && e.Value == a.Value))
                    differences.Add($"{formula.Replace(table, "F")} : SharePoint [{Text(expected)}], mémoire [{Text(actual)}]");
            }
            Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));

            foreach (var write in writes)
                if (await live.EvalAsync(null, write, true, null) is ErrorValue error) Assert.Fail($"{write} : {Runtime.Errors(error)}");
            Assert.True(await live.EvalAsync(null, check, false, null) is BooleanValue { Value: true }, Text(await live.EvalAsync(null, check, false, null)));
        }
        finally
        {
            await live.EvalAsync(null, cleanup, true, null);
        }
        Assert.Empty((await store.QueryAsync(new TableQuery(new StartsWith("Title", code), [], 1), 1)).Rows);
    }

    // Ligne supprimée entre-temps (record gardé en variable) : pas d'upsert sur un connecteur tabulaire, Patch et Remove
    // rendent l'erreur du service
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task MissingRowWrites()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] scripts =
        [
            $$"""Set(gone, Collect({{List}}, {Title: "{{code}}"}))""",
            $"Remove({List}, gone)",
            $$"""Patch({{List}}, gone, {cr96f_marque: "X"})""",
            $"Remove({List}, gone)",
            $$"""CountRows(Filter({{List}}, StartsWith(Title, "{{code}}")))""",
            $$"""RemoveIf({{List}}, StartsWith(Title, "{{code}}"))""",
        ];
        var (live, store) = await Live(scripts);
        try
        {
            foreach (var script in scripts[..2])
                if (await live.EvalAsync(null, script, true, null) is ErrorValue error) Assert.Fail($"{script} : {Runtime.Errors(error)}");
            // Pas d'upsert : erreur du service (relevé : « Could not find list item. »), aucune ligne recréée
            var patch = await live.EvalAsync(null, scripts[2], true, null);
            Assert.True(patch is ErrorValue { Errors: [{ Kind: ErrorKind.Sync }] }, Text(patch));
            Assert.Contains("Could not find list item", Text(patch));
            var remove = await live.EvalAsync(null, scripts[3], true, null);
            Assert.True(remove is ErrorValue { Errors: [{ Kind: ErrorKind.NotFound }] }, Text(remove));
            Assert.Equal("0", Text(await live.EvalAsync(null, scripts[4], false, null)));
        }
        finally
        {
            await live.EvalAsync(null, scripts[5], true, null);
        }
    }

    // Pièces jointes : colonne {Attachments} (« Pièces jointes ») typée en table {AbsoluteUri, DisplayName, Id, Value} (relevé)
    [Fact]
    public async Task AttachmentsTyped()
    {
        var value = await Memory().EvalAsync(null, $"CountRows(First({List}).'Pièces jointes')", false, null);
        Assert.Equal("0", Text(value));
    }

    // Choices d'une colonne de choix : table de {Value}, vide hors connecteur (valeurs lues par GetEntityValues)
    [Fact]
    public async Task ChoicesTyped()
    {
        var value = await Memory().EvalAsync(null, $"CountRows(Choices({List}.cr96f_moteur)) & First(Choices({List}.cr96f_moteur)).Value", false, null);
        Assert.Equal("0", Text(value));
    }

    // Choix d'une colonne, lus par le connecteur (GetEntityValues) : table de {Value}, non vide
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task ChoicesRead()
    {
        var (live, _) = await Live();
        var value = await live.EvalAsync(null, $"Concat(Choices({List}.cr96f_moteur), Value, \",\")", false, null);
        Assert.False(value is ErrorValue, Text(value));
        Assert.NotEqual("", Text(value));
    }

    // Ligne 1 : deux pièces (relevé : la seconde est le fichier réservé de la colonne image), Value au format du player
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task AttachmentsRead()
    {
        var (live, _) = await Live();
        var value = await live.EvalAsync(null,
            $"With({{p: LookUp({List}, ID = 1).'Pièces jointes'}}, CountRows(p) & \"|\" & First(p).DisplayName & \"|\" & First(p).Value)", false, null);
        var lu = Text(value);
        Assert.NotNull(lu);
        var parts = lu.Split('|');
        Assert.Equal("2", parts[0]);
        Assert.Equal("business-central-logo-2026.png", parts[1]);
        Assert.StartsWith($"appres://datasources/{List}/table/", parts[2]);
        Assert.Contains("/rows/1/reference/https:%2F%2F", parts[2]);
        Assert.EndsWith("%2F$value", parts[2]);
    }
}
