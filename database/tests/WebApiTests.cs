// Web API sur une base en mémoire : schéma de l'app Donnees (fixtures/Donnees.msapr), données de fixtures/data
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Dataworld.Schema;
using Dataworld.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace Dataworld.Tests;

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

    [Theory]
    [InlineData("localhost", null, HttpStatusCode.OK)]
    [InlineData("localhost", "http://localhost:5173", HttpStatusCode.OK)]
    [InlineData("evil.example", null, HttpStatusCode.Forbidden)]
    [InlineData("localhost", "https://evil.example", HttpStatusCode.Forbidden)]
    public async Task LocalOnly(string host, string? origin, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "pptst_ppprojets?$top=1");
        request.Headers.Host = host;
        if (origin != null) request.Headers.Add("Origin", origin);
        using var response = await _http.SendAsync(request);
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public void Schema()
    {
        var projet = _db.Table("pptst_ppprojet")!;
        Assert.Equal("pptst_ppprojets", projet.EntitySet);
        Assert.Equal("pptst_PpProjet", projet.SchemaName);
        Assert.Equal(Kind.Date, projet.Attribute("pptst_datedebut")!.Kind);
        Assert.Equal(Kind.Choices, projet.Attribute("pptst_tags")!.Kind);
        Assert.True(projet.Attribute("pptst_fxtexte")!.Computed);
        Assert.Contains(projet.Attribute("pptst_statut")!.Options!, o => o.Label == "Actif");
        Assert.Null(projet.Attribute("pptst_clientname"));
        // Image non stockée : sa version seule, lue vide (le client sait ainsi qu'il n'y a pas d'image)
        Assert.Null(projet.Attribute("pptst_photo"));
        Assert.True(projet.Attribute("pptst_photo_timestamp")!.Computed);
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

    // Base rouverte, .msapr dont une colonne a changé de type : la colonne est recréée avec le nouveau type, vide
    [Fact]
    public void ChangedTypeRecreated()
    {
        var file = Path.Combine(Path.GetTempPath(), $"dataworld-{Guid.NewGuid():N}.db");
        var meta = Msapr.Tables(Path.Combine(Fixtures, "Donnees.msapr")).First(t => (string?)t["LogicalName"] == "pptst_pptache");
        try
        {
            using (var db = Database.Open(file))
            {
                db.Import(meta);
                db.Execute("INSERT INTO pptst_pptache (pptst_pptacheid, pptst_titre) VALUES (x'00', 'a')");
            }
            var changed = (JsonObject)meta.DeepClone();
            ((JsonArray)changed["Attributes"]!).OfType<JsonObject>().First(a => (string?)a["LogicalName"] == "pptst_titre")["AttributeType"] = "Integer";
            using (var db = Database.Open(file))
            {
                db.Import(changed);
                Assert.Equal(Kind.Integer, db.Table("pptst_pptache")!.Attribute("pptst_titre")!.Kind);
                using var command = db.Command("SELECT type FROM pragma_table_info('pptst_pptache') WHERE name = 'pptst_titre'");
                Assert.Equal("INTEGER", command.ExecuteScalar());
                using var value = db.Command("SELECT pptst_titre FROM pptst_pptache");
                Assert.Equal(DBNull.Value, value.ExecuteScalar());
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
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
        Assert.Null((await Get("pptst_ppprojets?$select=pptst_photo_timestamp"))["value"]![0]!["pptst_photo_timestamp"]);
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

    // Décompte d'une table entière (CountRows de Power Apps) : exact, table inconnue absente
    [Fact]
    public async Task TotalRecordCount()
    {
        var all = ((JsonArray)(await Get("pptst_ppprojets?$select=pptst_ppprojetid"))["value"]!).Count;
        var counts = (await Get("RetrieveTotalRecordCount(EntityNames=[\"pptst_ppprojet\",\"inconnue\"])"))["EntityRecordCountCollection"]!;
        Assert.Equal(["pptst_ppprojet"], ((JsonArray)counts["Keys"]!).Select(k => (string?)k));
        Assert.Equal(all, (long)counts["Values"]![0]!);
    }

    // Notes (annotation) : document lié à une ligne, lu et vidé comme le player, supprimé avec la ligne (cascade)
    [Fact]
    public async Task Annotations()
    {
        var row = await Create("pptst_ppprojets", new Dictionary<string, object?> { ["pptst_nom"] = "Notes" });
        var body = Convert.ToBase64String("bonjour"u8.ToArray());
        var note = await Create("annotations", new Dictionary<string, object?>
        {
            ["subject"] = "a.txt",
            ["filename"] = "a.txt",
            ["mimetype"] = "text/plain",
            ["documentbody"] = body,
            ["objectid_pptst_ppprojet@odata.bind"] = $"/pptst_ppprojets({row})",
        });
        var notes = (JsonArray)(await Get($"annotations?$select=annotationid,filename&$filter=_objectid_value eq {row} and isdocument eq true&$orderby=createdon"))["value"]!;
        Assert.Single(notes);
        Assert.Equal("a.txt", (string?)notes[0]!["filename"]);
        var read = await Get($"annotations({note})?$select=documentbody,mimetype");
        Assert.Equal(body, (string?)read["documentbody"]);
        Assert.Equal("text/plain", (string?)read["mimetype"]);
        // retrait : la note reste, vidée de son document (isdocument faux)
        using var patch = await _http.PatchAsJsonAsync($"annotations({note})", new Dictionary<string, object?> { ["documentbody"] = null, ["filename"] = null });
        Assert.Equal(HttpStatusCode.NoContent, patch.StatusCode);
        Assert.False((bool)(await Get($"annotations({note})"))["isdocument"]!);
        Assert.Empty((JsonArray)(await Get($"annotations?$filter=_objectid_value eq {row} and isdocument eq true"))["value"]!);
        // suppression de la ligne : ses notes suivent
        using var delete = await _http.DeleteAsync($"pptst_ppprojets({row})");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using var gone = await _http.GetAsync($"annotations({note})");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task Errors()
    {
        using var unknown = await _http.GetAsync("pptst_ppprojets?$select=inconnue");
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Contains("inconnue", await Message(unknown));
        using var date = await _http.GetAsync("pptst_ppprojets?$filter=createdon gt 2024-13-45T99:99");
        Assert.Equal(HttpStatusCode.BadRequest, date.StatusCode);
        Assert.NotEmpty(await Message(date));
        using var fraction = await _http.GetAsync("pptst_ppprojets?$filter=pptst_statut eq 1.5");
        Assert.Equal(HttpStatusCode.BadRequest, fraction.StatusCode);
        Assert.Contains("incompatible types", await Message(fraction));
        using var array = await _http.PostAsJsonAsync("pptst_ppprojets", new[] { 1 });
        Assert.Equal(HttpStatusCode.BadRequest, array.StatusCode);
        Assert.Equal("JSON object expected.", await Message(array));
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

    // Requêtes de pp data (pp-toolkit, core/data.mjs : readTable, tableCache)
    [Fact]
    public async Task EntityDefinitions()
    {
        var table = await Get("EntityDefinitions(LogicalName='pptst_pptache')?$select=LogicalName,SchemaName,EntitySetName,PrimaryIdAttribute,PrimaryNameAttribute"
            + "&$expand=Attributes($select=LogicalName,SchemaName,AttributeTypeName,IsValidForCreate,IsValidForUpdate,IsCustomAttribute,AttributeOf)"
            + ",Keys($select=KeyAttributes,EntityKeyIndexStatus)"
            + ",ManyToOneRelationships($select=ReferencingAttribute,ReferencedEntity,ReferencingEntityNavigationPropertyName)"
            + ",ManyToManyRelationships($select=SchemaName,Entity1LogicalName,Entity2LogicalName,Entity1NavigationPropertyName,Entity2NavigationPropertyName)");
        Assert.Equal("pptst_pptaches", (string?)table["EntitySetName"]);
        Assert.Null(table["Description"]);
        var titre = ((JsonArray)table["Attributes"]!).Single(a => (string?)a!["LogicalName"] == "pptst_titre")!;
        Assert.Equal("StringType", (string?)titre["AttributeTypeName"]!["Value"]);
        Assert.Null(titre["MaxLength"]);
        Assert.Empty((JsonArray)table["Keys"]!);
        Assert.Contains((JsonArray)table["ManyToOneRelationships"]!, r => (string?)r!["ReferencingEntityNavigationPropertyName"] == "pptst_Projet");

        var picklists = (JsonArray)(await Get("EntityDefinitions(LogicalName='pptst_ppprojet')/Attributes/Microsoft.Dynamics.CRM.PicklistAttributeMetadata?$select=LogicalName&$expand=OptionSet"))["value"]!;
        var statut = picklists.Single(a => (string?)a!["LogicalName"] == "pptst_statut")!;
        Assert.Contains((JsonArray)statut["OptionSet"]!["Options"]!, o => (int)o!["Value"]! == 144950001);
        var booleans = (JsonArray)(await Get("EntityDefinitions(LogicalName='pptst_ppprojet')/Attributes/Microsoft.Dynamics.CRM.BooleanAttributeMetadata?$select=LogicalName&$expand=OptionSet"))["value"]!;
        Assert.NotNull(booleans.Single(a => (string?)a!["LogicalName"] == "pptst_actif")!["OptionSet"]!["TrueOption"]);

        var bySet = (JsonArray)(await Get("EntityDefinitions?$select=LogicalName&$filter=EntitySetName eq 'pptst_ppprojets'"))["value"]!;
        Assert.Equal("pptst_ppprojet", (string?)bySet.Single()!["LogicalName"]);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("EntityDefinitions(LogicalName='inconnue')")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _http.PostAsJsonAsync("EntityDefinitions", new { })).StatusCode);
    }

    // Contexte de solution de pp-toolkit (core/tables.mjs : solutionContext), déduit du schéma
    [Fact]
    public async Task Platform()
    {
        var solution = (await Get("solutions?$filter=uniquename%20eq%20'pptst'&$select=uniquename&$expand=publisherid($select=customizationprefix,customizationoptionvalueprefix)"))["value"]![0]!;
        Assert.Equal("pptst", (string?)solution["uniquename"]);
        Assert.Equal("pptst", (string?)solution["publisherid"]!["customizationprefix"]);
        Assert.Equal(14495, (int)solution["publisherid"]!["customizationoptionvalueprefix"]!);
        Assert.Equal(1033, (int)(await Get("organizations?$select=languagecode"))["value"]![0]!["languagecode"]!);
        Assert.Contains(1033, ((JsonArray)(await Get("RetrieveProvisionedLanguages()"))["RetrieveProvisionedLanguages"]!).Select(l => (int)l!));
    }

    // Lecture de pp data pull : lookup développé, valeurs mises en forme
    [Fact]
    public async Task ExpandAndFormatted()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "pptst_pptaches?$select=pptst_titre,_pptst_projet_value&$expand=pptst_Projet($select=pptst_code)&$filter=pptst_titre eq 'Publier'");
        request.Headers.Add("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
        using var response = await _http.SendAsync(request);
        var tache = JsonNode.Parse(await response.Content.ReadAsStringAsync())!["value"]![0]!;
        Assert.Equal("P1", (string?)tache["pptst_Projet"]!["pptst_code"]);
        Assert.Equal("Alpha", (string?)tache["_pptst_projet_value@OData.Community.Display.V1.FormattedValue"]);

        request = new HttpRequestMessage(HttpMethod.Get, "pptst_ppprojets?$select=pptst_statut,pptst_tags,pptst_actif&$filter=pptst_code eq 'DATA-001'");
        request.Headers.Add("Prefer", "odata.include-annotations=*");
        using var formatted = await _http.SendAsync(request);
        var projet = JsonNode.Parse(await formatted.Content.ReadAsStringAsync())!["value"]![0]!;
        Assert.Equal("Actif", (string?)projet["pptst_statut@OData.Community.Display.V1.FormattedValue"]);
        Assert.Equal("A; B", (string?)projet["pptst_tags@OData.Community.Display.V1.FormattedValue"]);
    }

    // pp data push : If-None-Match (création seulement), If-Match (modification seulement)
    [Fact]
    public async Task CreateOnly()
    {
        var id = Guid.NewGuid();
        var create = new HttpRequestMessage(HttpMethod.Patch, $"pptst_ppprojets({id})") { Content = JsonContent.Create(new { pptst_nom = "N" }) };
        create.Headers.IfNoneMatch.ParseAdd("*");
        Assert.Equal(HttpStatusCode.NoContent, (await _http.SendAsync(create)).StatusCode);
        var again = new HttpRequestMessage(HttpMethod.Patch, $"pptst_ppprojets({id})") { Content = JsonContent.Create(new { pptst_nom = "N" }) };
        again.Headers.IfNoneMatch.ParseAdd("*");
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await _http.SendAsync(again)).StatusCode);
    }

    // Lignes liées : 1-N par la propriété de navigation de la table visée (N-N : ManyToManyTests, schéma réel de l'app Dataverse)
    [Fact]
    public async Task OneToMany()
    {
        var projet = (string)(await Get("pptst_ppprojets?$filter=pptst_code eq 'DATA-001'"))["value"]![0]!["pptst_ppprojetid"]!;
        var taches = (JsonArray)(await Get($"pptst_ppprojets({projet})/pptst_pptache_projet_ppprojet?$select=pptst_titre&$orderby=pptst_titre"))["value"]!;
        Assert.Equal(["Écrire", "Relire, corriger"], taches.Select(t => (string?)t!["pptst_titre"]));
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

    // Lookup vidé par "_<lookup>_value": null, comme le player : accepté avec l'en-tête AutoDisassociate, refusé sans
    [Fact]
    public async Task LookupClearedByValueProperty()
    {
        var projet = await Create("pptst_ppprojets", new { pptst_nom = "Parent" });
        var tache = await Create("pptst_pptaches", new Dictionary<string, object> { ["pptst_titre"] = "T", ["pptst_Projet@odata.bind"] = $"/pptst_ppprojets({projet})" });
        var body = new Dictionary<string, object?> { ["_pptst_projet_value"] = null };
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PatchAsJsonAsync($"pptst_pptaches({tache})", body)).StatusCode);

        var request = new HttpRequestMessage(HttpMethod.Patch, $"pptst_pptaches({tache})") { Content = JsonContent.Create(body) };
        request.Headers.Add("AutoDisassociate", "true");
        Assert.True((await _http.SendAsync(request)).IsSuccessStatusCode);
        Assert.Null((await Get($"pptst_pptaches({tache})"))["_pptst_projet_value"]);
    }
}
