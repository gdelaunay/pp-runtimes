// Web API sur une base en mémoire : schéma de l'app Donnees (fixtures/Donnees.msapr), données de fixtures/data
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DataWorld.Schema;
using DataWorld.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace DataWorld.Tests;

public sealed class WebApiTests : IAsyncLifetime
{
    static readonly string Fixtures = Path.Combine(AppContext.BaseDirectory, "fixtures");

    Database _db = null!;
    WebApplication _app = null!;
    HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        _db = Database.Open(":memory:");
        foreach (var table in Msapr.Tables(Path.Combine(Fixtures, "Donnees.msapr"))) _db.Import(table);
        Seed.Load(_db, Path.Combine(Fixtures, "data"));
        _app = Server.Create(_db, web => web.UseTestServer());
        await _app.StartAsync();
        _http = _app.GetTestClient();
        _http.BaseAddress = new Uri("http://localhost/api/data/v9.2/");
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        _db.Dispose();
    }

    async Task<JsonObject> Get(string url)
    {
        using var response = await _http.GetAsync(url);
        var json = (JsonObject)JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.True(response.IsSuccessStatusCode, json.ToJsonString());
        return json;
    }

    async Task<List<string?>> Codes(string query) =>
        [.. ((JsonArray)(await Get($"pptst_ppprojets?$select=pptst_code&{query}"))["value"]!).Select(r => (string?)r!["pptst_code"])];

    async Task<Guid> Create(string set, object body)
    {
        using var response = await _http.PostAsJsonAsync(set, body);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return Guid.Parse(response.Headers.GetValues("OData-EntityId").Single().Split('(', ')')[1]);
    }

    static async Task<string> Message(HttpResponseMessage response) =>
        (string)JsonNode.Parse(await response.Content.ReadAsStringAsync())!["error"]!["message"]!;

    [Fact]
    public void Schema()
    {
        var projet = _db.Table("pptst_ppprojet")!;
        Assert.Equal("pptst_ppprojets", projet.EntitySet);
        Assert.Equal(Kind.Date, projet.Attribute("pptst_datedebut")!.Kind);
        Assert.Equal(Kind.Choices, projet.Attribute("pptst_tags")!.Kind);
        Assert.True(projet.Attribute("pptst_fxtexte")!.Computed);
        Assert.Contains(projet.Attribute("pptst_statut")!.Options!, o => o.Label == "Actif");
        Assert.Null(projet.Attribute("pptst_clientname"));
        var tache = _db.Table("pptst_pptache")!;
        Assert.Contains(tache.Lookups, l => l is { Attribute: "pptst_projet", Target: "pptst_ppprojet", Navigation: "pptst_Projet", Delete: "Cascade" });
    }

    // Schéma additif : même table importée à nouveau sans changement ; colonne d'un autre type refusée
    [Fact]
    public void Merge()
    {
        var meta = Msapr.Tables(Path.Combine(Fixtures, "Donnees.msapr")).First(t => (string?)t["LogicalName"] == "pptst_pptache");
        _db.Import(meta);
        Assert.Equal(Kind.Text, _db.Table("pptst_pptache")!.Attribute("pptst_titre")!.Kind);
        var added = (JsonObject)meta.DeepClone();
        ((JsonArray)added["Attributes"]!).Add(new JsonObject { ["LogicalName"] = "pptst_nouvelle", ["AttributeType"] = "Integer" });
        _db.Import(added);
        Assert.Equal(Kind.Integer, _db.Table("pptst_pptache")!.Attribute("pptst_nouvelle")!.Kind);
        var conflict = (JsonObject)meta.DeepClone();
        ((JsonArray)conflict["Attributes"]!).OfType<JsonObject>().First(a => (string?)a["LogicalName"] == "pptst_titre")["AttributeType"] = "Integer";
        Assert.Throws<InvalidDataException>(() => _db.Import(conflict));
    }

    [Fact]
    public async Task SeedData()
    {
        var projet = (await Get("pptst_ppprojets?$filter=pptst_code eq 'DATA-001'"))["value"]![0]!;
        Assert.Equal(144950001, (int)projet["pptst_statut"]!);
        Assert.Equal("144950000,144950001", (string?)projet["pptst_tags"]);
        Assert.Equal("2026-11-01", (string?)projet["pptst_datedebut"]);
        Assert.True((bool)projet["pptst_actif"]!);
        Assert.Equal(0, (int)projet["statecode"]!);
        Assert.Equal(1, (int)projet["statuscode"]!);
        var taches = await Get($"pptst_pptaches?$filter=_pptst_projet_value eq {projet["pptst_ppprojetid"]}");
        Assert.Equal(2, ((JsonArray)taches["value"]!).Count);
    }

    [Fact]
    public void SeedErrors()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "PPProjet.yaml"), "Records:\n  - Nom: X\n    Statut: Inconnu\n    Inconnue: 1\n");
            File.WriteAllText(Path.Combine(dir.FullName, "pptst_pptache.csv"), "pptst_titre,pptst_projet\nT,Absent\n");
            var e = Assert.Throws<InvalidDataException>(() => Seed.Load(_db, dir.FullName));
            Assert.Contains("choix inconnu « Inconnu »", e.Message);
            Assert.Contains("Inconnue : colonne inconnue", e.Message);
            Assert.Contains("aucune ligne de pptst_ppprojet pour Absent", e.Message);
        }
        finally { dir.Delete(true); }
    }

    // Comme Dataverse : sans casse ni accents, colonne vide différente de toute valeur, ni inférieure ni supérieure
    [Fact]
    public async Task Filters()
    {
        Assert.Equal(["DATA-001"], await Codes("$filter=pptst_nom eq 'DONNEES'"));
        Assert.Equal(["DATA-001"], await Codes("$filter=startswith(pptst_nom,'don')"));
        Assert.Equal(["P1"], await Codes("$filter=contains(pptst_nom,'LPH')"));
        Assert.Equal(["P1"], await Codes("$filter=pptst_priorite ne 3"));
        Assert.Equal(["P1"], await Codes("$filter=not (pptst_priorite eq 3)"));
        Assert.Empty(await Codes("$filter=pptst_priorite lt 10 and pptst_priorite gt 3"));
        Assert.Equal(["P1"], await Codes("$filter=pptst_priorite eq null"));
        Assert.Equal(["DATA-001"], await Codes("$filter=pptst_datedebut ge 2026-11-01 or pptst_code eq 'X'"));
        Assert.Equal(["P1"], await Codes("$filter=pptst_statut eq 144950003"));
        Assert.Equal(["DATA-001"], await Codes("$filter=pptst_code eq 'it''s' or pptst_code eq 'DATA-001'"));
    }

    // Vide avant les valeurs, après en ordre décroissant
    [Fact]
    public async Task OrderAndPages()
    {
        Assert.Equal(["P1", "DATA-001"], await Codes("$orderby=pptst_priorite"));
        Assert.Equal(["DATA-001", "P1"], await Codes("$orderby=pptst_priorite desc"));
        Assert.Equal(["P1"], await Codes("$orderby=pptst_nom&$top=1"));
        _http.DefaultRequestHeaders.Add("Prefer", "odata.maxpagesize=1");
        var first = await Get("pptst_ppprojets?$select=pptst_code&$orderby=pptst_code");
        Assert.Single((JsonArray)first["value"]!);
        var next = await Get((string)first["@odata.nextLink"]!);
        Assert.Equal("P1", (string?)next["value"]![0]!["pptst_code"]);
        Assert.Null(next["@odata.nextLink"]);
    }

    [Fact]
    public async Task Aggregates()
    {
        var result = (await Get("pptst_ppprojets?$apply=filter(pptst_priorite ne null)/aggregate(pptst_priorite with sum as s,pptst_priorite with max as m,$count as n)"))["value"]![0]!;
        Assert.Equal(3, (long)result["s"]!);
        Assert.Equal(3, (long)result["m"]!);
        Assert.Equal(1, (long)result["n"]!);
    }

    [Fact]
    public async Task Errors()
    {
        using var unknown = await _http.GetAsync("pptst_ppprojets?$select=inconnue");
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Contains("inconnue", await Message(unknown));
        using var set = await _http.GetAsync("inconnus");
        Assert.Equal(HttpStatusCode.NotFound, set.StatusCode);
        using var tooLong = await _http.PostAsJsonAsync("pptst_ppprojets", new Dictionary<string, object> { ["pptst_code"] = new string('x', 1000) });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Contains("maximum allowed length", await Message(tooLong));
        using var option = await _http.PostAsJsonAsync("pptst_ppprojets", new Dictionary<string, object> { ["pptst_statut"] = 1 });
        Assert.Contains("outside the valid range", await Message(option));
        using var range = await _http.PostAsJsonAsync("pptst_ppprojets", new Dictionary<string, object> { ["pptst_priorite"] = 99 });
        Assert.Contains("outside the valid range", await Message(range));
        using var missing = await _http.PostAsJsonAsync("pptst_pptaches",
            new Dictionary<string, object> { ["pptst_Projet@odata.bind"] = $"/pptst_ppprojets({Guid.NewGuid()})" });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Contains("Does Not Exist", await Message(missing));
    }

    [Fact]
    public async Task Writes()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "pptst_ppprojets?$select=pptst_nom,pptst_actif,statuscode")
        {
            Content = JsonContent.Create(new Dictionary<string, object> { ["pptst_nom"] = "Nouveau", ["pptst_taux"] = 1.23456 }),
        };
        request.Headers.Add("Prefer", "return=representation");
        using var created = await _http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var row = JsonNode.Parse(await created.Content.ReadAsStringAsync())!;
        Assert.True((bool)row["pptst_actif"]!);
        var id = Guid.Parse((string)row["pptst_ppprojetid"]!);
        Assert.Equal(1.235, (double)(await Get($"pptst_ppprojets({id})?$select=pptst_taux"))["pptst_taux"]!);

        // statuscode : statecode de son état ; etag vérifié
        var etag = (string)(await Get($"pptst_ppprojets({id})"))["@odata.etag"]!;
        var patch = new HttpRequestMessage(HttpMethod.Patch, $"pptst_ppprojets({id})") { Content = JsonContent.Create(new { statuscode = 2 }) };
        patch.Headers.IfMatch.ParseAdd(etag);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.SendAsync(patch)).StatusCode);
        Assert.Equal(1, (int)(await Get($"pptst_ppprojets({id})"))["statecode"]!);
        var stale = new HttpRequestMessage(HttpMethod.Patch, $"pptst_ppprojets({id})") { Content = JsonContent.Create(new { pptst_nom = "X" }) };
        stale.Headers.IfMatch.ParseAdd(etag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await _http.SendAsync(stale)).StatusCode);

        // If-Match * : jamais de création ; sans If-Match : création (upsert)
        var absent = Guid.NewGuid();
        var update = new HttpRequestMessage(HttpMethod.Patch, $"pptst_ppprojets({absent})") { Content = JsonContent.Create(new { pptst_nom = "U" }) };
        update.Headers.IfMatch.ParseAdd("*");
        Assert.Equal(HttpStatusCode.NotFound, (await _http.SendAsync(update)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.PatchAsJsonAsync($"pptst_ppprojets({absent})", new { pptst_nom = "U" })).StatusCode);
        Assert.Equal("U", (string?)(await Get($"pptst_ppprojets({absent})"))["pptst_nom"]);
    }

    // Lookup posé par @odata.bind, vidé par $ref ; suppression en cascade des lignes liées
    [Fact]
    public async Task Lookups()
    {
        var projet = await Create("pptst_ppprojets", new { pptst_nom = "Parent" });
        var tache = await Create("pptst_pptaches", new Dictionary<string, object> { ["pptst_titre"] = "T", ["pptst_Projet@odata.bind"] = $"/pptst_ppprojets({projet})" });
        Assert.Equal(projet.ToString(), (string?)(await Get($"pptst_pptaches({tache})"))["_pptst_projet_value"]);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"pptst_pptaches({tache})/pptst_Projet/$ref")).StatusCode);
        Assert.Null((await Get($"pptst_pptaches({tache})"))["_pptst_projet_value"]);

        await _http.PatchAsJsonAsync($"pptst_pptaches({tache})", new Dictionary<string, object> { ["pptst_Projet@odata.bind"] = $"/pptst_ppprojets({projet})" });
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"pptst_ppprojets({projet})")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"pptst_pptaches({tache})")).StatusCode);
    }
}
