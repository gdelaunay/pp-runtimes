// Requêtes de DataverseStore, sur un faux serveur : pages des lectures, forme des écritures relevée au player
using System.Net;
using System.Text.Json.Nodes;
using PpCanvas.Data;

namespace PpCanvas.Tests;

public class DataverseStoreTests
{
    sealed class Recorder : HttpMessageHandler
    {
        public readonly List<(HttpRequestMessage Request, string Body)> Requests = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Requests.Add((request, request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancel)));
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }

    // Lectures : chaque GET reçoit la page suivante de `pages` (lignes vides, @odata.nextLink si elle en porte un)
    sealed class Pager(params (int Rows, string? Next)[] pages) : HttpMessageHandler
    {
        public readonly List<HttpRequestMessage> Requests = [];

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancel)
        {
            var (rows, next) = pages[Requests.Count];
            Requests.Add(request);
            var json = new JsonObject { ["value"] = new JsonArray([.. Enumerable.Range(0, rows).Select(_ => new JsonObject())]) };
            if (next != null) json["@odata.nextLink"] = next;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json.ToJsonString()) };
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(Send(request, cancel));
    }

    static (DataverseStore Store, T Server) Store<T>(T server) where T : HttpMessageHandler
    {
        var data = Fixtures.Load("Dataverse").Data;
        var http = new HttpClient(server) { BaseAddress = new Uri("https://org.test/api/data/v9.2/") };
        return (new DataverseStore(http, data.Sources.Single(s => s.Name == "Projets pp"), data), server);
    }

    // Requête déléguée par pages : Prefer odata.maxpagesize, page suivante par @odata.nextLink (relatif à la racine du
    // service : Dataworld), jeton rendu au runtime ; nombre de lignes fixé : $top, sans pagination
    [Fact]
    public async Task QueryPages()
    {
        var (store, server) = Store(new Pager((2, "pptst_ppprojets?$skiptoken=2"), (1, null), (3, null)));
        var first = await store.QueryAsync(new TableQuery(null, [], null), 2);
        Assert.Equal(2, first.Rows.Count);
        Assert.Equal("odata.maxpagesize=2", Assert.Single(server.Requests[0].Headers.GetValues("Prefer")));
        Assert.Equal("https://org.test/api/data/v9.2/pptst_ppprojets?$skiptoken=2", first.Next);
        var last = await store.QueryAsync(new TableQuery(null, [], null), 2, first.Next);
        Assert.Equal((1, null), (last.Rows.Count, last.Next));
        Assert.Equal(first.Next, server.Requests[1].RequestUri!.AbsoluteUri);

        var top = await store.QueryAsync(new TableQuery(null, [], 3), 2);
        Assert.Equal((3, null), (top.Rows.Count, top.Next));
        Assert.Contains("$top=3", server.Requests[2].RequestUri!.Query);
        Assert.False(server.Requests[2].Headers.Contains("Prefer"));
    }

    // Lecture non déléguée : pages suivies jusqu'à la limite de lignes de l'app ; page suivante sur un autre hôte : refusée
    [Fact]
    public async Task ReadUpToLimit()
    {
        var (store, server) = Store(new Pager((2, "pptst_ppprojets?$skiptoken=2"), (2, "pptst_ppprojets?$skiptoken=4")));
        Assert.Equal(3, store.Read(3).Count);
        Assert.Equal("odata.maxpagesize=1", Assert.Single(server.Requests[1].Headers.GetValues("Prefer")));

        var (foreign, _) = Store(new Pager((1, "https://ailleurs.test/api/data/v9.2/pptst_ppprojets?$skiptoken=1")));
        await Assert.ThrowsAsync<RejectedException>(() => foreign.QueryAsync(new TableQuery(null, [], null), 1));
    }

    // Réponse fixe à chaque GET
    sealed class Fixed(string json) : HttpMessageHandler
    {
        public readonly List<HttpRequestMessage> Requests = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }

    // Comptage d'une table entière (relevé) : RetrieveTotalRecordCount, le décompte en cache de Dataverse, rendu tel quel
    [Fact]
    public async Task WholeTableCount()
    {
        var (store, server) = Store(new Fixed("""{"EntityRecordCountCollection":{"Count":1,"IsReadOnly":false,"Keys":["pptst_ppprojet"],"Values":[0]}}"""));
        Assert.Equal(0, await store.AggregateAsync(new TableQuery(null, [], null), Aggregate.Count, null));
        Assert.Equal("/api/data/v9.2/RetrieveTotalRecordCount(EntityNames=[%22pptst_ppprojet%22])", Assert.Single(server.Requests).RequestUri!.PathAndQuery);
    }

    static (DataverseStore Store, Recorder Server) Store() => Store(new Recorder());

    // Lookup vidé : un seul PATCH, "_<lookup>_value": null et l'en-tête AutoDisassociate (pas de DELETE …/$ref)
    [Fact]
    public async Task ClearedLookupInOnePatch()
    {
        var (store, server) = Store();
        var key = Guid.NewGuid();
        await store.UpdateAsync(key, new Dictionary<string, object?> { ["pptst_TachePrincipale"] = null });
        var (request, body) = Assert.Single(server.Requests);
        Assert.Equal(HttpMethod.Patch, request.Method);
        Assert.EndsWith($"pptst_ppprojets({key})", request.RequestUri!.ToString());
        Assert.Equal("true", Assert.Single(request.Headers.GetValues("AutoDisassociate")));
        var json = JsonNode.Parse(body)!.AsObject();
        Assert.True(json.ContainsKey("_pptst_tacheprincipale_value"));
        Assert.Null(json["_pptst_tacheprincipale_value"]);
    }

    // Lookup posé : @odata.bind, sans AutoDisassociate ; rien à écrire : aucune requête
    [Fact]
    public async Task SetLookupAndNothingToWrite()
    {
        var (store, server) = Store();
        var target = Guid.NewGuid();
        await store.UpdateAsync(Guid.NewGuid(), new Dictionary<string, object?> { ["pptst_TachePrincipale"] = target });
        await store.UpdateAsync(Guid.NewGuid(), new Dictionary<string, object?>());
        var (request, body) = Assert.Single(server.Requests);
        Assert.False(request.Headers.Contains("AutoDisassociate"));
        Assert.Equal($"/pptst_pptaches({target})", JsonNode.Parse(body)!["pptst_TachePrincipale@odata.bind"]!.GetValue<string>());
    }
}
