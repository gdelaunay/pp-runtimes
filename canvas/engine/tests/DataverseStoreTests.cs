// Requêtes de DataverseStore, sur un faux serveur : forme des écritures relevée au player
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

    static (DataverseStore Store, Recorder Server) Store()
    {
        var data = Fixtures.Load("Dataverse").Data;
        var server = new Recorder();
        var http = new HttpClient(server) { BaseAddress = new Uri("https://org.test/api/data/v9.2/") };
        return (new DataverseStore(http, data.Sources.Single(s => s.Name == "Projets pp"), data), server);
    }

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
