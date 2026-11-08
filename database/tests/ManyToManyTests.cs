// Relations N-N sur le schéma réel de l'app Dataverse (fixtures/Dataverse.msapr) : la seule relation entre deux tables de
// l'app, pptst_ppessai ↔ contact (nom d'intersection = nom de schéma = propriété de navigation des deux côtés, préfixe pptst_).
// Les formes que cette app ne porte pas (relation d'une table vers elle-même, plusieurs relations entre les mêmes deux
// tables, propriété de navigation distincte du nom d'intersection) sont ajoutées au schéma dans les tests concernés.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DataWorld.Schema;
using DataWorld.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace DataWorld.Tests;

public sealed class ManyToManyTests : IAsyncLifetime
{
    static readonly string Fixtures = Path.Combine(AppContext.BaseDirectory, "fixtures");

    // Relation réelle de l'app
    const string Intersect = "pptst_ppessai_contact";
    const string Essais = "pptst_ppessais", Contacts = "contacts";
    const string EssaiId = "pptst_ppessaiid", ContactId = "contactid";
    static readonly Guid Anne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly Guid Essai1 = Guid.Parse("22222222-2222-2222-2222-222222222222");

    Database _db = null!;
    WebApplication _app = null!;
    HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        _db = Open();
        Seed.Load(_db, Path.Combine(Fixtures, "dataverse"));
        (_app, _http) = await Serve(_db);
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        _db.Dispose();
    }

    // Base de l'app Dataverse ; inject : rapports N-N ajoutés au schéma (formes que l'app ne porte pas)
    static Database Open(Action<JsonObject>? inject = null)
    {
        var db = Database.Open(":memory:");
        foreach (var table in Msapr.Tables(Path.Combine(Fixtures, "Dataverse.msapr")))
        {
            inject?.Invoke(table);
            db.Import(table);
        }
        return db;
    }

    static void ManyToMany(JsonObject table, string schemaName, string entity1, string attribute1, string navigation1,
        string entity2, string attribute2, string navigation2, string intersect) =>
        ((JsonArray)(table["ManyToManyRelationships"] ??= new JsonArray())).Add(new JsonObject
        {
            ["SchemaName"] = schemaName, ["IntersectEntityName"] = intersect,
            ["Entity1LogicalName"] = entity1, ["Entity1IntersectAttribute"] = attribute1, ["Entity1NavigationPropertyName"] = navigation1,
            ["Entity2LogicalName"] = entity2, ["Entity2IntersectAttribute"] = attribute2, ["Entity2NavigationPropertyName"] = navigation2,
        });

    // Une seconde relation entre les mêmes deux tables (essai ↔ assistant de contact), navigation distincte de l'intersection
    static void Assistant(JsonObject table)
    {
        if ((string?)table["LogicalName"] == "contact")
            ManyToMany(table, "pptst_ppessai_assistant", "pptst_ppessai", EssaiId, "pptst_ppessai_assistant", "contact", ContactId, "pptst_assistant", "pptst_assistant");
    }

    static async Task<(WebApplication, HttpClient)> Serve(Database db)
    {
        var app = Server.Create(db, web => web.UseTestServer());
        await app.StartAsync();
        var http = app.GetTestClient();
        http.BaseAddress = new Uri("http://localhost/api/data/v9.2/");
        return (app, http);
    }

    async Task<JsonObject> Get(HttpClient http, string url)
    {
        using var response = await http.GetAsync(url);
        var json = (JsonObject)JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.True(response.IsSuccessStatusCode, $"{url} : {json.ToJsonString()}");
        return json;
    }

    async Task<Guid> Create(HttpClient http, string set, object body)
    {
        using var response = await http.PostAsJsonAsync(set, body);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return Guid.Parse(response.Headers.GetValues("OData-EntityId").Single().Split('(', ')')[1]);
    }

    // Association N-N (POST …/<navigation>/$ref) ; reference : <set>(<id>) ou URL complète
    async Task<(HttpStatusCode Status, string Body)> Associate(HttpClient http, string navigation, string set, Guid id, string reference)
    {
        using var response = await http.PostAsync($"{set}({id})/{navigation}/$ref",
            JsonContent.Create(new Dictionary<string, string> { ["@odata.id"] = $"http://localhost/api/data/v9.2/{reference}" }));
        return (response.StatusCode, response.Content.Headers.ContentLength > 0 ? await response.Content.ReadAsStringAsync() : "");
    }

    // Valeur d'une colonne des lignes associées, lues par la navigation
    async Task<List<string?>> Nav(HttpClient http, string set, Guid id, string navigation, string column) =>
        [.. ((JsonArray)(await Get(http, $"{set}({id})/{navigation}?$select={column}"))["value"]!).Select(r => (string?)r![column])];

    // Le schéma réel sert la relation N-N, avec ses vrais noms (intersection = schéma = navigation des deux côtés)
    [Fact]
    public void SchemaRelationship()
    {
        var relation = _db.ManyToMany.Single(r => r.SchemaName == Intersect);
        Assert.Equal(Intersect, relation.Intersect);
        Assert.Equal(("pptst_ppessai", EssaiId, Intersect), (relation.Entity1, relation.Attribute1, relation.Navigation1));
        Assert.Equal(("contact", ContactId, Intersect), (relation.Entity2, relation.Attribute2, relation.Navigation2));
        // les autres rapports déclarés par contact visent des tables absentes de l'app : non retenus
        Assert.Single(_db.ManyToMany, r => r.Entity1 == "contact" || r.Entity2 == "contact");
        Assert.Equal(Essais, _db.Table("pptst_ppessai")!.EntitySet);
    }

    // EntityDefinitions : ManyToManyRelationships telles que dans le .msapr (tous les rapports déclarés, vers les tables absentes compris)
    [Fact]
    public async Task EntityDefinitions()
    {
        var table = await Get(_http, $"EntityDefinitions(LogicalName='contact')?$select=LogicalName"
            + "&$expand=ManyToManyRelationships($select=SchemaName,Entity1LogicalName,Entity2LogicalName,Entity1NavigationPropertyName,Entity2NavigationPropertyName)");
        var relations = (JsonArray)table["ManyToManyRelationships"]!;
        var active = relations.Single(r => (string?)r!["SchemaName"] == Intersect)!;
        Assert.Equal("pptst_ppessai", (string?)active["Entity1LogicalName"]);
        Assert.Equal("contact", (string?)active["Entity2LogicalName"]);
        Assert.Equal(Intersect, (string?)active["Entity1NavigationPropertyName"]);
        Assert.Equal(Intersect, (string?)active["Entity2NavigationPropertyName"]);
        // rapport vers subscription : déclaré mais table absente de DataWorld (non navigable)
        Assert.Contains(relations, r => (string?)r!["SchemaName"] == "contact_subscription_association");
        Assert.Equal(5, relations.Count);
    }

    // Association, lecture des deux côtés, dissociation, doublon refusé (412, 0x80040237)
    [Fact]
    public async Task AssociateReadDissociate()
    {
        var essai = await Create(_http, Essais, new { pptst_libelle = "X" });
        var contact = await Create(_http, Contacts, new { lastname = "Clo", emailaddress1 = "clo@contoso.fr" });

        Assert.Equal(HttpStatusCode.NoContent, (await Associate(_http, Intersect, Essais, essai, $"{Contacts}({contact})")).Status);
        Assert.Equal(["Clo"], await Nav(_http, Essais, essai, Intersect, "lastname"));
        Assert.Equal(["X"], await Nav(_http, Contacts, contact, Intersect, "pptst_libelle"));

        // déjà présente : refusée, comme Dataverse
        var (again, body) = await Associate(_http, Intersect, Essais, essai, $"{Contacts}({contact})");
        Assert.Equal(HttpStatusCode.PreconditionFailed, again);
        Assert.Contains("0x80040237", body);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"{Essais}({essai})/{Intersect}({contact})/$ref")).StatusCode);
        Assert.Empty((JsonArray)(await Get(_http, $"{Essais}({essai})/{Intersect}"))["value"]!);
    }

    // Suppression d'une ligne : ses associations N-N retirées ; ligne visée absente du service : association refusée
    [Fact]
    public async Task DeleteRemovesAssociations()
    {
        Assert.Equal(["Anne"], await Nav(_http, Essais, Essai1, Intersect, "lastname"));
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"{Contacts}({Anne})")).StatusCode);
        Assert.Empty((JsonArray)(await Get(_http, $"{Essais}({Essai1})/{Intersect}"))["value"]!);

        var contact = await Create(_http, Contacts, new { lastname = "Abs" });
        await _http.DeleteAsync($"{Contacts}({contact})");
        var (status, _) = await Associate(_http, Intersect, Essais, Essai1, $"{Contacts}({contact})");
        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    // Seed : association lue des deux côtés (désignation par la table de l'autre côté)
    [Fact]
    public async Task SeedFromFixture()
    {
        Assert.Equal(["Anne"], await Nav(_http, Essais, Essai1, Intersect, "lastname"));
        Assert.Equal(["E1"], await Nav(_http, Contacts, Anne, Intersect, "pptst_libelle"));
    }

    // Seed : désignation par nom de relation (schéma, avec ou sans préfixe) et par table de l'autre côté ; ligne introuvable
    [Fact]
    public void SeedDesignation()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "contact.yaml"), "Records:\n  - emailaddress1: zoe@contoso.fr\n    lastname: Zoe\n");
            File.WriteAllText(Path.Combine(dir.FullName, "pptst_ppessai.yaml"),
                "Records:\n  - pptst_libelle: A\n    ManyToMany: { pptst_ppessai_contact: [{ emailaddress1: zoe@contoso.fr }] }\n"
                + "  - pptst_libelle: B\n    ManyToMany: { contact: [{ emailaddress1: zoe@contoso.fr }] }\n"
                + "  - pptst_libelle: C\n    ManyToMany: { ppessai_contact: [{ emailaddress1: zoe@contoso.fr }] }\n");
            Assert.Equal(4, Seed.Load(Open(), dir.FullName));

            // ligne introuvable de l'autre côté
            File.WriteAllText(Path.Combine(dir.FullName, "pptst_ppessai.yaml"),
                "Records:\n  - pptst_libelle: D\n    ManyToMany: { contact: [{ emailaddress1: personne@inconnu.fr }] }\n");
            Assert.Contains("aucune ligne de contact pour", Assert.Throws<InvalidDataException>(() => Seed.Load(Open(), dir.FullName)).Message);

            // aucune relation N-N de cette table vers la désignation inconnue
            File.WriteAllText(Path.Combine(dir.FullName, "contact.yaml"), "Records:\n  - emailaddress1: rien@x.fr\n");
            File.WriteAllText(Path.Combine(dir.FullName, "pptst_ppessai.yaml"),
                "Records:\n  - pptst_libelle: E\n    ManyToMany: { pptst_pptache: [x] }\n");
            Assert.Contains("aucune relation N-N de pptst_ppessai", Assert.Throws<InvalidDataException>(() => Seed.Load(Open(), dir.FullName)).Message);
        }
        finally { dir.Delete(true); }
    }

    // Plusieurs relations N-N entre les mêmes deux tables : la navigation les distingue ; désignation par la table : ambiguë
    [Fact]
    public async Task SeveralRelationshipsBetweenSameTables()
    {
        const string Assistants = "pptst_ppessai_assistant";
        var db = Open(Assistant);
        var (app, http) = await Serve(db);
        using (app)
        {
            var essai = await Create(http, Essais, new { pptst_libelle = "X" });
            var anne = await Create(http, Contacts, new { lastname = "Anne" });
            var boti = await Create(http, Contacts, new { lastname = "Boti" });
            // les deux relations portent chacune une association distincte
            Assert.Equal(HttpStatusCode.NoContent, (await Associate(http, Intersect, Essais, essai, $"{Contacts}({anne})")).Status);
            Assert.Equal(HttpStatusCode.NoContent, (await Associate(http, Assistants, Essais, essai, $"{Contacts}({boti})")).Status);
            Assert.Equal(["Anne"], await Nav(http, Essais, essai, Intersect, "lastname"));
            Assert.Equal(["Boti"], await Nav(http, Essais, essai, Assistants, "lastname"));
            // dissociée de la première, la seconde reste
            Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"{Essais}({essai})/{Intersect}({anne})/$ref")).StatusCode);
            Assert.Empty(await Nav(http, Essais, essai, Intersect, "lastname"));
            Assert.Equal(["Boti"], await Nav(http, Essais, essai, Assistants, "lastname"));

            // désigner la relation par la table de l'autre côté est ambiguë : deux relations vers contact ; par le nom : levée
            var dir = Directory.CreateTempSubdirectory();
            try
            {
                File.WriteAllText(Path.Combine(dir.FullName, "contact.yaml"), "Records:\n  - emailaddress1: zoe@contoso.fr\n");
                File.WriteAllText(Path.Combine(dir.FullName, "pptst_ppessai.yaml"),
                    "Records:\n  - pptst_libelle: Z\n    ManyToMany: { contact: [{ emailaddress1: zoe@contoso.fr }] }\n");
                Assert.Contains("plusieurs relations N-N vers contact",
                    Assert.Throws<InvalidDataException>(() => Seed.Load(Open(Assistant), dir.FullName)).Message);
                File.WriteAllText(Path.Combine(dir.FullName, "pptst_ppessai.yaml"),
                    "Records:\n  - pptst_libelle: Z\n    ManyToMany: { pptst_ppessai_assistant: [{ emailaddress1: zoe@contoso.fr }] }\n");
                Assert.Equal(2, Seed.Load(Open(Assistant), dir.FullName));
            }
            finally { dir.Delete(true); }
        }
    }

    // Relation d'une table vers elle-même, colonne distincte de chaque côté (comme Dataverse) ; la navigation désigne le côté
    [Fact]
    public async Task SelfRelationship()
    {
        const string Precede = "pptst_precede", Suit = "pptst_suit";
        var db = Open(table =>
        {
            if ((string?)table["LogicalName"] == "pptst_ppessai")
                ManyToMany(table, "pptst_essai_link", "pptst_ppessai", "pptst_fromid", Precede, "pptst_ppessai", "pptst_toid", Suit, "pptst_essai_link");
        });
        Seed.Load(db, Path.Combine(Fixtures, "dataverse"));
        var (app, http) = await Serve(db);
        using (app)
        {
            var a = await Create(http, Essais, new { pptst_libelle = "A" });
            var b = await Create(http, Essais, new { pptst_libelle = "B" });
            Assert.Equal(HttpStatusCode.NoContent, (await Associate(http, Precede, Essais, a, $"{Essais}({b})")).Status);

            // côté « précède » de a : les essais qui le suivent ; côté « suit » de b : ceux qui le précèdent
            Assert.Equal(["B"], await Nav(http, Essais, a, Precede, "pptst_libelle"));
            Assert.Equal(["A"], await Nav(http, Essais, b, Suit, "pptst_libelle"));
            Assert.Empty(await Nav(http, Essais, a, Suit, "pptst_libelle"));   // la navigation désigne le côté

            // la table peut s'associer à elle-même
            Assert.Equal(HttpStatusCode.NoContent, (await Associate(http, Precede, Essais, a, $"{Essais}({a})")).Status);
            Assert.Equal(["A", "B"], (await Nav(http, Essais, a, Precede, "pptst_libelle")).Order());
        }
    }

    // $expand sur une navigation N-N et filtre ContainValues d'une colonne N-N : non pris en charge (documenté). Les lignes
    // liées se lisent par navigation <set>(<id>)/<nav>, pas par $expand.
    [Fact]
    public async Task ExpandAndContainValuesUnsupported()
    {
        using var expand = await _http.GetAsync($"{Essais}({Essai1})?$expand={Intersect}");
        Assert.Equal(HttpStatusCode.BadRequest, expand.StatusCode);
        Assert.Contains("single-valued navigation", await expand.Content.ReadAsStringAsync());

        using var filter = await _http.GetAsync($"{Contacts}?$filter=Microsoft.Dynamics.CRM.ContainValues(PropertyName='{Intersect}',PropertyValues=[{Essai1}])");
        Assert.Equal(HttpStatusCode.BadRequest, filter.StatusCode);
    }
}
