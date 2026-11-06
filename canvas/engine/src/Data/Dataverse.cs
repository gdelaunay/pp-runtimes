// Connexion à un environnement Dataverse (Web API v9.2). Jeton : DefaultAzureCredential (variables AZURE_TENANT_ID,
// AZURE_CLIENT_ID et AZURE_CLIENT_SECRET d'un utilisateur d'application en CI, session az en dev), gardé jusqu'à son expiration ;
// aucun sur une adresse locale (DataWorld, service compatible du dossier database/).
using System.Net.Http.Headers;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class Dataverse
{
    readonly HttpClient _http;
    readonly AppData _data;

    public Dataverse(Uri url, AppData data, TokenCredential? credential = null)
    {
        _data = data;
        HttpMessageHandler handler = url.IsLoopback ? new HttpClientHandler()
            : new TokenHandler(credential ?? new DefaultAzureCredential(), $"{url.GetLeftPart(UriPartial.Authority)}/.default");
        _http = new HttpClient(handler)
        {
            BaseAddress = new Uri($"{url.GetLeftPart(UriPartial.Authority)}/api/data/v9.2/"),
        };
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _http.DefaultRequestHeaders.Add("OData-MaxVersion", "4.0");
        _http.DefaultRequestHeaders.Add("OData-Version", "4.0");
    }

    public ITableStore Store(DataSource source) => new DataverseStore(_http, source, _data);

    // Identifiant de l'environnement Power Platform (connecteurs : Data/ConnectorClient)
    public async Task<string> EnvironmentIdAsync()
    {
        using var response = await _http.GetAsync("RetrieveCurrentOrganization(AccessType=@a)?@a=Microsoft.Dynamics.CRM.EndpointAccessType'Default'");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("Detail").GetProperty("EnvironmentId").GetString()!;
    }
}
