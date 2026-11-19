// Tables de l'app Donnees lues en direct (Data/Dataverse), dans l'environnement de PP_CANVAS_ENV (Live)
using System.Net.Http.Json;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class DataverseTests
{
    // Runtime sur l'environnement ; scripts : formules des étapes (types des variables)
    static Runtime Live(params string[] scripts)
    {
        var app = Fixtures.Load("Donnees");
        var context = RunContext.Empty with { Store = new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Tables)!), app.Data).Store };
        return new Runtime(app, scripts.Select(s => new Script(s)), context);
    }

    static async Task<FormulaValue> Eval(string formula) => await Live().EvalAsync(null, formula, true, null);

    static string? Text(FormulaValue value) => value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString();

    static void AssertTrue(FormulaValue value) =>
        Assert.True(value is BooleanValue { Value: true }, value is ErrorValue e ? Runtime.Errors(e) : value.ToObject()?.ToString());

    [LiveFact]
    public async Task Rows() => AssertTrue(await Eval("!IsEmpty('Projets pp')"));

    // CountRows d'une table entière : décompte en cache de Dataverse (RetrieveTotalRecordCount), peut-être en retard (0)
    [LiveFact]
    public async Task CachedCount() => AssertTrue(await Eval("CountRows('Projets pp') >= 0"));

    // Choix, choix multiple, date et date et heure de DATA-001
    [LiveFact]
    public async Task Values()
    {
        var value = await Eval("""
            With({p: LookUp('Projets pp', 'Code (maker)' = "DATA-001")},
                p.Statut = 'Statut (Projets pp)'.Actif && CountRows(p.Tags) = 2 && p.'Date de début' = Date(2026, 11, 1))
            """);
        AssertTrue(value);
    }

    // Lookup vers une ligne lue dans la table liée, relation 1-N
    [LiveFact]
    public async Task Links()
    {
        var value = await Eval("""
            CountRows(Filter('Tâches pp', !IsBlank(Projet) && Projet.Nom = LookUp('Projets pp', 'Projet pp' = Projet.'Projet pp').Nom))
                = CountRows(Filter('Tâches pp', !IsBlank(Projet)))
            """);
        AssertTrue(value);
    }

    // Lignes créées par le test (code unique), relues sur le serveur (Refresh), supprimées à la fin
    [LiveFact]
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

    // Pièces jointes (notes) : jointes à la création, relues {AbsoluteUri, DisplayName, Id, Value}, retirées par Patch
    [LiveFact]
    public async Task Attachments()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        const string Dropped = "appres://blobmanager/0123/1";
        string[] steps =
        [
            $$"""Collect('Projets pp', {Nom: "Runtime", 'Code (maker)': "{{code}}", Attachments: Table({DisplayName: "a.txt", Value: "{{Dropped}}"})})""",
            $$"""
            With({a: LookUp('Projets pp', 'Code (maker)' = "{{code}}").Attachments},
                CountRows(a) = 1 && First(a).DisplayName = "a.txt" && StartsWith(First(a).Value, "appres://datasources/Projets%20pp/table/pptst_ppprojet/rows/")
                && EndsWith(First(a).AbsoluteUri, "%29?%24select=documentbody%2Cmimetype") && !IsBlank(First(a).Id))
            """,
            // Sortie du contrôle Attachments (Name, Value) : a.txt retirée, b.txt jointe
            $$"""With({p: LookUp('Projets pp', 'Code (maker)' = "{{code}}")}, Patch('Projets pp', p, {Attachments: Table({Name: "b.txt", Value: "{{Dropped}}"})}))""",
            $$"""With({a: LookUp('Projets pp', 'Code (maker)' = "{{code}}").Attachments}, CountRows(a) = 1 && First(a).DisplayName = "b.txt")""",
            $$"""With({p: LookUp('Projets pp', 'Code (maker)' = "{{code}}")}, Patch('Projets pp', p, {Attachments: Filter(p.Attachments, false)}))""",
            $$"""IsEmpty(LookUp('Projets pp', 'Code (maker)' = "{{code}}").Attachments)""",
        ];
        string[] cleanup = [$$"""RemoveIf('Projets pp', 'Code (maker)' = "{{code}}")"""];
        var app = Fixtures.Load("Donnees");
        var context = RunContext.Empty with
        {
            Store = new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Tables)!), app.Data).Store,
            Blob = uri => uri == Dropped ? ("http://hote/blob/1", "a.txt", "text/plain", "bonjour"u8.ToArray()) : null,
        };
        var runtime = new Runtime(app, steps.Concat(cleanup).Select(s => new Script(s)), context);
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
    }

    // Ligne supprimée entre-temps puis écrite avec un lookup vidé : recréée par l'upsert (PATCH), lookup vide, sans erreur
    [LiveFact]
    public async Task RecreatedRowClearedLookup()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] steps =
        [
            $$"""Collect('Projets pp', {Nom: "Runtime", 'Code (maker)': "{{code}}"})""",
            $$"""Set(gTache, Collect('Tâches pp', {Titre: "{{code}}", Projet: LookUp('Projets pp', 'Code (maker)' = "{{code}}")}))""",
            "Remove('Tâches pp', gTache)",
            $$"""Patch('Tâches pp', gTache, {Titre: "{{code}}-2", Projet: Blank()})""",
            "Refresh('Tâches pp')",
            $$"""With({t: LookUp('Tâches pp', Titre = "{{code}}-2")}, !IsBlank(t) && IsBlank(t.Projet))""",
        ];
        string[] cleanup = [$$"""RemoveIf('Tâches pp', StartsWith(Titre, "{{code}}"))""", $$"""RemoveIf('Projets pp', 'Code (maker)' = "{{code}}")"""];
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
    }

    // Colonne image (Photo, sans format réel) : image envoyée par la Web API sur une ligne créée par le test, lue par le store
    // (version, octets) et par le moteur (URL) ; Dataverse rend une miniature carrée (8×4 → 4×4), le format réel retombe sur elle
    [LiveFact]
    public async Task SourceImage()
    {
        var url = new Uri(LiveFactAttribute.Url(LiveFactAttribute.Tables)!);
        // Dataworld ne stocke pas d'images (version toujours vide) : rien à vérifier
        if (url.IsLoopback) return;
        var app = Fixtures.Load("Donnees");
        var source = app.Data.Sources.Single(s => s.Name == "Projets pp");
        var store = new Dataverse(url, app.Data).Store(source);
        var png = Fixtures.Load("Runtime").Media.Single(m => m.Name == "banniere").Content!;
        var key = (Guid)(await store.InsertAsync(new Dictionary<string, object?> { ["pptst_nom"] = $"RT-{Guid.NewGuid():N}"[..12] }))[source.PrimaryKey!];
        try
        {
            using (var http = new HttpClient(new TokenHandler(new Azure.Identity.DefaultAzureCredential(), $"{url.GetLeftPart(UriPartial.Authority)}/.default")))
            {
                var body = JsonContent.Create(new Dictionary<string, string> { ["pptst_photo"] = Convert.ToBase64String(png) });
                using var response = await http.PatchAsync($"{url.GetLeftPart(UriPartial.Authority)}/api/data/v9.2/{source.EntitySet}({key})", body);
                response.EnsureSuccessStatusCode();
            }
            var row = (await store.QueryAsync(new TableQuery(new Comparison(source.PrimaryKey!, Op.Eq, key), [], null), 1)).Rows.Single();
            Assert.IsType<SourceImage>(row["pptst_photo"]);
            Assert.Equal(new ImageInfo(4, 4, 1), ImageInfo.Decode(await store.ImageAsync(key, "pptst_photo", false)));
            Assert.Equal(new ImageInfo(4, 4, 1), ImageInfo.Decode(await store.ImageAsync(key, "pptst_photo", true)));

            var runtime = new Runtime(app, null, RunContext.Empty with { Store = new Dataverse(url, app.Data).Store, ImageUrl = l => $"{l.Key}/{l.Full}" });
            var photo = await runtime.EvalAsync(null, $"LookUp('Projets pp', 'Projet pp' = GUID(\"{key}\")).Photo", false, null);
            Assert.Equal($"{key}/False", Assert.IsType<StringValue>(((RecordValue)photo).GetField("Value")).Value);
            Assert.Equal($"{key}/True", Assert.IsType<StringValue>(((RecordValue)photo).GetField("Full")).Value);
        }
        finally
        {
            await store.DeleteAsync(key);
        }
    }

    // Délégation : mêmes lignes filtrées, recherchées, triées et comptées par Dataverse et par la table simulée (Data/MemoryStore),
    // qui doit donner le même résultat (casse, accents, colonnes et choix vides, Not, in, ordre des colonnes vides, agrégats)
    [LiveFact]
    public async Task DelegationMatchesMemory()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] rows =
        [
            $$"""{Nom: "Alpha", 'Code (maker)': "{{code}}-1", pptst_priorite: 1, Statut: 'Statut (Projets pp)'.Actif, 'Date de début': Date(2026, 11, 1)}""",
            $$"""{Nom: "alpha", 'Code (maker)': "{{code}}-2", pptst_priorite: 2}""",
            $$"""{Nom: "Beta", 'Code (maker)': "{{code}}-3", Statut: 'Statut (Projets pp)'.'En pause', 'Date de début': Date(2026, 12, 1)}""",
            $$"""{Nom: "Élan", 'Code (maker)': "{{code}}-4", pptst_priorite: 10}""",
        ];
        string[] conditions =
        [
            "Nom = \"alpha\"", "Nom <> \"Alpha\"", "StartsWith(Nom, \"AL\")", "Nom = \"Elan\"", "\"LPH\" in Nom",
            "Nom in [\"ALPHA\", \"beta\"]", "Nom in Filter([\"x\"], false)",
            "pptst_priorite > 1", "pptst_priorite <> 1", "IsBlank(pptst_priorite)", "!(pptst_priorite = 1)",
            "!IsBlank(Statut)", "Statut = 'Statut (Projets pp)'.Actif", "Statut <> 'Statut (Projets pp)'.Actif",
            "'Date de début' >= Date(2026, 11, 15)", "'Date de début' <> Date(2026, 11, 1)",
        ];
        // Lignes du test (F), dans l'ordre donné par la source ; critère final sur le code pour départager les égalités
        var table = $$"""Filter('Projets pp', StartsWith('Code (maker)', "{{code}}"))""";
        string Codes(string rows) => $"Concat({rows}, Right('Code (maker)', 1), \",\")";
        string[] formulas =
        [
            .. conditions.Select(c => Codes($"SortByColumns(Filter({table}, {c}), pptst_code)")),
            Codes($"SortByColumns(Search({table}, \"LPH\", Nom), pptst_code)"),
            Codes($"SortByColumns({table}, pptst_nom, SortOrder.Ascending, pptst_code, SortOrder.Descending)"),
            Codes($"SortByColumns({table}, pptst_priorite, SortOrder.Ascending, pptst_code)"),
            Codes($"SortByColumns({table}, pptst_priorite, SortOrder.Descending, pptst_code)"),
            Codes($"SortByColumns({table}, pptst_datedebut, SortOrder.Descending, pptst_code)"),
            Codes($"FirstN(SortByColumns({table}, pptst_priorite, SortOrder.Descending), 2)"),
            $"Text(CountRows(Filter({table}, \"lph\" in Nom)))",
            $"Text(CountIf({table}, pptst_priorite > 1))",
            // Colonne entière avec une ligne vide : moyenne tronquée (13 / 3)
            $"Text(Sum({table}, pptst_priorite)) & \",\" & Text(Average({table}, pptst_priorite)) & \",\" & Text(Min({table}, pptst_priorite)) & \",\" & Text(Max({table}, pptst_priorite))",
            $"Text(Sum(Filter({table}, Nom = \"alpha\"), pptst_priorite))",
            $"Text(IsBlank(Max(Filter({table}, Nom = \"Beta\"), pptst_priorite))) & \",\" & Text(IsError(Average(Filter({table}, Nom = \"x\"), pptst_priorite)))",
        ];
        string cleanup = $$"""RemoveIf('Projets pp', StartsWith('Code (maker)', "{{code}}"))""";
        var live = Live([.. rows.Select(r => $"Collect('Projets pp', {r})"), cleanup, .. formulas]);
        try
        {
            foreach (var row in rows) Assert.IsNotType<ErrorValue>(await live.EvalAsync(null, $"Collect('Projets pp', {row})", true, null));
            var app = Fixtures.Load("Donnees");
            var store = new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Tables)!), app.Data).Store(app.Data.Sources.First(s => s.Name == "Projets pp"));
            var data = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>
            {
                ["Projets pp"] = (await store.QueryAsync(new TableQuery(new StartsWith("pptst_code", code), [], 500), 500)).Rows,
            };
            var memory = new Runtime(app, formulas.Select(f => new Script(f)), RunContext.Empty with { Data = data });
            var differences = new List<string>();
            foreach (var formula in formulas)
            {
                var expected = await live.EvalAsync(null, formula, false, null);
                var actual = await memory.EvalAsync(null, formula, false, null);
                if (!(expected is StringValue e && actual is StringValue a && e.Value == a.Value))
                    differences.Add($"{formula.Replace(table, "F")} : Dataverse [{Text(expected)}], mémoire [{Text(actual)}]");
            }
            Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));
        }
        finally
        {
            await live.EvalAsync(null, cleanup, true, null);
        }
    }

    // Écriture refusée par le serveur (lookup vers une ligne supprimée) : erreur ErrorKind.Sync, dans Errors
    [LiveFact]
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
